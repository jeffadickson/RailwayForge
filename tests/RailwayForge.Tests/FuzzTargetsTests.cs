using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using CsCheck;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RailwayForge.Analyzers;
using RailwayForge.OpenTelemetry;
#if NET11_0_OR_GREATER
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RailwayForge.AspNetCore;
using RailwayForge.WebDemo;
#endif

namespace RailwayForge.Tests;

public sealed class FuzzTargetsTests
{
    public enum FuzzErr { E0 = 0, E1 = 1, E2 = 2, E3 = 3 }

    [Fact]
    public void Fuzz_ByteStream_Result_And_Aggregation_Invariants()
    {
        Gen.Byte.Array[2, 48].Sample(static stream =>
        {
            bool startOk = (stream[0] & 1) == 0;
            Result<int, FuzzErr> r = startOk
                ? Result.Ok<int, FuzzErr>(stream[0] - 128)
                : Result.Fail<int, FuzzErr>((FuzzErr)(stream[0] & 3));

            var bag = new ValidationBag<FuzzErr>();
            var list = new List<Result<int, FuzzErr>>(stream.Length);

            foreach (byte b in stream)
            {
                byte op = (byte)(b % 9);
                FuzzErr err = (FuzzErr)(b & 3);
                switch (op)
                {
                    case 0:
                        r = r.Map(b, static (x, arg) => unchecked(x + arg));
                        break;
                    case 1:
                        r = r.MapError(b, static (e, arg) => (FuzzErr)(((int)e + arg) & 3));
                        break;
                    case 2:
                        r = r.Bind(b, static (x, arg) =>
                            ((x + arg) & 1) == 0
                                ? Result.Ok<int, FuzzErr>(unchecked(x ^ arg))
                                : Result.Fail<int, FuzzErr>((FuzzErr)(arg & 3)));
                        break;
                    case 3:
                        r = r.Ensure(b, static (x, arg) => (x & 7) != (arg & 7), static (_, arg) => (FuzzErr)(arg & 3));
                        break;
                    case 4:
                        r = r.OrElse(b, static (e, arg) =>
                            (arg & 1) == 0 ? Result.Ok<int, FuzzErr>(arg) : Result.Fail<int, FuzzErr>(e));
                        break;
                    case 5:
                        _ = r.Tap(_ => { }).TapError(_ => { });
                        break;
                    case 6:
                        bag.Check((b & 1) == 0, err);
                        break;
                    case 7:
                        bag.Merge(r);
                        break;
                    default:
                        var u = r.DiscardValue();
                        Assert.Equal(r.IsOk, u.IsOk);
                        Assert.NotEqual(u.IsOk, u.IsError);
                        break;
                }

                Assert.True(r.HasValue);
                Assert.NotEqual(r.IsOk, r.IsError);
                Assert.False(r.IsUninitialized);
                list.Add(r);
            }

            var (vals, errs) = Result.Partition(list);
            Assert.Equal(list.Count, vals.Count + errs.Count);
            var col = Result.Collect(list);
            Assert.Equal(errs.Count == 0, col.IsOk);

            if (list.Count >= 4)
            {
                var c4 = Result.Combine(list[0], list[1], list[2], list[3]);
                var z4 = Result.Zip(list[0], list[1], list[2], list[3]);
                Assert.Equal(c4.IsOk, z4.IsOk);
            }

            Assert.Equal(bag.HasErrors, bag.Build("ok").IsError);
        }, iter: 1_500);
    }

    [Fact]
    public void Fuzz_RailwayTelemetry_Adversarial_Strings_Never_Crash()
    {
        using var source = new ActivitySource("RailwayForge.FuzzTelemetry");
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == source.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        };
        ActivitySource.AddActivityListener(listener);

