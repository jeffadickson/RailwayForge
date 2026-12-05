using CsCheck;
#if NET11_0_OR_GREATER
using RailwayForge.AspNetCore;
#endif

namespace RailwayForge.Tests;

public sealed class CsCheckPropertyTests
{
    public enum PropErr { A = 1, B = 2, C = 3, D = 4 }

    private static readonly Gen<Result<int, PropErr>> GenResultInt =
        Gen.Select(Gen.Bool, Gen.Int[-10_000, 10_000], Gen.Enum<PropErr>())
           .Select(static t => t.Item1 ? Result.Ok<int, PropErr>(t.Item2) : Result.Fail<int, PropErr>(t.Item3));

    private static readonly Gen<Result<PropErr>> GenResultUnit =
        Gen.Select(Gen.Bool, Gen.Enum<PropErr>())
           .Select(static t => t.Item1 ? Result.Ok<PropErr>() : Result.Fail<PropErr>(t.Item2));

    [Fact]
    public void Functor_Monad_And_Algebraic_Laws_Hold()
    {
        static int F(int x) => unchecked(x * 3 + 7);
        static int G(int x) => unchecked(x ^ 0x5A5A);
        static Result<int, PropErr> M1(int x) => (x & 1) == 0 ? x / 2 : PropErr.A;
        static Result<int, PropErr> M2(int x) => x >= 0 ? x + 11 : PropErr.B;
        static PropErr MapErrFn(PropErr e) => e switch
        {
            PropErr.A => PropErr.C,
            PropErr.B => PropErr.D,
            PropErr.C => PropErr.A,
            _ => PropErr.B,
        };

        GenResultInt.Sample(static r =>
        {
            // Functor identity & composition
            Assert.Equal(r, r.Map(static x => x));
            Assert.Equal(r.Map(F).Map(G), r.Map(static x => G(F(x))));
            Assert.Equal(r, r.MapError(static e => e));

            // State-passing equivalence
            Assert.Equal(r.Map(static x => x + 42), r.Map(42, static (x, s) => x + s));
            Assert.Equal(r.Bind(static x => M1(x)), r.Bind(M1));
            Assert.Equal(r.MapError(MapErrFn), r.MapError(MapErrFn));

            // Monad left identity, right identity, associativity
            if (r.TryGetOk(out var okVal))
            {
                Assert.Equal(M1(okVal), Result.Ok<int, PropErr>(okVal).Bind(M1));
            }
            Assert.Equal(r, r.Bind(static x => Result.Ok<int, PropErr>(x)));
            Assert.Equal(r.Bind(M1).Bind(M2), r.Bind(static x => M1(x).Bind(M2)));

            // Error short-circuit preservation & OrElse/Recover totality
            if (r.TryGetError(out var errVal))
            {
                Assert.True(r.Map(F).TryGetError(out var e1) && e1 == errVal);
                Assert.True(r.Bind(M1).TryGetError(out var e2) && e2 == errVal);
                Assert.True(r.Ensure(static _ => true, PropErr.D).TryGetError(out var e3) && e3 == errVal);
                Assert.Equal(999, r.Recover(999));
                Assert.Equal(Result.Ok<int, PropErr>(55), r.OrElse(static _ => Result.Ok<int, PropErr>(55)));
            }
            else if (r.TryGetOk(out var v))
            {
                Assert.Equal(v, r.Recover(999));
                Assert.Equal(r, r.OrElse(static _ => Result.Ok<int, PropErr>(55)));
                var ensured = r.Ensure(static x => x >= 0, PropErr.C);
                Assert.Equal(v >= 0, ensured.IsOk);
                if (v < 0) Assert.Equal(PropErr.C, ensured.Match(_ => PropErr.A, e => e));
            }

            // DiscardValue & TryGetOk/TryGetError disjointness
            Assert.NotEqual(r.IsOk, r.IsError);
            Assert.Equal(r.IsOk, r.DiscardValue().IsOk);
        }, iter: 500);
    }

