using System;
using LanguageExt;
using static LanguageExt.Prelude;

class Program
{
    static void Main()
    {
        var opt = Some(21).Map(x => x * 2);
        Console.WriteLine(opt.IfNone(0));
        var seq = Seq(1, 2, 3, 4).Map(x => x * x).Filter(x => x > 4);
        Console.WriteLine(string.Join(",", seq));
        Either<string, int> ok = Right<string, int>(7);
        Console.WriteLine(ok.Match(Right: v => v + 3, Left: _ => -1));
    }
}
