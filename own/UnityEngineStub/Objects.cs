// A small stand-in for the part of UnityEngine that code compiled for Unity is shaped by: the types and
// operators it is bound against. It is written for this corpus from how Unity documents them to behave,
// has none of Unity's code, and does nothing but what the scenarios in own/UnityConstructions need.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    /// <summary>An object that can be destroyed while there still are references to it, and equals null then.</summary>
    public class Object
    {
        static int lastId;
        readonly int id = ++lastId;

        /// <summary>How often the operators below were called: which one the compiler chose shows here.</summary>
        public static int Comparisons;

        public string name = "";
        bool destroyed;

        public int GetInstanceID() => id;

        public static void DestroyImmediate(Object target)
        {
            if (target is null) return;
            target.destroyed = true;
            target.OnDestroyed();
        }

        protected virtual void OnDestroyed() { }

        static bool IsAlive(Object target) => target is object && !target.destroyed;

        static bool AreSame(Object left, Object right)
        {
            Comparisons++;
            bool isLeftAlive = IsAlive(left), isRightAlive = IsAlive(right);
            return isLeftAlive && isRightAlive ? ReferenceEquals(left, right) : isLeftAlive == isRightAlive;
        }

        public static bool operator ==(Object left, Object right) => AreSame(left, right);
        public static bool operator !=(Object left, Object right) => !AreSame(left, right);
        public static implicit operator bool(Object target)
        {
            Comparisons++;
            return IsAlive(target);
        }

        public override bool Equals(object other) => other is Object target && AreSame(this, target);
        public override int GetHashCode() => id;
        public override string ToString() => IsAlive(this) ? name + " (" + GetType().Name + ")" : "null";
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public sealed class GameObject : Object
    {
        readonly List<Component> components = new List<Component>();
        public readonly Transform transform;
        public int layer;

        public GameObject(string name)
        {
            this.name = name;
            transform = AddComponent<Transform>();
        }

        public T AddComponent<T>() where T : Component, new()
        {
            var component = new T { name = name };
            component.Attach(this);
            components.Add(component);
            return component;
        }

        /// <summary>The first component of a type, which may be an interface, or null.</summary>
        public T GetComponent<T>()
        {
            foreach (Component component in components)
            {
                if (component is T found && component) return found;
            }
            return default;
        }

        public bool TryGetComponent<T>(out T component)
        {
            component = GetComponent<T>();
            return component is object;
        }

        protected override void OnDestroyed()
        {
            foreach (Component component in components) DestroyImmediate(component);
        }
    }

    public class Component : Object
    {
        GameObject owner;
        internal void Attach(GameObject target) => owner = target;
        public GameObject gameObject => owner;
        public Transform transform => owner.transform;
        public T GetComponent<T>() => owner.GetComponent<T>();
        public bool TryGetComponent<T>(out T component) => owner.TryGetComponent(out component);
    }

    /// <summary>It is enumerated through the interface that is not generic, as Unity's is.</summary>
    public sealed class Transform : Component, IEnumerable
    {
        readonly List<Transform> children = new List<Transform>();
        Transform above;

        public Vector3 position { get; set; }
        public Vector3 localScale { get; set; } = Vector3.one;
        public int childCount => children.Count;
        public Transform GetChild(int index) => children[index];

        public Transform parent
        {
            get => above;
            set
            {
                if (above is object) above.children.Remove(this);
                above = value;
                if (above is object) above.children.Add(this);
            }
        }

        public IEnumerator GetEnumerator() => children.GetEnumerator();
    }

    public class Behaviour : Component
    {
        public bool enabled { get; set; } = true;
    }
}
