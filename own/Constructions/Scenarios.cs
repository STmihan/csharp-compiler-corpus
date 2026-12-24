using System;
using System.Collections.Generic;

namespace Constructions;

/// <summary>What a library itself does through more than one construction.</summary>
public static class Scenarios
{
    static int calls;
    static int Next() { calls++; return calls % 2; }

    public static string Catalog(ICatalog c) => $"{c[1]} {c["two"]} {c[true]} {c[0].Length + c["one"]}";

    public static string CatalogOf<T>(T c) where T : ILookup<int, string>, ILookup<string, int> => $"{c[2]} {c["one"]} {c?["zero"]}";

    public static string Stores(IDeep s)
    {
        s[1] = "one"; s["k"] = "kay"; s['c'] = "see";
        s[1] += "!"; s["k"] += "?"; s['c'] ??= "never"; s['d'] = null; s['d'] ??= "dee";
        s[Next()] += "n";
        string kept = s["z"] = "zed";
        return $"{s[1]} {s["k"]} {s['c']} {s['d']} {kept} {s[2, 3]} {s["x", 4]} {s['y', 5]} {calls}";
    }

    public static string StoresOf<T>(T s) where T : IStore<int, int>, IStore<string, int>
    {
        s[1] = 5; s["a"] = 6; s[1]++; ++s["a"]; s[1] -= 2; var old = s["a"]++;
        return $"{s[1]} {s["a"]} {old} {s[3, 4]} {s["four", 5]}";
    }

    public static string ByReference<T>(T slots) where T : ISlots<int>, ISlots<string>
    {
        slots[0, 1] = 7; slots[0, 1]++; ref var s = ref slots["", 2]; s += "x"; slots["", 3] = "z";
        return $"{slots[0, 1]} {slots["", 2]} {slots["", 3]}";
    }

    public static string TagsOf<T>(T t) where T : IByRef<int>, IByRef<string>
    {
        int i = 3; string s = "s";
        return $"{t[i]} {t[in s]} {t[4]} {t["lit"]}";
    }

    public static string DefaultsOf<T>(T t) where T : IWithDefault<int>, IWithDefault<string> => $"{t[1]} {t["a"]} {t[2, "?"]} {t[suffix: ".", value: "b"]}";

    public static string ManyOf<T>(T t) where T : IMany<int>, IMany<string> => $"{t[1, 2]} {t["a"]} {t["a", "b", "c"]} {t[new[] { 1 }]}";

    public static T Sum<T>(T start) where T : IArithmetic<T, int>, IArithmetic<T, string>, IArithmetic<T, T>
    {
        var total = T.Add(start, 5); total = T.Add(total, "2"); total = T.Add(total, total);
        total = total + 1; total += "1"; return total + start;
    }

    public static string Names<T>() where T : IArithmetic<T, int>, IArithmetic<T, string> => T.Name(1) + " " + T.Name("a");

    public static void Fill<T>(T sink) where T : ISink<int>, ISink<string>, ISink<object>
    {
        sink.Put(1); sink.Put("two"); sink.Put(3.5); Action<int> a = sink.Put; a(4); Action<string> b = sink.Put; b("five");
        new List<string> { "six" }.ForEach(sink.Put);
    }

    public static string Converted<T>(T c) where T : IConvert<int>, IConvert<string> => $"{c.Convert(1)} {c.Convert("a")} {c.Count(2)} {c.Count("abc")}";
}
