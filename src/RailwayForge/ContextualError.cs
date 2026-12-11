using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace RailwayForge;

/// <summary>
/// Structured key-value diagnostic metadata attached to an <see cref="ErrorContextFrame"/>.
/// Uses string keys and values for zero-reflection NativeAOT/Trimming compatibility and structural equality.
/// </summary>
public readonly record struct ErrorMetadata
{
    /// <summary>Metadata key (for example, <c>"uart"</c>, <c>"reg"</c>, or <c>"row"</c>).</summary>
    public string Key { get; }

    /// <summary>Formatted metadata value.</summary>
    public string Value { get; }

    /// <summary>Creates a new <see cref="ErrorMetadata"/> entry.</summary>
    public ErrorMetadata(string key, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);
        Key = key;
        Value = value;
    }

    /// <summary>Creates an <see cref="ErrorMetadata"/> entry from a string key and value.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ErrorMetadata Create(string key, string value) => new(key, value);

    /// <summary>Creates an <see cref="ErrorMetadata"/> entry by formatting <paramref name="value"/> using invariant culture.</summary>
    public static ErrorMetadata Of<T>(string key, T value)
    {
        string formatted = value switch
        {
            null => "null",
            string s => s,
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty,
        };
        return new ErrorMetadata(key, formatted);
    }

    /// <summary>Implicitly converts a <c>(Key, Value)</c> string tuple into <see cref="ErrorMetadata"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator ErrorMetadata((string Key, string Value) pair) => new(pair.Key, pair.Value);

    /// <inheritdoc />
    public override string ToString() => $"{Key}={Value}";
}

/// <summary>
/// Immutable context frame attached as an error bubbles up through pipeline or subsystem layers.
/// </summary>
public sealed class ErrorContextFrame : IEquatable<ErrorContextFrame>
{
    private readonly ErrorMetadata[] _metadata;

    internal ErrorContextFrame(
        string context,
        ErrorMetadata[] metadata,
        ErrorContextFrame? next,
        object? innerCause)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(context);
        Context = context;
        _metadata = metadata;
        Next = next;
        InnerCause = innerCause;
    }

    /// <summary>Human-readable operation or layer label (for example, <c>"init uart0"</c> or <c>"load batch"</c>).</summary>
    public string Context { get; }

    /// <summary>Optional structured key-value metadata attached to this frame.</summary>
    public IReadOnlyList<ErrorMetadata> Metadata => _metadata;

    /// <summary>Next (inner) frame in the immutable context trail, or <see langword="null"/> at the bottom.</summary>
    internal ErrorContextFrame? Next { get; }

    /// <summary>Optional lower-layer typed cause preserved when crossing error domains via <c>WrapCause</c>.</summary>
    internal object? InnerCause { get; }

    /// <summary>Formats this frame as <c>context</c> or <c>context [k1=v1, k2=v2]</c>.</summary>
    public string FormatFrame()
    {
        if (_metadata.Length == 0)
            return Context;

        var sb = new StringBuilder(Context.Length + (_metadata.Length * 12) + 4);
        AppendFormatted(sb);
        return sb.ToString();
    }

    internal void AppendFormatted(StringBuilder sb)
    {
        sb.Append(Context);
        if (_metadata.Length == 0)
            return;

        sb.Append(" [");
        for (int i = 0; i < _metadata.Length; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(_metadata[i].Key);
            sb.Append('=');
            sb.Append(_metadata[i].Value);
        }
        sb.Append(']');
    }

    /// <inheritdoc />
    public bool Equals(ErrorContextFrame? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is null) return false;

        ErrorContextFrame? a = this;
        ErrorContextFrame? b = other;
        while (a is not null && b is not null)
        {
            if (ReferenceEquals(a, b)) return true;
            if (!string.Equals(a.Context, b.Context, StringComparison.Ordinal)) return false;
            if (!Equals(a.InnerCause, b.InnerCause)) return false;
            if (a._metadata.Length != b._metadata.Length) return false;
            for (int i = 0; i < a._metadata.Length; i++)
            {
                if (a._metadata[i] != b._metadata[i]) return false;
            }
            a = a.Next;
            b = b.Next;
        }
        return a is null && b is null;
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is ErrorContextFrame other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hc = new HashCode();
        for (var cur = this; cur is not null; cur = cur.Next)
        {
            hc.Add(cur.Context, StringComparer.Ordinal);
            hc.Add(cur.InnerCause);
            for (int i = 0; i < cur._metadata.Length; i++)
            {
                hc.Add(cur._metadata[i]);
            }
        }
        return hc.ToHashCode();
    }

    /// <inheritdoc />
    public override string ToString() => FormatFrame();
}

