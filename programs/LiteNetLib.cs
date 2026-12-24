using System;
using LiteNetLib.Utils;

class Program
{
    static void Main()
    {
        var w = new NetDataWriter();
        w.Put("corpus");
        w.Put(42);
        w.Put(true);
        w.PutArray(new[] { 10, 20, 30 });

        var r = new NetDataReader(w.CopyData());
        Console.WriteLine(r.GetString());
        Console.WriteLine(r.GetInt());
        Console.WriteLine(r.GetBool());
        Console.WriteLine(string.Join(",", r.GetIntArray()));
    }
}
