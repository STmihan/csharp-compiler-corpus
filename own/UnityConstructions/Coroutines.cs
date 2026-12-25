using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace UnityConstructions
{
    public class Spawner : MonoBehaviour
    {
        public readonly List<string> Log = new List<string>();
        public bool IsReady;
        int spawned;

        sealed class Scope : IDisposable
        {
            readonly Spawner owner;
            readonly string what;
            public Scope(Spawner owner, string what) { this.owner = owner; this.what = what; owner.Log.Add("+" + what); }
            public void Dispose() => owner.Log.Add("-" + what);
        }

        /// <summary>`finally` runs whether the routine ends, returns early or is stopped between two yields.</summary>
        public IEnumerator Guarded(int count, int stopAt)
        {
            Log.Add("start");
            try
            {
                for (int i = 0; i < count; i++)
                {
                    if (i == stopAt) yield break;
                    try
                    {
                        Log.Add("step " + i);
                        yield return null;
                        Log.Add("after " + i);
                    }
                    finally
                    {
                        Log.Add("inner " + i);
                    }
                }
                Log.Add("all");
            }
            finally
            {
                spawned += count;
                Log.Add("outer " + spawned);
            }
            Log.Add("end");
        }

        /// <summary>Variables of the routine that lambdas have captured, one of each turn of the loop.</summary>
        public IEnumerator Captured(string prefix, List<Func<string>> later)
        {
            int total = 0;
            foreach (string name in new[] { "a", "b", "c" })
            {
                int length = later.Count;
                later.Add(() => $"{prefix}{name}{length}{total}");
                yield return null;
                total += 10;
                length++;
            }
            Action finish = () => { total++; prefix += "."; spawned = total; };
            finish();
            yield return new WaitUntil(() => IsReady && total > 0);
            finish();
            Log.Add($"captured {total} {spawned}");
        }

        public IEnumerator Nested()
        {
            using (new Scope(this, "nested"))
            {
                yield return Inner(2);
                Coroutine other = StartCoroutine(Inner(1));
                yield return other;
                Log.Add("waited " + other.IsDone);
                yield return new WaitForSeconds(Time.deltaTime * 2);
                Log.Add("rested");
            }

            IEnumerator Inner(int turns)
            {
                using var scope = new Scope(this, "inner" + turns);
                while (turns-- > 0) yield return new WaitForEndOfFrame();
            }
        }

        /// <summary>An error is caught in a part without `yield`, which may not be in a `try` that catches.</summary>
        public IEnumerator Failing(Func<int, int> work)
        {
            for (int i = 0; i < 3; i++)
            {
                Exception error = null;
                int result = 0;
                try { result = work(i); }
                catch (InvalidOperationException e) when (e.Message.Length > 0) { error = e; }
                if (error != null)
                {
                    Log.Add("failed " + error.Message);
                    continue;
                }
                switch (result)
                {
                    case 0: yield return null; Log.Add("zero"); break;
                    case 1: goto default;
                    default: Log.Add("result " + result); yield return result; break;
                }
            }
        }

        public static IEnumerable<T> Every<T>(List<T> items, int step) where T : struct
        {
            int at = 0;
            foreach (T item in items)
            {
                if (at++ % step == 0) yield return item;
            }
        }

        public IEnumerator Children(Transform parent)
        {
            foreach (Transform child in parent)
            {
                Vector3 position = child.position;
                position.y += 1;
                child.position = position;
                yield return null;
                Log.Add(child.name + child.position);
            }
        }
    }
}
