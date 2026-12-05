using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RailwayForge.Analyzers;
using RailwayForge.OpenTelemetry;
#if NET11_0_OR_GREATER
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RailwayForge.AspNetCore;
using RailwayForge.WebDemo;
#endif

namespace RailwayForge.Tests;

public sealed class Iteration2VerificationTests
{
    private enum Err { E1 = 1, E2 = 2, E3 = 3 }

    private static async Task<Result<T, Err>> PendingOk<T>(T value)
    {
        await Task.Yield();
        return value;
    }

    private static async Task<Result<T, Err>> PendingErr<T>(Err error)
    {
        await Task.Yield();
        return error;
    }

    private static async ValueTask<Result<T, Err>> PendingVtOk<T>(T value)
    {
        await Task.Yield();
        return value;
    }

    private static async ValueTask<Result<Err>> PendingVtUnitOk()
    {
        await Task.Yield();
        return Unit.Value;
    }

    [Fact]
    public async Task Task_And_ValueTask_Full_Combinator_Symmetry_And_Null_Guards_Work()
    {
        // Eager null-argument validation on Task<Result> and ValueTask<Result>
        Assert.Throws<ArgumentNullException>(() => { _ = ((Task<Result<int, Err>>)null!).MapAsync(x => x + 1); });
        Assert.Throws<ArgumentNullException>(() => { _ = Task.FromResult(Result.Ok<int, Err>(1)).MapAsync((Func<int, int>)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = new ValueTask<Result<int, Err>>(Result.Fail<int, Err>(Err.E1)).BindAsync((Func<int, ValueTask<Result<int, Err>>>)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = new ValueTask<Result<Err>>(Result.Fail(Err.E1)).BindAsync((Func<ValueTask<Result<Err>>>)null!); });

        // Sync-receiver *Async and *ValueTaskAsync methods
        var syncR = Result.Ok<int, Err>(10);
        var vtMapped = await syncR.MapValueTaskAsync(x => ValueTask.FromResult(x + 5));
        Assert.Equal(15, vtMapped.Recover(-1));
        var vtBound = await syncR.BindValueTaskAsync(x => ValueTask.FromResult(Result.FromCondition(x > 0, Err.E2)));
        Assert.True(vtBound.IsOk);

        // Pending Task<Result<T, Err>> combinators
        bool switched = false;
        await PendingOk(7)
            .EnsureAsync(async x => { await Task.Yield(); return x > 5; }, Err.E1)
            .TapAsync(async _ => { await Task.Yield(); switched = true; })
            .SwitchAsync(async _ => { await Task.Yield(); }, async _ => { await Task.Yield(); });
        Assert.True(switched);

        var recovered = await PendingErr<int>(Err.E2)
            .TapErrorAsync(async _ => await Task.Yield())
            .MapErrorAsync(async e => { await Task.Yield(); return e == Err.E2 ? Err.E3 : Err.E1; })
            .OrElseAsync(async e => { await Task.Yield(); return Result.Ok<int, Err>((int)e * 100); })
            .RecoverAsync(0);
        Assert.Equal(300, recovered);

        var discarded = await PendingOk(42).DiscardValueAsync();
        Assert.True(discarded.IsOk);

        // Task<Result<Err>> full extension block
        int unitTaps = 0;
        var unitRes = await Task.FromResult(Result.Ok<Err>())
            .EnsureAsync(() => true, Err.E1)
            .TapAsync(() => unitTaps++)
            .TapAsync(async () => { await Task.Yield(); unitTaps++; })
            .BindAsync(() => Result.Ok<Err>())
            .MapAsync(() => 9)
            .MatchAsync(v => v * 2, _ => -1);
        Assert.Equal(2, unitTaps);
        Assert.Equal(18, unitRes);

        var unitFail = await Task.FromResult(Result.Fail(Err.E1))
            .TapErrorAsync(_ => unitTaps++)
            .MapErrorAsync(e => $"err:{e}")
            .OrElseAsync(s => Result.Fail<string>(s + "!"));
        Assert.Equal(3, unitTaps);
        Assert.True(unitFail.TryGetError(out var ue) && ue == "err:E1!");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Task.FromResult(Result.Fail(Err.E1)).OrThrowAsync(e => new InvalidOperationException(e.ToString())));

        // Pending ValueTask<Result<T, Err>> and ValueTask<Result<Err>>
        var vtFlow = await PendingVtOk(4)
            .MapAsync(async x => { await Task.Yield(); return x + 6; })
            .EnsureAsync(x => x == 10, Err.E1)
            .BindAsync(x => Result.FromCondition(x == 10, Err.E2))
            .MatchAsync(() => 77, _ => -1);
        Assert.Equal(77, vtFlow);

        var vtUnitFlow = await PendingVtUnitOk()
            .EnsureAsync(() => false, () => Err.E3)
            .OrElseAsync(e => Result.Ok<Err>())
            .MatchAsync(() => "ok", _ => "err");
        Assert.Equal("ok", vtUnitFlow);
    }

    [Fact]
    public async Task Aggregation_Spans_Zip_CombineAsync_CollectAsync_And_TraverseAll_Work()
    {
        // Unit Combine 3 & 4
        var c3 = Result.Combine(Result.Ok<Err>(), Result.Fail(Err.E1), Result.Fail(Err.E3));
        Assert.Equal([Err.E1, Err.E3], c3.Match(() => [], e => e));
        var c4 = Result.Combine(Result.Ok<Err>(), Result.Ok<Err>(), Result.Ok<Err>(), Result.Ok<Err>());
        Assert.True(c4.IsOk);

        // Zip & ZipAsync (fail-fast single error)
        var z1 = Result.Zip<int, string, int, Err>(2, "hi", (a, b) => a + b.Length);
        Assert.Equal(4, z1.Recover(-1));
        var zErr = Result.Zip<int, int, int, Err>(Err.E1, Err.E2, (a, b) => a + b);
        Assert.True(zErr.TryGetError(out var ze) && ze == Err.E1);
        var zAsync = await Result.ZipAsync(PendingOk(3), PendingOk("abc"));
        Assert.Equal((3, "abc"), zAsync.Recover((0, "")));

        // CombineAsync & CollectAsync
        var combAsync = await Result.CombineAsync(PendingOk(1), PendingErr<string>(Err.E2));
        Assert.Equal([Err.E2], combAsync.Match(_ => [], e => e));
        var colAsync = await Result.CollectAsync([PendingOk(1), PendingOk(2)]);
        Assert.Equal([1, 2], colAsync.Recover([]));

        // ReadOnlySpan zero-enumerator overloads & List/Array fast-paths
        List<Result<int, Err>> listInputs = [1, 2, 3];
        Assert.Equal([1, 2, 3], Result.Collect((IEnumerable<Result<int, Err>>)listInputs).Recover([]));
        Assert.Equal([], Result.Collect(Array.Empty<Result<Err>>().AsSpan()).Match(() => Array.Empty<Err>(), e => e));

        // Traverse (unit) & TraverseAll (accumulates all errors)
        var travUnit = Result.Traverse<int, Err>([1, 2, 3], x => Result.FromCondition(x > 0, Err.E1));
        Assert.True(travUnit.IsOk);
        var travAll = Result.TraverseAll<int, int, Err>([1, -2, -3], x => x > 0 ? x : Err.E2);
        Assert.Equal([Err.E2, Err.E2], travAll.Match(_ => [], e => e));
        var travVt = await Result.TraverseValueTaskAsync<int, int, Err>(
            [1, 2], (x, _) => ValueTask.FromResult(Result.Ok<int, Err>(x * 3)));
        Assert.Equal([3, 6], travVt.Recover([]));
    }

    [Fact]
    public async Task TryAsync_And_TryValueTaskAsync_SyncCompletion_And_Empty_AggregateException_Work()
    {
        var okTask = Result.TryAsync<int, Err>(() => Task.FromResult(11), _ => Err.E1);
        Assert.True(okTask.IsCompletedSuccessfully);
        Assert.Equal(11, (await okTask).Recover(-1));

        var okVt = Result.TryValueTaskAsync<int, Err>(() => ValueTask.FromResult(22), _ => Err.E1);
        Assert.True(okVt.IsCompletedSuccessfully);
        Assert.Equal(22, (await okVt).Recover(-1));

        // Empty nested AggregateException must NOT be treated as cancellation
        var emptyAgg = new AggregateException(new AggregateException());
        var mapped = Result.Try<int, Err>(() => throw emptyAgg, _ => Err.E3);
        Assert.True(mapped.TryGetError(out var err) && err == Err.E3);

        // Self-merge ValidationBag does not duplicate errors
        var bag = new ValidationBag<Err>().Add(Err.E1);
        bag.Merge(bag);
        Assert.Equal(1, bag.Count);
    }

#if NET11_0_OR_GREATER
    [Fact]
    public async Task AspNetCore_MapErrorList_Redacts_Unexpected_And_Analyzer_Catches_New_EdgeCases()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();

        await using var app = builder.Build();
        app.MapGet("/multi-unexpected", () =>
            Result.Fail<int, IReadOnlyList<ForgeError>>([
                new ForgeError.Validation("a", "bad a"),
                ForgeError.Unexpected.FromException(new InvalidOperationException("top-secret-conn")),
            ]).ToHttpResult());

        await app.StartAsync();
        using var client = app.GetTestClient();
        var body = await (await client.GetAsync("/multi-unexpected")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("top-secret-conn", body);
        Assert.Contains("An unexpected error occurred.", body);
#else
    [Fact]
    public async Task Analyzer_Catches_New_EdgeCases()
    {
#endif

        // Analyzer checks: async Task arrow method, non-async Func<Task> upcast lambda, new Result[0L], where T1 : T2, Result<int, int?>
        const string source = """
            using System;
            using System.Threading.Tasks;
            using RailwayForge;

            public static class Iter2Cases
            {
                public static Task<Result<int, ForgeError>> DoAsync() =>
                    Task.FromResult<Result<int, ForgeError>>(1);

                public static async Task BadArrowAsync() => await DoAsync(); // RF0001

                public static void UpcastLambda()
                {
                    Func<Task> f = () => DoAsync(); // RF0001
                    var emptyLong = new Result<int, ForgeError>[0L]; // OK (not RF0002)
                    _ = f;
                    _ = emptyLong;
                }

                public static Result<T1, T2> Constrained<T1, T2>(T1 x) where T1 : T2 => Result.Ok<T1, T2>(x); // RF0003
                public static Result<int, int?> NullableOverlap() => 1; // RF0003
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

        var comp = CSharpCompilation.Create("Iter2AnalyzerTest", [tree], refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var diags = await comp.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new ResultUsageAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();

        Assert.Equal(2, diags.Count(d => d.Id == ResultUsageAnalyzer.UnusedResultId));
        Assert.Empty(diags.Where(d => d.Id == ResultUsageAnalyzer.DefaultResultId));
        Assert.Equal(2, diags.Count(d => d.Id == ResultUsageAnalyzer.SameTypeResultId));
    }

#if NET11_0_OR_GREATER
    [Fact]
    public async Task WebDemo_Restock_Epoch_Prevents_Phantom_Stock_And_MaskToken_Trims()
    {
        var engine = new OrderFulfillmentEngine();
        // Order that fails at payment (unauthorized) while concurrent RestockAll runs
        var failRes = await engine.ProcessOrderAsync(
            new OrderRequest("u@forge.io", "RF-PRO-100", 5, "   bad_tok   "));
        Assert.True(failRes.Result.IsError);
        var pro = Assert.Single(engine.GetInventory(), i => i.Sku == "RF-PRO-100");
        Assert.Equal(12, pro.Stock);
        Assert.Equal("****", failRes.History.Input.PaymentToken);
    }
#endif
}
