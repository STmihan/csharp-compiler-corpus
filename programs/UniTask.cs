// Tasks of UniTask that are finished by hand, one after the other, so that the order never depends on time.
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Linq;

static class Program
{
    static readonly List<string> Log = new List<string>();

    static async UniTask<int> After(UniTaskCompletionSource<int> source, string name, CancellationToken cancellation = default)
    {
        using var registration = cancellation.Register(() => source.TrySetCanceled(cancellation));
        try
        {
            int value = await source.Task;
            Log.Add($"{name} got {value}");
            return value * 2;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Log.Add(name + " canceled");
            throw;
        }
        finally
        {
            Log.Add(name + " done");
        }
    }

    static async UniTask<string> All()
    {
        var first = new UniTaskCompletionSource<int>();
        var second = new UniTaskCompletionSource<int>();
        var third = new UniTaskCompletionSource<int>();
        var typed = UniTask.WhenAll(After(first, "first"), After(second, "second"), UniTask.FromResult("text"));
        var many = UniTask.WhenAll(new[] { After(third, "third"), UniTask.FromResult(1) });
        third.TrySetResult(3);
        second.TrySetResult(2);
        first.TrySetResult(1);
        var (a, b, text) = await typed;
        return $"{a} {b} {text} {string.Join("/", await many)}";
    }

    static async UniTask<string> Any()
    {
        var never = new UniTaskCompletionSource<int>();
        var soon = new UniTaskCompletionSource<int>();
        var race = UniTask.WhenAny(never.Task, soon.Task);
        soon.TrySetResult(5);
        var (winner, _, result) = await race;
        return $"{winner} {result}";
    }

    static async UniTask<string> Canceled()
    {
        using var cancellation = new CancellationTokenSource();
        var waiting = After(new UniTaskCompletionSource<int>(), "waiting", cancellation.Token);
        var quiet = After(new UniTaskCompletionSource<int>(), "quiet", cancellation.Token).SuppressCancellationThrow();
        cancellation.Cancel();
        var (isCanceled, value) = await quiet;
        try
        {
            await waiting;
            return "not canceled";
        }
        catch (OperationCanceledException error)
        {
            return $"{isCanceled} {value} {error.CancellationToken == cancellation.Token}";
        }
    }

    static async UniTask<string> Failed()
    {
        async UniTask Fail(string message)
        {
            await UniTask.CompletedTask;
            throw new InvalidOperationException(message);
        }

        try
        {
            await UniTask.WhenAll(Fail("one"), UniTask.CompletedTask);
        }
        catch (InvalidOperationException error)
        {
            return error.Message;
        }
        return "nothing";
    }

    static async UniTask<string> Streamed()
    {
        var channel = Channel.CreateSingleConsumerUnbounded<int>();
        for (int i = 1; i <= 4; i++) channel.Writer.TryWrite(i);
        channel.Writer.Complete();
        int sum = 0;
        await foreach (int item in channel.Reader.ReadAllAsync().Where(x => x % 2 == 0).Select(x => x * 10)) sum += item;

        var made = UniTaskAsyncEnumerable.Create<string>(async (writer, token) =>
        {
            foreach (char c in "abc") await writer.YieldAsync(c.ToString());
        });
        var property = new AsyncReactiveProperty<int>(1);
        var next = property.WaitAsync();
        property.Value = 8;
        return $"{sum} {string.Join("", await made.ToArrayAsync())} {await next} {await UniTaskAsyncEnumerable.Range(1, 5).SumAsync()}";
    }

    static async UniTask<string> Lazy()
    {
        int made = 0;
        var lazy = UniTask.Lazy(async () => { made++; await UniTask.CompletedTask; return made; });
        int first = await lazy, second = await lazy;
        int deferred = await UniTask.Defer(() => UniTask.FromResult(++made));
        return $"{first} {second} {deferred} {await UniTask.Run(() => 6 * 7)}";
    }

    static async UniTaskVoid Forget(UniTaskCompletionSource source)
    {
        await source.Task;
        Log.Add("forgotten");
    }

    static async UniTask Run()
    {
        foreach (var scenario in new Func<UniTask<string>>[] { All, Any, Canceled, Failed, Streamed, Lazy })
        {
            string result = await scenario();
            Console.WriteLine($"{scenario.Method.Name}: {result} | {string.Join(", ", Log)}");
            Log.Clear();
        }
        var source = new UniTaskCompletionSource();
        Forget(source).Forget();
        source.TrySetResult();
        Console.WriteLine(string.Join(", ", Log));
    }

    static void Main() => Run().AsTask().GetAwaiter().GetResult();
}
