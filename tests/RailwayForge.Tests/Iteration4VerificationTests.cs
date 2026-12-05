using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading.Tasks.Sources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RailwayForge.Analyzers;
using RailwayForge.OpenTelemetry;
#if NET11_0_OR_GREATER
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RailwayForge.AspNetCore;
using RailwayForge.WebDemo;
#endif

namespace RailwayForge.Tests;

public sealed class Iteration4VerificationTests
{
    private enum Err { E1 = 1, E2 = 2, E3 = 3 }

    private sealed class AllCancelValueTaskSource : IValueTaskSource<int>, IValueTaskSource
    {
        private readonly Exception _exception;
        public AllCancelValueTaskSource(Exception ex) => _exception = ex;

        public int GetResult(short token) => throw _exception;
        void IValueTaskSource.GetResult(short token) => throw _exception;
        public ValueTaskSourceStatus GetStatus(short token) => ValueTaskSourceStatus.Faulted;
        public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags) { }
    }

    [Fact]
    public async Task TryAsync_And_TryValueTaskAsync_Do_Not_Reinvoke_Throwing_MapException_And_Preserve_Cancellation()
    {
        int mapCalls = 0;
        Func<Exception, Err> throwingMapper = _ =>
        {
            mapCalls++;
            throw new InvalidOperationException("mapper failed");
        };

        var syncEx = Assert.Throws<InvalidOperationException>(() =>
        {
            _ = Result.TryAsync<int, Err>(() => throw new ArgumentException("inner"), throwingMapper);
        });
        Assert.Equal("mapper failed", syncEx.Message);
        Assert.Equal(1, mapCalls);

        mapCalls = 0;
        var vtSyncEx = Assert.Throws<InvalidOperationException>(() =>
        {
            _ = Result.TryValueTaskAsync<int, Err>(() => throw new ArgumentException("inner"), throwingMapper);
        });
        Assert.Equal("mapper failed", vtSyncEx.Message);
        Assert.Equal(1, mapCalls);

        // Mixed AggregateException inside Task-backed ValueTask must map the non-cancel exception rather than dropping it.
        var mixedTask = Task.FromException<int>(new AggregateException(
            new OperationCanceledException(),
            new InvalidOperationException("real fault")));
        var mixedVtRes = await Result.TryValueTaskAsync<int, Err>(
            () => new ValueTask<int>(mixedTask),
            ex => ex is AggregateException ? Err.E2 : Err.E1);
        Assert.True(mixedVtRes.TryGetError(out var mixedErr) && mixedErr == Err.E2);

        // Custom IValueTaskSource throwing an all-cancellation AggregateException returns canceled ValueTask.
        var src = new AllCancelValueTaskSource(new AggregateException(new TaskCanceledException()));
        var cancelVt = Result.TryValueTaskAsync<int, Err>(
            () => new ValueTask<int>(src, 0),
            _ => Err.E1);
        Assert.True(cancelVt.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await cancelVt);

        var unitSrc = new AllCancelValueTaskSource(new AggregateException(new TaskCanceledException()));
        var unitCancelVt = Result.TryValueTaskAsync<Err>(
            () => new ValueTask(unitSrc, 0),
            _ => Err.E1);
        Assert.True(unitCancelVt.IsCanceled);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await unitCancelVt);
    }

    [Fact]
    public async Task Aggregation_And_Combinator_Coverage_Paths_Work()
    {
#pragma warning disable RF0002
        // 2-arg Zip checks r2.IsUninitialized even when r1 is Error (consistent with 3/4-arg & Combine).
        Assert.Throws<InvalidOperationException>(() =>
            Result.Zip(Result.Fail<int, Err>(Err.E1), default(Result<int, Err>)));
        Assert.Throws<InvalidOperationException>(() =>
            Result.Zip(Result.Fail<int, Err>(Err.E1), default(Result<int, Err>), (a, b) => a + b));
#pragma warning restore RF0002

        // 4-arg Zip selector & 3-arg/unit Zip & ZipAsync error paths
        var z4 = Result.Zip(
            Result.Ok<int, Err>(1), Result.Ok<int, Err>(2), Result.Ok<int, Err>(3), Result.Ok<int, Err>(4),
            static (a, b, c, d) => a + b + c + d);
        Assert.Equal(10, z4.OrThrow(e => new InvalidOperationException(e.ToString())));

        Assert.Equal(Err.E2, Result.Zip(
            Result.Ok<int, Err>(1), Result.Fail<int, Err>(Err.E2), Result.Fail<int, Err>(Err.E3)).Match(_ => Err.E1, e => e));

        var uz = Result.Zip(Result.Ok<Err>(), Result.Ok<Err>(), Result.Fail<Err>(Err.E3), Result.Fail<Err>(Err.E2));
        Assert.True(uz.TryGetError(out var uzErr) && uzErr == Err.E3);

        var zAsyncErr = await Result.ZipAsync(
            Task.FromResult(Result.Ok<int, Err>(1)),
            Task.FromResult(Result.Fail<int, Err>(Err.E2)),
            static (a, b) => a + b);
        Assert.True(zAsyncErr.TryGetError(out var zae) && zae == Err.E2);

        // Slow CollectAsync hitting Task.WhenAll path without intermediate array allocation
        var slowTasks = new[]
        {
            Task.Run(async () => { await Task.Delay(5); return Result.Ok<int, Err>(10); }),
            Task.Run(async () => { await Task.Delay(5); return Result.Ok<int, Err>(20); }),
        };
        var collected = await Result.CollectAsync(slowTasks);
        Assert.Equal(new[] { 10, 20 }, collected.Match(v => v, _ => []));

        // CollectAsync<T, TError>(IAsyncEnumerable)
        static async IAsyncEnumerable<Result<int, Err>> StreamAsync(bool includeErr)
        {
            yield return 1;
            await Task.Yield();
            if (includeErr) yield return Err.E2;
            yield return 3;
        }
        var streamOk = await Result.CollectAsync(StreamAsync(false));
        Assert.Equal(new[] { 1, 3 }, streamOk.Match(v => v, _ => []));
        var streamErr = await Result.CollectAsync(StreamAsync(true));
        Assert.Equal(new[] { Err.E2 }, streamErr.Match(_ => [], e => e));

        // TraverseAll (non-array IEnumerable), TraverseAllAsync (array & IEnumerable), TraverseValueTaskAsync unit
        IEnumerable<int> seq = Enumerable.Range(1, 3);
        var travAllSeq = Result.TraverseAll(seq, static i => i % 2 == 0 ? Result.Ok<int, Err>(i) : Result.Fail<int, Err>(Err.E1));
        Assert.Equal(2, travAllSeq.Match(_ => 0, e => e.Count));

        var travAllAsyncArr = await Result.TraverseAllAsync(
            new[] { 1, 2, 3 },
            static (i, _) => Task.FromResult(i == 2 ? Result.Fail<int, Err>(Err.E2) : Result.Ok<int, Err>(i * 10)));
        Assert.Equal(new[] { Err.E2 }, travAllAsyncArr.Match(_ => [], e => e));

        var travAllUnitArr = await Result.TraverseAllAsync(
            new[] { 1, 2 },
            static (i, _) => Task.FromResult(i == 1 ? Result.Fail<Err>(Err.E1) : Result.Ok<Err>()));
        Assert.Equal(new[] { Err.E1 }, travAllUnitArr.Match(() => [], e => e));

        var travVtUnit = await Result.TraverseValueTaskAsync(
            new[] { 1, 2 },
            static (i, _) => ValueTask.FromResult(i == 2 ? Result.Fail<Err>(Err.E3) : Result.Ok<Err>()));
        Assert.True(travVtUnit.TryGetError(out var tvu) && tvu == Err.E3);

        // EnsureAsync / EnsureValueTaskAsync & Result<TError> SwitchAsync/MatchAsync
        var ensuredAsync = await Result.Ok<int, Err>(5)
            .EnsureAsync(v => Task.FromResult(v > 10), _ => Err.E2);
        Assert.True(ensuredAsync.TryGetError(out var ea) && ea == Err.E2);

        var ensuredVt = await Result.Ok<int, Err>(5)
            .EnsureValueTaskAsync(v => ValueTask.FromResult(v == 5), _ => Err.E3);
        Assert.Equal(5, ensuredVt.OrThrow(e => new InvalidOperationException(e.ToString())));

        int switched = 0;
        await Result.Ok<Err>().SwitchAsync(() => { switched = 1; return Task.CompletedTask; }, _ => Task.CompletedTask);
        Assert.Equal(1, switched);

        var matchedVt = await Result.Fail<Err>(Err.E2)
            .MatchValueTaskAsync(() => ValueTask.FromResult("ok"), e => ValueTask.FromResult(e.ToString()));
        Assert.Equal("E2", matchedVt);
    }

