using System.Diagnostics;
using System.Runtime.CompilerServices;
using RailwayForge;

// Verifies zero-boxing hot-path performance of RailwayForge's [Union] Result<T, TError>
// vs syntactic boxed C# 15 union types vs exceptions, plus TState, ValueTask, Span, and ValidationBag.
const int iterations = 1_000_000;
const int exceptionIterations = 50_000;

[MethodImpl(MethodImplOptions.AggressiveInlining)]
static Result<int, BenchErr> ComputeZeroBox(int i) =>
    (i & 7) == 0 ? BenchErr.DivisibleByEight : i * 2;

[MethodImpl(MethodImplOptions.NoInlining)]
static Result<int, BenchErr> ComputeZeroBoxNoInline(int i) =>
    (i & 7) == 0 ? BenchErr.DivisibleByEight : i * 2;

[MethodImpl(MethodImplOptions.NoInlining)]
static BoxedUnion<int, BenchErr> ComputeBoxedNoInline(int i) =>
    (i & 7) == 0 ? BenchErr.DivisibleByEight : i * 2;

[MethodImpl(MethodImplOptions.NoInlining)]
static int ComputeOrThrowNoInline(int i) =>
    (i & 7) == 0 ? throw new BenchException() : i * 2;

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunZeroBoxSwitch(int count)
{
    long sum = 0;
    for (int i = 0; i < count; i++)
    {
        var r = ComputeZeroBoxNoInline(i);
        sum += r switch { int v => v, BenchErr => 0 };
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunBoxedSwitch(int count)
{
    long sum = 0;
    for (int i = 0; i < count; i++)
    {
        var r = ComputeBoxedNoInline(i);
        sum += r switch { int v => v, BenchErr => 0 };
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunPipe(int count)
{
    long sum = 0;
    for (int i = 0; i < count; i++)
    {
        sum += ComputeZeroBox(i)
            .Map(static v => v + 1)
            .Ensure(static v => v > 0, BenchErr.NonPositive)
            .Recover(0);
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunStatePassingPipe(int count, int bias, int min)
{
    long sum = 0;
    for (int i = 0; i < count; i++)
    {
        sum += ComputeZeroBox(i)
            .Map(bias, static (v, b) => v + b)
            .Ensure(min, static (v, m) => v > m, BenchErr.NonPositive)
            .Recover(0);
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunExceptions(int count)
{
    long sum = 0;
    for (int i = 0; i < count; i++)
    {
        try
        {
            sum += ComputeOrThrowNoInline(i);
        }
        catch (BenchException)
        {
        }
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunValueTaskSync(int count)
{
    long sum = 0;
    for (int i = 0; i < count; i++)
    {
        var vt = Result.TryValueTaskAsync<int, int, BenchErr>(
                i,
                static x => ValueTask.FromResult(x * 2),
                static _ => BenchErr.NonPositive)
            .EnsureAsync(static x => (x & 7) != 0, BenchErr.DivisibleByEight)
            .MapAsync(static x => x + 1)
            .RecoverAsync(0);
        sum += vt.Result;
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunSpanTraverse(int count, int[] batch)
{
    long sum = 0;
    for (int i = 0; i < count; i++)
    {
        var r = Result.Traverse<int, BenchErr>(batch.AsSpan(), static x =>
            x > 0 ? new Result<BenchErr>(Unit.Value) : BenchErr.NonPositive);
        sum += r.IsOk ? 1 : 0;
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static long RunValidationBagHappy(int count, ValidationBag<BenchErr> bag)
{
    long sum = 0;
    for (int i = 1; i <= count; i++)
    {
        bag.Clear();
        bag.Check(i > 0, i, static _ => BenchErr.NonPositive);
        if (bag.Build().IsOk) sum++;
    }
    return sum;
}

static (double Ms, long Alloc, long Checksum) Measure(Func<long> action)
{
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();
    long before = GC.GetAllocatedBytesForCurrentThread();
    long t0 = Stopwatch.GetTimestamp();
    long checksum = action();
    double ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
    long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
    return (ms, alloc, checksum);
}

int[] spanBatch = [1, 2, 3, 4, 5, 6, 7, 8];
var sharedBag = new ValidationBag<BenchErr>();

// Tier-1 / PGO warmup (>= 60 calls and >= 150 ms)
long warm = 0;
long warmStart = Stopwatch.GetTimestamp();
for (int round = 0; round < 60 || Stopwatch.GetElapsedTime(warmStart).TotalMilliseconds < 150; round++)
{
    warm += RunZeroBoxSwitch(5_000);
    warm += RunBoxedSwitch(5_000);
    warm += RunPipe(5_000);
    warm += RunStatePassingPipe(5_000, 1, 0);
    warm += RunValueTaskSync(5_000);
    warm += RunSpanTraverse(2_000, spanBatch);
    warm += RunValidationBagHappy(5_000, sharedBag);
    if (round < 20) warm += RunExceptions(100);
}

var mZeroBox = Measure(() => RunZeroBoxSwitch(iterations));
var mBoxed = Measure(() => RunBoxedSwitch(iterations));
var mPipe = Measure(() => RunPipe(iterations));
var mState = Measure(() => RunStatePassingPipe(iterations, 1, 0));
var mVt = Measure(() => RunValueTaskSync(iterations));
var mSpan = Measure(() => RunSpanTraverse(iterations / 10, spanBatch));
var mBag = Measure(() => RunValidationBagHappy(iterations, sharedBag));
var mEx = Measure(() => RunExceptions(exceptionIterations));

long checksum = warm + mZeroBox.Checksum + mBoxed.Checksum + mPipe.Checksum + mState.Checksum + mVt.Checksum + mSpan.Checksum + mBag.Checksum + mEx.Checksum;

Console.WriteLine($"[bench] iterations={iterations:N0} (checksum={checksum})");
Console.WriteLine($"[bench] RailwayForge [Union] switch (NoInline) : {mZeroBox.Ms,7:F2} ms | {mZeroBox.Alloc,12:N0} bytes allocated");
Console.WriteLine($"[bench] RailwayForge pipeline (Map+Ensure+Recover): {mPipe.Ms,7:F2} ms | {mPipe.Alloc,12:N0} bytes allocated");
Console.WriteLine($"[bench] RailwayForge TState pipeline (closure-free): {mState.Ms,7:F2} ms | {mState.Alloc,12:N0} bytes allocated");
Console.WriteLine($"[bench] RailwayForge ValueTask sync pipeline       : {mVt.Ms,7:F2} ms | {mVt.Alloc,12:N0} bytes allocated");
Console.WriteLine($"[bench] RailwayForge Span Traverse (100k x 8)      : {mSpan.Ms,7:F2} ms | {mSpan.Alloc,12:N0} bytes allocated");
Console.WriteLine($"[bench] RailwayForge ValidationBag (reused happy)  : {mBag.Ms,7:F2} ms | {mBag.Alloc,12:N0} bytes allocated");
Console.WriteLine($"[bench] Syntactic boxed C# 15 union (NoInline)     : {mBoxed.Ms,7:F2} ms | {mBoxed.Alloc,12:N0} bytes allocated");
Console.WriteLine($"[bench] Try/Catch exceptions ({exceptionIterations:N0} ops, 12.5%)   : {mEx.Ms,7:F2} ms | {mEx.Alloc,12:N0} bytes allocated");

bool zeroAllocPass = mZeroBox.Alloc == 0 && mPipe.Alloc == 0 && mState.Alloc == 0 && mVt.Alloc == 0 && mSpan.Alloc == 0 && mBag.Alloc == 0;
Console.WriteLine($"[bench] zero-allocation guarantee                  : {(zeroAllocPass ? "PASS (0 bytes)" : "FAIL")}");
return zeroAllocPass ? 0 : 1;

enum BenchErr { DivisibleByEight = 1, NonPositive = 2 }

sealed class BenchException : Exception;

public union BoxedUnion<T, TError>(T, TError);
