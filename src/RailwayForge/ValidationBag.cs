namespace RailwayForge;

/// <summary>
/// Accumulates multiple validation errors before producing a typed <see cref="Result{T, TError}"/>
/// without throwing or short-circuiting on the first invalid field.
/// </summary>
public sealed class ValidationBag<TError>
{
    private List<TError>? _errors;

    /// <summary>Creates an empty validation bag (allocates zero heap storage until the first error is recorded).</summary>
    public ValidationBag() { }

    /// <summary>Creates an empty validation bag with preallocated error list <paramref name="capacity"/>.</summary>
    public ValidationBag(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        if (capacity > 0) _errors = new List<TError>(capacity);
    }

    /// <summary>True when at least one error has been recorded.</summary>
    public bool HasErrors => _errors is { Count: > 0 };

    /// <summary>Number of errors currently recorded in the bag.</summary>
    public int Count => _errors?.Count ?? 0;

    /// <summary>Read-only view of all recorded errors in insertion order.</summary>
    public IReadOnlyList<TError> Errors => _errors is not { Count: > 0 } ? Array.Empty<TError>() : _errors.AsReadOnly();

    private List<TError> EnsureList() => _errors ??= [];

    /// <summary>Records <paramref name="error"/> when <paramref name="condition"/> is false.</summary>
    public ValidationBag<TError> Check(bool condition, TError error)
    {
        if (!condition) EnsureList().Add(error);
        return this;
    }

    /// <summary>Lazily constructs and records an error via <paramref name="errorFactory"/> when <paramref name="condition"/> is false.</summary>
    public ValidationBag<TError> Check(bool condition, Func<TError> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(errorFactory);
        if (!condition) EnsureList().Add(errorFactory());
        return this;
    }

    /// <summary>Closure-free state-passing overload of <see cref="Check(bool, Func{TError})"/>.</summary>
    public ValidationBag<TError> Check<TState>(bool condition, TState state, Func<TState, TError> errorFactory)
    {
        ArgumentNullException.ThrowIfNull(errorFactory);
        if (!condition) EnsureList().Add(errorFactory(state));
        return this;
    }

    /// <summary>Unconditionally records <paramref name="error"/>.</summary>
    public ValidationBag<TError> Add(TError error)
    {
        EnsureList().Add(error);
        return this;
    }

    /// <summary>Appends all errors from <paramref name="errors"/>.</summary>
    public ValidationBag<TError> AddRange(IEnumerable<TError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.TryGetNonEnumeratedCount(out int count) && count == 0)
            return this;
        EnsureList().AddRange(errors);
        return this;
    }

    /// <summary>Records the error of <paramref name="result"/> if it failed; throws if <paramref name="result"/> is uninitialized.</summary>
    public ValidationBag<TError> Merge(Result<TError> result)
    {
        if (result.TryGetError(out var error)) EnsureList().Add(error);
        else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        return this;
    }

    /// <summary>Records the error of <paramref name="result"/> if it failed; throws if <paramref name="result"/> is uninitialized.</summary>
    public ValidationBag<TError> Merge<T>(Result<T, TError> result)
    {
        if (result.TryGetError(out var error)) EnsureList().Add(error);
        else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        return this;
    }

    /// <summary>Records all errors from a multi-error <see cref="Result{TError}"/> if it failed.</summary>
    public ValidationBag<TError> Merge(Result<IReadOnlyList<TError>> result)
    {
        if (result.TryGetError(out var errors))
        {
            if (errors is null) throw new InvalidOperationException("Null error list in ValidationBag.Merge.");
            AddRange(errors);
        }
        else if (result.IsUninitialized)
        {
            ResultThrowHelper.ThrowUninitialized("Result<IReadOnlyList<TError>>");
        }
        return this;
    }

    /// <summary>Records all errors from a multi-error <see cref="Result{T, TError}"/> if it failed.</summary>
    public ValidationBag<TError> Merge<T>(Result<T, IReadOnlyList<TError>> result)
    {
        if (result.TryGetError(out var errors))
        {
            if (errors is null) throw new InvalidOperationException("Null error list in ValidationBag.Merge.");
            AddRange(errors);
        }
        else if (result.IsUninitialized)
        {
            ResultThrowHelper.ThrowUninitialized("Result<T, IReadOnlyList<TError>>");
        }
        return this;
    }

    /// <summary>Merges all errors from <paramref name="other"/> into this bag.</summary>
    public ValidationBag<TError> Merge(ValidationBag<TError> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (!ReferenceEquals(other, this) && other._errors is { Count: > 0 })
            EnsureList().AddRange(other._errors);
        return this;
    }

    /// <summary>Clears all recorded errors so the bag can be reused.</summary>
    public void Clear() => _errors?.Clear();

    /// <summary>Builds an eager value if no errors were recorded, or returns all accumulated errors.</summary>
    public Result<T, IReadOnlyList<TError>> Build<T>(T value) =>
        _errors is not { Count: > 0 }
            ? new Result<T, IReadOnlyList<TError>>(value)
            : new Result<T, IReadOnlyList<TError>>(_errors.ToArray());

    /// <summary>Builds a value if no errors were recorded, or returns all accumulated errors.</summary>
    public Result<T, IReadOnlyList<TError>> Build<T>(Func<T> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return _errors is not { Count: > 0 }
            ? new Result<T, IReadOnlyList<TError>>(factory())
            : new Result<T, IReadOnlyList<TError>>(_errors.ToArray());
    }

    /// <summary>Closure-free state-passing overload of <see cref="Build{T}(Func{T})"/>.</summary>
    public Result<T, IReadOnlyList<TError>> Build<TState, T>(TState state, Func<TState, T> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return _errors is not { Count: > 0 }
            ? new Result<T, IReadOnlyList<TError>>(factory(state))
            : new Result<T, IReadOnlyList<TError>>(_errors.ToArray());
    }

    /// <summary>Returns <see cref="Unit.Value"/> if valid, or all accumulated errors.</summary>
    public Result<IReadOnlyList<TError>> Build() =>
        _errors is not { Count: > 0 }
            ? new Result<IReadOnlyList<TError>>(Unit.Value)
            : new Result<IReadOnlyList<TError>>(_errors.ToArray());
}