#if NET11_0_OR_GREATER
    private sealed class CustomHttpError : IHttpError
    {
        public string Code => "CUSTOM_ERR";
        public string Message => "Custom error happened";
        public int StatusCode { get; init; } = 422;
        public string Title => "Unprocessable Entity";
        public string? Type => "https://example.com/errors/custom";
        public string? Instance => "  /orders/42  ";
        public IDictionary<string, object?>? Extensions => new Dictionary<string, object?>
        {
            ["code"] = "HIJACKED",
            ["status"] = 200,
            ["errors"] = "hijacked",
            ["safeKey"] = "safeValue",
            [""] = "ignored",
        };
    }

    private sealed class InvalidStatusHttpError : IHttpError
    {
        public string Code => "BAD";
        public string Message => "Bad";
        public int StatusCode => 999;
        public string Title => "Bad";
    }

    [Fact]
    public async Task ProblemDetails_Guards_Reserved_Keys_Validates_StatusCode_And_Supports_Unit_And_Created_Overloads()
    {
        var invalidStatus = new InvalidStatusHttpError();
        Assert.Throws<ArgumentOutOfRangeException>(() => invalidStatus.ToProblemDetails());
        Assert.Throws<InvalidOperationException>(() => new ForgeError?[] { null! }!.ToProblemDetails());

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();

        await using var app = builder.Build();
        app.MapGet("/custom", () => Result.Fail<int, CustomHttpError>(new CustomHttpError()).ToHttpResult());
        app.MapGet("/unit-err", () => Result.Fail<ForgeError>(new ForgeError.Unauthorized("Denied")).ToHttpResult());
        app.MapGet("/unit-custom", () => Result.Fail<CustomHttpError>(new CustomHttpError()).ToHttpResult());
        app.MapPost("/created-custom", () => Result.Ok<int, CustomHttpError>(7).ToCreatedHttpResult(id => new Uri($"/items/{id}", UriKind.Relative)));
        app.MapPost("/created-multi", () => Result.Fail<int, IReadOnlyList<ForgeError>>([
            new ForgeError.Validation("a", "bad a"),
            ForgeError.Unexpected.FromException(new InvalidOperationException("hidden secret"))
        ]).ToCreatedHttpResult(id => $"/items/{id}"));

        await app.StartAsync();
        using var client = app.GetTestClient();

        var customResp = await client.GetAsync("/custom");
        Assert.Equal(422, (int)customResp.StatusCode);
        using (var doc = JsonDocument.Parse(await customResp.Content.ReadAsStringAsync()))
        {
            var root = doc.RootElement;
            Assert.Equal("https://example.com/errors/custom", root.GetProperty("type").GetString());
            Assert.Equal("/orders/42", root.GetProperty("instance").GetString());
            Assert.Equal("CUSTOM_ERR", root.GetProperty("code").GetString());
            Assert.Equal("safeValue", root.GetProperty("safeKey").GetString());
            Assert.Equal(422, root.GetProperty("status").GetInt32());
            Assert.False(root.TryGetProperty("errors", out _));
        }

        Assert.Equal(401, (int)(await client.GetAsync("/unit-err")).StatusCode);
        Assert.Equal(422, (int)(await client.GetAsync("/unit-custom")).StatusCode);
        var created = await client.PostAsync("/created-custom", null);
        Assert.Equal(201, (int)created.StatusCode);
        Assert.Equal("/items/7", created.Headers.Location?.ToString());

        var createdMultiResp = await client.PostAsync("/created-multi", null);
        Assert.Equal(400, (int)createdMultiResp.StatusCode);
        var createdMultiBody = await createdMultiResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("hidden secret", createdMultiBody);
        Assert.Contains("VALIDATION_MULTIPLE", createdMultiBody);
        Assert.Contains("An unexpected error occurred.", createdMultiBody);
    }

    [Fact]
    public async Task WebDemo_Concurrent_Restock_Epoch_Prevents_Phantom_Stock()
    {
        var engine = new OrderFulfillmentEngine();
        await Assert.ThrowsAsync<ArgumentNullException>(() => engine.ProcessOrderAsync(null!));

        // AuthorizePaymentAsync rejects tokens not starting with "tok_", forcing payment failure -> ReleaseInventory.
        var badOrderTask = engine.ProcessOrderAsync(new OrderRequest("u@forge.io", "RF-HSM-KEY", 2, "bad_token"));
        engine.RestockAll();
        var (badResult, historyEntry) = await badOrderTask;

        Assert.True(badResult.IsError);
        Assert.Equal("UNAUTHORIZED", historyEntry.ErrorCode);
        var item = Assert.Single(engine.GetInventory(), i => i.Sku == "RF-HSM-KEY");
        Assert.Equal(2, item.Stock);
    }
