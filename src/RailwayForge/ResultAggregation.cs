using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RailwayForge;

public static partial class Result
{
    /// <summary>Combines two results, accumulating all errors if either or both fail.</summary>
    public static Result<(T1, T2), IReadOnlyList<TError>> Combine<T1, T2, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2)
    {
        if (r1.IsUninitialized || r2.IsUninitialized)
            ResultThrowHelper.ThrowUninitialized("Result<T, TError>");

        int errCount = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0);
        if (errCount == 0)
            return new Result<(T1, T2), IReadOnlyList<TError>>((r1.UnsafeValue, r2.UnsafeValue));

        var errors = new TError[errCount];
        int idx = 0;
        if (r1.IsError) errors[idx++] = r1.UnsafeError;
        if (r2.IsError) errors[idx] = r2.UnsafeError;
        return new Result<(T1, T2), IReadOnlyList<TError>>(errors);
    }

    /// <summary>Combines three results, accumulating all errors if any fail.</summary>
    public static Result<(T1, T2, T3), IReadOnlyList<TError>> Combine<T1, T2, T3, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2,
        Result<T3, TError> r3)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized)
            ResultThrowHelper.ThrowUninitialized("Result<T, TError>");

        int errCount = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0) + (r3.IsError ? 1 : 0);
        if (errCount == 0)
            return new Result<(T1, T2, T3), IReadOnlyList<TError>>(
                (r1.UnsafeValue, r2.UnsafeValue, r3.UnsafeValue));

        var errors = new TError[errCount];
        int idx = 0;
        if (r1.IsError) errors[idx++] = r1.UnsafeError;
        if (r2.IsError) errors[idx++] = r2.UnsafeError;
        if (r3.IsError) errors[idx] = r3.UnsafeError;
        return new Result<(T1, T2, T3), IReadOnlyList<TError>>(errors);
    }

    /// <summary>Combines four results, accumulating all errors if any fail.</summary>
    public static Result<(T1, T2, T3, T4), IReadOnlyList<TError>> Combine<T1, T2, T3, T4, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2,
        Result<T3, TError> r3,
        Result<T4, TError> r4)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized || r4.IsUninitialized)
            ResultThrowHelper.ThrowUninitialized("Result<T, TError>");

        int errCount = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0) + (r3.IsError ? 1 : 0) + (r4.IsError ? 1 : 0);
        if (errCount == 0)
            return new Result<(T1, T2, T3, T4), IReadOnlyList<TError>>(
                (r1.UnsafeValue, r2.UnsafeValue, r3.UnsafeValue, r4.UnsafeValue));

        var errors = new TError[errCount];
        int idx = 0;
        if (r1.IsError) errors[idx++] = r1.UnsafeError;
        if (r2.IsError) errors[idx++] = r2.UnsafeError;
        if (r3.IsError) errors[idx++] = r3.UnsafeError;
        if (r4.IsError) errors[idx] = r4.UnsafeError;
        return new Result<(T1, T2, T3, T4), IReadOnlyList<TError>>(errors);
    }

    /// <summary>Combines two void-equivalent results, accumulating all errors if either or both fail.</summary>
    public static Result<IReadOnlyList<TError>> Combine<TError>(
        Result<TError> r1,
        Result<TError> r2)
    {
        if (r1.IsUninitialized || r2.IsUninitialized)
            ResultThrowHelper.ThrowUninitialized("Result<TError>");

        int errCount = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0);
        if (errCount == 0)
            return new Result<IReadOnlyList<TError>>(Unit.Value);

        var errors = new TError[errCount];
        int idx = 0;
        if (r1.IsError) errors[idx++] = r1.UnsafeError;
        if (r2.IsError) errors[idx] = r2.UnsafeError;
        return new Result<IReadOnlyList<TError>>(errors);
    }

    /// <summary>Combines three void-equivalent results, accumulating all errors if any fail.</summary>
    public static Result<IReadOnlyList<TError>> Combine<TError>(
        Result<TError> r1,
        Result<TError> r2,
        Result<TError> r3)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized)
            ResultThrowHelper.ThrowUninitialized("Result<TError>");

        int errCount = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0) + (r3.IsError ? 1 : 0);
        if (errCount == 0)
            return new Result<IReadOnlyList<TError>>(Unit.Value);

        var errors = new TError[errCount];
        int idx = 0;
        if (r1.IsError) errors[idx++] = r1.UnsafeError;
        if (r2.IsError) errors[idx++] = r2.UnsafeError;
        if (r3.IsError) errors[idx] = r3.UnsafeError;
        return new Result<IReadOnlyList<TError>>(errors);
    }

    /// <summary>Combines four void-equivalent results, accumulating all errors if any fail.</summary>
    public static Result<IReadOnlyList<TError>> Combine<TError>(
        Result<TError> r1,
        Result<TError> r2,
        Result<TError> r3,
        Result<TError> r4)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized || r4.IsUninitialized)
            ResultThrowHelper.ThrowUninitialized("Result<TError>");

        int errCount = (r1.IsError ? 1 : 0) + (r2.IsError ? 1 : 0) + (r3.IsError ? 1 : 0) + (r4.IsError ? 1 : 0);
        if (errCount == 0)
            return new Result<IReadOnlyList<TError>>(Unit.Value);

        var errors = new TError[errCount];
        int idx = 0;
        if (r1.IsError) errors[idx++] = r1.UnsafeError;
        if (r2.IsError) errors[idx++] = r2.UnsafeError;
        if (r3.IsError) errors[idx++] = r3.UnsafeError;
        if (r4.IsError) errors[idx] = r4.UnsafeError;
        return new Result<IReadOnlyList<TError>>(errors);
    }

    /// <summary>Awaits two result tasks concurrently and combines them, accumulating all errors.</summary>
    public static Task<Result<(T1, T2), IReadOnlyList<TError>>> CombineAsync<T1, T2, TError>(
        Task<Result<T1, TError>> r1,
        Task<Result<T2, TError>> r2)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully)
            return Task.FromResult(Combine(r1.Result, r2.Result));
        return CoreAsync(r1, r2);

        static async Task<Result<(T1, T2), IReadOnlyList<TError>>> CoreAsync(
            Task<Result<T1, TError>> r1, Task<Result<T2, TError>> r2)
        {
            await Task.WhenAll(r1, r2).ConfigureAwait(false);
            return Combine(r1.Result, r2.Result);
        }
    }

    /// <summary>Awaits three result tasks concurrently and combines them, accumulating all errors.</summary>
    public static Task<Result<(T1, T2, T3), IReadOnlyList<TError>>> CombineAsync<T1, T2, T3, TError>(
        Task<Result<T1, TError>> r1,
        Task<Result<T2, TError>> r2,
        Task<Result<T3, TError>> r3)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        ArgumentNullException.ThrowIfNull(r3);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully && r3.IsCompletedSuccessfully)
            return Task.FromResult(Combine(r1.Result, r2.Result, r3.Result));
        return CoreAsync(r1, r2, r3);

        static async Task<Result<(T1, T2, T3), IReadOnlyList<TError>>> CoreAsync(
            Task<Result<T1, TError>> r1, Task<Result<T2, TError>> r2, Task<Result<T3, TError>> r3)
        {
            await Task.WhenAll(r1, r2, r3).ConfigureAwait(false);
            return Combine(r1.Result, r2.Result, r3.Result);
        }
    }

    /// <summary>Awaits four result tasks concurrently and combines them, accumulating all errors.</summary>
    public static Task<Result<(T1, T2, T3, T4), IReadOnlyList<TError>>> CombineAsync<T1, T2, T3, T4, TError>(
        Task<Result<T1, TError>> r1,
        Task<Result<T2, TError>> r2,
        Task<Result<T3, TError>> r3,
        Task<Result<T4, TError>> r4)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        ArgumentNullException.ThrowIfNull(r3);
        ArgumentNullException.ThrowIfNull(r4);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully && r3.IsCompletedSuccessfully && r4.IsCompletedSuccessfully)
            return Task.FromResult(Combine(r1.Result, r2.Result, r3.Result, r4.Result));
        return CoreAsync(r1, r2, r3, r4);

        static async Task<Result<(T1, T2, T3, T4), IReadOnlyList<TError>>> CoreAsync(
            Task<Result<T1, TError>> r1, Task<Result<T2, TError>> r2, Task<Result<T3, TError>> r3, Task<Result<T4, TError>> r4)
        {
            await Task.WhenAll(r1, r2, r3, r4).ConfigureAwait(false);
            return Combine(r1.Result, r2.Result, r3.Result, r4.Result);
        }
    }

    /// <summary>Awaits two void-equivalent result tasks concurrently and combines them, accumulating all errors.</summary>
    public static Task<Result<IReadOnlyList<TError>>> CombineAsync<TError>(
        Task<Result<TError>> r1,
        Task<Result<TError>> r2)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully)
            return Task.FromResult(Combine(r1.Result, r2.Result));
        return CoreAsync(r1, r2);

        static async Task<Result<IReadOnlyList<TError>>> CoreAsync(
            Task<Result<TError>> r1, Task<Result<TError>> r2)
        {
            await Task.WhenAll(r1, r2).ConfigureAwait(false);
            return Combine(r1.Result, r2.Result);
        }
    }

    /// <summary>Awaits three void-equivalent result tasks concurrently and combines them, accumulating all errors.</summary>
    public static Task<Result<IReadOnlyList<TError>>> CombineAsync<TError>(
        Task<Result<TError>> r1,
        Task<Result<TError>> r2,
        Task<Result<TError>> r3)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        ArgumentNullException.ThrowIfNull(r3);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully && r3.IsCompletedSuccessfully)
            return Task.FromResult(Combine(r1.Result, r2.Result, r3.Result));
        return CoreAsync(r1, r2, r3);

        static async Task<Result<IReadOnlyList<TError>>> CoreAsync(
            Task<Result<TError>> r1, Task<Result<TError>> r2, Task<Result<TError>> r3)
        {
            await Task.WhenAll(r1, r2, r3).ConfigureAwait(false);
            return Combine(r1.Result, r2.Result, r3.Result);
        }
    }

    /// <summary>Awaits four void-equivalent result tasks concurrently and combines them, accumulating all errors.</summary>
    public static Task<Result<IReadOnlyList<TError>>> CombineAsync<TError>(
        Task<Result<TError>> r1,
        Task<Result<TError>> r2,
        Task<Result<TError>> r3,
        Task<Result<TError>> r4)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        ArgumentNullException.ThrowIfNull(r3);
        ArgumentNullException.ThrowIfNull(r4);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully && r3.IsCompletedSuccessfully && r4.IsCompletedSuccessfully)
            return Task.FromResult(Combine(r1.Result, r2.Result, r3.Result, r4.Result));
        return CoreAsync(r1, r2, r3, r4);

        static async Task<Result<IReadOnlyList<TError>>> CoreAsync(
            Task<Result<TError>> r1, Task<Result<TError>> r2, Task<Result<TError>> r3, Task<Result<TError>> r4)
        {
            await Task.WhenAll(r1, r2, r3, r4).ConfigureAwait(false);
            return Combine(r1.Result, r2.Result, r3.Result, r4.Result);
        }
    }

    /// <summary>Short-circuiting zip of two results, returning the first error or the tuple of both values.</summary>
    public static Result<(T1, T2), TError> Zip<T1, T2, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2)
    {
        if (r1.IsUninitialized || r2.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        if (r1.IsError) return new Result<(T1, T2), TError>(r1.UnsafeError);
        if (r2.IsError) return new Result<(T1, T2), TError>(r2.UnsafeError);
        return new Result<(T1, T2), TError>((r1.UnsafeValue, r2.UnsafeValue));
    }

    /// <summary>Short-circuiting zip of two results projected via <paramref name="selector"/>.</summary>
    public static Result<TOut, TError> Zip<T1, T2, TOut, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2,
        Func<T1, T2, TOut> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (r1.IsUninitialized || r2.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        if (r1.IsError) return new Result<TOut, TError>(r1.UnsafeError);
        if (r2.IsError) return new Result<TOut, TError>(r2.UnsafeError);
        return new Result<TOut, TError>(selector(r1.UnsafeValue, r2.UnsafeValue));
    }

    /// <summary>Short-circuiting zip of three results, returning the first error or the tuple of all values.</summary>
    public static Result<(T1, T2, T3), TError> Zip<T1, T2, T3, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2,
        Result<T3, TError> r3)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        if (r1.IsError) return new Result<(T1, T2, T3), TError>(r1.UnsafeError);
        if (r2.IsError) return new Result<(T1, T2, T3), TError>(r2.UnsafeError);
        if (r3.IsError) return new Result<(T1, T2, T3), TError>(r3.UnsafeError);
        return new Result<(T1, T2, T3), TError>((r1.UnsafeValue, r2.UnsafeValue, r3.UnsafeValue));
    }

    /// <summary>Short-circuiting zip of three results projected via <paramref name="selector"/>.</summary>
    public static Result<TOut, TError> Zip<T1, T2, T3, TOut, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2,
        Result<T3, TError> r3,
        Func<T1, T2, T3, TOut> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        if (r1.IsError) return new Result<TOut, TError>(r1.UnsafeError);
        if (r2.IsError) return new Result<TOut, TError>(r2.UnsafeError);
        if (r3.IsError) return new Result<TOut, TError>(r3.UnsafeError);
        return new Result<TOut, TError>(selector(r1.UnsafeValue, r2.UnsafeValue, r3.UnsafeValue));
    }

    /// <summary>Short-circuiting zip of four results, returning the first error or the tuple of all values.</summary>
    public static Result<(T1, T2, T3, T4), TError> Zip<T1, T2, T3, T4, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2,
        Result<T3, TError> r3,
        Result<T4, TError> r4)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized || r4.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        if (r1.IsError) return new Result<(T1, T2, T3, T4), TError>(r1.UnsafeError);
        if (r2.IsError) return new Result<(T1, T2, T3, T4), TError>(r2.UnsafeError);
        if (r3.IsError) return new Result<(T1, T2, T3, T4), TError>(r3.UnsafeError);
        if (r4.IsError) return new Result<(T1, T2, T3, T4), TError>(r4.UnsafeError);
        return new Result<(T1, T2, T3, T4), TError>((r1.UnsafeValue, r2.UnsafeValue, r3.UnsafeValue, r4.UnsafeValue));
    }

    /// <summary>Short-circuiting zip of four results projected via <paramref name="selector"/>.</summary>
    public static Result<TOut, TError> Zip<T1, T2, T3, T4, TOut, TError>(
        Result<T1, TError> r1,
        Result<T2, TError> r2,
        Result<T3, TError> r3,
        Result<T4, TError> r4,
        Func<T1, T2, T3, T4, TOut> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized || r4.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        if (r1.IsError) return new Result<TOut, TError>(r1.UnsafeError);
        if (r2.IsError) return new Result<TOut, TError>(r2.UnsafeError);
        if (r3.IsError) return new Result<TOut, TError>(r3.UnsafeError);
        if (r4.IsError) return new Result<TOut, TError>(r4.UnsafeError);
        return new Result<TOut, TError>(selector(r1.UnsafeValue, r2.UnsafeValue, r3.UnsafeValue, r4.UnsafeValue));
    }

    /// <summary>Short-circuiting zip of two void-equivalent results, returning the first error or <see cref="Unit.Value"/>.</summary>
    public static Result<TError> Zip<TError>(Result<TError> r1, Result<TError> r2)
    {
        if (r1.IsUninitialized || r2.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        if (r1.IsError) return r1;
        if (r2.IsError) return r2;
        return new Result<TError>(Unit.Value);
    }

    /// <summary>Short-circuiting zip of three void-equivalent results.</summary>
    public static Result<TError> Zip<TError>(Result<TError> r1, Result<TError> r2, Result<TError> r3)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        if (r1.IsError) return r1;
        if (r2.IsError) return r2;
        if (r3.IsError) return r3;
        return new Result<TError>(Unit.Value);
    }

    /// <summary>Short-circuiting zip of four void-equivalent results.</summary>
    public static Result<TError> Zip<TError>(Result<TError> r1, Result<TError> r2, Result<TError> r3, Result<TError> r4)
    {
        if (r1.IsUninitialized || r2.IsUninitialized || r3.IsUninitialized || r4.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        if (r1.IsError) return r1;
        if (r2.IsError) return r2;
        if (r3.IsError) return r3;
        if (r4.IsError) return r4;
        return new Result<TError>(Unit.Value);
    }

    /// <summary>Awaits two result tasks concurrently and zips them, returning the first error.</summary>
    public static Task<Result<(T1, T2), TError>> ZipAsync<T1, T2, TError>(
        Task<Result<T1, TError>> r1,
        Task<Result<T2, TError>> r2)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully)
            return Task.FromResult(Zip(r1.Result, r2.Result));
        return CoreAsync(r1, r2);

        static async Task<Result<(T1, T2), TError>> CoreAsync(
            Task<Result<T1, TError>> r1, Task<Result<T2, TError>> r2)
        {
            await Task.WhenAll(r1, r2).ConfigureAwait(false);
            return Zip(r1.Result, r2.Result);
        }
    }

    /// <summary>Awaits two result tasks concurrently and projects them via <paramref name="selector"/>, returning the first error.</summary>
    public static Task<Result<TOut, TError>> ZipAsync<T1, T2, TOut, TError>(
        Task<Result<T1, TError>> r1,
        Task<Result<T2, TError>> r2,
        Func<T1, T2, TOut> selector)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        ArgumentNullException.ThrowIfNull(selector);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully)
            return Task.FromResult(Zip(r1.Result, r2.Result, selector));
        return CoreAsync(r1, r2, selector);

        static async Task<Result<TOut, TError>> CoreAsync(
            Task<Result<T1, TError>> r1, Task<Result<T2, TError>> r2, Func<T1, T2, TOut> selector)
        {
            await Task.WhenAll(r1, r2).ConfigureAwait(false);
            return Zip(r1.Result, r2.Result, selector);
        }
    }

    /// <summary>Awaits two void-equivalent result tasks concurrently and zips them, returning the first error.</summary>
    public static Task<Result<TError>> ZipAsync<TError>(
        Task<Result<TError>> r1,
        Task<Result<TError>> r2)
    {
        ArgumentNullException.ThrowIfNull(r1);
        ArgumentNullException.ThrowIfNull(r2);
        if (r1.IsCompletedSuccessfully && r2.IsCompletedSuccessfully)
            return Task.FromResult(Zip(r1.Result, r2.Result));
        return CoreAsync(r1, r2);

        static async Task<Result<TError>> CoreAsync(
            Task<Result<TError>> r1, Task<Result<TError>> r2)
        {
            await Task.WhenAll(r1, r2).ConfigureAwait(false);
            return Zip(r1.Result, r2.Result);
        }
    }

    /// <summary>
    /// Collects a span of results without enumerator allocation, returning all values in order if every element succeeded,
    /// or all accumulated errors in order if one or more failed.
    /// </summary>
    public static Result<IReadOnlyList<T>, IReadOnlyList<TError>> Collect<T, TError>(
        ReadOnlySpan<Result<T, TError>> results)
    {
        if (results.IsEmpty)
            return new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(Array.Empty<T>());

        List<TError>? errors = null;
        for (int i = 0; i < results.Length; i++)
        {
            ref readonly var r = ref results[i];
            if (r.IsError)
                (errors ??= []).Add(r.UnsafeError);
            else if (r.IsUninitialized)
                ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        }

        if (errors is not null)
            return new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(errors);

        var values = new T[results.Length];
        for (int i = 0; i < results.Length; i++)
            values[i] = results[i].UnsafeValue;
        return new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(values);
    }

    /// <summary>
    /// Collects a sequence of results, returning all values in order if every element succeeded,
    /// or all accumulated errors in order if one or more failed (proved complete in formal/RailwayLaws.dfy).
    /// </summary>
    public static Result<IReadOnlyList<T>, IReadOnlyList<TError>> Collect<T, TError>(
        IEnumerable<Result<T, TError>> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (results is Result<T, TError>[] arr)
            return Collect(arr.AsSpan());
        if (results is List<Result<T, TError>> list)
            return Collect(CollectionsMarshal.AsSpan(list));
        if (results.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(Array.Empty<T>());

        List<T>? values = null;
        List<TError>? errors = null;
        foreach (var r in results)
        {
            if (r.IsOk)
            {
                if (errors is null)
                    (values ??= knownCount > 0 ? new List<T>(knownCount) : []).Add(r.UnsafeValue);
            }
            else if (r.IsError)
            {
                (errors ??= []).Add(r.UnsafeError);
            }
            else
            {
                ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            }
        }

        return errors is not null
            ? new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(values ?? (IReadOnlyList<T>)Array.Empty<T>());
    }

    /// <summary>Collects a span of void-equivalent results without enumerator allocation.</summary>
    public static Result<IReadOnlyList<TError>> Collect<TError>(ReadOnlySpan<Result<TError>> results)
    {
        if (results.IsEmpty)
            return new Result<IReadOnlyList<TError>>(Unit.Value);

        List<TError>? errors = null;
        for (int i = 0; i < results.Length; i++)
        {
            ref readonly var r = ref results[i];
            if (r.IsError)
                (errors ??= []).Add(r.UnsafeError);
            else if (r.IsUninitialized)
                ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        return errors is not null
            ? new Result<IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TError>>(Unit.Value);
    }

    /// <summary>
    /// Collects a sequence of void-equivalent results, returning <see cref="Unit.Value"/> if all succeeded
    /// or all accumulated errors in order if one or more failed.
    /// </summary>
    public static Result<IReadOnlyList<TError>> Collect<TError>(
        IEnumerable<Result<TError>> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (results is Result<TError>[] arr)
            return Collect(arr.AsSpan());
        if (results is List<Result<TError>> list)
            return Collect(CollectionsMarshal.AsSpan(list));
        if (results.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<TError>>(Unit.Value);

        List<TError>? errors = null;
        foreach (var r in results)
        {
            if (r.IsError)
                (errors ??= []).Add(r.UnsafeError);
            else if (r.IsUninitialized)
                ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        return errors is not null
            ? new Result<IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TError>>(Unit.Value);
    }

    /// <summary>Awaits all result tasks concurrently and collects values or accumulated errors.</summary>
    public static Task<Result<IReadOnlyList<T>, IReadOnlyList<TError>>> CollectAsync<T, TError>(
        IEnumerable<Task<Result<T, TError>>> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        if (results is Task<Result<T, TError>>[] arr)
            return CollectTaskArrayAsync(arr);
        if (results is List<Task<Result<T, TError>>> list)
            return CollectTaskListAsync(list);

        var tasks = results.ToArray();
        return CollectTaskArrayAsync(tasks);

        static Task<Result<IReadOnlyList<T>, IReadOnlyList<TError>>> CollectTaskListAsync(List<Task<Result<T, TError>>> list)
        {
            var span = CollectionsMarshal.AsSpan(list);
            bool allCompletedOk = true;
            for (int i = 0; i < span.Length; i++)
            {
                ArgumentNullException.ThrowIfNull(span[i]);
                if (!span[i].IsCompletedSuccessfully) allCompletedOk = false;
            }
            if (span.Length == 0)
                return Task.FromResult(new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(Array.Empty<T>()));
            if (allCompletedOk)
            {
                List<TError>? errors = null;
                for (int i = 0; i < span.Length; i++)
                {
                    var r = span[i].Result;
                    if (r.IsError) (errors ??= []).Add(r.UnsafeError);
                    else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
                }
                if (errors is not null)
                    return Task.FromResult(new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(errors));
                var values = new T[span.Length];
                for (int i = 0; i < span.Length; i++) values[i] = span[i].Result.UnsafeValue;
                return Task.FromResult(new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(values));
            }
            return AwaitTasksAsync(list.ToArray());
        }

        static Task<Result<IReadOnlyList<T>, IReadOnlyList<TError>>> CollectTaskArrayAsync(Task<Result<T, TError>>[] tasks)
        {
            bool allCompletedOk = true;
            for (int i = 0; i < tasks.Length; i++)
            {
                ArgumentNullException.ThrowIfNull(tasks[i]);
                if (!tasks[i].IsCompletedSuccessfully) allCompletedOk = false;
            }
            if (tasks.Length == 0)
                return Task.FromResult(new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(Array.Empty<T>()));
            if (allCompletedOk)
            {
                List<TError>? errors = null;
                for (int i = 0; i < tasks.Length; i++)
                {
                    var r = tasks[i].Result;
                    if (r.IsError) (errors ??= []).Add(r.UnsafeError);
                    else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
                }
                if (errors is not null)
                    return Task.FromResult(new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(errors));
                var values = new T[tasks.Length];
                for (int i = 0; i < tasks.Length; i++) values[i] = tasks[i].Result.UnsafeValue;
                return Task.FromResult(new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(values));
            }
            return AwaitTasksAsync(tasks);
        }

        static async Task<Result<IReadOnlyList<T>, IReadOnlyList<TError>>> AwaitTasksAsync(Task<Result<T, TError>>[] tasks)
        {
            await Task.WhenAll((Task[])tasks).ConfigureAwait(false);
            List<TError>? errors = null;
            for (int i = 0; i < tasks.Length; i++)
            {
                var r = tasks[i].Result;
                if (r.IsError) (errors ??= []).Add(r.UnsafeError);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            }
            if (errors is not null)
                return new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(errors);

            var values = new T[tasks.Length];
            for (int i = 0; i < tasks.Length; i++) values[i] = tasks[i].Result.UnsafeValue;
            return new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(values);
        }
    }

    /// <summary>Awaits all void-equivalent result tasks concurrently and collects unit or accumulated errors.</summary>
    public static Task<Result<IReadOnlyList<TError>>> CollectAsync<TError>(
        IEnumerable<Task<Result<TError>>> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        if (results is Task<Result<TError>>[] arr)
            return CollectUnitArrayAsync(arr);
        if (results is List<Task<Result<TError>>> list)
            return CollectUnitListAsync(list);

        return CollectUnitArrayAsync(results.ToArray());

        static Task<Result<IReadOnlyList<TError>>> CollectUnitListAsync(List<Task<Result<TError>>> list)
        {
            var span = CollectionsMarshal.AsSpan(list);
            bool allCompletedOk = true;
            for (int i = 0; i < span.Length; i++)
            {
                ArgumentNullException.ThrowIfNull(span[i]);
                if (!span[i].IsCompletedSuccessfully) allCompletedOk = false;
            }
            if (span.Length == 0)
                return Task.FromResult(new Result<IReadOnlyList<TError>>(Unit.Value));
            if (allCompletedOk)
            {
                List<TError>? errors = null;
                for (int i = 0; i < span.Length; i++)
                {
                    var r = span[i].Result;
                    if (r.IsError) (errors ??= []).Add(r.UnsafeError);
                    else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                }
                return Task.FromResult(errors is not null
                    ? new Result<IReadOnlyList<TError>>(errors)
                    : new Result<IReadOnlyList<TError>>(Unit.Value));
            }
            return AwaitTasksAsync(list.ToArray());
        }

        static Task<Result<IReadOnlyList<TError>>> CollectUnitArrayAsync(Task<Result<TError>>[] tasks)
        {
            bool allCompletedOk = true;
            for (int i = 0; i < tasks.Length; i++)
            {
                ArgumentNullException.ThrowIfNull(tasks[i]);
                if (!tasks[i].IsCompletedSuccessfully) allCompletedOk = false;
            }
            if (tasks.Length == 0)
                return Task.FromResult(new Result<IReadOnlyList<TError>>(Unit.Value));
            if (allCompletedOk)
            {
                List<TError>? errors = null;
                for (int i = 0; i < tasks.Length; i++)
                {
                    var r = tasks[i].Result;
                    if (r.IsError) (errors ??= []).Add(r.UnsafeError);
                    else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                }
                return Task.FromResult(errors is not null
                    ? new Result<IReadOnlyList<TError>>(errors)
                    : new Result<IReadOnlyList<TError>>(Unit.Value));
            }
            return AwaitTasksAsync(tasks);
        }

        static async Task<Result<IReadOnlyList<TError>>> AwaitTasksAsync(Task<Result<TError>>[] tasks)
        {
            await Task.WhenAll((Task[])tasks).ConfigureAwait(false);
            List<TError>? errors = null;
            for (int i = 0; i < tasks.Length; i++)
            {
                var r = tasks[i].Result;
                if (r.IsError) (errors ??= []).Add(r.UnsafeError);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            }
            return errors is not null
                ? new Result<IReadOnlyList<TError>>(errors)
                : new Result<IReadOnlyList<TError>>(Unit.Value);
        }
    }

    /// <summary>Collects an <see cref="IAsyncEnumerable{T}"/> of results, accumulating all errors.</summary>
    public static Task<Result<IReadOnlyList<T>, IReadOnlyList<TError>>> CollectAsync<T, TError>(
        IAsyncEnumerable<Result<T, TError>> results,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<IReadOnlyList<T>, IReadOnlyList<TError>>>(ct);
        return CoreAsync(results, ct);

        static async Task<Result<IReadOnlyList<T>, IReadOnlyList<TError>>> CoreAsync(
            IAsyncEnumerable<Result<T, TError>> results, CancellationToken ct)
        {
            List<T>? values = null;
            List<TError>? errors = null;
            await foreach (var r in results.WithCancellation(ct).ConfigureAwait(false))
            {
                if (r.IsOk)
                {
                    if (errors is null) (values ??= []).Add(r.UnsafeValue);
                }
                else if (r.IsError)
                {
                    (errors ??= []).Add(r.UnsafeError);
                }
                else
                {
                    ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
                }
            }

            return errors is not null
                ? new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(errors)
                : new Result<IReadOnlyList<T>, IReadOnlyList<TError>>(values ?? (IReadOnlyList<T>)Array.Empty<T>());
        }
    }

    /// <summary>Collects an <see cref="IAsyncEnumerable{T}"/> of void-equivalent results, accumulating all errors.</summary>
    public static Task<Result<IReadOnlyList<TError>>> CollectAsync<TError>(
        IAsyncEnumerable<Result<TError>> results,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<IReadOnlyList<TError>>>(ct);
        return CoreAsync(results, ct);

        static async Task<Result<IReadOnlyList<TError>>> CoreAsync(
            IAsyncEnumerable<Result<TError>> results, CancellationToken ct)
        {
            List<TError>? errors = null;
            await foreach (var r in results.WithCancellation(ct).ConfigureAwait(false))
            {
                if (r.IsError) (errors ??= []).Add(r.UnsafeError);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            }

            return errors is not null
                ? new Result<IReadOnlyList<TError>>(errors)
                : new Result<IReadOnlyList<TError>>(Unit.Value);
        }
    }

    /// <summary>Splits a span of results into separate lists of successes and errors without enumerator allocation.</summary>
    public static (IReadOnlyList<T> Values, IReadOnlyList<TError> Errors) Partition<T, TError>(
        ReadOnlySpan<Result<T, TError>> results)
    {
        if (results.IsEmpty)
            return (Array.Empty<T>(), Array.Empty<TError>());

        List<T>? values = null;
        List<TError>? errors = null;
        for (int i = 0; i < results.Length; i++)
        {
            ref readonly var r = ref results[i];
            if (r.IsOk) (values ??= new List<T>(results.Length)).Add(r.UnsafeValue);
            else if (r.IsError) (errors ??= []).Add(r.UnsafeError);
            else ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        }
        return (values ?? (IReadOnlyList<T>)Array.Empty<T>(), errors ?? (IReadOnlyList<TError>)Array.Empty<TError>());
    }

    /// <summary>Splits a sequence of results into separate lists of successes and errors.</summary>
    public static (IReadOnlyList<T> Values, IReadOnlyList<TError> Errors) Partition<T, TError>(
        IEnumerable<Result<T, TError>> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        if (results is Result<T, TError>[] arr)
            return Partition(arr.AsSpan());
        if (results is List<Result<T, TError>> list)
            return Partition(CollectionsMarshal.AsSpan(list));
        if (results.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return (Array.Empty<T>(), Array.Empty<TError>());

        List<T>? values = null;
        List<TError>? errors = null;
        foreach (var r in results)
        {
            if (r.IsOk) (values ??= knownCount > 0 ? new List<T>(knownCount) : []).Add(r.UnsafeValue);
            else if (r.IsError) (errors ??= []).Add(r.UnsafeError);
            else ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        }
        return (values ?? (IReadOnlyList<T>)Array.Empty<T>(), errors ?? (IReadOnlyList<TError>)Array.Empty<TError>());
    }

    /// <summary>Applies a synchronous result-producing projection across a span, short-circuiting on the first error.</summary>
    public static Result<IReadOnlyList<TOut>, TError> Traverse<TIn, TOut, TError>(
        ReadOnlySpan<TIn> items,
        Func<TIn, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (items.IsEmpty)
            return new Result<IReadOnlyList<TOut>, TError>(Array.Empty<TOut>());

        var values = new TOut[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i]);
            if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            values[i] = res.UnsafeValue;
        }
        return new Result<IReadOnlyList<TOut>, TError>(values);
    }

    /// <summary>Closure-free state-passing overload of <see cref="Traverse{TIn, TOut, TError}(ReadOnlySpan{TIn}, Func{TIn, Result{TOut, TError}})"/>.</summary>
    public static Result<IReadOnlyList<TOut>, TError> Traverse<TIn, TState, TOut, TError>(
        ReadOnlySpan<TIn> items,
        TState state,
        Func<TIn, TState, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (items.IsEmpty)
            return new Result<IReadOnlyList<TOut>, TError>(Array.Empty<TOut>());

        var values = new TOut[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i], state);
            if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            values[i] = res.UnsafeValue;
        }
        return new Result<IReadOnlyList<TOut>, TError>(values);
    }

    /// <summary>
    /// Applies a synchronous result-producing projection across <paramref name="items"/>,
    /// short-circuiting on the first error.
    /// </summary>
    public static Result<IReadOnlyList<TOut>, TError> Traverse<TIn, TOut, TError>(
        IEnumerable<TIn> items,
        Func<TIn, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return Traverse(arr.AsSpan(), selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<TOut>, TError>(Array.Empty<TOut>());

        List<TOut>? values = null;
        foreach (var item in items)
        {
            var res = selector(item);
            if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
        }
        return new Result<IReadOnlyList<TOut>, TError>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
    }

    /// <summary>Closure-free state-passing overload of <see cref="Traverse{TIn, TOut, TError}(IEnumerable{TIn}, Func{TIn, Result{TOut, TError}})"/>.</summary>
    public static Result<IReadOnlyList<TOut>, TError> Traverse<TIn, TState, TOut, TError>(
        IEnumerable<TIn> items,
        TState state,
        Func<TIn, TState, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return Traverse(arr.AsSpan(), state, selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<TOut>, TError>(Array.Empty<TOut>());

        List<TOut>? values = null;
        foreach (var item in items)
        {
            var res = selector(item, state);
            if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
        }
        return new Result<IReadOnlyList<TOut>, TError>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
    }

    /// <summary>Applies a synchronous void-equivalent result projection across a span, short-circuiting on the first error.</summary>
    public static Result<TError> Traverse<TIn, TError>(
        ReadOnlySpan<TIn> items,
        Func<TIn, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i]);
            if (res.IsError) return res;
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }
        return new Result<TError>(Unit.Value);
    }

    /// <summary>Closure-free state-passing overload of <see cref="Traverse{TIn, TError}(ReadOnlySpan{TIn}, Func{TIn, Result{TError}})"/>.</summary>
    public static Result<TError> Traverse<TIn, TState, TError>(
        ReadOnlySpan<TIn> items,
        TState state,
        Func<TIn, TState, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i], state);
            if (res.IsError) return res;
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }
        return new Result<TError>(Unit.Value);
    }

    /// <summary>Applies a synchronous void-equivalent result projection across <paramref name="items"/>, short-circuiting on the first error.</summary>
    public static Result<TError> Traverse<TIn, TError>(
        IEnumerable<TIn> items,
        Func<TIn, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return Traverse(arr.AsSpan(), selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<TError>(Unit.Value);

        foreach (var item in items)
        {
            var res = selector(item);
            if (res.IsError) return res;
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }
        return new Result<TError>(Unit.Value);
    }

    /// <summary>Closure-free state-passing overload of <see cref="Traverse{TIn, TError}(IEnumerable{TIn}, Func{TIn, Result{TError}})"/>.</summary>
    public static Result<TError> Traverse<TIn, TState, TError>(
        IEnumerable<TIn> items,
        TState state,
        Func<TIn, TState, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return Traverse(arr.AsSpan(), state, selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<TError>(Unit.Value);

        foreach (var item in items)
        {
            var res = selector(item, state);
            if (res.IsError) return res;
            if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }
        return new Result<TError>(Unit.Value);
    }

    /// <summary>Applies a synchronous result-producing projection across a span, accumulating all errors.</summary>
    public static Result<IReadOnlyList<TOut>, IReadOnlyList<TError>> TraverseAll<TIn, TOut, TError>(
        ReadOnlySpan<TIn> items,
        Func<TIn, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (items.IsEmpty)
            return new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(Array.Empty<TOut>());

        List<TOut>? values = null;
        List<TError>? errors = null;
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i]);
            if (res.IsOk)
            {
                if (errors is null) (values ??= new List<TOut>(items.Length)).Add(res.UnsafeValue);
            }
            else if (res.IsError)
            {
                (errors ??= []).Add(res.UnsafeError);
            }
            else
            {
                ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            }
        }

        return errors is not null
            ? new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
    }

    /// <summary>Closure-free state-passing overload of <see cref="TraverseAll{TIn, TOut, TError}(ReadOnlySpan{TIn}, Func{TIn, Result{TOut, TError}})"/>.</summary>
    public static Result<IReadOnlyList<TOut>, IReadOnlyList<TError>> TraverseAll<TIn, TState, TOut, TError>(
        ReadOnlySpan<TIn> items,
        TState state,
        Func<TIn, TState, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        if (items.IsEmpty)
            return new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(Array.Empty<TOut>());

        List<TOut>? values = null;
        List<TError>? errors = null;
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i], state);
            if (res.IsOk)
            {
                if (errors is null) (values ??= new List<TOut>(items.Length)).Add(res.UnsafeValue);
            }
            else if (res.IsError)
            {
                (errors ??= []).Add(res.UnsafeError);
            }
            else
            {
                ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            }
        }

        return errors is not null
            ? new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
    }

    /// <summary>Applies a synchronous result-producing projection across <paramref name="items"/>, accumulating all errors.</summary>
    public static Result<IReadOnlyList<TOut>, IReadOnlyList<TError>> TraverseAll<TIn, TOut, TError>(
        IEnumerable<TIn> items,
        Func<TIn, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return TraverseAll(arr.AsSpan(), selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(Array.Empty<TOut>());

        List<TOut>? values = null;
        List<TError>? errors = null;
        foreach (var item in items)
        {
            var res = selector(item);
            if (res.IsOk)
            {
                if (errors is null) (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
            }
            else if (res.IsError)
            {
                (errors ??= []).Add(res.UnsafeError);
            }
            else
            {
                ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            }
        }

        return errors is not null
            ? new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
    }

    /// <summary>Closure-free state-passing overload of <see cref="TraverseAll{TIn, TOut, TError}(IEnumerable{TIn}, Func{TIn, Result{TOut, TError}})"/>.</summary>
    public static Result<IReadOnlyList<TOut>, IReadOnlyList<TError>> TraverseAll<TIn, TState, TOut, TError>(
        IEnumerable<TIn> items,
        TState state,
        Func<TIn, TState, Result<TOut, TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return TraverseAll(arr.AsSpan(), state, selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(Array.Empty<TOut>());

        List<TOut>? values = null;
        List<TError>? errors = null;
        foreach (var item in items)
        {
            var res = selector(item, state);
            if (res.IsOk)
            {
                if (errors is null) (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
            }
            else if (res.IsError)
            {
                (errors ??= []).Add(res.UnsafeError);
            }
            else
            {
                ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
            }
        }

        return errors is not null
            ? new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
    }

    /// <summary>Applies a synchronous void-equivalent result projection across a span, accumulating all errors.</summary>
    public static Result<IReadOnlyList<TError>> TraverseAll<TIn, TError>(
        ReadOnlySpan<TIn> items,
        Func<TIn, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        List<TError>? errors = null;
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i]);
            if (res.IsError) (errors ??= []).Add(res.UnsafeError);
            else if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }
        return errors is not null
            ? new Result<IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TError>>(Unit.Value);
    }

    /// <summary>Closure-free state-passing overload of <see cref="TraverseAll{TIn, TError}(ReadOnlySpan{TIn}, Func{TIn, Result{TError}})"/>.</summary>
    public static Result<IReadOnlyList<TError>> TraverseAll<TIn, TState, TError>(
        ReadOnlySpan<TIn> items,
        TState state,
        Func<TIn, TState, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        List<TError>? errors = null;
        for (int i = 0; i < items.Length; i++)
        {
            var res = selector(items[i], state);
            if (res.IsError) (errors ??= []).Add(res.UnsafeError);
            else if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }
        return errors is not null
            ? new Result<IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TError>>(Unit.Value);
    }

    /// <summary>Applies a synchronous void-equivalent result projection across <paramref name="items"/>, accumulating all errors.</summary>
    public static Result<IReadOnlyList<TError>> TraverseAll<TIn, TError>(
        IEnumerable<TIn> items,
        Func<TIn, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return TraverseAll(arr.AsSpan(), selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<TError>>(Unit.Value);

        List<TError>? errors = null;
        foreach (var item in items)
        {
            var res = selector(item);
            if (res.IsError) (errors ??= []).Add(res.UnsafeError);
            else if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        return errors is not null
            ? new Result<IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TError>>(Unit.Value);
    }

    /// <summary>Closure-free state-passing overload of <see cref="TraverseAll{TIn, TError}(IEnumerable{TIn}, Func{TIn, Result{TError}})"/>.</summary>
    public static Result<IReadOnlyList<TError>> TraverseAll<TIn, TState, TError>(
        IEnumerable<TIn> items,
        TState state,
        Func<TIn, TState, Result<TError>> selector)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (items is TIn[] arr)
            return TraverseAll(arr.AsSpan(), state, selector);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return new Result<IReadOnlyList<TError>>(Unit.Value);

        List<TError>? errors = null;
        foreach (var item in items)
        {
            var res = selector(item, state);
            if (res.IsError) (errors ??= []).Add(res.UnsafeError);
            else if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        return errors is not null
            ? new Result<IReadOnlyList<TError>>(errors)
            : new Result<IReadOnlyList<TError>>(Unit.Value);
    }

    /// <summary>
    /// Applies an async result-producing projection sequentially across <paramref name="items"/>,
    /// short-circuiting on the first error.
    /// </summary>
    public static Task<Result<IReadOnlyList<TOut>, TError>> TraverseAsync<TIn, TOut, TError>(
        IEnumerable<TIn> items,
        Func<TIn, CancellationToken, Task<Result<TOut, TError>>> selector,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<IReadOnlyList<TOut>, TError>>(ct);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return Task.FromResult(new Result<IReadOnlyList<TOut>, TError>(Array.Empty<TOut>()));

        return CoreAsync(items, knownCount, selector, ct);

        static async Task<Result<IReadOnlyList<TOut>, TError>> CoreAsync(
            IEnumerable<TIn> items,
            int knownCount,
            Func<TIn, CancellationToken, Task<Result<TOut, TError>>> selector,
            CancellationToken ct)
        {
            if (items is TIn[] arr)
            {
                var arrOut = new TOut[arr.Length];
                for (int i = 0; i < arr.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(arr[i], ct).ConfigureAwait(false);
                    if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
                    if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                    arrOut[i] = res.UnsafeValue;
                }
                return new Result<IReadOnlyList<TOut>, TError>(arrOut);
            }

            List<TOut>? values = null;
            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();
                var res = await selector(item, ct).ConfigureAwait(false);
                if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
                if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
            }
            return new Result<IReadOnlyList<TOut>, TError>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
        }
    }

    /// <summary>Applies an async result-producing projection sequentially across <paramref name="items"/> without requiring a <see cref="CancellationToken"/> parameter on the selector.</summary>
    public static Task<Result<IReadOnlyList<TOut>, TError>> TraverseAsync<TIn, TOut, TError>(
        IEnumerable<TIn> items,
        Func<TIn, Task<Result<TOut, TError>>> selector,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<IReadOnlyList<TOut>, TError>>(ct);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return Task.FromResult(new Result<IReadOnlyList<TOut>, TError>(Array.Empty<TOut>()));

        return CoreAsync(items, knownCount, selector, ct);

        static async Task<Result<IReadOnlyList<TOut>, TError>> CoreAsync(
            IEnumerable<TIn> items,
            int knownCount,
            Func<TIn, Task<Result<TOut, TError>>> selector,
            CancellationToken ct)
        {
            if (items is TIn[] arr)
            {
                var arrOut = new TOut[arr.Length];
                for (int i = 0; i < arr.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(arr[i]).ConfigureAwait(false);
                    if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
                    if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                    arrOut[i] = res.UnsafeValue;
                }
                return new Result<IReadOnlyList<TOut>, TError>(arrOut);
            }

            List<TOut>? values = null;
            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();
                var res = await selector(item).ConfigureAwait(false);
                if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
                if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
            }
            return new Result<IReadOnlyList<TOut>, TError>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
        }
    }

    /// <summary>Applies an async void-equivalent result projection sequentially across <paramref name="items"/>, short-circuiting on the first error.</summary>
    public static Task<Result<TError>> TraverseAsync<TIn, TError>(
        IEnumerable<TIn> items,
        Func<TIn, CancellationToken, Task<Result<TError>>> selector,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<TError>>(ct);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return Task.FromResult(new Result<TError>(Unit.Value));

        return CoreAsync(items, selector, ct);

        static async Task<Result<TError>> CoreAsync(
            IEnumerable<TIn> items,
            Func<TIn, CancellationToken, Task<Result<TError>>> selector,
            CancellationToken ct)
        {
            if (items is TIn[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(arr[i], ct).ConfigureAwait(false);
                    if (res.IsError) return res;
                    if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                }
                return new Result<TError>(Unit.Value);
            }

            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();
                var res = await selector(item, ct).ConfigureAwait(false);
                if (res.IsError) return res;
                if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            }
            return new Result<TError>(Unit.Value);
        }
    }

    /// <summary>Applies a <see cref="ValueTask{TResult}"/> result-producing projection sequentially across <paramref name="items"/>, short-circuiting on the first error.</summary>
    public static ValueTask<Result<IReadOnlyList<TOut>, TError>> TraverseValueTaskAsync<TIn, TOut, TError>(
        IEnumerable<TIn> items,
        Func<TIn, CancellationToken, ValueTask<Result<TOut, TError>>> selector,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (ct.IsCancellationRequested)
            return ValueTask.FromCanceled<Result<IReadOnlyList<TOut>, TError>>(ct);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return ValueTask.FromResult(new Result<IReadOnlyList<TOut>, TError>(Array.Empty<TOut>()));

        return CoreAsync(items, knownCount, selector, ct);

        static async ValueTask<Result<IReadOnlyList<TOut>, TError>> CoreAsync(
            IEnumerable<TIn> items,
            int knownCount,
            Func<TIn, CancellationToken, ValueTask<Result<TOut, TError>>> selector,
            CancellationToken ct)
        {
            if (items is TIn[] arr)
            {
                var arrOut = new TOut[arr.Length];
                for (int i = 0; i < arr.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(arr[i], ct).ConfigureAwait(false);
                    if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
                    if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                    arrOut[i] = res.UnsafeValue;
                }
                return new Result<IReadOnlyList<TOut>, TError>(arrOut);
            }

            List<TOut>? values = null;
            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();
                var res = await selector(item, ct).ConfigureAwait(false);
                if (res.IsError) return new Result<IReadOnlyList<TOut>, TError>(res.UnsafeError);
                if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
            }
            return new Result<IReadOnlyList<TOut>, TError>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
        }
    }

    /// <summary>Applies a <see cref="ValueTask{TResult}"/> void-equivalent result projection sequentially across <paramref name="items"/>, short-circuiting on the first error.</summary>
    public static ValueTask<Result<TError>> TraverseValueTaskAsync<TIn, TError>(
        IEnumerable<TIn> items,
        Func<TIn, CancellationToken, ValueTask<Result<TError>>> selector,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (ct.IsCancellationRequested)
            return ValueTask.FromCanceled<Result<TError>>(ct);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return ValueTask.FromResult(new Result<TError>(Unit.Value));

        return CoreAsync(items, selector, ct);

        static async ValueTask<Result<TError>> CoreAsync(
            IEnumerable<TIn> items,
            Func<TIn, CancellationToken, ValueTask<Result<TError>>> selector,
            CancellationToken ct)
        {
            if (items is TIn[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(arr[i], ct).ConfigureAwait(false);
                    if (res.IsError) return res;
                    if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                }
                return new Result<TError>(Unit.Value);
            }

            foreach (var item in items)
            {
                ct.ThrowIfCancellationRequested();
                var res = await selector(item, ct).ConfigureAwait(false);
                if (res.IsError) return res;
                if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            }
            return new Result<TError>(Unit.Value);
        }
    }

    /// <summary>Applies an async result-producing projection sequentially across <paramref name="items"/>, accumulating all errors.</summary>
    public static Task<Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>> TraverseAllAsync<TIn, TOut, TError>(
        IEnumerable<TIn> items,
        Func<TIn, CancellationToken, Task<Result<TOut, TError>>> selector,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>>(ct);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return Task.FromResult(new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(Array.Empty<TOut>()));

        return CoreAsync(items, knownCount, selector, ct);

        static async Task<Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>> CoreAsync(
            IEnumerable<TIn> items,
            int knownCount,
            Func<TIn, CancellationToken, Task<Result<TOut, TError>>> selector,
            CancellationToken ct)
        {
            List<TOut>? values = null;
            List<TError>? errors = null;
            if (items is TIn[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(arr[i], ct).ConfigureAwait(false);
                    if (res.IsOk)
                    {
                        if (errors is null) (values ??= new List<TOut>(arr.Length)).Add(res.UnsafeValue);
                    }
                    else if (res.IsError)
                    {
                        (errors ??= []).Add(res.UnsafeError);
                    }
                    else
                    {
                        ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                    }
                }
            }
            else
            {
                foreach (var item in items)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(item, ct).ConfigureAwait(false);
                    if (res.IsOk)
                    {
                        if (errors is null) (values ??= knownCount > 0 ? new List<TOut>(knownCount) : []).Add(res.UnsafeValue);
                    }
                    else if (res.IsError)
                    {
                        (errors ??= []).Add(res.UnsafeError);
                    }
                    else
                    {
                        ResultThrowHelper.ThrowUninitialized("Result<TOut, TError>");
                    }
                }
            }
            return errors is not null
                ? new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(errors)
                : new Result<IReadOnlyList<TOut>, IReadOnlyList<TError>>(values ?? (IReadOnlyList<TOut>)Array.Empty<TOut>());
        }
    }

    /// <summary>Applies an async void-equivalent result projection sequentially across <paramref name="items"/>, accumulating all errors.</summary>
    public static Task<Result<IReadOnlyList<TError>>> TraverseAllAsync<TIn, TError>(
        IEnumerable<TIn> items,
        Func<TIn, CancellationToken, Task<Result<TError>>> selector,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(selector);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<IReadOnlyList<TError>>>(ct);
        if (items.TryGetNonEnumeratedCount(out int knownCount) && knownCount == 0)
            return Task.FromResult(new Result<IReadOnlyList<TError>>(Unit.Value));

        return CoreAsync(items, selector, ct);

        static async Task<Result<IReadOnlyList<TError>>> CoreAsync(
            IEnumerable<TIn> items,
            Func<TIn, CancellationToken, Task<Result<TError>>> selector,
            CancellationToken ct)
        {
            List<TError>? errors = null;
            if (items is TIn[] arr)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(arr[i], ct).ConfigureAwait(false);
                    if (res.IsError) (errors ??= []).Add(res.UnsafeError);
                    else if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                }
            }
            else
            {
                foreach (var item in items)
                {
                    ct.ThrowIfCancellationRequested();
                    var res = await selector(item, ct).ConfigureAwait(false);
                    if (res.IsError) (errors ??= []).Add(res.UnsafeError);
                    else if (res.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                }
            }
            return errors is not null
                ? new Result<IReadOnlyList<TError>>(errors)
                : new Result<IReadOnlyList<TError>>(Unit.Value);
        }
    }
}
