using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

namespace UnityConstructions
{
    [StructLayout(LayoutKind.Explicit)]
    public struct Bits
    {
        [FieldOffset(0)] public float single;
        [FieldOffset(0)] public int integer;
        [FieldOffset(0)] public byte lowest;
        [FieldOffset(3)] public byte highest;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct Packed { public byte kind; public int id; public short size; }

    [StructLayout(LayoutKind.Sequential, Size = 32)]
    public struct Padded { public int id; }

    public struct Loose { public byte kind; public int id; public short size; }

    public unsafe struct Packet
    {
        public int length;
        public fixed byte data[16];
        public fixed float weights[4];
        public Vector3 origin;

        public int Sum()
        {
            int sum = 0;
            for (int i = 0; i < length; i++) sum += data[i];
            return sum;
        }
    }

    /// <summary>Memory of its own, as the native containers of Unity have.</summary>
    public unsafe struct Buffer<T> : IDisposable where T : unmanaged
    {
        T* items;
        public int Length { get; private set; }

        public Buffer(int length)
        {
            items = (T*)Marshal.AllocHGlobal(length * sizeof(T));
            Length = length;
            for (T* at = items; at < items + length; at++) *at = default;
        }

        public ref T this[int index] => ref items[index];
        public T* Pointer => items;
        public readonly long Bytes => (byte*)(items + Length) - (byte*)items;
        public Span<T> AsSpan() => new Span<T>(items, Length);

        public void Dispose()
        {
            Marshal.FreeHGlobal((IntPtr)items);
            items = null;
            Length = 0;
        }
    }

    public static unsafe class Memory
    {
        public static string Sizes() =>
            $"{sizeof(Bits)} {sizeof(Packed)} {sizeof(Padded)} {sizeof(Loose)} {sizeof(Packet)} {SizeOf<Vector3>()} {SizeOf<Buffer<int>>() == 2 * sizeof(void*)}"
            + $" {Marshal.OffsetOf<Packed>("size")} {Marshal.OffsetOf<Loose>("size")}";

        static int SizeOf<T>() where T : unmanaged => sizeof(T);

        public static string Overlaid()
        {
            var bits = new Bits { single = 1 };
            int one = bits.integer;
            bits.highest = 0xC0;
            return $"{one:x} {bits.integer:x} {bits.single} {bits.lowest}";
        }

        public static string FixedBuffers()
        {
            var packet = new Packet { length = 5, origin = Vector3.up };
            for (int i = 0; i < 16; i++) packet.data[i] = (byte)(i * i);
            packet.data[1] += 9;
            packet.data[2] <<= 1;
            packet.weights[3] = 0.5f;
            Packet copy = packet;
            copy.data[0] = 100;
            Packet* pointer = &copy;
            pointer->weights[3]++;
            pointer->origin.z = pointer->data[4];
            var boxed = new[] { packet };
            fixed (byte* start = boxed[0].data) start[3] = 1;
            boxed[0].data[4]--;
            return $"{packet.Sum()} {copy.Sum()} {boxed[0].Sum()} {copy.weights[3]} {copy.origin}";
        }

        public static string Pointers()
        {
            using var buffer = new Buffer<Vector3>(4);
            for (int i = 0; i < buffer.Length; i++) buffer[i] = new Vector3(i, i * 2, 0);
            buffer[1].z = 7;
            buffer[2] += buffer[1];
            Vector3* at = buffer.Pointer + 2;
            at->x *= 2;
            (*at).y--;
            at[1].z = (at - 1)->z;
            Vector3 last = *++at;
            float sum = 0;
            foreach (ref readonly Vector3 v in buffer.AsSpan()) sum += v.x + v.y + v.z;

            int* local = stackalloc int[] { 3, 1, 2 };
            Span<int> span = stackalloc int[4];
            span[1] = local[0] + *(local + 2);
            char[] letters = { 'a', 'b', 'c' };
            fixed (char* text = "unity", first = letters)
            {
                *first = text[2];
                first[2] = *(text + 4);
            }
            return $"{buffer[2]} {last} {sum} {buffer.Bytes} {span[1]} {new string(letters)}";
        }

        static int Add(int a, int b) => a + b;
        static int Multiply(int a, int b) => a * b;
        static void Increase(ref int value, Vector3 by) => value += (int)by.x;
        static T Same<T>(T value) => value;
        [UnmanagedCallersOnly] static int Native(int value) => -value;

        static int Fold(int[] items, int start, delegate*<int, int, int> step)
        {
            foreach (int item in items) start = step(start, item);
            return start;
        }

        public static string FunctionPointers()
        {
            int[] items = { 2, 3, 4 };
            delegate*<int, int, int> step = &Add;
            int sum = Fold(items, 0, step), product = Fold(items, 1, &Multiply);
            var table = stackalloc delegate*<int, int, int>[2];
            table[0] = &Multiply;
            table[1] = step;
            delegate*<ref int, Vector3, void> increase = &Increase;
            int value = table[0](5, 6);
            increase(ref value, Vector3.one * 3);
            delegate*<string, string> same = &Same<string>;
            delegate* unmanaged<int, int> native = &Native;
            void* address = step;
            bool isAdd = (delegate*<int, int, int>)address == step;
            return $"{sum} {product} {value} {table[1](1, 1)} {same("s")} {native(8)} {isAdd}";
        }

        static void Advance<T>(ref Span<T> span, T first)
        {
            span[0] = first;
            span = span.Slice(1);
        }

        /// <summary>The stub has a `Span` and an `AsSpan` of its own in `System`, which are internal: these are the
        /// ones of the framework.</summary>
        public static string Hidden()
        {
            int[] items = { 1, 2, 3, 4 };
            var span = items.AsSpan(0, 3);
            Advance(ref span, 10);
            Advance(ref span, 20);
            Type hidden = typeof(UnityEngine.Object).Assembly.GetType("System.Span`1");
            return $"{string.Join(",", items)} {span.Length} {typeof(Span<int>).Assembly == typeof(object).Assembly} {hidden.IsNotPublic}";
        }

        public static string Reinterpreted()
        {
            int[] numbers = { 1, 0x3F800000, 3 };
            ref float asFloat = ref Unsafe.As<int, float>(ref numbers[1]);
            asFloat *= 2;
            fixed (int* start = &numbers[0])
            {
                long both = *(long*)start;
                ((short*)start)[4] = -1;
                return $"{numbers[1]:x} {both:x} {numbers[2]:x}";
            }
        }
    }
}