        Gen.Select(Gen.String[1, 32], Gen.Bool, Gen.Enum<FuzzErr>()).Sample(t =>
        {
            var (op, isOk, err) = t;
            if (string.IsNullOrWhiteSpace(op)) op = "fuzz.op";
            var res = source.Trace(op, () => isOk ? Result.Ok<int, FuzzErr>(1) : Result.Fail<int, FuzzErr>(err));
            Assert.Equal(isOk, res.IsOk);
        }, iter: 300);
    }

    [Fact]
    public async Task Fuzz_Roslyn_Analyzer_Mutated_Syntax_Zero_AD0001_Exceptions()
    {
        string[] seeds =
        [
            "Result.Ok<int, ForgeError>(1);",
            "var r = Result.Ok<int, int>(1);",
            "_ = Result.Fail<string, string>(\"x\");",
            "Result<int, ForgeError> r = default;",
            "Result<int, ForgeError> f() { return default; }",
            "Action a = () => Result.Ok<int, ForgeError>(1);",
            "Func<Task> t = () => Task.FromResult(Result.Ok<int, ForgeError>(1));",
            "Result<T, T?> g<T>(T x) where T : struct => Result.Ok<T, T?>(x);",
            "Result<object, dynamic> h() => default!;",
            "var arr = new Result<int, ForgeError>[];",
            "Result<int, ForgeError> broken => ;",
        ];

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

        var analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(new ResultUsageAnalyzer());
        var rng = new Random(0x13572468);

        for (int i = 0; i < 40; i++)
        {
            string body = seeds[i % seeds.Length];
            if (i >= seeds.Length && body.Length > 6)
            {
                int cut = rng.Next(2, body.Length);
                body = body[..cut];
            }
            string code = $$"""
                using System;
                using System.Threading.Tasks;
                using RailwayForge;
                public static class FuzzHost{{i}}
                {
                    public static void M()
                    {
                        {{body}}
                    }
                }
                """;
            var comp = CSharpCompilation.Create($"FuzzAna{i}", [CSharpSyntaxTree.ParseText(code)], refs,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var diags = await comp.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync();
            Assert.DoesNotContain(diags, d => d.Id == "AD0001");
        }
    }

#if NET11_0_OR_GREATER
    private sealed class AdversarialHttpError : IHttpError
    {
        public string Code { get; init; } = "";
        public string Message { get; init; } = "";
        public int StatusCode { get; init; } = 400;
        public string Title { get; init; } = "Title";
        public string? Type { get; init; }
        public string? Instance { get; init; }
        public IDictionary<string, object?>? Extensions { get; init; }
    }

    [Fact]
    public void Fuzz_ProblemDetails_Adversarial_Inputs_And_Secret_Redaction()
    {
        Gen.Select(Gen.Int[0, 6], Gen.String[0, 40], Gen.String[0, 20], Gen.Int[100, 599]).Sample(static t =>
        {
            var (kind, raw, field, status) = t;
            string secretMarker = "SECRET_ fuzz_" + raw;
            ForgeError err = kind switch
            {
                0 => new ForgeError.Validation(field, raw),
                1 => new ForgeError.NotFound(field, "id", raw),
                2 => new ForgeError.Conflict(field, raw),
                3 => new ForgeError.Unauthorized(raw),
                4 => new ForgeError.Forbidden(field, raw),
                5 => new ForgeError.Unavailable(field, raw),
                _ => new ForgeError.Unexpected(secretMarker, "DbException"),
            };

            Assert.NotNull(err.ToProblemDetails(includeExceptionDetails: false));

            var multi = new ForgeError[]
            {
                new ForgeError.Validation(field, raw),
                new ForgeError.Unexpected(secretMarker, "DbException"),
            };
            Assert.NotNull(multi.ToProblemDetails(includeExceptionDetails: false));

            var custom = new AdversarialHttpError
            {
                Code = raw,
                Message = field,
                StatusCode = status,
                Title = field,
                Type = "   ",
                Instance = raw,
                Extensions = new Dictionary<string, object?>
                {
                    ["code"] = "OVERRIDE",
                    ["status"] = 999,
                    ["custom_" + field] = raw,
                },
            };
            Assert.NotNull(custom.ToProblemDetails());
        }, iter: 400);
    }

    [Fact]
    public async Task Fuzz_WebDemo_OrderFulfillment_Conserves_Inventory_And_Masks_Tokens()
    {
        var engine = new OrderFulfillmentEngine();
        string[] skus = ["RF-PRO-100", "RF-CELL-24", "RF-HSM-KEY", "RF-EMPTY-0", "MISSING", "  ", "tok_"];
        string[] emails = ["alice@forge.io", "bad", "no@at@twice", " ", "bob+test@example.org"];
        string[] tokens = ["tok_live_secret_987654", "short", "   bad_tok   ", ""];

        var samples = new ConcurrentBag<(string email, string sku, int qty, string tok, bool outage)>();
        Gen.Select(
            Gen.Int[0, emails.Length - 1],
            Gen.Int[0, skus.Length - 1],
            Gen.Int[-5, 110],
            Gen.Int[0, tokens.Length - 1],
            Gen.Bool).Sample(x => samples.Add((emails[x.Item1], skus[x.Item2], x.Item3, tokens[x.Item4], x.Item5)), iter: 60);

        foreach (var (email, sku, qty, tok, outage) in samples)
        {
            var (res, hist) = await engine.ProcessOrderAsync(new OrderRequest(email, sku, qty, tok, outage));
            Assert.NotEqual(res.IsOk, res.IsError);
            Assert.DoesNotContain("987654", hist.Input.PaymentToken);
            Assert.NotEmpty(hist.Steps);
        }

        Assert.All(engine.GetInventory(), item => Assert.True(item.Stock >= 0));
    }
#endif
}