#endif

    [Fact]
    public async Task Telemetry_FastPath_ValueTask_DurationOutcome_AddException_And_Cancel_Work()
    {
        using var unsubscribed = new ActivitySource("RailwayForge.Iter4.Unsubscribed");
        int executed = 0;
        var fastRes = await unsubscribed.TraceValueTaskAsync<int, Err>("fast", () =>
        {
            executed++;
            return ValueTask.FromResult(Result.Ok<int, Err>(42));
        });
        Assert.Equal(1, executed);
        Assert.Equal(42, fastRes.OrThrow(e => new InvalidOperationException(e.ToString())));

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await unsubscribed.TraceAsync<int, Err>("canceled", _ => { executed++; return Task.FromResult(Result.Ok<int, Err>(1)); }, ct: cts.Token));
        Assert.Equal(1, executed);

        using var source = new ActivitySource("RailwayForge.Iter4.Observed");
        Activity? last = null;
        using var actListener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == source.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a => last = a,
        };
        ActivitySource.AddActivityListener(actListener);

        ConcurrentBag<string?> recordedOutcomes = [];
        using var meterListener = new MeterListener();
        meterListener.InstrumentPublished = (inst, listener) =>
        {
            if (inst.Meter == RailwayTelemetry.Meter && inst.Name == "railway.results.duration_ms")
                listener.EnableMeasurementEvents(inst);
        };
        meterListener.SetMeasurementEventCallback<double>((inst, _, tags, _) =>
        {
            string? op = null;
            string? outcome = null;
            foreach (var tag in tags)
            {
                if (tag.Key == "operation") op = tag.Value?.ToString();
                else if (tag.Key == "outcome") outcome = tag.Value?.ToString();
            }
            if (op is "vt.unit.iter4" or "ex.op.iter4")
                recordedOutcomes.Add(outcome);
        });
        meterListener.Start();

        var vtUnit = await source.TraceValueTaskAsync("vt.unit.iter4", () => ValueTask.FromResult(Result.Fail<Err>(Err.E2)));
        Assert.True(vtUnit.IsError);
        Assert.Contains("error", recordedOutcomes);

        Assert.Throws<InvalidOperationException>(() =>
            source.Trace<int, Err>("ex.op.iter4", () => throw new InvalidOperationException("oops")));
        Assert.NotNull(last);
        Assert.Contains(last!.Events, e => e.Name == "exception");
        Assert.Contains("exception", recordedOutcomes);
        Assert.Equal("1.1.0", RailwayTelemetry.Meter.Version);
    }

    [Fact]
    public async Task Analyzer_Handles_Lambda_Returns_Discards_And_Constraints_Cleanly()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;
            using RailwayForge;

            public static class Cases
            {
                public static Task<Result<int, ForgeError>> WorkAsync() => Task.FromResult<Result<int, ForgeError>>(1);
                public static Result<int, ForgeError> WorkSync() => 1;

                public static void EnclosingMethod()
                {
                    Func<Task> badLambda = () => { return WorkAsync(); }; // RF0001
                    Func<Task<Result<int, ForgeError>>> goodLambda = () => { return WorkAsync(); }; // OK
                    _ = Result.Ok<int, int>(1); // RF0003 on discard
                    var inferredLambda = () => Result.Ok<int, int>(2); // RF0003 on inferred var lambda
                    _ = badLambda;
                    _ = goodLambda;
                    _ = inferredLambda;
                }

                public static int NonVoidEnclosing()
                {
                    Action a = () => { var x = WorkSync(); _ = x; };
                    Func<Result<int, ForgeError>> ok = () => WorkSync();
                    _ = a;
                    _ = ok;
                    return 0;
                }

                public static Result<T, dynamic> DynamicOverlap<T>(T x) => Result.Ok<T, dynamic>(x); // RF0003
                public static Result<T, ValueType> StructValueTypeOverlap<T>(T x) where T : struct => Result.Ok<T, ValueType>(x); // RF0003
                public static Result<T, T?> NullableStructOverlap<T>(T x) where T : struct => Result.Ok<T, T?>(x); // RF0003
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

        var comp = CSharpCompilation.Create("Iter4AnalyzerTest", [tree], refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var diags = await comp.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new ResultUsageAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();

        Assert.Single(diags, d => d.Id == ResultUsageAnalyzer.UnusedResultId);
        // 5 RF0003 sites: discard, inferredLambda, DynamicOverlap, StructValueTypeOverlap, NullableStructOverlap.
        Assert.Equal(5, diags.Count(d => d.Id == ResultUsageAnalyzer.SameTypeResultId));
    }
}
