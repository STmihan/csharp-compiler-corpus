using System;
using System.IO;
using CsvHelper;

class Program
{
    static void Main()
    {
        using var csv = CsvReader.Create(new StringReader("Name,Score\nAda,99\nBob,84\n"));
        csv.Read(); // header
        while (csv.Read())
        {
            Console.WriteLine($"{csv.GetString(0)}={csv.GetString(1)}");
        }
    }
}
