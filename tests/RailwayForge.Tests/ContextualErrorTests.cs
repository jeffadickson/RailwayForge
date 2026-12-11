using System.Diagnostics;
using System.Diagnostics.Metrics;
using RailwayForge;
using RailwayForge.OpenTelemetry;

namespace RailwayForge.Tests;

public sealed class ContextualErrorTests
{
    private enum BusErr { Timeout = 1, Nack = 2, ParityError = 3 }
    private enum StageErr { ExtractFailed = 1, TransformFailed = 2, LoadFailed = 3 }
    private enum PipelineErr { Aborted = 1, Retryable = 2 }

    private static Result<uint, BusErr> WriteReg(uint addr, uint value, bool fail) =>
        fail ? BusErr.Timeout : value ^ addr;

    private static Result<uint, ContextualError<BusErr>> InitUart0(uint regAddr, bool fail) =>
        WriteReg(regAddr, 0x1A2Bu, fail)
            .WithContext("init uart0", ("uart", "uart0"), ErrorMetadata.Of("reg", $"0x{regAddr:X8}"));

    private static Result<uint, ContextualError<BusErr>> BringUpConsole(uint regAddr, bool fail) =>
        InitUart0(regAddr, fail)
            .WithContext("bringup console");

    private static Result<uint, ContextualError<BusErr>> BootBoard(uint regAddr, bool fail) =>
        BringUpConsole(regAddr, fail)
            .WithContext("boot board", ("slot", "0"));

    [Fact]
    public void FourLayer_BringUp_Preserves_Typed_Enum_Cause_And_Ordered_Breadcrumbs_Without_DoubleWrapping()
    {
        Result<uint, ContextualError<BusErr>> res = BootBoard(0x4000C004u, fail: true);
        Assert.True(res.IsError);
        Assert.True(res.TryGetError(out var err));

        // Exhaustive match on the strongly-typed underlying enum cause:
        string action = err.Cause switch
        {
            BusErr.Timeout => "retry",
            BusErr.Nack => "reset-bus",
            BusErr.ParityError => "abort",
            _ => throw new UnreachableException(),
        };
        Assert.Equal("retry", action);
        Assert.True(err.HasCause(BusErr.Timeout));
        Assert.False(err.HasCause(BusErr.Nack));
        Assert.True(err.TryFindCause<BusErr>(out var foundBus) && foundBus == BusErr.Timeout);
        Assert.Equal(BusErr.Timeout, err.RootCauseObject);

        // Exact outermost -> innermost breadcrumb order:
        Assert.True(err.HasContext);
        Assert.Equal(3, err.ContextDepth);
        var frames = err.ContextFrames;
        Assert.Equal("boot board", frames[0].Context);
        Assert.Equal("slot", frames[0].Metadata[0].Key);
        Assert.Equal("0", frames[0].Metadata[0].Value);
        Assert.Equal("bringup console", frames[1].Context);
        Assert.Empty(frames[1].Metadata);
        Assert.Equal("init uart0", frames[2].Context);
        Assert.Equal(2, frames[2].Metadata.Count);
        Assert.Equal("uart=uart0", frames[2].Metadata[0].ToString());
        Assert.Equal("reg=0x4000C004", frames[2].Metadata[1].ToString());

        Assert.Equal(
            "boot board [slot=0] -> bringup console -> init uart0 [uart=uart0, reg=0x4000C004]",
            err.FormatContextTrail());
        Assert.Equal(
            "boot board [slot=0]: bringup console: init uart0 [uart=uart0, reg=0x4000C004]: Timeout",
            err.FormatChain());

        // Ok path passes value through untouched:
        var ok = BootBoard(0x4000C004u, fail: false);
        Assert.True(ok.IsOk);
        Assert.Equal(0x4000C004u ^ 0x1A2Bu, ok.Recover(0u));
    }

