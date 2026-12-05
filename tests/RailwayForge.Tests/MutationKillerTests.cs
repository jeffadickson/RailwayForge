namespace RailwayForge.Tests;

public sealed class MutationKillerTests
{
    private enum Err { E1 = 1, E2 = 2, E3 = 3, E4 = 4 }

    private static async Task<Result<int, Err>> DelayOk(int v) { await Task.Yield(); return v; }
    private static async Task<Result<int, Err>> DelayErr(Err e) { await Task.Yield(); return e; }
    private static async Task<Result<Err>> DelayUnitOk() { await Task.Yield(); return Result.Ok<Err>(); }
    private static async Task<Result<Err>> DelayUnitErr(Err e) { await Task.Yield(); return e; }
    private static async ValueTask<Result<int, Err>> DelayVtOk(int v) { await Task.Yield(); return v; }
    private static async ValueTask<Result<int, Err>> DelayVtErr(Err e) { await Task.Yield(); return e; }
    private static async ValueTask<Result<Err>> DelayVtUnitOk() { await Task.Yield(); return Result.Ok<Err>(); }
    private static async ValueTask<Result<Err>> DelayVtUnitErr(Err e) { await Task.Yield(); return e; }

    [Fact]
    public void ForgeError_All_Variants_And_FromException_Contracts()
    {
        var val = new ForgeError.Validation("email", "invalid");
        var nf = new ForgeError.NotFound("Order", "99", "missing");
        var cf = new ForgeError.Conflict("Stock", "empty");
        var un = new ForgeError.Unauthorized("no token");
        var fb = new ForgeError.Forbidden("Delete", "denied");
        var uv = new ForgeError.Unavailable("Redis", "timeout");
        var ux = ForgeError.Unexpected.FromException(new InvalidOperationException("boom"));

        Assert.Equal("VALIDATION", val.Code);
        Assert.Equal("email", val.Field);
        Assert.Equal("NOT_FOUND", nf.Code);
        Assert.Equal("Order", nf.Resource);
        Assert.Equal("99", nf.Id);
        Assert.Equal("CONFLICT", cf.Code);
        Assert.Equal("Stock", cf.Target);
        Assert.Equal("UNAUTHORIZED", un.Code);
        Assert.Equal("FORBIDDEN", fb.Code);
        Assert.Equal("Delete", fb.Operation);
        Assert.Equal("UNAVAILABLE", uv.Code);
        Assert.Equal("Redis", uv.Dependency);
        Assert.Equal("UNEXPECTED", ux.Code);
        Assert.Equal("boom", ux.Message);
        Assert.Equal("InvalidOperationException", ux.ExceptionType);
        Assert.Throws<ArgumentNullException>(() => ForgeError.Unexpected.FromException(null!));
    }

    [Fact]
    public void Result_Core_Accessors_And_Equality_Work()
    {
        var ok = Result.Ok<int, Err>(42);
        var err = Result.Fail<int, Err>(Err.E2);
        var okStr = Result.Ok<string?, Err>(null);
        var errStr = Result.Fail<string?, string?>(null);

        Assert.True(ok.TryGetValue(out int ov) && ov == 42);
        Assert.False(err.TryGetValue(out int _));
        Assert.False(ok.TryGetValue(out Err _));
        Assert.True(err.TryGetValue(out Err oe) && oe == Err.E2);

        Assert.True(ok.TryGetValue(out int dv1, out Err de1) && dv1 == 42 && de1 == default);
        Assert.False(err.TryGetValue(out int dv2, out Err de2) && dv2 == 0);
        Assert.Equal(Err.E2, de2);

        Assert.True(ok.TryGetOk(out int ov2) && ov2 == 42);
        Assert.False(err.TryGetOk(out _));
        Assert.False(ok.TryGetError(out _));
        Assert.True(err.TryGetError(out Err oe2) && oe2 == Err.E2);

        Assert.Equal("Ok(42)", ok.ToString());
        Assert.Equal("Error(E2)", err.ToString());
        Assert.Equal("Ok(null)", okStr.ToString());
        Assert.Equal("Error(null)", errStr.ToString());

        Assert.True(ok == Result.Ok<int, Err>(42));
        Assert.True(ok != err);
        Assert.False(ok.Equals("not-a-result"));
        Assert.Equal(ok.GetHashCode(), Result.Ok<int, Err>(42).GetHashCode());
        Assert.NotEqual(ok.GetHashCode(), err.GetHashCode());
        Assert.Equal(0, okStr.GetHashCode() ^ Result.Ok<string?, Err>(null).GetHashCode());

        var uOk = Result.Ok<Err>();
        var uErr = Result.Fail(Err.E3);
        Assert.True(uOk.TryGetValue(out Unit _) && !uErr.TryGetValue(out Unit _));
        Assert.True(uOk.TryGetValue(out _, out Err ue0) && ue0 == default);
        Assert.False(uErr.TryGetValue(out _, out Err ue1));
        Assert.Equal(Err.E3, ue1);
        Assert.Equal("Ok(())", uOk.ToString());
        Assert.Equal("Error(E3)", uErr.ToString());
        Assert.True(uOk == Result.Ok<Err>());
        Assert.True(uOk != uErr);
        Assert.False(uOk.Equals("nope"));
        Assert.Equal(uOk.GetHashCode(), Result.Ok<Err>().GetHashCode());
    }

