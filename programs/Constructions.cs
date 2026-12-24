// Types that implement one generic interface several times, used from inside and outside their library.
using System;
using System.Linq.Expressions;
using Constructions;

interface ILocal : ILookup<int, string>, ILookup<string, int> { }
class Local : ILocal { public string this[int k] => "L" + k; public int this[string k] => k.Length; }

static class Program
{
    static string Outside<T>(T s) where T : IStore<int, string>, IStore<string, string>
    {
        s[7] = "seven"; s["seven"] = "7"; s[7] += "+"; s["seven"] += "-";
        Func<string> later = () => s[7] + s["seven"];
        return later() + s[1, 2] + s["q", 3];
    }

    static void Main()
    {
        Console.WriteLine(Scenarios.Catalog(new Catalog()));
        Console.WriteLine(Scenarios.CatalogOf(new Catalog()) + " " + Scenarios.CatalogOf<ICatalog>(new Catalog()) + " " + Scenarios.CatalogOf(new Local()));
        var hidden = new Hidden();
        Console.WriteLine(Scenarios.Stores(hidden) + $" {hidden.Reads} {hidden.Writes}");
        Console.WriteLine(Scenarios.StoresOf(new Numbers()));
        Console.WriteLine(Scenarios.ByReference(new Slots()));
        Console.WriteLine(Scenarios.TagsOf(new Tags()) + " " + Scenarios.DefaultsOf(new Tags()) + " " + Scenarios.ManyOf(new Tags()));
        Console.WriteLine($"{Scenarios.Sum(new Money(10))} {Scenarios.Names<Money>()}");
        var recorder = new Recorder(); Scenarios.Fill(recorder);
        Console.WriteLine(string.Join(",", recorder.Log) + " " + Scenarios.Converted(recorder));

        ICatalog catalog = new Catalog(); ILocal local = new Local(); IBoth both = new Hidden();
        Console.WriteLine($"{catalog[1]} {catalog["one"]} {catalog[false]} {local[4]} {local["four"]} {local?["fi"]}");
        Console.WriteLine(Outside(both) + " " + Outside(new Hidden()));
        Expression<Func<ICatalog, int>> tree = c => c["two"] + c[0].Length;
        Console.WriteLine(tree.Compile()(catalog) + " " + tree);
        IDeep deep = new Hidden(); deep['a'] = "ch"; deep[1] = "in"; deep["a"] = "st"; Console.WriteLine(deep['a'] + deep[1] + deep["a"]);
        try { Console.WriteLine(catalog[9]); } catch (ArgumentOutOfRangeException) { Console.WriteLine("out of range"); }
    }
}
