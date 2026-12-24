using System;
using System.IO;
using System.Linq;
using LiteDB;

public class Item
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Value { get; set; }
}

class Program
{
    static void Main()
    {
        using var ms = new MemoryStream();
        using var db = new LiteDatabase(ms);
        var col = db.GetCollection<Item>("items");
        col.Insert(new Item { Name = "alpha", Value = 10 });
        col.Insert(new Item { Name = "beta", Value = 25 });
        var found = col.Find(x => x.Value > 12).OrderBy(x => x.Name).ToList();
        foreach (var item in found)
        {
            Console.WriteLine($"{item.Name}={item.Value}");
        }
    }
}