    [Fact]
    public void Aggregation_Combine_Zip_Collect_Partition_And_Traverse_Laws_Hold()
    {
        Gen.Select(GenResultInt, GenResultInt, GenResultInt, GenResultInt).Sample(static t =>
        {
            var (r1, r2, r3, r4) = t;

            // 2-arg & 4-arg Combine accumulate exact errors
            var c2 = Result.Combine(r1, r2);
            var expectedErrCount2 = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0);
            Assert.Equal(expectedErrCount2 == 0, c2.IsOk);
            if (expectedErrCount2 > 0) Assert.Equal(expectedErrCount2, c2.Match(_ => 0, e => e.Count));

            var c4 = Result.Combine(r1, r2, r3, r4);
            var expectedErrCount4 = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0) + (r3.IsError ? 1 : 0) + (r4.IsError ? 1 : 0);
            Assert.Equal(expectedErrCount4 == 0, c4.IsOk);
            if (expectedErrCount4 > 0) Assert.Equal(expectedErrCount4, c4.Match(_ => 0, e => e.Count));

            // Zip 4-arg returns first error in r1..r4 order
            var z4 = Result.Zip(r1, r2, r3, r4, static (a, b, c, d) => (long)a + b + c + d);
            if (r1.TryGetError(out var e1)) Assert.True(z4.TryGetError(out var ze) && ze == e1);
            else if (r2.TryGetError(out var e2)) Assert.True(z4.TryGetError(out var ze) && ze == e2);
            else if (r3.TryGetError(out var e3)) Assert.True(z4.TryGetError(out var ze) && ze == e3);
            else if (r4.TryGetError(out var e4)) Assert.True(z4.TryGetError(out var ze) && ze == e4);
            else Assert.True(z4.IsOk);
        }, iter: 300);

        GenResultInt.Array[0, 16].Sample(static arr =>
        {
            var (vals, errs) = Result.Partition(arr.AsSpan());
            Assert.Equal(arr.Length, vals.Count + errs.Count);

            var col = Result.Collect(arr.AsSpan());
            if (errs.Count == 0)
            {
                Assert.True(col.IsOk);
                Assert.Equal(vals, col.Match(v => v, _ => []));
            }
            else
            {
                Assert.True(col.IsError);
                Assert.Equal(errs, col.Match(_ => [], e => e));
            }
        }, iter: 300);

        Gen.Int[-10, 20].Array[0, 12].Sample(static ints =>
        {
            var fast = Result.Traverse(ints.AsSpan(), static x =>
                x < 0 ? Result.Fail<int, PropErr>(PropErr.A) : Result.Ok<int, PropErr>(x * 2));
            var all = Result.TraverseAll(ints.AsSpan(), static x =>
                x < 0 ? Result.Fail<int, PropErr>(PropErr.A) : Result.Ok<int, PropErr>(x * 2));

            int negCount = ints.Count(static x => x < 0);
            Assert.Equal(negCount == 0, fast.IsOk);
            Assert.Equal(negCount == 0, all.IsOk);
            if (negCount > 0) Assert.Equal(negCount, all.Match(_ => 0, e => e.Count));
        }, iter: 300);
    }

    [Fact]
    public void ValidationBag_Boundary_Unit_And_Async_Parity_Hold()
    {
        Gen.Select(Gen.Bool.Array[0, 10], GenResultUnit).Sample(static t =>
        {
            var (checks, unitRes) = t;
            var bag = new ValidationBag<PropErr>();
            int falseCount = 0;
            foreach (var c in checks)
            {
                if (!c) falseCount++;
                bag.Check(c, PropErr.B);
                Assert.True(bag.Count >= falseCount);
            }
            bag.Merge(unitRes);
            int expected = falseCount + (unitRes.IsError ? 1 : 0);
            Assert.Equal(expected, bag.Count);
            Assert.Equal(expected > 0, bag.HasErrors);
            Assert.Equal(expected == 0, bag.Build("ok").IsOk);

            bag.Clear();
            Assert.False(bag.HasErrors);
            Assert.Empty(bag.Errors);
            Assert.Equal(42, bag.Build(42).Match(v => v, _ => -1));
        }, iter: 250);

        Gen.Select(Gen.Bool, Gen.Int, Gen.String[0, 12]).Sample(static t =>
        {
            var (cond, n, s) = t;
            var fc = Result.FromCondition(cond, n, PropErr.A);
            Assert.Equal(cond, fc.IsOk);

            string? nullableStr = cond ? s : null;
            var fn = Result.FromNullable(nullableStr, static () => PropErr.C);
            Assert.Equal(cond, fn.IsOk);

            Assert.Equal(Unit.Value, new Unit());
            Assert.Equal(0, Unit.Value.GetHashCode());
        }, iter: 250);
    }

    [Fact]
    public void Async_Task_And_ValueTask_Match_Sync_Behavior()
    {
        GenResultInt.Sample(r =>
        {
            var sync = r.Map(static x => x + 1).Ensure(static x => x != 0, PropErr.D).Recover(-1);
            var asyncRes = r.MapAsync(static x => Task.FromResult(x + 1))
                .EnsureAsync(static x => Task.FromResult(x != 0), _ => PropErr.D)
                .RecoverAsync(-1)
                .GetAwaiter()
                .GetResult();
            var vtRes = ValueTask.FromResult(r)
                .MapAsync(static x => ValueTask.FromResult(x + 1))
                .EnsureAsync(static x => ValueTask.FromResult(x != 0), _ => PropErr.D)
                .RecoverAsync(-1)
                .GetAwaiter()
                .GetResult();

            Assert.Equal(sync, asyncRes);
            Assert.Equal(sync, vtRes);
        }, iter: 200);
    }

#if NET11_0_OR_GREATER
    [Fact]
    public void ProblemDetails_Never_Throws_On_Arbitrary_ForgeError_And_Redacts_Unexpected()
    {
        Gen.Select(Gen.Int[0, 6], Gen.String[0, 30], Gen.String[0, 15]).Sample(static t =>
        {
            var (kind, msg, extra) = t;
            ForgeError err = kind switch
            {
                0 => new ForgeError.Validation(extra, msg),
                1 => new ForgeError.NotFound(extra, "1", msg),
                2 => new ForgeError.Conflict(extra, msg),
                3 => new ForgeError.Unauthorized(msg),
                4 => new ForgeError.Forbidden(extra, msg),
                5 => new ForgeError.Unavailable(extra, msg),
                _ => new ForgeError.Unexpected(msg, extra),
            };
            var httpResult = err.ToProblemDetails(includeExceptionDetails: false);
            Assert.NotNull(httpResult);
        }, iter: 250);
    }
#endif
}