    [Fact]
    public void Result_From_Factories_Work()
    {
        Assert.True(Result.FromCondition(true, Err.E1).IsOk);
        Assert.Equal(Err.E1, Result.FromCondition(false, Err.E1).Match(() => Err.E2, e => e));
        Assert.True(Result.FromCondition(true, () => Err.E1).IsOk);
        Assert.Equal(Err.E2, Result.FromCondition(false, () => Err.E2).Match(() => Err.E1, e => e));
        Assert.Equal(10, Result.FromCondition(true, 5, static s => s * 2, static _ => Err.E1).Match(v => v, _ => -1));
        Assert.Equal(Err.E3, Result.FromCondition(false, 3, static _ => 0, static s => (Err)s).Match(v => (Err)v, e => e));
        Assert.True(Result.FromCondition(true, 1, static _ => Err.E1).IsOk);
        Assert.Equal(Err.E2, Result.FromCondition(false, 2, static s => (Err)s).Match(() => Err.E1, e => e));
        Assert.Equal(9, Result.FromCondition(true, static () => 9, static () => Err.E1).Match(v => v, _ => 0));
        Assert.Equal(Err.E4, Result.FromCondition(false, static () => 9, static () => Err.E4).Match(_ => Err.E1, e => e));

        Assert.Equal("hi", Result.FromNullable("hi", Err.E1).Match(v => v, _ => ""));
        Assert.Equal(Err.E2, Result.FromNullable<string, Err>(null, Err.E2).Match(_ => Err.E1, e => e));
        Assert.Equal("ok", Result.FromNullable("ok", static () => Err.E1).Match(v => v, _ => ""));
        Assert.Equal(Err.E3, Result.FromNullable<string, Err>(null, static () => Err.E3).Match(_ => Err.E1, e => e));
        Assert.Equal("ok", Result.FromNullable("ok", 4, static s => (Err)s).Match(v => v, _ => ""));
        Assert.Equal(Err.E4, Result.FromNullable<string, int, Err>(null, 4, static s => (Err)s).Match(_ => Err.E1, e => e));

        int? nOk = 7;
        int? nNull = null;
        Assert.Equal(7, Result.FromNullable(nOk, static () => Err.E1).Match(v => v, _ => 0));
        Assert.Equal(Err.E2, Result.FromNullable(nNull, static () => Err.E2).Match(_ => Err.E1, e => e));
        Assert.Equal(7, Result.FromNullable(nOk, 3, static s => (Err)s).Match(v => v, _ => 0));
        Assert.Equal(Err.E3, Result.FromNullable(nNull, 3, static s => (Err)s).Match(_ => Err.E1, e => e));

        Assert.Equal(8, Result.FromTry(true, 8, static () => Err.E1).Match(v => v, _ => 0));
        Assert.Equal(Err.E2, Result.FromTry(false, 8, static () => Err.E2).Match(_ => Err.E1, e => e));
        Assert.Equal(8, Result.FromTry(true, 8, 3, static s => (Err)s).Match(v => v, _ => 0));
        Assert.Equal(Err.E3, Result.FromTry(false, 8, 3, static s => (Err)s).Match(_ => Err.E1, e => e));
    }

