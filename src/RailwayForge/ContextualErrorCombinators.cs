using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RailwayForge;

/// <summary>
/// Zero-allocation interpolated string handler for <see cref="Result{T, TError}"/> context wrapping.
/// Skips all formatting and string allocation when the result is <c>Ok</c> or uninitialized.
/// </summary>
[InterpolatedStringHandler]
[EditorBrowsable(EditorBrowsableState.Never)]
public ref struct ResultContextInterpolatedStringHandler<T, TError>
{
    private DefaultInterpolatedStringHandler _inner;
    private readonly bool _enabled;

    /// <summary>Initializes the handler, enabling formatting only when <paramref name="result"/> is an error.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ResultContextInterpolatedStringHandler(
        int literalLength,
        int formattedCount,
        Result<T, TError> result,
        out bool shouldAppend)
    {
        if (result.IsError)
        {
            _inner = new DefaultInterpolatedStringHandler(literalLength, formattedCount);
            _enabled = true;
            shouldAppend = true;
        }
        else
        {
            _inner = default;
            _enabled = false;
            shouldAppend = false;
        }
    }

    /// <summary>Appends a literal string segment when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendLiteral(string value)
    {
        if (_enabled) _inner.AppendLiteral(value);
    }

    /// <summary>Appends a formatted value when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value)
    {
        if (_enabled) _inner.AppendFormatted(value);
    }

    /// <summary>Appends a formatted value with a format specifier when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value, string? format)
    {
        if (_enabled) _inner.AppendFormatted(value, format);
    }

    /// <summary>Appends a formatted value with alignment when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value, int alignment)
    {
        if (_enabled) _inner.AppendFormatted(value, alignment);
    }

    /// <summary>Appends a formatted value with alignment and format specifier when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value, int alignment, string? format)
    {
        if (_enabled) _inner.AppendFormatted(value, alignment, format);
    }

    /// <summary>Appends a character span when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted(ReadOnlySpan<char> value)
    {
        if (_enabled) _inner.AppendFormatted(value);
    }

    /// <summary>Appends a string value when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted(string? value)
    {
        if (_enabled) _inner.AppendFormatted(value);
    }

    internal string ToStringAndClear() => _enabled ? _inner.ToStringAndClear() : string.Empty;
}

/// <summary>
/// Zero-allocation interpolated string handler for void-equivalent <see cref="Result{TError}"/> context wrapping.
/// Skips all formatting and string allocation when the result is <c>Ok</c> or uninitialized.
/// </summary>
[InterpolatedStringHandler]
[EditorBrowsable(EditorBrowsableState.Never)]
public ref struct UnitResultContextInterpolatedStringHandler<TError>
{
    private DefaultInterpolatedStringHandler _inner;
    private readonly bool _enabled;

    /// <summary>Initializes the handler, enabling formatting only when <paramref name="result"/> is an error.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public UnitResultContextInterpolatedStringHandler(
        int literalLength,
        int formattedCount,
        Result<TError> result,
        out bool shouldAppend)
    {
        if (result.IsError)
        {
            _inner = new DefaultInterpolatedStringHandler(literalLength, formattedCount);
            _enabled = true;
            shouldAppend = true;
        }
        else
        {
            _inner = default;
            _enabled = false;
            shouldAppend = false;
        }
    }

    /// <summary>Appends a literal string segment when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendLiteral(string value)
    {
        if (_enabled) _inner.AppendLiteral(value);
    }

    /// <summary>Appends a formatted value when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value)
    {
        if (_enabled) _inner.AppendFormatted(value);
    }

    /// <summary>Appends a formatted value with a format specifier when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value, string? format)
    {
        if (_enabled) _inner.AppendFormatted(value, format);
    }

    /// <summary>Appends a formatted value with alignment when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value, int alignment)
    {
        if (_enabled) _inner.AppendFormatted(value, alignment);
    }

    /// <summary>Appends a formatted value with alignment and format specifier when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted<TValue>(TValue value, int alignment, string? format)
    {
        if (_enabled) _inner.AppendFormatted(value, alignment, format);
    }

    /// <summary>Appends a character span when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted(ReadOnlySpan<char> value)
    {
        if (_enabled) _inner.AppendFormatted(value);
    }

    /// <summary>Appends a string value when formatting is enabled.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void AppendFormatted(string? value)
    {
        if (_enabled) _inner.AppendFormatted(value);
    }

    internal string ToStringAndClear() => _enabled ? _inner.ToStringAndClear() : string.Empty;
}

