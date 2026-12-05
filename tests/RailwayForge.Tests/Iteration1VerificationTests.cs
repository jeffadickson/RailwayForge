using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RailwayForge.Analyzers;
using RailwayForge.OpenTelemetry;
#if NET11_0_OR_GREATER
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RailwayForge.AspNetCore;
using RailwayForge.WebDemo;
#endif

namespace RailwayForge.Tests;

public sealed class Iteration1VerificationTests
{
    private enum TestErr { A = 1, B = 2 }

    [Fact]
    public async Task Null_Arguments_Throw_ArgumentNullException_Eagerly()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Try<int, TestErr>(null!, _ => TestErr.A));
        Assert.Throws<ArgumentNullException>(() => Result.Try<int, TestErr>(() => 1, null!));
        Assert.Throws<ArgumentNullException>(() => Result.Try<TestErr>(null!, _ => TestErr.A));
        Assert.Throws<ArgumentNullException>(() => Result.Try<TestErr>(() => { }, null!));
        Assert.Throws<ArgumentNullException>(() => { _ = Result.TryAsync<int, TestErr>(null!, _ => TestErr.A); });
        Assert.Throws<ArgumentNullException>(() => { _ = Result.TryAsync<int, TestErr>(() => Task.FromResult(1), null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = Result.TryValueTaskAsync<int, TestErr>(null!, _ => TestErr.A); });
        Assert.Throws<ArgumentNullException>(() => { _ = Result.TryValueTaskAsync<TestErr>(null!, _ => TestErr.A); });
        Assert.Throws<ArgumentNullException>(() => Result.FromCondition<TestErr>(true, null!));
        Assert.Throws<ArgumentNullException>(() => Result.FromCondition<int, TestErr>(true, null!, () => TestErr.A));
        Assert.Throws<ArgumentNullException>(() => Result.FromNullable<string, TestErr>("x", null!));
        Assert.Throws<ArgumentNullException>(() => Result.FromNullable<int, TestErr>(1, null!));
        Assert.Throws<ArgumentNullException>(() => Result.FromTry<int, TestErr>(true, 1, null!));

        Assert.Throws<ArgumentNullException>(() => Result.Collect((IEnumerable<Result<int, TestErr>>)null!));
        Assert.Throws<ArgumentNullException>(() => Result.Partition((IEnumerable<Result<int, TestErr>>)null!));
        Assert.Throws<ArgumentNullException>(() => Result.Traverse<int, int, TestErr>([], null!));
        Assert.Throws<ArgumentNullException>(() => { _ = Result.TraverseAsync<int, int, TestErr>([], (Func<int, CancellationToken, Task<Result<int, TestErr>>>)null!); });

        var err = Result.Fail<int, TestErr>(TestErr.A);
        Assert.Throws<ArgumentNullException>(() => err.Map((Func<int, int>)null!));
        Assert.Throws<ArgumentNullException>(() => err.Bind((Func<int, Result<int, TestErr>>)null!));
        Assert.Throws<ArgumentNullException>(() => err.MapError((Func<TestErr, string>)null!));

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Result.TraverseAsync<int, int, TestErr>([], (x, _) => Task.FromResult<Result<int, TestErr>>(x), cts.Token));
    }

    [Fact]
    public void Try_Propagates_Cancellation_Wrapped_In_AggregateException()
    {
        var aggCancel = new AggregateException(new TaskCanceledException());
        Assert.Throws<AggregateException>(() =>
            Result.Try<int, TestErr>(() => throw aggCancel, _ => TestErr.A));

        var mixedAgg = new AggregateException(new TaskCanceledException(), new InvalidOperationException("boom"));
        var res = Result.Try<int, TestErr>(() => throw mixedAgg, _ => TestErr.B);
        Assert.True(res.TryGetError(out var e) && e == TestErr.B);
    }

    [Fact]
    public void TryGetOk_And_ToString_Null_Handling_And_Bind_Uninitialized_Guard_Work()
    {
        var sameTypeOk = Result.Ok<string, string>("value");
        Assert.True(sameTypeOk.TryGetOk(out var okVal));
        Assert.Equal("value", okVal);
        Assert.False(sameTypeOk.TryGetError(out _));

        var nullOk = Result.Ok<string?, TestErr>(null);
        Assert.Equal("Ok(null)", nullOk.ToString());

        var uFail = Result.Fail<Unit>(Unit.Value);
        Assert.True(uFail.IsError);
        var uOk = Result.Ok<Unit>();
        Assert.True(uOk.TryGetOk(out _));
        Assert.True(uOk.TryGetValue(out _, out _));

#pragma warning disable RF0002
        Assert.Throws<InvalidOperationException>(() =>
            Result.Ok<int, TestErr>(1).Bind(_ => default(Result<int, TestErr>)));
        Assert.Throws<InvalidOperationException>(() =>
            Result.Fail<int, TestErr>(TestErr.A).OrElse(_ => default(Result<int, TestErr>)));
#pragma warning restore RF0002
    }

    [Fact]
    public void ValidationBag_ReadOnly_Errors_And_Merge_Overloads_Work()
    {
        var bag = new ValidationBag<ForgeError>();
        Assert.Empty(bag.Errors);
        Assert.Throws<NotSupportedException>(() => ((ICollection<ForgeError>)bag.Errors).Add(ForgeError.Unexpected.FromException(new Exception("x"))));

        bag.Merge(Result.Fail<int, ForgeError>(new ForgeError.Validation("a", "bad a")))
           .Merge(Result.Ok<int, ForgeError>(1))
           .Merge(Result.Fail<IReadOnlyList<ForgeError>>([new ForgeError.Validation("b", "bad b")]));

        var other = new ValidationBag<ForgeError>().Add(new ForgeError.Validation("c", "bad c"));
        bag.Merge(other);

        Assert.Equal(3, bag.Count);
        Assert.Equal(new[] { "bad a", "bad b", "bad c" }, bag.Errors.Select(e => e.Message));
        var built = bag.Build("ok");
        Assert.True(built.IsError);
        var builtErrors = built.Match(_ => [], e => e);
        Assert.Equal(3, builtErrors.Count);
        Assert.Equal("bad a", builtErrors[0].Message);

        var validBag = new ValidationBag<ForgeError>();
        Assert.Equal("ready:42", validBag.Build(42, static s => $"ready:{s}").Match(v => v, _ => ""));
    }

    [Fact]
    public async Task Analyzer_Catches_New_RF0001_RF0002_RF0003_Cases()
    {
        const string source = """
            using System;
            using System.Threading.Tasks;
            using RailwayForge;
            using AliasSame = RailwayForge.Result<int, int>;

            public class BaseErr { }
            public sealed class DerivedErr : BaseErr { }

            public static class Cases
            {
                public static Task<Result<int, ForgeError>> DoAsync() =>
                    Task.FromResult<Result<int, ForgeError>>(1);
                public static Result<int, ForgeError> DoSync() => 1;

                public static void VoidArrow() => DoSync(); // RF0001

                public static void LambdaAndUnawaited()
                {
                    Action a = () => DoSync(); // RF0001
                    DoAsync();                 // RF0001 (unawaited Task<Result>)
                    var arr = new Result<int, ForgeError>[2]; // RF0002
                    _ = a;
                    _ = arr;
                }

                public static Result<T, T> GenericSame<T>(T x) => Result.Ok<T, T>(x); // RF0003
                public static Result<DerivedErr, BaseErr> SubtypeOverlap() => new DerivedErr(); // RF0003

                public static void InferredAndAlias()
                {
                    var inferred = Result.Ok<int, int>(1); // RF0003
                    AliasSame? a = null; // RF0003
                    _ = inferred;
                    _ = a;
                }

                public static Result<T1, T2> DistinctGeneric<T1, T2>(T1 x) => Result.Ok<T1, T2>(x); // OK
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

        var comp = CSharpCompilation.Create("Iter1AnalyzerTest", [tree], refs,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var diags = await comp.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new ResultUsageAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();

        Assert.Equal(3, diags.Count(d => d.Id == ResultUsageAnalyzer.UnusedResultId));
        Assert.Single(diags, d => d.Id == ResultUsageAnalyzer.DefaultResultId);
        // 5 RF0003 sites: using AliasSame, GenericSame<T>, SubtypeOverlap, var inferred, AliasSame? a
        Assert.Equal(5, diags.Count(d => d.Id == ResultUsageAnalyzer.SameTypeResultId));
    }

#if NET11_0_OR_GREATER
    [Fact]
    public async Task AspNetCore_Redacts_Unexpected_By_Default_And_Telemetry_Records_Exceptions()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();

        await using var app = builder.Build();
        app.MapGet("/redacted", () => Result.Fail<int, ForgeError>(
            ForgeError.Unexpected.FromException(new InvalidOperationException("secret db password"))).ToHttpResult());
        app.MapGet("/detailed", () => Result.Fail<int, ForgeError>(
            ForgeError.Unexpected.FromException(new InvalidOperationException("secret db password"))).ToHttpResult(includeExceptionDetails: true));

        await app.StartAsync();
        using var client = app.GetTestClient();

        var redactedBody = await (await client.GetAsync("/redacted")).Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret db password", redactedBody);
        Assert.DoesNotContain("InvalidOperationException", redactedBody);

        var detailedBody = await (await client.GetAsync("/detailed")).Content.ReadAsStringAsync();
        Assert.Contains("secret db password", detailedBody);
        Assert.Contains("InvalidOperationException", detailedBody);

        using var source = new ActivitySource("RailwayForge.Iter1Tests");
        Activity? last = null;
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == source.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a => last = a,
        };
        ActivitySource.AddActivityListener(listener);

        Assert.Throws<InvalidOperationException>(() =>
            source.Trace<int, ForgeError>("boom", () => throw new InvalidOperationException("boom")));
        Assert.NotNull(last);
        Assert.Equal(ActivityStatusCode.Error, last!.Status);
        Assert.Equal("exception", last.GetTagItem("railway.outcome"));

        last = null;
        var multi = source.Trace<int, IReadOnlyList<ForgeError>>("multi",
            () => Result.Fail<int, IReadOnlyList<ForgeError>>([
                new ForgeError.Validation("a", "bad a"),
                new ForgeError.Validation("b", "bad b"),
            ]));
        Assert.True(multi.IsError);
        Assert.NotNull(last);
        Assert.Equal("VALIDATION_MULTIPLE", last!.GetTagItem("error.code"));
    }

    [Fact]
    public async Task WebDemo_Concurrent_Orders_Conserve_Stock_And_Mask_Tokens()
    {
        var engine = new OrderFulfillmentEngine();
        // RF-HSM-KEY starts with Stock = 2; launch 5 concurrent orders of qty 1.
        var tasks = Enumerable.Range(0, 5).Select(i =>
            engine.ProcessOrderAsync(new OrderRequest($"u{i}@forge.io", "RF-HSM-KEY", 1, "tok_secret_123456")));
        var results = await Task.WhenAll(tasks);

        Assert.Equal(2, results.Count(r => r.Result.IsOk));
        Assert.Equal(3, results.Count(r => r.Result.IsError));

        var inv = Assert.Single(engine.GetInventory(), i => i.Sku == "RF-HSM-KEY");
        Assert.Equal(0, inv.Stock);

        // Verify token masking in history
        var history = engine.GetHistory();
        Assert.All(history, h => Assert.Equal("tok_****", h.Input.PaymentToken));
    }
#endif
}