    [Fact]
    public async Task Result_Try_Sync_And_Async_Work()
    {
        Assert.Equal(5, Result.Try(5, static s => s, static _ => Err.E1).Match(v => v, _ => 0));
        Assert.Equal(Err.E2, Result.Try(0, static int (int _) => throw new InvalidOperationException(), static _ => Err.E2).Match(_ => Err.E1, e => e));
        Assert.True(Result.Try(5, static _ => { }, static _ => Err.E1).IsOk);
        Assert.Equal(Err.E3, Result.Try(5, static _ => throw new InvalidOperationException(), static _ => Err.E3).Match(() => Err.E1, e => e));

        var t1 = await Result.TryAsync(10, static s => Task.FromResult(s), static _ => Err.E1);
        Assert.Equal(10, t1.Match(v => v, _ => 0));

        var multiAggTask = Task.FromException<int>(new AggregateException(
            new InvalidOperationException("a"),
            new ArgumentException("b")));
        var tMulti = await Result.TryAsync(
            () => multiAggTask,
            ex => ex is AggregateException a && a.InnerExceptions.Count == 2 ? Err.E4 : Err.E1);
        Assert.Equal(Err.E4, tMulti.Match(_ => Err.E1, e => e));

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Result.TryAsync(() => Task.FromCanceled<int>(cts.Token), static _ => Err.E1));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Result.TryAsync(cts.Token, static Task<int> (CancellationToken t) => Task.FromCanceled<int>(t), static _ => Err.E1));

        var tPendingFault = await Result.TryAsync(1, async static Task<int> (int _) =>
        {
            await Task.Yield();
            throw new InvalidOperationException("async");
        }, static _ => Err.E3);
        Assert.Equal(Err.E3, tPendingFault.Match(_ => Err.E1, e => e));

        var uAsyncOk = await Result.TryAsync(1, static _ => Task.CompletedTask, static _ => Err.E1);
        Assert.True(uAsyncOk.IsOk);
        var uAsyncErr = await Result.TryAsync(1, async static Task (int _) => { await Task.Yield(); throw new Exception(); }, static _ => Err.E2);
        Assert.Equal(Err.E2, uAsyncErr.Match(() => Err.E1, e => e));

        var vtStateOk = await Result.TryValueTaskAsync(11, static s => ValueTask.FromResult(s), static _ => Err.E1);
        Assert.Equal(11, vtStateOk.Match(v => v, _ => 0));
        var vtStateErr = await Result.TryValueTaskAsync(11, async static ValueTask<int> (int s) => { await Task.Yield(); if (s > 0) throw new Exception(); return 0; }, static _ => Err.E3);
        Assert.Equal(Err.E3, vtStateErr.Match(_ => Err.E1, e => e));
        var vtUnitOk = await Result.TryValueTaskAsync(11, static _ => ValueTask.CompletedTask, static _ => Err.E1);
        Assert.True(vtUnitOk.IsOk);
        var vtUnitErr = await Result.TryValueTaskAsync(11, async static ValueTask (int _) => { await Task.Yield(); throw new Exception(); }, static _ => Err.E4);
        Assert.Equal(Err.E4, vtUnitErr.Match(() => Err.E1, e => e));
    }

    [Fact]
    public void ValidationBag_All_Branches_Killed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ValidationBag<Err>(-1));
        var prealloc = new ValidationBag<Err>(4);
        Assert.False(prealloc.HasErrors);
        Assert.Equal(0, prealloc.Count);
        Assert.Empty(prealloc.Errors);

        prealloc.Check(true, Err.E1)
                .Check(true, static () => Err.E1)
                .Check(true, 1, static _ => Err.E1)
                .AddRange(Array.Empty<Err>())
                .Merge(Result.Ok<Err>())
                .Merge(Result.Ok<int, Err>(1))
                .Merge(Result.Ok<IReadOnlyList<Err>>())
                .Merge(Result.Ok<int, IReadOnlyList<Err>>(1))
                .Merge(new ValidationBag<Err>());
        Assert.False(prealloc.HasErrors);

        prealloc.Check(false, 2, static s => (Err)s);
        Assert.Equal(new[] { Err.E2 }, prealloc.Errors);

        bool factoryRan = false;
        var builtErr = prealloc.Build(9, s => { factoryRan = true; return s; });
        Assert.True(builtErr.IsError);
        Assert.False(factoryRan);
        Assert.Equal(new[] { Err.E2 }, builtErr.Match(_ => [], e => e));

        prealloc.Clear();
        Assert.Equal(18, prealloc.Build(9, s => s * 2).Match(v => v, _ => 0));
        Assert.Equal(Err.E4, prealloc.Merge(Result.Fail<int, IReadOnlyList<Err>>([Err.E4])).Errors[0]);

        Assert.Throws<InvalidOperationException>(() =>
            new ValidationBag<Err>().Merge(Result.Fail<IReadOnlyList<Err>>(null!)));
        Assert.Throws<InvalidOperationException>(() =>
            new ValidationBag<Err>().Merge(Result.Fail<int, IReadOnlyList<Err>>(null!)));

#pragma warning disable RF0002
        Assert.Throws<InvalidOperationException>(() => new ValidationBag<Err>().Merge(default(Result<Err>)));
        Assert.Throws<InvalidOperationException>(() => new ValidationBag<Err>().Merge(default(Result<int, Err>)));
        Assert.Throws<InvalidOperationException>(() => new ValidationBag<Err>().Merge(default(Result<IReadOnlyList<Err>>)));
        Assert.Throws<InvalidOperationException>(() => new ValidationBag<Err>().Merge(default(Result<int, IReadOnlyList<Err>>)));