/// <summary>
/// Synchronous, state-passing, zero-alloc interpolated, <see cref="Task{TResult}"/>, and <see cref="ValueTask{TResult}"/>
/// contextual error wrapping combinators for <see cref="Result{T, TError}"/> and <see cref="Result{TError}"/>.
/// <para>
/// Overloads on <see cref="ContextualError{TError}"/> append frames without double-wrapping
/// (<c>ContextualError&lt;ContextualError&lt;TError&gt;&gt;</c>), while overloads on bare error types
/// lift into <see cref="ContextualError{TError}"/> seamlessly.
/// </para>
/// </summary>
public static class ContextualErrorCombinators
{
    // =========================================================================
    // Result<T, TError> (lifts bare TError -> ContextualError<TError>)
    // =========================================================================

    /// <summary>Attaches a context label on error, lifting <typeparamref name="TError"/> into <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, TError> result,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, context));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, TError>");
    }

    /// <summary>Attaches a context label and structured metadata on error, allocating zero bytes on the <c>Ok</c> path.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, TError> result,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, TError>");
    }

    /// <summary>Lazily formats an interpolated context message only when <paramref name="result"/> is an error (0 B allocated on <c>Ok</c>).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, TError> result,
        [InterpolatedStringHandlerArgument("result")] ref ResultContextInterpolatedStringHandler<T, TError> context)
    {
        if (result.IsOk) return new Result<T, ContextualError<TError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, context.ToStringAndClear()));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, TError>");
    }

    /// <summary>Lazily invokes <paramref name="contextFactory"/> on error to attach a context label.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, TError> result,
        Func<string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return new Result<T, ContextualError<TError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, contextFactory()));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, TError>");
    }

    /// <summary>Closure-free state-passing overload of <c>WithContext</c> (0 B allocated on <c>Ok</c>).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TState, TError>(
        this Result<T, TError> result,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return new Result<T, ContextualError<TError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, contextFactory(state)));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, TError>");
    }

    /// <summary>Translates a bare error into <typeparamref name="TNewError"/> while preserving the original error as an inner cause.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TNewError>> WrapCause<T, TError, TNewError>(
        this Result<T, TError> result,
        TNewError outerCause,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TNewError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TNewError>>(new ContextualError<TError>(result.UnsafeError).WrapCause(outerCause, context));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TNewError>>>("Result<T, TError>");
    }

    /// <summary>Translates a bare error into <typeparamref name="TNewError"/> with structured metadata while preserving the original error as an inner cause.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TNewError>> WrapCause<T, TError, TNewError>(
        this Result<T, TError> result,
        TNewError outerCause,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TNewError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TNewError>>(new ContextualError<TError>(result.UnsafeError).WrapCause(outerCause, context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TNewError>>>("Result<T, TError>");
    }

    /// <summary>Lazily maps a bare error into <typeparamref name="TNewError"/> while preserving the original error as an inner cause.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TNewError>> WrapCause<T, TError, TNewError>(
        this Result<T, TError> result,
        Func<TError, TNewError> mapCause,
        string context)
    {
        ArgumentNullException.ThrowIfNull(mapCause);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TNewError>>(result.UnsafeValue);
        if (result.IsError)
        {
            var inner = result.UnsafeError;
            return new Result<T, ContextualError<TNewError>>(new ContextualError<TError>(inner).WrapCause(mapCause(inner), context));
        }
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TNewError>>>("Result<T, TError>");
    }

    // =========================================================================
    // Result<T, ContextualError<TError>> (appends frame without double-wrapping)
    // =========================================================================

    /// <summary>Prepends a context label to an existing <see cref="ContextualError{TError}"/> without double-wrapping.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, ContextualError<TError>> result,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<T, ContextualError<TError>>(result.UnsafeError.Wrap(context));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, ContextualError<TError>>");
    }

    /// <summary>Prepends a context label and structured metadata to an existing <see cref="ContextualError{TError}"/> without double-wrapping.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, ContextualError<TError>> result,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<T, ContextualError<TError>>(result.UnsafeError.Wrap(context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, ContextualError<TError>>");
    }

    /// <summary>Lazily formats an interpolated context message onto an existing <see cref="ContextualError{TError}"/> (0 B allocated on <c>Ok</c>).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, ContextualError<TError>> result,
        [InterpolatedStringHandlerArgument("result")] ref ResultContextInterpolatedStringHandler<T, ContextualError<TError>> context)
    {
        if (result.IsOk) return result;
        if (result.IsError) return new Result<T, ContextualError<TError>>(result.UnsafeError.Wrap(context.ToStringAndClear()));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, ContextualError<TError>>");
    }

    /// <summary>Lazily invokes <paramref name="contextFactory"/> to prepend a frame onto an existing <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TError>(
        this Result<T, ContextualError<TError>> result,
        Func<string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<T, ContextualError<TError>>(result.UnsafeError.Wrap(contextFactory()));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, ContextualError<TError>>");
    }

    /// <summary>Closure-free state-passing overload appending a context frame to an existing <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TError>> WithContext<T, TState, TError>(
        this Result<T, ContextualError<TError>> result,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<T, ContextualError<TError>>(result.UnsafeError.Wrap(contextFactory(state)));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TError>>>("Result<T, ContextualError<TError>>");
    }

    /// <summary>Translates the error cause into <typeparamref name="TNewError"/> while preserving the full prior trail and inner causes.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TNewError>> WrapCause<T, TError, TNewError>(
        this Result<T, ContextualError<TError>> result,
        TNewError outerCause,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TNewError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TNewError>>(result.UnsafeError.WrapCause(outerCause, context));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TNewError>>>("Result<T, ContextualError<TError>>");
    }

    /// <summary>Translates the error cause into <typeparamref name="TNewError"/> with structured metadata while preserving the full prior trail and inner causes.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TNewError>> WrapCause<T, TError, TNewError>(
        this Result<T, ContextualError<TError>> result,
        TNewError outerCause,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TNewError>>(result.UnsafeValue);
        if (result.IsError) return new Result<T, ContextualError<TNewError>>(result.UnsafeError.WrapCause(outerCause, context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TNewError>>>("Result<T, ContextualError<TError>>");
    }

    /// <summary>Lazily maps the typed cause into <typeparamref name="TNewError"/> while preserving the full prior trail and inner causes.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, ContextualError<TNewError>> WrapCause<T, TError, TNewError>(
        this Result<T, ContextualError<TError>> result,
        Func<TError, TNewError> mapCause,
        string context)
    {
        ArgumentNullException.ThrowIfNull(mapCause);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<T, ContextualError<TNewError>>(result.UnsafeValue);
        if (result.IsError)
        {
            var err = result.UnsafeError;
            return new Result<T, ContextualError<TNewError>>(err.WrapCause(mapCause(err.Cause), context));
        }
        return ResultThrowHelper.ThrowUninitialized<Result<T, ContextualError<TNewError>>>("Result<T, ContextualError<TError>>");
    }

    // =========================================================================
    // Result<TError> (void-equivalent: lifts bare TError -> ContextualError<TError>)
    // =========================================================================

    /// <summary>Attaches a context label on a void-equivalent error, lifting <typeparamref name="TError"/> into <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<TError> result,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<ContextualError<TError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, context));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<TError>");
    }

    /// <summary>Attaches a context label and structured metadata on a void-equivalent error (0 B allocated on <c>Ok</c>).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<TError> result,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<ContextualError<TError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<TError>");
    }

    /// <summary>Lazily formats an interpolated context message on a void-equivalent error (0 B allocated on <c>Ok</c>).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<TError> result,
        [InterpolatedStringHandlerArgument("result")] ref UnitResultContextInterpolatedStringHandler<TError> context)
    {
        if (result.IsOk) return new Result<ContextualError<TError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, context.ToStringAndClear()));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<TError>");
    }

    /// <summary>Lazily invokes <paramref name="contextFactory"/> on a void-equivalent error.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<TError> result,
        Func<string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return new Result<ContextualError<TError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, contextFactory()));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<TError>");
    }

    /// <summary>Closure-free state-passing overload of <c>WithContext</c> for <see cref="Result{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TState, TError>(
        this Result<TError> result,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return new Result<ContextualError<TError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TError>>(new ContextualError<TError>(result.UnsafeError, contextFactory(state)));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<TError>");
    }

    /// <summary>Translates a void-equivalent bare error into <typeparamref name="TNewError"/> while preserving the original error as an inner cause.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TNewError>> WrapCause<TError, TNewError>(
        this Result<TError> result,
        TNewError outerCause,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<ContextualError<TNewError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TNewError>>(new ContextualError<TError>(result.UnsafeError).WrapCause(outerCause, context));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TNewError>>>("Result<TError>");
    }

    /// <summary>Translates a void-equivalent bare error into <typeparamref name="TNewError"/> with structured metadata while preserving the original error as an inner cause.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TNewError>> WrapCause<TError, TNewError>(
        this Result<TError> result,
        TNewError outerCause,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<ContextualError<TNewError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TNewError>>(new ContextualError<TError>(result.UnsafeError).WrapCause(outerCause, context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TNewError>>>("Result<TError>");
    }

    // =========================================================================
    // Result<ContextualError<TError>> (void-equivalent: appends without double-wrapping)
    // =========================================================================

    /// <summary>Prepends a context label to an existing void-equivalent <see cref="ContextualError{TError}"/> without double-wrapping.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<ContextualError<TError>> result,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<ContextualError<TError>>(result.UnsafeError.Wrap(context));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<ContextualError<TError>>");
    }

    /// <summary>Prepends a context label and metadata to an existing void-equivalent <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<ContextualError<TError>> result,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<ContextualError<TError>>(result.UnsafeError.Wrap(context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<ContextualError<TError>>");
    }

    /// <summary>Lazily formats an interpolated context message onto an existing void-equivalent <see cref="ContextualError{TError}"/> (0 B allocated on <c>Ok</c>).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<ContextualError<TError>> result,
        [InterpolatedStringHandlerArgument("result")] ref UnitResultContextInterpolatedStringHandler<ContextualError<TError>> context)
    {
        if (result.IsOk) return result;
        if (result.IsError) return new Result<ContextualError<TError>>(result.UnsafeError.Wrap(context.ToStringAndClear()));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<ContextualError<TError>>");
    }

    /// <summary>Lazily invokes <paramref name="contextFactory"/> to prepend a frame onto an existing void-equivalent <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TError>(
        this Result<ContextualError<TError>> result,
        Func<string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<ContextualError<TError>>(result.UnsafeError.Wrap(contextFactory()));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<ContextualError<TError>>");
    }

    /// <summary>Closure-free state-passing overload appending a context frame to an existing void-equivalent <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TError>> WithContext<TState, TError>(
        this Result<ContextualError<TError>> result,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        if (result.IsOk) return result;
        if (result.IsError) return new Result<ContextualError<TError>>(result.UnsafeError.Wrap(contextFactory(state)));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TError>>>("Result<ContextualError<TError>>");
    }

    /// <summary>Translates the error cause into <typeparamref name="TNewError"/> while preserving the full prior trail and inner causes.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TNewError>> WrapCause<TError, TNewError>(
        this Result<ContextualError<TError>> result,
        TNewError outerCause,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<ContextualError<TNewError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TNewError>>(result.UnsafeError.WrapCause(outerCause, context));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TNewError>>>("Result<ContextualError<TError>>");
    }

    /// <summary>Translates the error cause into <typeparamref name="TNewError"/> with structured metadata while preserving the full prior trail and inner causes.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<ContextualError<TNewError>> WrapCause<TError, TNewError>(
        this Result<ContextualError<TError>> result,
        TNewError outerCause,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        if (result.IsOk) return new Result<ContextualError<TNewError>>(Unit.Value);
        if (result.IsError) return new Result<ContextualError<TNewError>>(result.UnsafeError.WrapCause(outerCause, context, metadata));
        return ResultThrowHelper.ThrowUninitialized<Result<ContextualError<TNewError>>>("Result<ContextualError<TError>>");
    }

    // =========================================================================
    // Task<Result<...>> Async Combinators
    // =========================================================================

    /// <summary>Asynchronously attaches a context label on error, lifting <typeparamref name="TError"/> into <see cref="ContextualError{TError}"/>.</summary>
    public static Task<Result<T, ContextualError<TError>>> WithContextAsync<T, TError>(
        this Task<Result<T, TError>> task,
        string context)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(context))
            : CoreAsync(task, context);

        static async Task<Result<T, ContextualError<TError>>> CoreAsync(Task<Result<T, TError>> t, string ctx) =>
            (await t.ConfigureAwait(false)).WithContext(ctx);
    }

    /// <summary>Asynchronously attaches a context label and metadata on error, lifting <typeparamref name="TError"/> into <see cref="ContextualError{TError}"/>.</summary>
    public static Task<Result<T, ContextualError<TError>>> WithContextAsync<T, TError>(
        this Task<Result<T, TError>> task,
        string context,
        params ErrorMetadata[] metadata)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        ArgumentNullException.ThrowIfNull(metadata);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(context, metadata.AsSpan()))
            : CoreAsync(task, context, metadata);

        static async Task<Result<T, ContextualError<TError>>> CoreAsync(Task<Result<T, TError>> t, string ctx, ErrorMetadata[] meta) =>
            (await t.ConfigureAwait(false)).WithContext(ctx, meta.AsSpan());
    }

    /// <summary>Asynchronously attaches a lazily-computed context label on error (closure-free <typeparamref name="TState"/> overload).</summary>
    public static Task<Result<T, ContextualError<TError>>> WithContextAsync<T, TState, TError>(
        this Task<Result<T, TError>> task,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(contextFactory);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(state, contextFactory))
            : CoreAsync(task, state, contextFactory);

        static async Task<Result<T, ContextualError<TError>>> CoreAsync(Task<Result<T, TError>> t, TState s, Func<TState, string> factory) =>
            (await t.ConfigureAwait(false)).WithContext(s, factory);
    }

    /// <summary>Asynchronously prepends a context label onto an existing <see cref="ContextualError{TError}"/> without double-wrapping.</summary>
    public static Task<Result<T, ContextualError<TError>>> WithContextAsync<T, TError>(
        this Task<Result<T, ContextualError<TError>>> task,
        string context)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(context))
            : CoreAsync(task, context);

        static async Task<Result<T, ContextualError<TError>>> CoreAsync(Task<Result<T, ContextualError<TError>>> t, string ctx) =>
            (await t.ConfigureAwait(false)).WithContext(ctx);
    }

    /// <summary>Asynchronously prepends a context label and metadata onto an existing <see cref="ContextualError{TError}"/> without double-wrapping.</summary>
    public static Task<Result<T, ContextualError<TError>>> WithContextAsync<T, TError>(
        this Task<Result<T, ContextualError<TError>>> task,
        string context,
        params ErrorMetadata[] metadata)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        ArgumentNullException.ThrowIfNull(metadata);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(context, metadata.AsSpan()))
            : CoreAsync(task, context, metadata);

        static async Task<Result<T, ContextualError<TError>>> CoreAsync(Task<Result<T, ContextualError<TError>>> t, string ctx, ErrorMetadata[] meta) =>
            (await t.ConfigureAwait(false)).WithContext(ctx, meta.AsSpan());
    }

    /// <summary>Asynchronously prepends a lazily-computed context label onto an existing <see cref="ContextualError{TError}"/>.</summary>
    public static Task<Result<T, ContextualError<TError>>> WithContextAsync<T, TState, TError>(
        this Task<Result<T, ContextualError<TError>>> task,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(contextFactory);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(state, contextFactory))
            : CoreAsync(task, state, contextFactory);

        static async Task<Result<T, ContextualError<TError>>> CoreAsync(Task<Result<T, ContextualError<TError>>> t, TState s, Func<TState, string> factory) =>
            (await t.ConfigureAwait(false)).WithContext(s, factory);
    }

    /// <summary>Asynchronously attaches a context label on a void-equivalent <see cref="Task{TResult}"/> error.</summary>
    public static Task<Result<ContextualError<TError>>> WithContextAsync<TError>(
        this Task<Result<TError>> task,
        string context)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(context))
            : CoreAsync(task, context);

        static async Task<Result<ContextualError<TError>>> CoreAsync(Task<Result<TError>> t, string ctx) =>
            (await t.ConfigureAwait(false)).WithContext(ctx);
    }

    /// <summary>Asynchronously prepends a context label onto an existing void-equivalent <see cref="ContextualError{TError}"/>.</summary>
    public static Task<Result<ContextualError<TError>>> WithContextAsync<TError>(
        this Task<Result<ContextualError<TError>>> task,
        string context)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return task.IsCompletedSuccessfully
            ? Task.FromResult(task.Result.WithContext(context))
            : CoreAsync(task, context);

        static async Task<Result<ContextualError<TError>>> CoreAsync(Task<Result<ContextualError<TError>>> t, string ctx) =>
            (await t.ConfigureAwait(false)).WithContext(ctx);
    }

    // =========================================================================
    // ValueTask<Result<...>> Async Combinators
    // =========================================================================

    /// <summary>Asynchronously attaches a context label on a <see cref="ValueTask{TResult}"/> error (0 B sync completion fast-path).</summary>
    public static ValueTask<Result<T, ContextualError<TError>>> WithContextValueTaskAsync<T, TError>(
        this ValueTask<Result<T, TError>> valueTask,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return valueTask.IsCompletedSuccessfully
            ? ValueTask.FromResult(valueTask.Result.WithContext(context))
            : CoreAsync(valueTask, context);

        static async ValueTask<Result<T, ContextualError<TError>>> CoreAsync(ValueTask<Result<T, TError>> vt, string ctx) =>
            (await vt.ConfigureAwait(false)).WithContext(ctx);
    }

    /// <summary>Asynchronously attaches a lazily-computed context label on a <see cref="ValueTask{TResult}"/> error (0 B sync completion fast-path).</summary>
    public static ValueTask<Result<T, ContextualError<TError>>> WithContextValueTaskAsync<T, TState, TError>(
        this ValueTask<Result<T, TError>> valueTask,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        return valueTask.IsCompletedSuccessfully
            ? ValueTask.FromResult(valueTask.Result.WithContext(state, contextFactory))
            : CoreAsync(valueTask, state, contextFactory);

        static async ValueTask<Result<T, ContextualError<TError>>> CoreAsync(ValueTask<Result<T, TError>> vt, TState s, Func<TState, string> factory) =>
            (await vt.ConfigureAwait(false)).WithContext(s, factory);
    }

    /// <summary>Asynchronously prepends a context label onto an existing <see cref="ContextualError{TError}"/> via <see cref="ValueTask{TResult}"/>.</summary>
    public static ValueTask<Result<T, ContextualError<TError>>> WithContextValueTaskAsync<T, TError>(
        this ValueTask<Result<T, ContextualError<TError>>> valueTask,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return valueTask.IsCompletedSuccessfully
            ? ValueTask.FromResult(valueTask.Result.WithContext(context))
            : CoreAsync(valueTask, context);

        static async ValueTask<Result<T, ContextualError<TError>>> CoreAsync(ValueTask<Result<T, ContextualError<TError>>> vt, string ctx) =>
            (await vt.ConfigureAwait(false)).WithContext(ctx);
    }

    /// <summary>Asynchronously prepends a lazily-computed context label onto an existing <see cref="ContextualError{TError}"/> via <see cref="ValueTask{TResult}"/>.</summary>
    public static ValueTask<Result<T, ContextualError<TError>>> WithContextValueTaskAsync<T, TState, TError>(
        this ValueTask<Result<T, ContextualError<TError>>> valueTask,
        TState state,
        Func<TState, string> contextFactory)
    {
        ArgumentNullException.ThrowIfNull(contextFactory);
        return valueTask.IsCompletedSuccessfully
            ? ValueTask.FromResult(valueTask.Result.WithContext(state, contextFactory))
            : CoreAsync(valueTask, state, contextFactory);

        static async ValueTask<Result<T, ContextualError<TError>>> CoreAsync(ValueTask<Result<T, ContextualError<TError>>> vt, TState s, Func<TState, string> factory) =>
            (await vt.ConfigureAwait(false)).WithContext(s, factory);
    }

    /// <summary>Asynchronously attaches a context label on a void-equivalent <see cref="ValueTask{TResult}"/> error.</summary>
    public static ValueTask<Result<ContextualError<TError>>> WithContextValueTaskAsync<TError>(
        this ValueTask<Result<TError>> valueTask,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return valueTask.IsCompletedSuccessfully
            ? ValueTask.FromResult(valueTask.Result.WithContext(context))
            : CoreAsync(valueTask, context);

        static async ValueTask<Result<ContextualError<TError>>> CoreAsync(ValueTask<Result<TError>> vt, string ctx) =>
            (await vt.ConfigureAwait(false)).WithContext(ctx);
    }

    /// <summary>Asynchronously prepends a context label onto an existing void-equivalent <see cref="ContextualError{TError}"/> via <see cref="ValueTask{TResult}"/>.</summary>
    public static ValueTask<Result<ContextualError<TError>>> WithContextValueTaskAsync<TError>(
        this ValueTask<Result<ContextualError<TError>>> valueTask,
        string context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        return valueTask.IsCompletedSuccessfully
            ? ValueTask.FromResult(valueTask.Result.WithContext(context))
            : CoreAsync(valueTask, context);

        static async ValueTask<Result<ContextualError<TError>>> CoreAsync(ValueTask<Result<ContextualError<TError>>> vt, string ctx) =>
            (await vt.ConfigureAwait(false)).WithContext(ctx);
    }
}