    [Fact]
    public void Heterogeneous_Etl_WrapCause_Preserves_Full_Cause_Chain_For_GoStyle_Matching()
    {
        var leaf = Result.Fail<int, BusErr>(BusErr.ParityError)
            .WithContext("read source partition", ErrorMetadata.Of("row", 4821));

        var stage = leaf
            .WrapCause(StageErr.ExtractFailed, "extract telemetry batch", ("batch", "2026-12-11"));

        var pipeline = stage
            .WithContext("run nightly etl")
            .WrapCause(PipelineErr.Aborted, "execute job", ("job", "etl-01"));

        Assert.True(pipeline.TryGetError(out var err));

        // Strongly-typed outer cause:
        Assert.Equal(PipelineErr.Aborted, err.Cause);

        // Go errors.Is equivalent across every layer:
        Assert.True(err.HasCause(PipelineErr.Aborted));
        Assert.True(err.HasCause(StageErr.ExtractFailed));
        Assert.True(err.HasCause(BusErr.ParityError));
        Assert.False(err.HasCause(BusErr.Timeout));
        Assert.True(err.HasCause<BusErr>(static e => e == BusErr.ParityError));

        // Go errors.As equivalent:
        Assert.True(err.TryFindCause<PipelineErr>(out var p) && p == PipelineErr.Aborted);
        Assert.True(err.TryFindCause<StageErr>(out var s) && s == StageErr.ExtractFailed);
        Assert.True(err.TryFindCause<BusErr>(out var b) && b == BusErr.ParityError);
        Assert.True(err.TryFindRootCause<BusErr>(out var rootBus) && rootBus == BusErr.ParityError);
        Assert.Equal(BusErr.ParityError, err.RootCauseObject);

        // All 4 context frames preserved in outermost -> innermost order:
        Assert.Equal(4, err.ContextDepth);
        Assert.Equal(
            ["execute job", "run nightly etl", "extract telemetry batch", "read source partition"],
            err.ContextFrames.Select(f => f.Context).ToArray());

        // Cause enumeration yields outermost -> innermost:
        Assert.Equal(
            new object[] { PipelineErr.Aborted, StageErr.ExtractFailed, BusErr.ParityError },
            err.EnumerateCauses().ToArray());

        string formatted = err.FormatChain();
        Assert.Contains("execute job [job=etl-01]", formatted);
        Assert.Contains("read source partition [row=4821]", formatted);
        Assert.Contains("Aborted (caused by: ExtractFailed -> ParityError)", formatted);
    }

