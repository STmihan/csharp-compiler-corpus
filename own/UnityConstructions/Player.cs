using System;
using UnityEngine;

namespace UnityConstructions
{
    /// <summary>Unity saves fields in the order of the metadata, and finds them by their attributes. This type
    /// goes on in Player.State.cs.</summary>
    [RequireComponent(typeof(Transform)), RequireComponent(typeof(Enemy))]
    public partial class Player : MonoBehaviour
    {
        const int MaxHealth = 100;
        static int created;

        [Header("Health"), SerializeField] int health = MaxHealth;
        [field: SerializeField] public int Armor { get; private set; } = 5;
        [SerializeField, Range(0, 1.5f)] float speed = 1.5f, jump = 0.5f;
        public string title = "none";
        [field: SerializeField, Header("Name", order = 2)] public string DisplayName { get; set; }
        [NonSerialized] public int hidden = created++;
        [field: NonSerialized] public event Action Died;
        public int Total => health + Armor;
    }
}
