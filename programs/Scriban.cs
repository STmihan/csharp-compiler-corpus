using System;
using Scriban;

class Program
{
    static void Main()
    {
        var template = Template.Parse("Hello {{ name | string.upcase }}! {{ for x in items }}[{{ x }}]{{ end }}");
        var result = template.Render(new { Name = "corpus", Items = new[] { 1, 2, 3 } });
        Console.WriteLine(result);
    }
}
