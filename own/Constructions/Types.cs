using System;
using System.Collections;
using System.Collections.Generic;

namespace Constructions;

public sealed class Catalog : ICatalog
{
    readonly List<string> names = new() { "zero", "one", "two" };
    public string this[int key] => names[key];
    public int this[string key] => names.IndexOf(key);
    public bool this[bool flag] => !flag;
}

/// <summary>Everything explicit, so that only the interfaces reach it.</summary>
public class Hidden : IDeep
{
    public readonly Dictionary<object, string> Values = new();
    public int Reads, Writes;
    string Read(object key) { Reads++; return Values.TryGetValue(key, out var v) ? v : "-"; }
    void Write(object key, string value) { Writes++; Values[key] = value; }
    string IStore<int, string>.this[int key] { get => Read(key); set => Write(key, value); }
    string IStore<string, string>.this[string key] { get => Read(key); set => Write(key, value); }
    string IStore<char, string>.this[char key] { get => Read(key); set => Write(key, value); }
    string IStore<int, string>.this[int key, int depth] => "int" + key + "/" + depth;
    string IStore<string, string>.this[string key, int depth] => "string" + key + "/" + depth;
    string IStore<char, string>.this[char key, int depth] => "char" + key + "/" + depth;
}

public class Numbers : IStore<int, int>, IStore<string, int>
{
    readonly Dictionary<object, int> values = new();
    int IStore<int, int>.this[int key] { get => values.GetValueOrDefault(key); set => values[key] = value; }
    int IStore<string, int>.this[string key] { get => values.GetValueOrDefault(key); set => values[key] = value + 100; }
    int IStore<int, int>.this[int key, int depth] => key * depth;
    int IStore<string, int>.this[string key, int depth] => key.Length * depth;
}

public class Slots : ISlots<int>, ISlots<string>
{
    readonly int[] ints = new int[4];
    readonly string[] strings = { "a", "b", "c", "d" };
    ref int ISlots<int>.this[int like, int at] => ref ints[at];
    ref string ISlots<string>.this[string like, int at] => ref strings[at];
}

public struct Tags : IByRef<int>, IByRef<string>, IWithDefault<int>, IWithDefault<string>, IMany<int>, IMany<string>
{
    string IByRef<int>.this[in int value] => "in int " + value;
    string IByRef<string>.this[in string value] => "in string " + value;
    string IWithDefault<int>.this[int value, string suffix] => "int " + value + suffix;
    string IWithDefault<string>.this[string value, string suffix] => "string " + value + suffix;
    string IMany<int>.this[params int[] values] => "ints " + values.Length;
    string IMany<string>.this[params string[] values] => "strings " + values.Length;
}

public readonly struct Money : IArithmetic<Money, int>, IArithmetic<Money, string>, IArithmetic<Money, Money>
{
    public readonly int Cents;
    public Money(int cents) { Cents = cents; }
    public static Money Add(Money left, int right) => new(left.Cents + right);
    public static Money Add(Money left, string right) => new(left.Cents + 100 * int.Parse(right));
    public static Money Add(Money left, Money right) => new(left.Cents + right.Cents);
    public static Money operator +(Money left, int right) => Add(left, right);
    public static Money operator +(Money left, string right) => Add(left, right);
    public static Money operator +(Money left, Money right) => Add(left, right);
    static string IArithmetic<Money, string>.Name(string other) => "text";
    public override string ToString() => Cents + "c";
}

public class Recorder : ISink<int>, ISink<string>, ISink<object>, IConvert<int>, IConvert<string>
{
    public readonly List<string> Log = new();
    void ISink<int>.Put(int value) => Log.Add("int " + value);
    void ISink<string>.Put(string value) => Log.Add("string " + value);
    void ISink<object>.Put(object value) => Log.Add("object " + value);
    int IConvert<int>.Convert(int value) => value + 1;
    string IConvert<string>.Convert(string value) => value + "+";
    int IConvert<string>.Count(string value) => value.Length;
}
