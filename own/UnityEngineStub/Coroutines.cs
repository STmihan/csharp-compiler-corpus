using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class YieldInstruction { }

    public sealed class WaitForSeconds : YieldInstruction
    {
        internal readonly float Seconds;
        public WaitForSeconds(float seconds) => Seconds = seconds;
    }

    public sealed class WaitForEndOfFrame : YieldInstruction { }

    public abstract class CustomYieldInstruction : IEnumerator
    {
        public abstract bool keepWaiting { get; }
        public object Current => null;
        public bool MoveNext() => keepWaiting;
        public virtual void Reset() { }
    }

    public sealed class WaitUntil : CustomYieldInstruction
    {
        readonly Func<bool> predicate;
        public WaitUntil(Func<bool> predicate) => this.predicate = predicate;
        public override bool keepWaiting => !predicate();
    }

    /// <summary>A routine that runs, with the ones it waits for on top of it.</summary>
    public sealed class Coroutine : YieldInstruction
    {
        readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        float waitUntil;
        Coroutine waitFor;

        internal Coroutine(IEnumerator routine) => routines.Push(routine);

        public bool IsDone => routines.Count == 0;

        internal void Step(float now)
        {
            if (now < waitUntil || (waitFor != null && !waitFor.IsDone)) return;
            waitFor = null;
            while (routines.Count > 0)
            {
                IEnumerator routine = routines.Peek();
                if (!routine.MoveNext())
                {
                    routines.Pop();
                    (routine as IDisposable)?.Dispose();
                    continue;
                }
                switch (routine.Current)
                {
                    case WaitForSeconds wait: waitUntil = now + wait.Seconds; return;
                    case Coroutine other: waitFor = other; return;
                    case IEnumerator inner: routines.Push(inner); continue;
                    default: return;
                }
            }
        }

        internal void Stop()
        {
            while (routines.Count > 0) (routines.Pop() as IDisposable)?.Dispose();
        }
    }

    public class MonoBehaviour : Behaviour
    {
        readonly List<Coroutine> running = new List<Coroutine>();

        public Coroutine StartCoroutine(IEnumerator routine)
        {
            var started = new Coroutine(routine);
            running.Add(started);
            started.Step(Time.time);
            return started;
        }

        public void StopCoroutine(Coroutine routine)
        {
            running.Remove(routine);
            routine.Stop();
        }

        /// <summary>What Unity's player loop would do in one frame.</summary>
        public void RunFrame()
        {
            foreach (Coroutine routine in running.ToArray()) routine.Step(Time.time);
            running.RemoveAll(routine => routine.IsDone);
        }

        protected override void OnDestroyed()
        {
            foreach (Coroutine routine in running) routine.Stop();
            running.Clear();
        }
    }

    public static class Time
    {
        public static float deltaTime = 0.25f;
        public static float time;
    }
}