/// <summary>
/// Non-generic read-only view of a <see cref="ContextualError{TError}"/> enabling AOT-safe
/// telemetry and HTTP boundary adapters to unwrap the typed cause and inspect breadcrumbs.
/// </summary>
public interface IContextualError
{
    /// <summary>The immediate typed cause value.</summary>
    object? CauseObject { get; }

    /// <summary>The deepest preserved cause in the chain (equals <see cref="CauseObject"/> unless <c>WrapCause</c> was used).</summary>
    object? RootCauseObject { get; }

    /// <summary>True when at least one context frame has been attached.</summary>
    bool HasContext { get; }

    /// <summary>Number of context frames attached from outermost to innermost.</summary>
    int ContextDepth { get; }

    /// <summary>Ordered context frames from outermost to innermost.</summary>
    IReadOnlyList<ErrorContextFrame> ContextFrames { get; }

    /// <summary>Formats only the context breadcrumb trail (empty string when no frames are attached).</summary>
    string FormatContextTrail(string separator = " -> ");

    /// <summary>Formats the full diagnostic chain from outermost context to typed cause and any inner causes.</summary>
    string FormatChain(string separator = ": ");

    /// <summary>Enumerates the immediate cause followed by any preserved inner causes across domain translations.</summary>
    IEnumerable<object> EnumerateCauses();
}

