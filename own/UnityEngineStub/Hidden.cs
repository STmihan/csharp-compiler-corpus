using System.Runtime.CompilerServices;

// Not UnityConstructions: what is internal here stays hidden from it.
[assembly: InternalsVisibleTo("UnityEngineStub.Tests")]

namespace System
{
    /// <summary>A copy of a type of the framework under its own name, as plugins for Unity carry them from before the
    /// framework had it. Whoever refers to this assembly must not find it.</summary>
    internal readonly ref struct Span<T>
    {
        readonly T[] items;
        readonly int start;
        public readonly int Length;
        public Span(T[] items, int start, int length) { this.items = items; this.start = start; Length = length; }
        public ref T this[int index] => ref items[start + index];
    }

    internal static class MemoryExtensions
    {
        public static Span<T> AsSpan<T>(this T[] array, int start, int length) => new Span<T>(array, start, length);
    }
}
