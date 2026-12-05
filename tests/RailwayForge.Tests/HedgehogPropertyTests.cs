using Hedgehog.Linq;
#if NET11_0_OR_GREATER
using RailwayForge.AspNetCore;
#endif
using HedgehogGen = Hedgehog.Linq.Gen;
using HedgehogRange = Hedgehog.Linq.Range;

namespace RailwayForge.Tests;

public sealed class HedgehogPropertyTests
{
    public enum HedgeErr { Alpha = 1, Beta = 2, Gamma = 3 }

    private static readonly Hedgehog.Gen<Result<int, HedgeErr>> GenResultInt =
        from isOk in HedgehogGen.Bool
        from value in HedgehogGen.Int32(HedgehogRange.Constant(-1000, 1000))
        from err in HedgehogGen.Item(new[] { HedgeErr.Alpha, HedgeErr.Beta, HedgeErr.Gamma })
        select isOk ? Result.Ok<int, HedgeErr>(value) : Result.Fail<int, HedgeErr>(err);

    private static readonly Hedgehog.Gen<Result<HedgeErr>> GenResultUnit =
        from isOk in HedgehogGen.Bool
        from err in HedgehogGen.Item(new[] { HedgeErr.Alpha, HedgeErr.Beta, HedgeErr.Gamma })
        select isOk ? Result.Ok<HedgeErr>() : Result.Fail<HedgeErr>(err);

    [Fact]
    public void Functor_Monad_Ensure_Recover_And_StatePassing_Laws_Hold()
    {
        static int F(int x) => x * 2 + 5;
        static int G(int x) => x - 9;
        static Result<int, HedgeErr> Bind1(int x) => x % 2 == 0 ? x / 2 : HedgeErr.Alpha;
        static Result<int, HedgeErr> Bind2(int x) => x >= 0 ? x + 3 : HedgeErr.Beta;

        var propResultLaws =
            from r in GenResultInt.ForAll()
            select CheckResultLaws(r);
        propResultLaws.Check();

        var propLeftId =
            from x in HedgehogGen.Int32(HedgehogRange.Constant(-500, 500)).ForAll()
            select Result.Ok<int, HedgeErr>(x).Bind(Bind1).Equals(Bind1(x));
        propLeftId.Check();

        static bool CheckResultLaws(Result<int, HedgeErr> r)
        {
            var identityOk = r.Map(static x => x).Equals(r);
            var compositionOk = r.Map(F).Map(G).Equals(r.Map(static x => G(F(x))));
            var stateEq = r.Map(10, static (x, s) => x + s).Equals(r.Map(static x => x + 10));
            var rightId = r.Bind(static x => Result.Ok<int, HedgeErr>(x)).Equals(r);
            var assoc = r.Bind(Bind1).Bind(Bind2).Equals(r.Bind(static x => Bind1(x).Bind(Bind2)));
            var recoverOk = r.IsOk ? r.Recover(-999) == r.Match(v => v, _ => 0) : r.Recover(-999) == -999;

            var orElseOk = r.IsOk
                ? r.OrElse(static _ => Result.Ok<int, HedgeErr>(123)).Equals(r)
                : r.OrElse(static _ => Result.Ok<int, HedgeErr>(123)).Equals(Result.Ok<int, HedgeErr>(123));

            var ensureOk = r.IsError
                ? r.Ensure(static _ => true, HedgeErr.Gamma).Equals(r)
                : r.Ensure(static x => x > 0, HedgeErr.Gamma).IsOk == (r.Match(v => v, _ => 0) > 0);

            return identityOk && compositionOk && stateEq && rightId && assoc && recoverOk && orElseOk && ensureOk;
        }
    }

    [Fact]
    public void Partition_Collect_Combine_Zip_And_ValidationBag_Laws_Hold()
    {
        var propPartition =
            from list in GenResultInt.List(HedgehogRange.Constant(0, 15)).ForAll()
            select CheckPartition(list);
        propPartition.Check();

        static bool CheckPartition(IReadOnlyList<Result<int, HedgeErr>> list)
        {
            var (vals, errs) = Result.Partition(list);
            if (vals.Count + errs.Count != list.Count) return false;

            var col = Result.Collect(list);
            if (errs.Count == 0)
            {
                return col.IsOk && col.Match(v => v.SequenceEqual(vals), _ => false);
            }
            return col.IsError && col.Match(_ => false, e => e.SequenceEqual(errs));
        }

        var tupleGen =
            from r1 in GenResultInt
            from r2 in GenResultInt
            from r3 in GenResultInt
            select (r1, r2, r3);

        var propTuple =
            from t in tupleGen.ForAll()
            select CheckTuple(t);
        propTuple.Check();

        static bool CheckTuple((Result<int, HedgeErr> r1, Result<int, HedgeErr> r2, Result<int, HedgeErr> r3) t)
        {
            var (r1, r2, r3) = t;
            int expectedErrs = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0) + (r3.IsError ? 1 : 0);
            var combined = Result.Combine(r1, r2, r3);
            if (combined.IsOk != (expectedErrs == 0)) return false;
            if (expectedErrs > 0 && combined.Match(_ => -1, e => e.Count) != expectedErrs) return false;

            var zipped = Result.Zip(r1, r2, r3);
            if (r1.TryGetError(out var e1)) return zipped.TryGetError(out var ze) && ze == e1;
            if (r2.TryGetError(out var e2)) return zipped.TryGetError(out var ze) && ze == e2;
            if (r3.TryGetError(out var e3)) return zipped.TryGetError(out var ze) && ze == e3;
            return zipped.IsOk;
        }

        var bagGen =
            from flags in HedgehogGen.Bool.List(HedgehogRange.Constant(0, 10))
            from unitRes in GenResultUnit
            select (flags, unitRes);

        var propBag =
            from t in bagGen.ForAll()
            select CheckBag(t);
        propBag.Check();

        static bool CheckBag((List<bool> flags, Result<HedgeErr> unitRes) t)
        {
            var bag = new ValidationBag<HedgeErr>();
            int expected = 0;
            foreach (var okFlag in t.flags)
            {
                if (!okFlag) expected++;
                bag.Check(okFlag, HedgeErr.Alpha);
            }
            bag.Merge(t.unitRes);
            if (t.unitRes.IsError) expected++;
            return bag.Count == expected && bag.Build(1).IsOk == (expected == 0);
        }
    }

#if NET11_0_OR_GREATER
    [Fact]
    public void ProblemDetails_Builds_Valid_HttpResult_Across_All_ForgeError_Cases()
    {
        var errGen =
            from kind in HedgehogGen.Int32(HedgehogRange.Constant(0, 6))
            from msg in HedgehogGen.AlphaNumeric.String(HedgehogRange.Constant(0, 20))
            select (ForgeError)(kind switch
            {
                0 => new ForgeError.Validation("field", msg),
                1 => new ForgeError.NotFound("res", "id", msg),
                2 => new ForgeError.Conflict("target", msg),
                3 => new ForgeError.Unauthorized(msg),
                4 => new ForgeError.Forbidden("op", msg),
                5 => new ForgeError.Unavailable("dep", msg),
                _ => new ForgeError.Unexpected(msg, "Exception"),
            });

        var propProblem =
            from err in errGen.ForAll()
            select err.ToProblemDetails() is not null;
        propProblem.Check();
    }
#endif
}
