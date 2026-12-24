using System;
using Bogus;

class Program
{
    static void Main()
    {
        var r = new Randomizer(12345);
        Console.WriteLine(r.Int(10, 99));
        Console.WriteLine(r.AlphaNumeric(8));
        Console.WriteLine(r.ArrayElement(new[] { "alpha", "beta", "gamma" }));
    }
}
