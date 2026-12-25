using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityConstructions
{
    [Serializable]
    public struct Slot
    {
        public string item;
        [Range(1, 99)] public int count;
        [field: SerializeField] public bool IsLocked { get; set; }
    }

    public partial class Player
    {
        [SerializeField] Slot[] slots = { new Slot { item = "sword", count = 1 }, new Slot { count = 2, IsLocked = true } };
        [HideInInspector] public LayerMask ground = ~0;
        [SerializeReference] IDamageable shield;
        [field: SerializeField] protected Vector3 Spawn { get; private set; } = Vector3.up;

        public void Kill() => Died?.Invoke();
        public string Values() => $"{health} {Armor} {speed + jump} {title} {DisplayName ?? "-"} {hidden >= 0} {Spawn} {shield == null} {Total}";

        /// <summary>The fields of a type in the order of their tokens, each with its attributes.</summary>
        public static string FieldsOf(Type type)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var lines = type.GetFields(all).OrderBy(field => field.MetadataToken).Select(field =>
                $"  {field.Attributes} {field.FieldType.Name} {field.Name}: "
                + string.Join(", ", field.GetCustomAttributesData().Select(Described).OrderBy(text => text, StringComparer.Ordinal)));
            return type.Name + "\n" + string.Join("\n", lines);
        }

        static string Described(CustomAttributeData data)
        {
            var values = data.ConstructorArguments.Select(argument => FormattableString.Invariant($"{argument.Value}"))
                .Concat(data.NamedArguments.Select(argument => $"{argument.MemberName}={argument.TypedValue.Value}"));
            return data.AttributeType.Name + "(" + string.Join(" ", values) + ")";
        }
    }
}
