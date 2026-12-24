using System;
using Markdig;

class Program
{
    static void Main()
    {
        var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
        var html = Markdown.ToHtml("# Hello\n\n*one* and **two**\n\n- a\n- b\n", pipeline);
        Console.WriteLine(html.Trim());
    }
}
