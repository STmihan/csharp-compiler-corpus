using UnityEngine;

namespace UnityConstructions
{
    public interface IDamageable { int Health { get; } }

    public class Enemy : MonoBehaviour, IDamageable
    {
        public int Health { get; set; } = 10;
        public Enemy target;
    }

    /// <summary>`==`, `!=` and `bool` of UnityEngine.Object are its own; `?.`, `??`, `is null` and patterns do not
    /// know of them. On a destroyed object the two kinds differ.</summary>
    public static class Objects
    {
        public static string Compared(Enemy enemy)
        {
            int before = Object.Comparisons;
            bool equal = enemy == null, unequal = null != enemy, truth = enemy, negated = !enemy;
            bool isNull = enemy is null, isNotNull = enemy is not null, isObject = enemy is object, reference = (object)enemy == null;
            return $"{equal} {unequal} {truth} {negated} | {isNull} {isNotNull} {isObject} {reference} | {Object.Comparisons - before} calls";
        }

        public static string Conditions(Enemy one, Enemy other)
        {
            int before = Object.Comparisons;
            string text = "";
            if (one && other) text += "both ";
            if (one || other) text += "any ";
            if (!one && other) text += "other ";
            if (one && one.target && one.target.Health > 0) text += "target ";
            text += one ? "one " : "none ";
            text += one != other ? "different " : "alike ";
            for (Enemy at = one; at; at = at.target) text += at.name + ",";
            return $"{text} {Object.Comparisons - before} calls";
        }

        public static string Coalesced(Enemy enemy, Enemy fallback)
        {
            int before = Object.Comparisons;
            // A destroyed enemy is not null to these, so its members are read and the fallback is not taken.
            string name = enemy?.name ?? "nobody";
            int health = enemy?.Health ?? -1;
            Enemy chosen = enemy ?? fallback;
            Enemy kept = enemy;
            kept ??= fallback;
            // This is what has to be written instead.
            Enemy alive = enemy ? enemy : fallback;
            string far = enemy?.target?.target?.name;
            return $"{name} {health} {chosen?.name} {kept?.name} {alive?.name} {far ?? "-"} | {Object.Comparisons - before} calls";
        }

        public static string Matched(Object target)
        {
            int before = Object.Comparisons;
            string kind = target switch
            {
                null => "null",
                Enemy { Health: > 5 and < 100 } strong => "strong " + strong.Health,
                Enemy => "weak",
                Component c when c => "component",
                Component => "dead component",
                _ => "other",
            };
            return $"{kind} | {Object.Comparisons - before} calls";
        }

        /// <summary>The constraint makes `==` the operator of UnityEngine.Object, on a value of a type parameter.</summary>
        public static string ComparedAs<T>(T target, T other) where T : Object
        {
            int before = Object.Comparisons;
            bool equal = target == null, unequal = target != null, truth = target, same = target == other;
            string text = target ? target.name : "gone";
            string name = target?.name ?? "nobody";
            T chosen = target ?? other;
            T alive = target ? target : other;
            if (!target) text += "!";
            return $"{equal} {unequal} {truth} {same} {text} {name} {chosen?.name} {alive?.name} | {Object.Comparisons - before} calls";
        }

        /// <summary>Without the constraint it is a comparison of references.</summary>
        public static string ComparedAsClass<T>(T target) where T : class
        {
            int before = Object.Comparisons;
            return $"{target == null} {target != null} {target is null} | {Object.Comparisons - before} calls";
        }

        public static string ComparedAsBoth<T>(T target) where T : MonoBehaviour, IDamageable
        {
            int before = Object.Comparisons;
            IDamageable damageable = target;
            string text = $"{target == null} {damageable == null} {target?.Health} {(target ? target.Health : 0)}";
            return $"{text} | {Object.Comparisons - before} calls";
        }

        public static T Find<T>(GameObject from, ref T cache) where T : Component
        {
            if (cache == null) cache = from.GetComponent<T>();
            return cache;
        }

        public static string Names(Transform parent)
        {
            string text = "";
            foreach (Transform child in parent) text += child ? child.name + " " : "gone ";
            return text;
        }
    }
}
