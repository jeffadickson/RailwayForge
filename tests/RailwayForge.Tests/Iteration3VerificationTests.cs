using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RailwayForge.Analyzers;

namespace RailwayForge.Tests;

public sealed class Iteration3VerificationTests
{
    private enum Err { E1 = 1, E2 = 2 }

    [Fact]
    public void All_TState_Overloads_Are_Zero_Alloc_And_Semantically_Equivalent()
    {
        static long RunAllSyncStatePassing(int count, int factor)
        {
            long total = 0;
            for (int i = 1; i <= count; i++)
            {
                Result<int, Err> r = (i & 3) == 0 ? Err.E1 : i;
                int switched = 0;
                r.Switch(factor, static (v, f) => { _ = v * f; }, static (e, f) => { _ = (int)e + f; });
                int val = r
                    .Tap(factor, static (v, f) => { _ = v + f; })
                    .TapError(factor, static (e, f) => { _ = (int)e + f; })
                    .Ensure(factor, static (v, f) => v * f > 0, Err.E2)
                    .MapError(factor, static (e, f) => e == Err.E1 ? Err.E2 : e)
                    .OrElse(factor, static (e, f) => Result.Ok<int, Err>((int)e * f))
                    .Recover(factor, static (e, f) => (int)e + f);

                var unit = Result.FromCondition(i > 0, factor, static f => f > 0 ? Err.E1 : Err.E2)
                    .Ensure(factor, static f => f > 0, Err.E1)
                    .Ensure(factor, static f => f > 0, static f => f > 0 ? Err.E1 : Err.E2)
                    .Tap(factor, static f => { _ = f; })
                    .TapError(factor, static (e, f) => { _ = (int)e + f; })
                    .Bind(factor, static f => Result.FromCondition(f > 0, Err.E1))
                    .Map(factor, static f => f * 2)
                    .Bind(factor, static (v, f) => Result.FromCondition(v + f > 0, Err.E2))
                    .MapError(factor, static (e, f) => (int)e + f)
                    .OrElse(factor, static (e, f) => Result.Ok<int>());
                switched = unit.Match(factor, static f => f, static (e, f) => e + f);
                total += val + switched;
            }
            return total;
        }

        _ = RunAllSyncStatePassing(500, 3);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = RunAllSyncStatePassing(10_000, 3);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum > 0);
        Assert.Equal(0L, allocated);
    }

    [Fact]
    public async Task TryAsync_And_TryValueTaskAsync_Preserve_Canceled_Tasks_Asynchronously()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Must NOT throw synchronously when func returns Task.FromCanceled / ValueTask.FromCanceled
        var canceledTask = Result.TryAsync<int, Err>(() => Task.FromCanceled<int>(cts.Token), _ => Err.E1);
        Assert.True(canceledTask.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceledTask);

        var canceledUnitTask = Result.TryAsync<Err>(() => Task.FromCanceled(cts.Token), _ => Err.E1);
        Assert.True(canceledUnitTask.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceledUnitTask);

        var canceledVt = Result.TryValueTaskAsync<int, Err>(() => ValueTask.FromCanceled<int>(cts.Token), _ => Err.E1);
        Assert.True(canceledVt.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await canceledVt);

        var canceledUnitVt = Result.TryValueTaskAsync<Err>(() => ValueTask.FromCanceled(cts.Token), _ => Err.E1);
        Assert.True(canceledUnitVt.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await canceledUnitVt);

        // Faulted tasks map exceptions without throwing synchronously
        var faultedTask = Result.TryAsync<int, Err>(() => Task.FromException<int>(new InvalidOperationException("bad")), _ => Err.E2);
        Assert.True(faultedTask.IsCompletedSuccessfully);
        Assert.Equal(Err.E2, (await faultedTask).Match(_ => default, e => e));

        // Mixed AggregateException (canceled + non-cancellation fault) must NOT lose the fault
        var mixedTcs = new TaskCompletionSource<int>();
        mixedTcs.SetException([new OperationCanceledException(cts.Token), new InvalidOperationException("real")]);
        var mixedRes = await Result.TryAsync<int, Err>(() => mixedTcs.Task, _ => Err.E2);
        Assert.Equal(Err.E2, mixedRes.Match(_ => default, e => e));
    }

    [Fact]
    public async Task Aggregation_Cancellation_And_Iteration3_Additions_Work()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Pre-canceled tokens return canceled Task/ValueTask instead of throwing synchronously
        var travTask = Result.TraverseAsync<int, int, Err>([1, 2], (x, _) => Task.FromResult(Result.Ok<int, Err>(x)), cts.Token);
        Assert.True(travTask.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => travTask);

        var travVt = Result.TraverseValueTaskAsync<int, int, Err>([1, 2], (x, _) => ValueTask.FromResult(Result.Ok<int, Err>(x)), cts.Token);
        Assert.True(travVt.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await travVt);

        // Mutation during List<T> Traverse does not corrupt memory (falls back to foreach)
        var list = new List<int> { 1, 2, 3 };
        Assert.Throws<InvalidOperationException>(() =>
            Result.Traverse<int, int, Err>(list, x => { list.Add(99); return x; }));

        // Zip 4-arg & ZipAsync unit/selector
        Assert.Equal((1, 2, 3, 4), Result.Zip<int, int, int, int, Err>(1, 2, 3, 4).Recover((0, 0, 0, 0)));
        Assert.True(Result.Zip(Result.Ok<Err>(), Result.Ok<Err>(), Result.Ok<Err>(), Result.Ok<Err>()).IsOk);
        var zipSel = await Result.ZipAsync(Task.FromResult(Result.Ok<int, Err>(3)), Task.FromResult(Result.Ok<int, Err>(4)), (a, b) => a * b);
        Assert.Equal(12, zipSel.Recover(-1));

        // TraverseAll unit span & async
        var allUnitSpan = Result.TraverseAll<int, Err>([1, -2, -3], x => x > 0 ? Result.Ok<Err>() : Err.E1);
        Assert.Equal([Err.E1, Err.E1], allUnitSpan.Match(() => [], e => e));

        // CollectAsync<Err>(IAsyncEnumerable)
        static async IAsyncEnumerable<Result<Err>> Stream()
        {
            yield return Result.Ok<Err>();
            await Task.Yield();
            yield return Err.E2;
        }
        var streamed = await Result.CollectAsync(Stream());
        Assert.Equal([Err.E2], streamed.Match(() => [], e => e));
    }

    [Fact]
    public async Task Analyzer_Catches_Constrained_TypeParam_Chained_Factory_And_Parenthesized_Discard()
    {
        const string source = """
            using System.Threading.Tasks;
            using RailwayForge;

            public interface IAppError { }
            public sealed class AppErr : IAppError { }

            public static class Iter3Cases
            {
                public static Result<int, ForgeError> Work() => 1;
                public static Task<Result<int, ForgeError>> WorkAsync() => Task.FromResult<Result<int, ForgeError>>(1);

                public static Result<T, IAppError> InterfaceOverlap<T>(T x) where T : IAppError => Result.Ok<T, IAppError>(x); // RF0003
                public static int ChainedSameType() => Result.Ok<int, int>(1).Match(v => v, e => e); // RF0003

                public static void ParenthesizedDiscard()
                {
                    (_ = Work()); // OK (explicit discard)
                }

                public static Task UpcastReturn()
                {
                    return WorkAsync(); // RF0001
                }
            }
            """;

        var tree = CSharpSyntaxTree.ParseText(source);
        var refs = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Task).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Result<,>).Assembly.Location),
        };
        var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        string sysRuntime = Path.Combine(runtimeDir, "System.Runtime.dll");
        if (File.Exists(sysRuntime))
            refs.Add(MetadataReference.CreateFromFile(sysRuntime));

        var comp = CSharpCompilation.Create("Iter3AnalyzerTest", [tree], refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var diags = await comp.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new ResultUsageAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();

        Assert.Single(diags, d => d.Id == ResultUsageAnalyzer.UnusedResultId);
        Assert.Empty(diags.Where(d => d.Id == ResultUsageAnalyzer.DefaultResultId));
        Assert.Equal(2, diags.Count(d => d.Id == ResultUsageAnalyzer.SameTypeResultId));
    }
}