#pragma warning restore RF0002
    }

    [Fact]
    public void Combinators_ResultT_Sync_Work()
    {
        var ok = Result.Ok<int, Err>(10);
        var err = Result.Fail<int, Err>(Err.E2);

        Assert.Equal(15, ok.Map(5, static (v, s) => v + s).Recover(0));
        Assert.True(err.Map(5, static (v, s) => v + s).TryGetError(out var eMap) && eMap == Err.E2);
        Assert.Equal(3, err.MapError(1, static (e, s) => (int)e + s).Match(_ => 0, x => x));
        Assert.Equal(10, ok.MapError(1, static (e, s) => (int)e + s).Recover(0));
        Assert.Equal(20, ok.Bind(2, static (v, s) => Result.Ok<int, Err>(v * s)).Recover(0));
        Assert.True(err.Bind(2, static (v, s) => Result.Ok<int, Err>(v * s)).TryGetError(out var eBind) && eBind == Err.E2);

        Assert.True(ok.Ensure(5, static (v, s) => v > s, static (_, _) => Err.E1).IsOk);
        Assert.Equal(Err.E3, ok.Ensure(99, static (v, s) => v > s, static (_, _) => Err.E3).Match(_ => Err.E1, e => e));
        Assert.Equal(Err.E2, err.Ensure(0, static (v, s) => v > s, static (_, _) => Err.E3).Match(_ => Err.E1, e => e));
        Assert.Equal(Err.E4, ok.Ensure(static v => v < 0, static _ => Err.E4).Match(_ => Err.E1, e => e));

        int tapped = 0;
        _ = ok.Tap(5, (v, s) => tapped = v + s);
        Assert.Equal(15, tapped);
        _ = err.Tap(5, (v, s) => tapped = -1);
        Assert.Equal(15, tapped);
        _ = err.TapError(5, (e, s) => tapped = (int)e + s);
        Assert.Equal(7, tapped);
        _ = ok.TapError(5, (e, s) => tapped = -1);
        Assert.Equal(7, tapped);

        int sw = 0;
        ok.Switch(3, (v, s) => sw = v + s, (_, _) => sw = -1);
        Assert.Equal(13, sw);
        err.Switch(3, (_, _) => sw = -1, (e, s) => sw = (int)e + s);
        Assert.Equal(5, sw);

        Assert.Equal(99, err.Recover(90, static (e, s) => (int)e + s + 7));
        Assert.Equal(10, ok.Recover(90, static (e, s) => (int)e + s));
        Assert.Equal(12, err.OrElse(10, static (e, s) => Result.Ok<int, Err>((int)e + s)).Recover(0));
        Assert.Equal(10, ok.OrElse(10, static (e, s) => Result.Ok<int, Err>((int)e + s)).Recover(0));
    }

    [Fact]
    public async Task Combinators_ResultT_Task_Work()
    {
        var ok = Result.Ok<int, Err>(10);
        var err = Result.Fail<int, Err>(Err.E2);

        foreach (bool delay in new[] { false, true })
        {
            Task<Result<int, Err>> MkOk() => delay ? DelayOk(10) : Task.FromResult(ok);
            Task<Result<int, Err>> MkErr() => delay ? DelayErr(Err.E2) : Task.FromResult(err);

            Assert.Equal("10", await MkOk().MatchAsync(v => v.ToString(), _ => "bad"));
            Assert.Equal("E2", await MkErr().MatchAsync(_ => "bad", e => e.ToString()));
            Assert.Equal("10", await MkOk().MatchAsync(v => Task.FromResult(v.ToString()), _ => Task.FromResult("bad")));
            Assert.Equal("E2", await MkErr().MatchAsync(_ => Task.FromResult("bad"), e => Task.FromResult(e.ToString())));

            int sCount = 0;
            await MkOk().SwitchAsync(_ => sCount++, _ => sCount += 10);
            await MkErr().SwitchAsync(_ => sCount += 100, _ => sCount += 2);
            Assert.Equal(3, sCount);

            await MkOk().SwitchAsync(async _ => { await Task.Yield(); sCount += 4; }, async _ => { await Task.Yield(); sCount += 100; });
            await MkErr().SwitchAsync(async _ => { await Task.Yield(); sCount += 100; }, async _ => { await Task.Yield(); sCount += 8; });
            Assert.Equal(15, sCount);

            Assert.Equal(20, (await MkOk().MapAsync(v => v * 2)).Recover(0));
            Assert.Equal(Err.E2, (await MkErr().MapAsync(v => v * 2)).Match(_ => Err.E1, e => e));
            Assert.Equal(20, (await MkOk().MapAsync(async v => { await Task.Yield(); return v * 2; })).Recover(0));
            Assert.Equal(Err.E3, (await MkErr().MapErrorAsync(_ => Err.E3)).Match(_ => Err.E1, e => e));
            Assert.Equal(Err.E4, (await MkErr().MapErrorAsync(async _ => { await Task.Yield(); return Err.E4; })).Match(_ => Err.E1, e => e));
            Assert.Equal(11, (await MkOk().BindAsync(v => Result.Ok<int, Err>(v + 1))).Recover(0));
            Assert.Equal(12, (await MkOk().BindAsync(async v => { await Task.Yield(); return Result.Ok<int, Err>(v + 2); })).Recover(0));
            Assert.Equal(Err.E2, (await MkErr().BindAsync(v => Result.Ok<int, Err>(v + 1))).Match(_ => Err.E1, e => e));

            Assert.Equal(Err.E4, (await MkOk().EnsureAsync(v => v > 100, Err.E4)).Match(_ => Err.E1, e => e));
            Assert.Equal(Err.E4, (await MkOk().EnsureAsync(v => v > 100, _ => Err.E4)).Match(_ => Err.E1, e => e));
            Assert.Equal(10, (await MkOk().EnsureAsync(async v => { await Task.Yield(); return v == 10; }, Err.E4)).Recover(0));
            Assert.Equal(10, (await MkOk().EnsureAsync(async v => { await Task.Yield(); return v == 10; }, _ => Err.E4)).Recover(0));

            int tSum = 0;
            _ = await MkOk().TapAsync(v => tSum += v);
            _ = await MkErr().TapErrorAsync(e => tSum += (int)e);
            _ = await MkOk().TapAsync(async v => { await Task.Yield(); tSum += v; });
            _ = await MkErr().TapErrorAsync(async e => { await Task.Yield(); tSum += (int)e; });
            Assert.Equal(24, tSum);

            Assert.Equal(-5, await MkErr().RecoverAsync(_ => -5));
            Assert.Equal(-6, await MkErr().RecoverAsync(async _ => { await Task.Yield(); return -6; }));
            Assert.Equal(77, (await MkErr().OrElseAsync(_ => Result.Ok<int, Err>(77))).Recover(0));
            Assert.Equal(88, (await MkErr().OrElseAsync(async _ => { await Task.Yield(); return Result.Ok<int, Err>(88); })).Recover(0));
            Assert.True((await MkOk().DiscardValueAsync()).IsOk);
            Assert.Equal(Err.E2, (await MkErr().DiscardValueAsync()).Match(() => Err.E1, e => e));
            Assert.Equal(10, await MkOk().OrThrowAsync(_ => new InvalidOperationException()));
            await Assert.ThrowsAsync<InvalidOperationException>(() => MkErr().OrThrowAsync(_ => new InvalidOperationException()));
        }
    }

    [Fact]
    public async Task Combinators_ResultT_ValueTask_Work()
    {
        var ok = Result.Ok<int, Err>(10);
        var err = Result.Fail<int, Err>(Err.E2);

        foreach (bool delay in new[] { false, true })
        {
            ValueTask<Result<int, Err>> MkVtOk() => delay ? DelayVtOk(10) : ValueTask.FromResult(ok);
            ValueTask<Result<int, Err>> MkVtErr() => delay ? DelayVtErr(Err.E2) : ValueTask.FromResult(err);

            Assert.Equal("10", await MkVtOk().MatchAsync(v => v.ToString(), _ => "bad"));
            Assert.Equal("E2", await MkVtErr().MatchAsync(v => ValueTask.FromResult(v.ToString()), e => ValueTask.FromResult(e.ToString())));
            int s2 = 0;
            await MkVtOk().SwitchAsync(_ => s2++, _ => { });
            await MkVtErr().SwitchAsync(async _ => await Task.Yield(), async _ => { await Task.Yield(); s2 += 2; });
            Assert.Equal(3, s2);

            Assert.Equal(15, (await MkVtOk().MapAsync(v => v + 5)).Recover(0));
            Assert.Equal(15, (await MkVtOk().MapAsync(async v => { await Task.Yield(); return v + 5; })).Recover(0));
            Assert.Equal(Err.E3, (await MkVtErr().MapErrorAsync(_ => Err.E3)).Match(_ => Err.E1, e => e));
            Assert.Equal(Err.E4, (await MkVtErr().MapErrorAsync(async _ => { await Task.Yield(); return Err.E4; })).Match(_ => Err.E1, e => e));
            Assert.Equal(12, (await MkVtOk().BindAsync(v => Result.Ok<int, Err>(v + 2))).Recover(0));
            Assert.Equal(13, (await MkVtOk().BindAsync(async v => { await Task.Yield(); return Result.Ok<int, Err>(v + 3); })).Recover(0));
            Assert.Equal(Err.E4, (await MkVtOk().EnsureAsync(v => v < 0, Err.E4)).Match(_ => Err.E1, e => e));
            Assert.Equal(Err.E4, (await MkVtOk().EnsureAsync(v => v < 0, _ => Err.E4)).Match(_ => Err.E1, e => e));
            Assert.Equal(10, (await MkVtOk().EnsureAsync(async v => { await Task.Yield(); return v > 0; }, Err.E4)).Recover(0));
            Assert.Equal(10, (await MkVtOk().EnsureAsync(async v => { await Task.Yield(); return v > 0; }, _ => Err.E4)).Recover(0));
            _ = await MkVtOk().TapAsync(_ => { });
            _ = await MkVtOk().TapAsync(async _ => await Task.Yield());
            _ = await MkVtErr().TapErrorAsync(_ => { });
            _ = await MkVtErr().TapErrorAsync(async _ => await Task.Yield());
            Assert.Equal(-1, await MkVtErr().RecoverAsync(-1));
            Assert.Equal(-2, await MkVtErr().RecoverAsync(_ => -2));
            Assert.Equal(-3, await MkVtErr().RecoverAsync(async _ => { await Task.Yield(); return -3; }));
            Assert.Equal(55, (await MkVtErr().OrElseAsync(_ => Result.Ok<int, Err>(55))).Recover(0));
            Assert.Equal(56, (await MkVtErr().OrElseAsync(async _ => { await Task.Yield(); return Result.Ok<int, Err>(56); })).Recover(0));
            Assert.True((await MkVtOk().DiscardValueAsync()).IsOk);
            Assert.Equal(10, await MkVtOk().OrThrowAsync(_ => new InvalidOperationException()));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await MkVtErr().OrThrowAsync(_ => new InvalidOperationException()));
        }
    }

    [Fact]
    public async Task Combinators_ResultUnit_Sync_Task_And_ValueTask_Work()
    {
        var uOk = Result.Ok<Err>();
        var uErr = Result.Fail(Err.E3);
        int ut = 0;
        uOk.Switch(3, s => ut += s, (_, _) => ut -= 100);
        uErr.Switch(4, _ => ut -= 100, (e, s) => ut += (int)e + s);
        Assert.Equal(10, ut);
        Assert.Equal(8, uOk.Map(8, s => s).Recover(0));
        Assert.Equal(Err.E4, uErr.MapError(1, (e, s) => (Err)((int)e + s)).Match(() => Err.E1, e => e));
        Assert.Equal(9, uOk.Bind(9, s => Result.Ok<int, Err>(s)).Recover(0));
        Assert.True(uOk.Bind(1, _ => Result.Ok<Err>()).IsOk);
        Assert.Equal(Err.E2, uOk.Ensure(() => false, Err.E2).Match(() => Err.E1, e => e));
        Assert.Equal(Err.E2, uOk.Ensure(2, static s => s > 10, Err.E2).Match(() => Err.E1, e => e));
        Assert.Equal(Err.E2, uOk.Ensure(2, static s => s > 10, static s => (Err)s).Match(() => Err.E1, e => e));
        Assert.Equal(Err.E2, uOk.Ensure(() => false, () => Err.E2).Match(() => Err.E1, e => e));
        _ = uOk.Tap(5, s => ut += s);
        _ = uErr.TapError(6, (e, s) => ut += (int)e + s);
        Assert.Equal(24, ut);
        Assert.True(uErr.OrElse(1, (_, _) => Result.Ok<Err>()).IsOk);

        foreach (bool delay in new[] { false, true })
        {
            Task<Result<Err>> MkUOk() => delay ? DelayUnitOk() : Task.FromResult(uOk);
            Task<Result<Err>> MkUErr() => delay ? DelayUnitErr(Err.E3) : Task.FromResult(uErr);
            Assert.Equal("ok", await MkUOk().MatchAsync(() => "ok", _ => "err"));
            Assert.Equal("E3", await MkUErr().MatchAsync(() => Task.FromResult("ok"), e => Task.FromResult(e.ToString())));
            await MkUOk().SwitchAsync(async () => await Task.Yield(), async _ => await Task.Yield());
            Assert.Equal(4, (await MkUOk().MapAsync(() => 4)).Recover(0));
            Assert.Equal(5, (await MkUOk().MapAsync(async () => { await Task.Yield(); return 5; })).Recover(0));
            Assert.Equal(Err.E4, (await MkUErr().MapErrorAsync(_ => Err.E4)).Match(() => Err.E1, e => e));
            Assert.Equal(Err.E4, (await MkUErr().MapErrorAsync(async _ => { await Task.Yield(); return Err.E4; })).Match(() => Err.E1, e => e));
            Assert.Equal(6, (await MkUOk().BindAsync(() => Result.Ok<int, Err>(6))).Recover(0));
            Assert.Equal(7, (await MkUOk().BindAsync(async () => { await Task.Yield(); return Result.Ok<int, Err>(7); })).Recover(0));
            Assert.True((await MkUOk().BindAsync(() => Result.Ok<Err>())).IsOk);
            Assert.True((await MkUOk().BindAsync(async () => { await Task.Yield(); return Result.Ok<Err>(); })).IsOk);
            Assert.Equal(Err.E2, (await MkUOk().EnsureAsync(() => false, Err.E2)).Match(() => Err.E1, e => e));
            _ = await MkUOk().TapAsync(() => { });
            _ = await MkUOk().TapAsync(async () => await Task.Yield());
            _ = await MkUErr().TapErrorAsync(_ => { });
            _ = await MkUErr().TapErrorAsync(async _ => await Task.Yield());
            Assert.True((await MkUErr().OrElseAsync(_ => Result.Ok<Err>())).IsOk);
            Assert.True((await MkUErr().OrElseAsync(async _ => { await Task.Yield(); return Result.Ok<Err>(); })).IsOk);
            await MkUOk().OrThrowAsync(_ => new InvalidOperationException());
            await Assert.ThrowsAsync<InvalidOperationException>(() => MkUErr().OrThrowAsync(_ => new InvalidOperationException()));

            ValueTask<Result<Err>> MkVtUOk() => delay ? DelayVtUnitOk() : ValueTask.FromResult(uOk);
            ValueTask<Result<Err>> MkVtUErr() => delay ? DelayVtUnitErr(Err.E3) : ValueTask.FromResult(uErr);
            Assert.Equal("ok", await MkVtUOk().MatchAsync(() => "ok", _ => "err"));
            await MkVtUOk().SwitchAsync(() => { }, _ => { });
            await MkVtUErr().SwitchAsync(async () => await Task.Yield(), async _ => await Task.Yield());
            Assert.Equal(4, (await MkVtUOk().MapAsync(() => 4)).Recover(0));
            Assert.Equal(5, (await MkVtUOk().MapAsync(async () => { await Task.Yield(); return 5; })).Recover(0));
            Assert.Equal(Err.E4, (await MkVtUErr().MapErrorAsync(_ => Err.E4)).Match(() => Err.E1, e => e));
            Assert.Equal(Err.E4, (await MkVtUErr().MapErrorAsync(async _ => { await Task.Yield(); return Err.E4; })).Match(() => Err.E1, e => e));
            Assert.Equal(6, (await MkVtUOk().BindAsync(() => Result.Ok<int, Err>(6))).Recover(0));
            Assert.Equal(7, (await MkVtUOk().BindAsync(async () => { await Task.Yield(); return Result.Ok<int, Err>(7); })).Recover(0));
            Assert.True((await MkVtUOk().BindAsync(() => Result.Ok<Err>())).IsOk);
            Assert.True((await MkVtUOk().BindAsync(async () => { await Task.Yield(); return Result.Ok<Err>(); })).IsOk);
            Assert.Equal(Err.E2, (await MkVtUOk().EnsureAsync(() => false, Err.E2)).Match(() => Err.E1, e => e));
            _ = await MkVtUOk().TapAsync(() => { });
            _ = await MkVtUOk().TapAsync(async () => await Task.Yield());
            _ = await MkVtUErr().TapErrorAsync(_ => { });
            _ = await MkVtUErr().TapErrorAsync(async _ => await Task.Yield());
            Assert.True((await MkVtUErr().OrElseAsync(_ => Result.Ok<Err>())).IsOk);
            Assert.True((await MkVtUErr().OrElseAsync(async _ => { await Task.Yield(); return Result.Ok<Err>(); })).IsOk);
            await MkVtUOk().OrThrowAsync(_ => new InvalidOperationException());
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await MkVtUErr().OrThrowAsync(_ => new InvalidOperationException()));
        }
    }

    [Fact]
    public async Task Aggregation_Combine_And_Zip_Work()
    {
        Assert.True(Result.Combine(Result.Ok<Err>(), Result.Ok<Err>(), Result.Ok<Err>()).IsOk);
        Assert.Equal(new[] { Err.E1, Err.E2, Err.E3 },
            Result.Combine(Result.Fail(Err.E1), Result.Fail(Err.E2), Result.Fail(Err.E3)).Match(() => [], e => e));
        Assert.Equal(new[] { Err.E2, Err.E4 },
            Result.Combine(Result.Ok<Err>(), Result.Fail(Err.E2), Result.Ok<Err>(), Result.Fail(Err.E4)).Match(() => [], e => e));
        Assert.True(Result.Combine(Result.Ok<Err>(), Result.Ok<Err>(), Result.Ok<Err>(), Result.Ok<Err>()).IsOk);

        var cAsync3 = await Result.CombineAsync(DelayOk(1), DelayOk(2), DelayOk(3));
        Assert.Equal((1, 2, 3), cAsync3.Match(v => v, _ => (0, 0, 0)));
        var cAsync4 = await Result.CombineAsync(DelayOk(1), DelayErr(Err.E2), DelayOk(3), DelayErr(Err.E4));
        Assert.Equal(new[] { Err.E2, Err.E4 }, cAsync4.Match(_ => [], e => e));
        var cAsyncUnit2 = await Result.CombineAsync(DelayUnitOk(), DelayUnitErr(Err.E3));
        Assert.Equal(new[] { Err.E3 }, cAsyncUnit2.Match(() => [], e => e));
        var cAsyncUnit3 = await Result.CombineAsync(DelayUnitOk(), DelayUnitOk(), DelayUnitErr(Err.E2));
        Assert.Equal(new[] { Err.E2 }, cAsyncUnit3.Match(() => [], e => e));
        var cAsyncUnit4 = await Result.CombineAsync(DelayUnitOk(), DelayUnitOk(), DelayUnitOk(), DelayUnitErr(Err.E4));
        Assert.Equal(new[] { Err.E4 }, cAsyncUnit4.Match(() => [], e => e));

        Assert.Equal(Err.E2, Result.Zip(Result.Ok<int, Err>(1), Result.Fail<int, Err>(Err.E2)).Match(_ => Err.E1, e => e));
        Assert.Equal(Err.E3, Result.Zip(Result.Ok<int, Err>(1), Result.Ok<int, Err>(2), Result.Fail<int, Err>(Err.E3), (a, b, c) => a + b + c).Match(_ => Err.E1, e => e));
        Assert.Equal(Err.E4, Result.Zip(Result.Ok<int, Err>(1), Result.Ok<int, Err>(2), Result.Ok<int, Err>(3), Result.Fail<int, Err>(Err.E4)).Match(_ => Err.E1, e => e));
        Assert.Equal(Err.E4, Result.Zip(Result.Ok<int, Err>(1), Result.Ok<int, Err>(2), Result.Ok<int, Err>(3), Result.Fail<int, Err>(Err.E4), (a, b, c, d) => a + b + c + d).Match(_ => Err.E1, e => e));
        Assert.Equal(Err.E2, (await Result.ZipAsync(DelayOk(1), DelayErr(Err.E2))).Match(_ => Err.E1, e => e));
        Assert.Equal(Err.E2, (await Result.ZipAsync(DelayUnitOk(), DelayUnitErr(Err.E2))).Match(() => Err.E1, e => e));
    }

    [Fact]
    public async Task Aggregation_Collect_Partition_And_Traverse_Work()
    {
        var list = new List<Result<int, Err>> { 1, 2, 3 };
        Assert.Equal(new[] { 1, 2, 3 }, Result.Collect(list).Match(v => v, _ => []));
        IEnumerable<Result<Err>> unitSeq = new[] { Result.Ok<Err>(), Result.Fail(Err.E2), Result.Ok<Err>() };
        Assert.Equal(new[] { Err.E2 }, Result.Collect(unitSeq).Match(() => [], e => e));
        var partList = Result.Partition(list);
        Assert.Equal(3, partList.Values.Count);
        Assert.Empty(partList.Errors);

        var colAsyncList = await Result.CollectAsync(new List<Task<Result<int, Err>>> { DelayOk(4), DelayOk(5) });
        Assert.Equal(new[] { 4, 5 }, colAsyncList.Match(v => v, _ => []));
        var colUnitAsync = await Result.CollectAsync(new List<Task<Result<Err>>> { DelayUnitOk(), DelayUnitErr(Err.E3) });
        Assert.Equal(new[] { Err.E3 }, colUnitAsync.Match(() => [], e => e));

        static async IAsyncEnumerable<Result<Err>> StreamUnitAsync(bool err)
        {
            yield return Result.Ok<Err>();
            await Task.Yield();
            if (err) yield return Result.Fail(Err.E4);
        }
        Assert.True((await Result.CollectAsync(StreamUnitAsync(false))).IsOk);
        Assert.Equal(new[] { Err.E4 }, (await Result.CollectAsync(StreamUnitAsync(true))).Match(() => [], e => e));

        Assert.Equal(new[] { 11, 12 }, Result.Traverse(new[] { 1, 2 }.AsSpan(), 10, static (x, s) => Result.Ok<int, Err>(x + s)).Match(v => v, _ => []));
        Assert.Equal(new[] { 11, 12 }, Result.Traverse((IEnumerable<int>)new[] { 1, 2 }, 10, static (x, s) => Result.Ok<int, Err>(x + s)).Match(v => v, _ => []));
        Assert.Equal(new[] { 11, 12 }, Result.TraverseAll(new[] { 1, 2 }.AsSpan(), 10, static (x, s) => Result.Ok<int, Err>(x + s)).Match(v => v, _ => []));
        Assert.Equal(new[] { 11, 12 }, Result.TraverseAll((IEnumerable<int>)new[] { 1, 2 }, 10, static (x, s) => Result.Ok<int, Err>(x + s)).Match(v => v, _ => []));
        Assert.Equal(new[] { Err.E1, Err.E2 }, Result.TraverseAll(new[] { 1, 2 }, static x => Result.Fail((Err)x)).Match(() => [], e => e));
        Assert.True(Result.TraverseValueTaskAsync(new[] { 1, 2 }, static (x, _) => ValueTask.FromResult(Result.Ok<Err>())).IsCompletedSuccessfully);
        Assert.Equal(Err.E2, (await Result.TraverseAsync(DelayList(), static x => Task.FromResult(x == 2 ? Result.Fail<int, Err>(Err.E2) : Result.Ok<int, Err>(x)))).Match(_ => Err.E1, e => e));

        static IEnumerable<int> DelayList()
        {
            yield return 1;
            yield return 2;
        }
    }

    [Fact]
    public void Uninitialized_Guards_And_Equality_EdgeCases_Killed()
    {
#pragma warning disable RF0002
        Result<int, Err> uninit = default;
        Result<Err> uUninit = default;
        var ok = Result.Ok<int, Err>(1);
        var uOk = Result.Ok<Err>();

        Assert.Equal("Uninitialized", uninit.ToString());
        Assert.Equal("Uninitialized", uUninit.ToString());
        Assert.True(uninit == default);
        Assert.False(uninit == ok);
        Assert.True(uUninit == default);
        Assert.False(uUninit == uOk);
        Assert.Equal(0, uninit.GetHashCode() ^ ((Result<int, Err>)default).GetHashCode());
        Assert.Equal(0, uUninit.GetHashCode() ^ ((Result<Err>)default).GetHashCode());

        Assert.Throws<InvalidOperationException>(() => uninit.TryGetValue(out _, out _));
        Assert.Throws<InvalidOperationException>(() => uUninit.TryGetValue(out _, out _));
        Assert.Throws<InvalidOperationException>(() => uninit.Match(v => v, _ => 0));
        Assert.Throws<InvalidOperationException>(() => uninit.Map(v => v));
        Assert.Throws<InvalidOperationException>(() => uninit.Bind(_ => ok));
        Assert.Throws<InvalidOperationException>(() => uninit.Ensure(_ => true, Err.E1));
        Assert.Throws<InvalidOperationException>(() => uninit.Recover(0));
        Assert.Throws<InvalidOperationException>(() => uninit.OrElse(_ => ok));
        Assert.Throws<InvalidOperationException>(() => uninit.DiscardValue());
        Assert.Throws<InvalidOperationException>(() => uninit.OrThrow(_ => new InvalidOperationException()));
        Assert.Throws<InvalidOperationException>(() => uUninit.Match(() => 1, _ => 0));
        Assert.Throws<InvalidOperationException>(() => uUninit.Map(() => 1));
        Assert.Throws<InvalidOperationException>(() => uUninit.Bind(() => ok));
        Assert.Throws<InvalidOperationException>(() => uUninit.Bind(() => uOk));
        Assert.Throws<InvalidOperationException>(() => uUninit.Ensure(() => true, Err.E1));
        Assert.Throws<InvalidOperationException>(() => uUninit.OrElse(_ => uOk));
        Assert.Throws<InvalidOperationException>(() => uUninit.OrThrow(_ => new InvalidOperationException()));

        Assert.Throws<InvalidOperationException>(() => Result.Combine(ok, uninit));
        Assert.Throws<InvalidOperationException>(() => Result.Combine(ok, ok, uninit));
        Assert.Throws<InvalidOperationException>(() => Result.Combine(ok, ok, ok, uninit));
        Assert.Throws<InvalidOperationException>(() => Result.Combine(uOk, uUninit));
        Assert.Throws<InvalidOperationException>(() => Result.Combine(uOk, uOk, uUninit));
        Assert.Throws<InvalidOperationException>(() => Result.Combine(uOk, uOk, uOk, uUninit));
        Assert.Throws<InvalidOperationException>(() => Result.Zip(ok, ok, uninit));
        Assert.Throws<InvalidOperationException>(() => Result.Zip(ok, ok, ok, uninit));
        Assert.Throws<InvalidOperationException>(() => Result.Zip(uOk, uUninit));
        Assert.Throws<InvalidOperationException>(() => Result.Collect([ok, uninit]));
        Assert.Throws<InvalidOperationException>(() => Result.Collect([uOk, uUninit]));
        Assert.Throws<InvalidOperationException>(() => Result.Partition([ok, uninit]));
        Assert.Throws<InvalidOperationException>(() => Result.Traverse([1], _ => uninit));
        Assert.Throws<InvalidOperationException>(() => Result.TraverseAll([1], _ => uninit));
#pragma warning restore RF0002
    }
}