    [Fact]
    public void HappyPath_WithContext_Literal_Interpolated_TState_And_Metadata_Allocate_Zero_Bytes()
    {
        static long Run(int iterations, uint regAddr)
        {
            long acc = 0;
            for (int i = 1; i <= iterations; i++)
            {
                Result<uint, BusErr> raw = (uint)i;
                Result<uint, ContextualError<BusErr>> res = raw
                    .WithContext("init uart0")
                    .WithContext($"write reg 0x{regAddr:X8} iter={i}")
                    .WithContext(regAddr, static r => $"verify 0x{r:X8}")
                    .WithContext("boot board", ("slot", "0"));

                if (res.TryGetOk(out var v))
                    acc += v;
            }
            return acc;
        }

        _ = Run(1_000, 0x4000C004u);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = Run(20_000, 0x4000C004u);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum > 0);
        Assert.Equal(0L, allocated);
    }

    [Fact]
    public void Unwrapped_ContextualError_Allocates_Zero_Bytes()
    {
        static int Run(int iterations)
        {
            int count = 0;
            for (int i = 0; i < iterations; i++)
            {
                ContextualError<BusErr> err = BusErr.Timeout;
                Result<int, ContextualError<BusErr>> res = err;
                if (res.TryGetError(out var e) && !e.HasContext && e.Cause == BusErr.Timeout)
                    count++;
            }
            return count;
        }

        _ = Run(1_000);
        long before = GC.GetAllocatedBytesForCurrentThread();
        int total = Run(20_000);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(20_000, total);
        Assert.Equal(0L, allocated);
    }

    [Fact]
    public void Interpolated_Handler_And_Lazy_Factory_Format_On_Error_And_Skip_On_Ok()
    {
        int calls = 0;
        string Eval(int n)
        {
            calls++;
            return $"uart{n}";
        }

        var ok = Result.Ok<int, BusErr>(42)
            .WithContext($"init {Eval(0)}")
            .WithContext(() => Eval(1));
        Assert.True(ok.IsOk);
        Assert.Equal(0, calls);

        var err = Result.Fail<int, BusErr>(BusErr.Nack)
            .WithContext($"init {Eval(0)}")
            .WithContext($"bringup {Eval(1)}");
        Assert.Equal(2, calls);
        Assert.True(err.TryGetError(out var ce));
        Assert.Equal("bringup uart1 -> init uart0", ce.FormatContextTrail());
    }

    [Fact]
    public async Task VoidResult_And_Async_Task_And_ValueTask_WithContext_Work_Without_DoubleWrapping()
    {
        var unitErr = Result.Fail(BusErr.Timeout)
            .WithContext("write ctrl reg", ("reg", "0x04"))
            .WithContext($"init uart{0}")
            .WithContext("boot");

        Assert.True(unitErr.TryGetError(out var uce));
        Assert.Equal(BusErr.Timeout, uce.Cause);
        Assert.Equal("boot -> init uart0 -> write ctrl reg [reg=0x04]", uce.FormatContextTrail());

        var taskRes = await Task.FromResult(Result.Fail<int, BusErr>(BusErr.Nack))
            .WithContextAsync("layer 1", ("bus", "i2c0"))
            .WithContextAsync("layer 2")
            .WithContextAsync(7, static id => $"layer 3 node={id}");

        Assert.True(taskRes.TryGetError(out var tce));
        Assert.Equal(BusErr.Nack, tce.Cause);
        Assert.Equal(3, tce.ContextDepth);
        Assert.Equal("layer 3 node=7 -> layer 2 -> layer 1 [bus=i2c0]", tce.FormatContextTrail());

        var vtRes = await ValueTask.FromResult(Result.Fail<int, BusErr>(BusErr.ParityError))
            .WithContextValueTaskAsync("vt layer 1")
            .WithContextValueTaskAsync(99, static row => $"vt row={row}");

        Assert.True(vtRes.TryGetError(out var vce));
        Assert.Equal(BusErr.ParityError, vce.Cause);
        Assert.Equal("vt row=99 -> vt layer 1", vce.FormatContextTrail());

        var unitTask = await Task.FromResult(Result.Fail(BusErr.Timeout))
            .WithContextAsync("u1")
            .WithContextAsync("u2");
        Assert.True(unitTask.TryGetError(out var utce) && utce.ContextDepth == 2);

        var unitVt = await ValueTask.FromResult(Result.Fail(BusErr.Timeout))
            .WithContextValueTaskAsync("uv1")
            .WithContextValueTaskAsync("uv2");
        Assert.True(unitVt.TryGetError(out var uvtce) && uvtce.ContextDepth == 2);
    }

    [Fact]
    public void Uninitialized_Default_Result_Throws_On_WithContext_And_WrapCause()
    {
#pragma warning disable RF0002
        Result<int, BusErr> uninit = default;
        Result<int, ContextualError<BusErr>> uninitCtx = default;
        Result<BusErr> uninitUnit = default;
#pragma warning restore RF0002

        int sideEffects = 0;
        Assert.Throws<InvalidOperationException>(() => uninit.WithContext("step"));
        Assert.Throws<InvalidOperationException>(() => uninit.WithContext($"step {++sideEffects}"));
        Assert.Equal(0, sideEffects);
        Assert.Throws<InvalidOperationException>(() => uninit.WrapCause(StageErr.LoadFailed, "step"));
        Assert.Throws<InvalidOperationException>(() => uninitCtx.WithContext("step"));
        Assert.Throws<InvalidOperationException>(() => uninitUnit.WithContext("step"));
    }

    [Fact]
    public void Structural_Equality_And_Deep_Context_Chain_Do_Not_Overflow_Stack()
    {
        var a = ContextualError.Wrap(BusErr.Timeout, "init uart0", ("reg", "0x04")).Wrap("boot");
        var b = ContextualError.Wrap(BusErr.Timeout, "init uart0", ("reg", "0x04")).Wrap("boot");
        var c = ContextualError.Wrap(BusErr.Timeout, "init uart1", ("reg", "0x04")).Wrap("boot");

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);

        // Deep chain (5,000 frames) verifies iterative traversal without StackOverflowException:
        var deep1 = ContextualError.From(BusErr.Timeout);
        var deep2 = ContextualError.From(BusErr.Timeout);
        for (int i = 0; i < 5_000; i++)
        {
            deep1 = deep1.Wrap("layer");
            deep2 = deep2.Wrap("layer");
        }
        Assert.Equal(5_000, deep1.ContextDepth);
        Assert.Equal(deep1, deep2);
        Assert.Equal(deep1.GetHashCode(), deep2.GetHashCode());
        Assert.True(deep1.HasCause(BusErr.Timeout));
    }

    [Fact]
    public void OpenTelemetry_Records_LowCardinality_Root_Code_And_Span_Context_Breadcrumbs()
    {
        using var source = new ActivitySource("RailwayForge.Tests.ContextualTelemetry");
        List<Activity> captured = [];
        using var activityListener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == source.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a => captured.Add(a),
        };
        ActivitySource.AddActivityListener(activityListener);

        List<string?> metricErrorCodes = [];
        using var meterListener = new MeterListener();
        meterListener.InstrumentPublished = (inst, listener) =>
        {
            if (inst.Meter.Name == RailwayTelemetry.MeterName && inst.Name == "railway.results.errors")
                listener.EnableMeasurementEvents(inst);
        };
        meterListener.SetMeasurementEventCallback<long>((_, _, tags, _) =>
        {
            string? op = null;
            string? code = null;
            foreach (var kv in tags)
            {
                if (kv.Key == "operation") op = kv.Value?.ToString();
                if (kv.Key == "error.code") code = kv.Value?.ToString();
            }
            if (op is "bringup.uart" or "etl.load")
                metricErrorCodes.Add(code);
        });
        meterListener.Start();

        var bringUp = source.Trace("bringup.uart", () => BootBoard(0x4000C004u, fail: true));
        Assert.True(bringUp.IsError);

        var etl = source.Trace("etl.load", () =>
            Result.Fail<int, ForgeError>(new ForgeError.Unavailable("WarehouseDb", "connection refused"))
                .WithContext("write chunk", ("table", "events"))
                .WithContext("run etl"));
        Assert.True(etl.IsError);

        Assert.Equal(2, captured.Count);

        // Span 0: enum cause -> low-cardinality type code + full breadcrumbs & metadata tags on Activity
        Assert.Equal("BusErr", captured[0].GetTagItem("error.code"));
        Assert.Equal("BusErr", captured[0].GetTagItem("error.type"));
        Assert.Equal(
            "boot board [slot=0] -> bringup console -> init uart0 [uart=uart0, reg=0x4000C004]",
            captured[0].GetTagItem("error.context_chain"));
        Assert.Equal(3, captured[0].GetTagItem("error.context_depth"));
        Assert.Equal("uart0", captured[0].GetTagItem("error.context.uart"));
        Assert.Equal("0x4000C004", captured[0].GetTagItem("error.context.reg"));
        Assert.Equal("0", captured[0].GetTagItem("error.context.slot"));

        // Span 1: ForgeError cause -> low-cardinality ForgeError.Code ("UNAVAILABLE")
        Assert.Equal("UNAVAILABLE", captured[1].GetTagItem("error.code"));
        Assert.Equal("run etl -> write chunk [table=events]", captured[1].GetTagItem("error.context_chain"));
        Assert.Equal("events", captured[1].GetTagItem("error.context.table"));

        // Metrics received low-cardinality root codes, NOT high-cardinality breadcrumbs:
        Assert.Equal(["BusErr", "UNAVAILABLE"], metricErrorCodes);
    }
}
