using System;
using System.Collections.Generic;

namespace Constructions;

/// <summary>An indexer read through every construction a type has of it.</summary>
public interface ILookup<in TKey, out TValue> { TValue this[TKey key] { get; } }

public interface IStore<in TKey, TValue>
{
    TValue this[TKey key] { get; set; }
    TValue this[TKey key, int depth] { get; }
}

public interface ISlots<T> { ref T this[T like, int at] { get; } }
public interface IByRef<T> { string this[in T value] { get; } }
public interface IWithDefault<T> { string this[T value, string suffix = "!"] { get; } }
public interface IMany<T> { string this[params T[] values] { get; } }

/// <summary>One name, two constructions, and a third way to index of its own.</summary>
public interface ICatalog : ILookup<int, string>, ILookup<string, int> { bool this[bool flag] { get; } }

public interface IBoth : IStore<int, string>, IStore<string, string> { }
public interface IDeep : IBoth, IStore<char, string> { }

public interface IArithmetic<TSelf, TOther> where TSelf : IArithmetic<TSelf, TOther>
{
    static abstract TSelf Add(TSelf left, TOther right);
    static abstract TSelf operator +(TSelf left, TOther right);
    static virtual string Name(TOther other) => typeof(TOther).Name;
}

public interface ISink<in T> { void Put(T value); }
public interface IConvert<T> { T Convert(T value); int Count(T value) => 1; }
