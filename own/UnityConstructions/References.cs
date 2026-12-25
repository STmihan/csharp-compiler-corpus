using System;
using UnityEngine;

namespace UnityConstructions
{
    public struct Body
    {
        public Vector3 position;
        public Vector3 velocity;
        public int hits;
        public int Hit() => ++hits;
        public readonly float Height => position.y;
    }

    /// <summary>Components kept in an array and given out by reference, as an entity component system does.</summary>
    public class Pool<T> where T : struct
    {
        T[] items = new T[2];
        int count;

        public int Count => count;
        public ref T this[int index] => ref items[index];
        public ref readonly T Peek(int index) => ref items[index];

        public ref T Add(in T item)
        {
            if (count == items.Length) Array.Resize(ref items, count * 2);
            ref T slot = ref items[count++];
            slot = item;
            return ref slot;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);

        public struct Enumerator
        {
            readonly Pool<T> pool;
            int at;
            internal Enumerator(Pool<T> pool) { this.pool = pool; at = -1; }
            public bool MoveNext() => ++at < pool.count;
            public ref T Current => ref pool.items[at];
        }
    }

    public static class References
    {
        public static void Push(this ref Body body, in Vector3 force) => body.velocity += force;

        static ref Body Lower(ref Body a, ref Body b) => ref a.position.y <= b.position.y ? ref a : ref b;

        public static string Moved()
        {
            var pool = new Pool<Body>();
            pool.Add(new Body { velocity = Vector3.up }).position.x = 3;
            pool.Add(default).hits++;
            ref var third = ref pool.Add(new Body { position = new Vector3(1, 2, 4) });
            third.velocity.z -= 2;
            third.Push(Vector3.one);

            foreach (ref var body in pool)
            {
                body.position += body.velocity * 0.5f;
                body.Hit();
            }
            pool[0].velocity.y *= 4;
            pool[1].position[2] = 9;
            pool[pool.Count - 1].hits += pool[1].hits;

            ref Body lower = ref Lower(ref pool[0], ref pool[1]);
            lower.position.y = -1;
            lower = ref pool[2];
            lower.hits <<= 2;

            string text = "";
            foreach (ref readonly var body in pool) text += $"{body.position} {body.velocity} {body.hits}; ";
            return text;
        }

        /// <summary>A method that may change a struct works on a copy, where the reference is read-only.</summary>
        public static string Copied(Pool<Body> pool)
        {
            ref readonly Body seen = ref pool.Peek(0);
            int first = seen.Hit(), second = seen.Hit();
            pool[0].hits = 7;
            Body copy = pool[0];
            copy.hits = 1;
            return $"{first} {second} {seen.hits} {seen.Height} {copy.Hit()} {pool[0].Hit()} {Counted(pool[0])} {pool[0].hits}";
        }

        static int Counted(in Body body) => body.Hit() + body.Hit();

        /// <summary>A property gives out a copy of a struct, so that is changed and put back.</summary>
        public static string Assigned(Transform transform)
        {
            var position = transform.position;
            position.x += 2;
            transform.position = position;
            transform.position += Vector3.forward * 2;
            var scale = transform.localScale;
            scale.Scale(new Vector3(2, 3, 4));
            transform.localScale = scale;
            transform.localScale *= 0.5f;
            var grid = new Vector3[2, 2];
            grid[1, 0].y = 5;
            ref float cell = ref grid[1, 0].y;
            cell++;
            var holder = (Name: "h", Place: Vector3.zero);
            holder.Place.z = 1;
            holder.Place.Scale(new Vector3(1, 1, 8));
            return $"{transform.position} {transform.localScale} {grid[1, 0]} {holder.Place}";
        }
    }
}
