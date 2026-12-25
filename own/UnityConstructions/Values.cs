using UnityEngine;

namespace UnityConstructions
{
    public class Masks
    {
        public LayerMask mask;
        public LayerMask Blocked { get; set; } = 1 << 3;
    }

    /// <summary>Operators that are found only through the conversions a struct has.</summary>
    public static class Values
    {
        public static string Layers(GameObject target)
        {
            LayerMask mask = LayerMask.GetMask("Default", "Water");
            mask |= 1 << 8;
            mask |= LayerMask.GetMask("UI");
            LayerMask others = ~mask;
            mask &= ~(1 << 4);
            mask ^= 3;
            var masks = new Masks { mask = 6 };
            masks.mask |= mask;
            masks.mask <<= 1;
            masks.Blocked |= masks.mask;
            masks.Blocked &= ~masks.mask;
            bool isHit = (mask & (1 << target.layer)) != 0, isEmpty = mask == 0, isSame = mask == others;
            int count = 0;
            for (int bits = mask; bits != 0; bits &= bits - 1) count++;
            return $"{mask.value} {others.value} {masks.mask.value} {masks.Blocked.value} {isHit} {isEmpty} {isSame} {count} {-mask} {mask >> 1}";
        }

        static string Named(Vector3 v) => "3" + v;
        static string Named(float f) => "f" + f;
        static string Planar(Vector2 v) => "2" + v;
        static string Last(params Vector3[] all) => all[all.Length - 1].ToString();

        public static string Vectors(bool flag)
        {
            Vector2 flat = new Vector2(1.5f, 2);
            Vector3 deep = flat;
            Vector3 sum = deep + (Vector3)flat;
            deep += (Vector3)(flat * 2);
            flat -= (Vector2)Vector3.one;
            flat *= 2;
            Vector4 wide = deep;
            Vector2 cut = wide;
            Vector3 chosen = flag ? flat : Vector3.forward;
            Vector3? maybe = flat;
            Vector2? none = null;
            Vector3? lifted = none;
            Vector3[] path = { flat, Vector2.up, new Vector3(1, 2, 3), wide };
            var (x, y) = (flat.x, (double)flat.y);
            bool isUp = Vector3.up == (Vector3)Vector2.up;
            return $"{sum} {deep} {flat} {wide} {cut} {chosen} {maybe} {lifted.HasValue} {path[1]} {path[3]} {x + y} {isUp} "
                + $"{Named(flat)} {Planar(sum)} {Last(flat, Vector2.right)} {2 * -deep}";
        }

        public static string Colors()
        {
            Color color = new Color(1, 0.5f, 0.25f);
            Color32 small = color;
            Color back = new Color32(255, 0, 255, 0);
            Vector4 vector = color * 0.5f;
            color = vector;
            color.a = 1;
            small.r /= 2;
            small.g += 200;
            small.b++;
            return $"{color} {small} {back} {vector} {(Color)(Vector4)Vector3.one}";
        }

        /// <summary>`field` is a name like any other before C# 14.</summary>
        public class Named14
        {
            int field = 3;
            public int Doubled { get => field * 2; set => field = value; }
        }

        public static string Contextual()
        {
            var named = new Named14();
            int before = named.Doubled;
            named.Doubled = 5;
            return before + " " + named.Doubled;
        }
    }
}