/// <summary>
/// Orthogonal contextual error wrapper pairing a strongly-typed <typeparamref name="TError"/> cause
/// with an immutable breadcrumb trail of <see cref="ErrorContextFrame"/>s and optional preserved inner causes.
/// <para>
/// Preserves zero heap allocations on unwrapped errors (<see cref="HasContext"/> is <see langword="false"/>)
/// and on the <c>Ok</c> path of <see cref="Result{T, TError}"/>, while allowing exhaustive <c>switch</c>
/// matching on <see cref="Cause"/> and Go-style root-cause inspection via <see cref="HasCause{TCause}(TCause)"/>
/// and <see cref="TryFindCause{TCause}(out TCause)"/>.
/// </para>
/// </summary>
public readonly struct ContextualError<TError> : IContextualError, IEquatable<ContextualError<TError>>
{
    private readonly TError _cause;
    private readonly ErrorContextFrame? _head;

    /// <summary>Creates a contextual error wrapping <paramref name="cause"/> with zero context frames (zero heap allocation).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ContextualError(TError cause)
    {
        _cause = cause;
        _head = null;
    }

    /// <summary>Creates a contextual error wrapping <paramref name="cause"/> with a single context frame.</summary>
    public ContextualError(TError cause, string context)
    {
        _cause = cause;
        _head = new ErrorContextFrame(context, [], next: null, innerCause: null);
    }

    /// <summary>Creates a contextual error wrapping <paramref name="cause"/> with a single context frame and structured metadata.</summary>
    public ContextualError(TError cause, string context, params ReadOnlySpan<ErrorMetadata> metadata)
    {
        _cause = cause;
        _head = new ErrorContextFrame(
            context,
            metadata.Length == 0 ? [] : metadata.ToArray(),
            next: null,
            innerCause: null);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ContextualError(TError cause, ErrorContextFrame? head)
    {
        _cause = cause;
        _head = head;
    }

    /// <summary>The strongly-typed cause suitable for exhaustive <c>switch</c> matching.</summary>
    public TError Cause
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _cause;
    }

    /// <inheritdoc />
    public object? CauseObject => _cause;

    /// <inheritdoc />
    public object? RootCauseObject
    {
        get
        {
            object? root = _cause;
            for (var cur = _head; cur is not null; cur = cur.Next)
            {
                if (cur.InnerCause is not null)
                    root = cur.InnerCause;
            }
            return root;
        }
    }

    /// <inheritdoc />
    public bool HasContext
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _head is not null;
    }

    /// <inheritdoc />
    public int ContextDepth
    {
        get
        {
            int count = 0;
            for (var cur = _head; cur is not null; cur = cur.Next)
                count++;
            return count;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ErrorContextFrame> ContextFrames
    {
        get
        {
            if (_head is null) return [];
            int count = ContextDepth;
            var frames = new ErrorContextFrame[count];
            int idx = 0;
            for (var cur = _head; cur is not null; cur = cur.Next)
                frames[idx++] = cur;
            return frames;
        }
    }

    /// <summary>Prepends a new context frame while preserving the exact typed <see cref="Cause"/>.</summary>
    public ContextualError<TError> Wrap(string context) =>
        new(_cause, new ErrorContextFrame(context, [], _head, innerCause: null));

    /// <summary>Prepends a new context frame with structured metadata while preserving the exact typed <see cref="Cause"/>.</summary>
    public ContextualError<TError> Wrap(string context, params ReadOnlySpan<ErrorMetadata> metadata) =>
        new(_cause, new ErrorContextFrame(
            context,
            metadata.Length == 0 ? [] : metadata.ToArray(),
            _head,
            innerCause: null));

    /// <summary>
    /// Translates this error into a higher-layer <typeparamref name="TNewError"/> while attaching
    /// <paramref name="context"/> and preserving both the existing context trail and the prior <see cref="Cause"/>
    /// for Go-style <see cref="HasCause{TCause}(TCause)"/> / <see cref="TryFindCause{TCause}(out TCause)"/> matching.
    /// </summary>
    public ContextualError<TNewError> WrapCause<TNewError>(TNewError outerCause, string context) =>
        new(outerCause, new ErrorContextFrame(context, [], _head, innerCause: _cause));

    /// <summary>
    /// Translates this error into a higher-layer <typeparamref name="TNewError"/> with structured metadata,
    /// preserving the existing context trail and prior <see cref="Cause"/>.
    /// </summary>
    public ContextualError<TNewError> WrapCause<TNewError>(
        TNewError outerCause,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata) =>
        new(outerCause, new ErrorContextFrame(
            context,
            metadata.Length == 0 ? [] : metadata.ToArray(),
            _head,
            innerCause: _cause));

    /// <summary>
    /// Returns <see langword="true"/> when <see cref="Cause"/> or any preserved inner cause equals <paramref name="expected"/>
    /// (Go <c>errors.Is</c> equivalent).
    /// </summary>
    public bool HasCause<TCause>(TCause expected)
    {
        if (_cause is TCause direct && EqualityComparer<TCause>.Default.Equals(direct, expected))
            return true;

        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            if (cur.InnerCause is TCause inner && EqualityComparer<TCause>.Default.Equals(inner, expected))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <see cref="Cause"/> or any preserved inner cause of type
    /// <typeparamref name="TCause"/> satisfies <paramref name="predicate"/>.
    /// </summary>
    public bool HasCause<TCause>(Func<TCause, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        if (_cause is TCause direct && predicate(direct))
            return true;

        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            if (cur.InnerCause is TCause inner && predicate(inner))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Finds the outermost cause in the chain matching <typeparamref name="TCause"/> (Go <c>errors.As</c> equivalent).
    /// </summary>
    public bool TryFindCause<TCause>([MaybeNullWhen(false)] out TCause cause)
    {
        if (_cause is TCause direct)
        {
            cause = direct;
            return true;
        }

        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            if (cur.InnerCause is TCause inner)
            {
                cause = inner;
                return true;
            }
        }

        cause = default;
        return false;
    }

    /// <summary>
    /// Finds the deepest (root) cause in the chain matching <typeparamref name="TCause"/>.
    /// </summary>
    public bool TryFindRootCause<TCause>([MaybeNullWhen(false)] out TCause cause)
    {
        bool found = false;
        TCause? match = default;

        if (_cause is TCause direct)
        {
            found = true;
            match = direct;
        }

        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            if (cur.InnerCause is TCause inner)
            {
                found = true;
                match = inner;
            }
        }

        if (found)
        {
            cause = match!;
            return true;
        }

        cause = default;
        return false;
    }

    /// <inheritdoc />
    public IEnumerable<object> EnumerateCauses()
    {
        if (_cause is not null)
            yield return _cause;

        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            if (cur.InnerCause is not null)
                yield return cur.InnerCause;
        }
    }

    /// <inheritdoc />
    public string FormatContextTrail(string separator = " -> ")
    {
        ArgumentNullException.ThrowIfNull(separator);
        if (_head is null) return string.Empty;

        var sb = new StringBuilder();
        bool first = true;
        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            if (!first) sb.Append(separator);
            first = false;
            cur.AppendFormatted(sb);
        }
        return sb.ToString();
    }

    /// <inheritdoc />
    public string FormatChain(string separator = ": ")
    {
        ArgumentNullException.ThrowIfNull(separator);

        var sb = new StringBuilder();
        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            cur.AppendFormatted(sb);
            sb.Append(separator);
        }

        AppendCauseSummary(sb, _cause);

        bool hasInner = false;
        for (var cur = _head; cur is not null; cur = cur.Next)
        {
            if (cur.InnerCause is null) continue;
            if (!hasInner)
            {
                sb.Append(" (caused by: ");
                hasInner = true;
            }
            else
            {
                sb.Append(" -> ");
            }
            AppendCauseSummary(sb, cur.InnerCause);
        }
        if (hasInner)
            sb.Append(')');

        return sb.ToString();
    }

    private static void AppendCauseSummary(StringBuilder sb, object? cause)
    {
        if (cause is null)
        {
            sb.Append("null");
            return;
        }

        if (cause is IForgeError fe)
        {
            sb.Append('[');
            sb.Append(fe.Code);
            sb.Append("] ");
            sb.Append(fe.Message);
            return;
        }

        sb.Append(cause.ToString() ?? cause.GetType().Name);
    }

    /// <summary>Implicitly lifts a bare <typeparamref name="TError"/> into an unwrapped <see cref="ContextualError{TError}"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static implicit operator ContextualError<TError>(TError cause) => new(cause);

    /// <inheritdoc />
    public bool Equals(ContextualError<TError> other) =>
        EqualityComparer<TError>.Default.Equals(_cause, other._cause) &&
        Equals(_head, other._head);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is ContextualError<TError> other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(_cause, _head);

    /// <summary>Returns <see langword="true"/> when two contextual errors carry equal causes and identical context chains.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(ContextualError<TError> left, ContextualError<TError> right) => left.Equals(right);

    /// <summary>Returns <see langword="true"/> when two contextual errors differ in cause or context chain.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator !=(ContextualError<TError> left, ContextualError<TError> right) => !left.Equals(right);

    /// <inheritdoc />
    public override string ToString() => FormatChain();
}

