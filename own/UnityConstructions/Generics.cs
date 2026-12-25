using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace UnityConstructions
{
    public interface IVisitor
    {
        string Visit<T>(T value);
        string VisitAll<T>(params T[] values) => string.Join("+", Array.ConvertAll(values, value => Visit(value)));
    }

    public abstract class Visitor : IVisitor
    {
        public virtual string Visit<T>(T value) => $"{typeof(T).Name}:{value}";
        public abstract string Pair<T, U>(T first, U second) where T : struct;
    }

    public class Quoting : Visitor
    {
        public override string Visit<T>(T value) => "'" + base.Visit(value) + "'";
        public override string Pair<T, U>(T first, U second) => $"{Visit(first)}{Visit(second)}{default(T)}{second is null}";
    }

    public sealed class Listing<TOwner> : Quoting, IVisitor
    {
        public override string Visit<T>(T value) => typeof(TOwner).Name + base.Visit(new List<T> { value }.Count);
        string IVisitor.Visit<T>(T value) => "explicit " + Visit(value);
    }

    public static class TypeCounter
    {
        static int next;
        internal static int Next() => next++;
    }

    /// <summary>Each construction has fields of its own, set once and in the order they are written.</summary>
    public static class TypeId<T>
    {
        public static readonly int Value = TypeCounter.Next();
        public static readonly string Name = typeof(T).Name + Value;
        public static int Uses;

        public static class Nested<U>
        {
            public static string Seen = typeof(T).Name + "/" + typeof(U).Name;
            public static readonly List<(T, U)> Items = new List<(T, U)>();
        }
    }

    public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>, new()
    {
        static T instance;
        public static int Created { get; private set; }

        public static T Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject(typeof(T).Name).AddComponent<T>();
                    Created++;
                    instance.OnCreated();
                }
                return instance;
            }
        }

        protected virtual void OnCreated() { }
    }

    public class AudioManager : Singleton<AudioManager> { public int volume = 3; }
    public class GameManager : Singleton<GameManager>
    {
        public int score;
        protected override void OnCreated() => score = AudioManager.Instance.volume * 2;
    }

    public static class EventBus<T> where T : struct
    {
        static event UnityAction<T> Raised;
        public static void Subscribe(UnityAction<T> listener) => Raised += listener;
        public static void Unsubscribe(UnityAction<T> listener) => Raised -= listener;
        public static bool Publish(T message)
        {
            Raised?.Invoke(message);
            return Raised != null;
        }
    }

    public static class Generics
    {
        public static string Virtual(IVisitor visitor, Visitor known) =>
            $"{visitor.Visit(1)} {visitor.Visit("s")} {visitor.Visit<object>(null)} {visitor.VisitAll(1.5f, 2)} "
            + $"{known.Visit(Vector2.up)} {known.Pair(1, "x")} {known.Pair<Vector2, Enemy>(default, null)}";

        public static string VirtualOn<T>(T visitor) where T : Visitor
        {
            Func<int, string> bound = visitor.Visit;
            Func<string, string> text = visitor.Visit<string>;
            return bound(5) + text("t") + visitor.Pair(2.5f, bound == null);
        }

        static int Use<T>() => ++TypeId<T>.Uses;

        public static string Statics()
        {
            string first = TypeId<int>.Name + TypeId<string>.Name + TypeId<List<int>>.Name + TypeId<int>.Name;
            Use<int>(); Use<int>(); Use<string>();
            TypeId<int>.Nested<string>.Seen += "!";
            TypeId<int>.Nested<string>.Items.Add((1, "one"));
            return $"{first} {TypeId<int>.Uses} {TypeId<string>.Uses} {TypeId<Enemy>.Uses} {TypeId<int>.Nested<string>.Seen} "
                + $"{TypeId<string>.Nested<int>.Seen} {TypeId<int>.Nested<string>.Items.Count} {TypeId<string>.Nested<int>.Items.Count}";
        }

        public static string Singletons()
        {
            GameManager first = GameManager.Instance;
            first.score++;
            string text = $"{GameManager.Instance.score} {GameManager.Created} {AudioManager.Created} {first == GameManager.Instance}";
            UnityEngine.Object.DestroyImmediate(first);
            return text + $" {first == null} {GameManager.Instance.score} {GameManager.Created} {AudioManager.Created}";
        }

        public static string Published()
        {
            string log = "";
            void OnInt(int value) => log += "int" + value + " ";
            UnityAction<Vector2> onVector = v => log += v + " ";
            EventBus<int>.Subscribe(OnInt);
            EventBus<int>.Subscribe(OnInt);
            EventBus<Vector2>.Subscribe(onVector);
            EventBus<int>.Publish(1);
            EventBus<Vector2>.Publish(Vector3.up);
            EventBus<int>.Unsubscribe(OnInt);
            EventBus<int>.Publish(2);
            EventBus<Vector2>.Unsubscribe(onVector);
            return log + EventBus<Vector2>.Publish(default) + EventBus<char>.Publish('c');
        }
    }
}
