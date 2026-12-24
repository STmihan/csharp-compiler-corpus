using System;
using System.Linq.Expressions;
using FastExpressionCompiler;

class Program
{
    static void Main()
    {
        Expression<Func<int, int, int>> expr = (a, b) => a * 10 + b;
        var fast = expr.CompileFast();
        Console.WriteLine(fast(4, 2));
    }
}