/// <summary>
/// Convenience factory methods for constructing and wrapping <see cref="ContextualError{TError}"/> values
/// without accidentally nesting <c>ContextualError&lt;ContextualError&lt;TError&gt;&gt;</c>.
/// </summary>
public static class ContextualError
{
    /// <summary>Lifts <paramref name="cause"/> into an unwrapped <see cref="ContextualError{TError}"/> (zero heap allocation).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ContextualError<TError> From<TError>(TError cause) => new(cause);

    /// <summary>Wraps <paramref name="cause"/> with a context frame.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ContextualError<TError> Wrap<TError>(TError cause, string context) => new(cause, context);

    /// <summary>Wraps <paramref name="cause"/> with a context frame and structured metadata.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ContextualError<TError> Wrap<TError>(
        TError cause,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata) => new(cause, context, metadata);

    /// <summary>Prepends a context frame to an existing <see cref="ContextualError{TError}"/> without double-wrapping.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ContextualError<TError> Wrap<TError>(ContextualError<TError> error, string context) =>
        error.Wrap(context);

    /// <summary>Prepends a context frame with metadata to an existing <see cref="ContextualError{TError}"/> without double-wrapping.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ContextualError<TError> Wrap<TError>(
        ContextualError<TError> error,
        string context,
        params ReadOnlySpan<ErrorMetadata> metadata) =>
        error.Wrap(context, metadata);
}
