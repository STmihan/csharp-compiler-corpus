using System;
using System.Collections.Generic;
using YamlDotNet.Serialization;

public class Config
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
    public List<string> Tags { get; set; } = new();
}

class Program
{
    static void Main()
    {
        var serializer = new SerializerBuilder().Build();
        var yaml = serializer.Serialize(new Config
        {
            Name = "corpus",
            Count = 42,
            Tags = new List<string> { "net10", "net11" },
        });
        Console.WriteLine(yaml.Trim());
        var deserializer = new DeserializerBuilder().Build();
        var back = deserializer.Deserialize<Config>(yaml);
        Console.WriteLine($"{back.Name}:{back.Count}:{string.Join(",", back.Tags)}");
    }
}
