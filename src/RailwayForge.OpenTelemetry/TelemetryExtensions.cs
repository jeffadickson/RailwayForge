using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Text;

namespace RailwayForge.OpenTelemetry;

/// <summary>
/// Built-in OpenTelemetry <see cref="Meter"/> and instrumentation helpers for RailwayForge operations.
/// Zero external dependencies: uses BCL <see cref="ActivitySource"/> and <see cref="Meter"/> directly.
/// </summary>
public static class RailwayTelemetry
{
    /// <summary>OpenTelemetry meter name emitted by RailwayForge (<c>"RailwayForge"</c>).</summary>
    public const string MeterName = "RailwayForge";

    private static string ResolveMeterVersion()
    {
        var asm = typeof(RailwayTelemetry).Assembly;
        var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            int plus = info.IndexOf('+');
            return plus > 0 ? info[..plus] : info;
        }
        return asm.GetName().Version?.ToString() ?? "1.0.0";
    }

    /// <summary>Shared <see cref="System.Diagnostics.Metrics.Meter"/> publishing RailwayForge counters and latency histograms.</summary>
    public static readonly Meter Meter = new(MeterName, ResolveMeterVersion());

    /// <summary>Total count of recorded RailwayForge result operations tagged by <c>operation</c> and <c>outcome</c>.</summary>
    public static readonly Counter<long> OperationsTotal =
        Meter.CreateCounter<long>("railway.results.total", "{operation}", "Total RailwayForge result operations.");

    /// <summary>Count of failed RailwayForge result operations tagged by <c>operation</c> and <c>error.code</c>.</summary>
    public static readonly Counter<long> ErrorsTotal =
        Meter.CreateCounter<long>("railway.results.errors", "{error}", "Failed RailwayForge result operations.");

    /// <summary>Duration histogram in milliseconds for traced RailwayForge operations.</summary>
    public static readonly Histogram<double> DurationMs =
        Meter.CreateHistogram<double>("railway.results.duration_ms", "ms", "Duration of traced RailwayForge operations.");

    private static bool IsTelemetryDisabled(ActivitySource source) =>
        !source.HasListeners() && !OperationsTotal.Enabled && !ErrorsTotal.Enabled && !DurationMs.Enabled;

    private static void RecordOk(string operationName, Activity? activity)
    {
        if (OperationsTotal.Enabled)
        {
            OperationsTotal.Add(1,
                new KeyValuePair<string, object?>("operation", operationName),
                new KeyValuePair<string, object?>("outcome", "ok"));
        }

        if (activity is { IsAllDataRequested: true })
            activity.SetTag("railway.outcome", "ok");
    }

    private static void RecordError<TError>(TError err, string operationName, Activity? activity)
    {
        bool needCounters = OperationsTotal.Enabled || ErrorsTotal.Enabled;
        bool needActivity = activity is { IsAllDataRequested: true };
        if (!needCounters && !needActivity) return;

        var (code, message, errorType) = ExtractErrorInfo(err, needActivity);

        if (OperationsTotal.Enabled)
        {
            OperationsTotal.Add(1,
                new KeyValuePair<string, object?>("operation", operationName),
                new KeyValuePair<string, object?>("outcome", "error"),
                new KeyValuePair<string, object?>("error.code", code));
        }

        if (ErrorsTotal.Enabled)
        {
            ErrorsTotal.Add(1,
                new KeyValuePair<string, object?>("operation", operationName),
                new KeyValuePair<string, object?>("error.code", code));
        }

        if (needActivity && activity is not null)
        {
            activity.SetStatus(ActivityStatusCode.Error, message);
            activity.SetTag("railway.outcome", "error");
            activity.SetTag("error.code", code);
            activity.SetTag("error.type", errorType);
            activity.SetTag("error.message", message);

            if (err is IContextualError ctx && ctx.HasContext)
            {
                activity.SetTag("error.context_chain", ctx.FormatContextTrail());
                activity.SetTag("error.context_depth", ctx.ContextDepth);

                var frames = ctx.ContextFrames;
                for (int i = frames.Count - 1; i >= 0; i--)
                {
                    var metadata = frames[i].Metadata;
                    for (int j = 0; j < metadata.Count; j++)
                    {
                        var meta = metadata[j];
                        activity.SetTag($"error.context.{meta.Key}", meta.Value);
                    }
                }
            }
        }
    }

    private static void RecordException(Exception ex, string operationName, Activity? activity)
    {
        bool needCounters = OperationsTotal.Enabled || ErrorsTotal.Enabled;
        bool needActivity = activity is { IsAllDataRequested: true };
        if (!needCounters && !needActivity) return;

        string exType = ex.GetType().Name;
        if (OperationsTotal.Enabled)
        {
            OperationsTotal.Add(1,
                new KeyValuePair<string, object?>("operation", operationName),
                new KeyValuePair<string, object?>("outcome", "exception"),
                new KeyValuePair<string, object?>("error.code", exType));
        }

        if (ErrorsTotal.Enabled)
        {
            ErrorsTotal.Add(1,
                new KeyValuePair<string, object?>("operation", operationName),
                new KeyValuePair<string, object?>("error.code", exType));
        }

        if (needActivity && activity is not null)
        {
            activity.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity.SetTag("railway.outcome", "exception");
            activity.SetTag("error.code", exType);
            activity.SetTag("error.type", exType);
            activity.SetTag("error.message", ex.Message);
            activity.AddException(ex);
        }
    }

    private static void RecordDuration(long startTimestamp, string operationName, string outcome)
    {
        DurationMs.Record(
            Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds,
            new KeyValuePair<string, object?>("operation", operationName),
            new KeyValuePair<string, object?>("outcome", outcome));
    }

    private static (string Code, string Message, string ErrorType) ExtractErrorInfo<TError>(TError err, bool needActivity)
    {
        if (err is IContextualError ctx)
        {
            var (causeCode, causeMsg, causeType) = ExtractErrorInfoObject(ctx.CauseObject, typeof(TError).Name, needActivity);
            string fullMsg = needActivity && ctx.HasContext ? ctx.FormatChain() : causeMsg;
            return (causeCode, fullMsg, causeType);
        }

        return ExtractErrorInfoObject(err, typeof(TError).Name, needActivity);
    }

    private static (string Code, string Message, string ErrorType) ExtractErrorInfoObject(object? err, string fallbackTypeName, bool needActivity)
    {
        while (err is IContextualError nestedCtx)
        {
            err = nestedCtx.CauseObject;
        }

        if (err is IForgeError fe)
        {
            string code = string.IsNullOrWhiteSpace(fe.Code) ? "unknown" : fe.Code;
            string msg = needActivity ? (fe.Message ?? string.Empty) : string.Empty;
            return (code, msg, needActivity ? err.GetType().Name : string.Empty);
        }

        if (err is IReadOnlyCollection<IForgeError> list)
        {
            if (list.Count == 0)
                return ("VALIDATION_MULTIPLE", needActivity ? "No error details" : string.Empty, needActivity ? err.GetType().Name : string.Empty);

            if (list.Count == 1)
            {
                using var enumerator = list.GetEnumerator();
                if (enumerator.MoveNext() && enumerator.Current is { } single)
                {
                    string code = string.IsNullOrWhiteSpace(single.Code) ? "unknown" : single.Code;
                    string msg = needActivity ? (single.Message ?? string.Empty) : string.Empty;
                    return (code, msg, needActivity ? single.GetType().Name : string.Empty);
                }
                return ("VALIDATION_MULTIPLE", needActivity ? "Multiple errors" : string.Empty, needActivity ? err.GetType().Name : string.Empty);
            }

            if (!needActivity)
                return ("VALIDATION_MULTIPLE", string.Empty, string.Empty);

            var sb = new StringBuilder();
            foreach (var item in list)
            {
                if (item is null) continue;
                string m = item.Message ?? string.Empty;
                if (m.Length == 0) continue;
                if (sb.Length > 0) sb.Append("; ");
                sb.Append(m);
            }
            string joined = sb.Length > 0 ? sb.ToString() : "Multiple errors";
            return ("VALIDATION_MULTIPLE", joined, err.GetType().Name);
        }

        string fallbackCode = err?.GetType().Name ?? fallbackTypeName;
        string fallbackMsg = needActivity ? (err?.ToString() ?? "error") : string.Empty;
        string fallbackType = needActivity ? fallbackCode : string.Empty;
        return (fallbackCode, fallbackMsg, fallbackType);
    }

    /// <summary>Records the outcome of a <see cref="Result{T, TError}"/> on the active span and meter.</summary>
    public static Result<T, TError> RecordTelemetry<T, TError>(
        this Result<T, TError> result,
        string operationName,
        Activity? activity = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        if (result.IsOk) RecordOk(operationName, activity);
        else if (result.TryGetError(out var err)) RecordError(err, operationName, activity);
        else throw new InvalidOperationException("Uninitialized default(Result<T, TError>) passed to RecordTelemetry.");
        return result;
    }

    /// <summary>Records the outcome of a void-equivalent <see cref="Result{TError}"/> on the active span and meter.</summary>
    public static Result<TError> RecordTelemetry<TError>(
        this Result<TError> result,
        string operationName,
        Activity? activity = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        if (result.IsOk) RecordOk(operationName, activity);
        else if (result.TryGetError(out var err)) RecordError(err, operationName, activity);
        else throw new InvalidOperationException("Uninitialized default(Result<TError>) passed to RecordTelemetry.");
        return result;
    }

    /// <summary>Wraps a synchronous result-producing operation in an OpenTelemetry span and duration histogram.</summary>
    public static Result<T, TError> Trace<T, TError>(
        this ActivitySource source,
        string operationName,
        Func<Result<T, TError>> work,
        ActivityKind kind = ActivityKind.Internal)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);

        if (IsTelemetryDisabled(source))
            return work();

        using var activity = source.StartActivity(operationName, kind);
        bool recordDuration = DurationMs.Enabled;
        long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
        string outcome = "error";
        try
        {
            var result = work().RecordTelemetry(operationName, activity);
            outcome = result.IsOk ? "ok" : "error";
            return result;
        }
        catch (Exception ex)
        {
            outcome = "exception";
            RecordException(ex, operationName, activity);
            throw;
        }
        finally
        {
            if (recordDuration)
                RecordDuration(start, operationName, outcome);
        }
    }

    /// <summary>Wraps a synchronous void-equivalent result operation in an OpenTelemetry span and duration histogram.</summary>
    public static Result<TError> Trace<TError>(
        this ActivitySource source,
        string operationName,
        Func<Result<TError>> work,
        ActivityKind kind = ActivityKind.Internal)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);

        if (IsTelemetryDisabled(source))
            return work();

        using var activity = source.StartActivity(operationName, kind);
        bool recordDuration = DurationMs.Enabled;
        long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
        string outcome = "error";
        try
        {
            var result = work().RecordTelemetry(operationName, activity);
            outcome = result.IsOk ? "ok" : "error";
            return result;
        }
        catch (Exception ex)
        {
            outcome = "exception";
            RecordException(ex, operationName, activity);
            throw;
        }
        finally
        {
            if (recordDuration)
                RecordDuration(start, operationName, outcome);
        }
    }

    /// <summary>Wraps an async result-producing operation in an OpenTelemetry span and duration histogram.</summary>
    public static Task<Result<T, TError>> TraceAsync<T, TError>(
        this ActivitySource source,
        string operationName,
        Func<Task<Result<T, TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<T, TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work();
        return CoreAsync(source, operationName, kind, work);

        static async Task<Result<T, TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<Task<Result<T, TError>>> work)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work().ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }

    /// <summary>Wraps a cancellation-aware async result-producing operation in an OpenTelemetry span and duration histogram.</summary>
    public static Task<Result<T, TError>> TraceAsync<T, TError>(
        this ActivitySource source,
        string operationName,
        Func<CancellationToken, Task<Result<T, TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<T, TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work(ct);
        return CoreAsync(source, operationName, kind, work, ct);

        static async Task<Result<T, TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<CancellationToken, Task<Result<T, TError>>> work,
            CancellationToken ct)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work(ct).ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }

    /// <summary>Wraps an async void-equivalent result operation in an OpenTelemetry span and duration histogram.</summary>
    public static Task<Result<TError>> TraceAsync<TError>(
        this ActivitySource source,
        string operationName,
        Func<Task<Result<TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work();
        return CoreAsync(source, operationName, kind, work);

        static async Task<Result<TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<Task<Result<TError>>> work)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work().ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }

    /// <summary>Wraps a cancellation-aware async void-equivalent result operation in an OpenTelemetry span and duration histogram.</summary>
    public static Task<Result<TError>> TraceAsync<TError>(
        this ActivitySource source,
        string operationName,
        Func<CancellationToken, Task<Result<TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return Task.FromCanceled<Result<TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work(ct);
        return CoreAsync(source, operationName, kind, work, ct);

        static async Task<Result<TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<CancellationToken, Task<Result<TError>>> work,
            CancellationToken ct)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work(ct).ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }

    /// <summary>Wraps a <see cref="ValueTask{TResult}"/> result-producing operation in an OpenTelemetry span and duration histogram.</summary>
    public static ValueTask<Result<T, TError>> TraceValueTaskAsync<T, TError>(
        this ActivitySource source,
        string operationName,
        Func<ValueTask<Result<T, TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return ValueTask.FromCanceled<Result<T, TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work();
        return CoreAsync(source, operationName, kind, work);

        static async ValueTask<Result<T, TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<ValueTask<Result<T, TError>>> work)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work().ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }

    /// <summary>Wraps a cancellation-aware <see cref="ValueTask{TResult}"/> result-producing operation in an OpenTelemetry span and duration histogram.</summary>
    public static ValueTask<Result<T, TError>> TraceValueTaskAsync<T, TError>(
        this ActivitySource source,
        string operationName,
        Func<CancellationToken, ValueTask<Result<T, TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return ValueTask.FromCanceled<Result<T, TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work(ct);
        return CoreAsync(source, operationName, kind, work, ct);

        static async ValueTask<Result<T, TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<CancellationToken, ValueTask<Result<T, TError>>> work,
            CancellationToken ct)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work(ct).ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }

    /// <summary>Wraps a void-equivalent <see cref="ValueTask{TResult}"/> result operation in an OpenTelemetry span and duration histogram.</summary>
    public static ValueTask<Result<TError>> TraceValueTaskAsync<TError>(
        this ActivitySource source,
        string operationName,
        Func<ValueTask<Result<TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return ValueTask.FromCanceled<Result<TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work();
        return CoreAsync(source, operationName, kind, work);

        static async ValueTask<Result<TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<ValueTask<Result<TError>>> work)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work().ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }

    /// <summary>Wraps a cancellation-aware void-equivalent <see cref="ValueTask{TResult}"/> result operation in an OpenTelemetry span and duration histogram.</summary>
    public static ValueTask<Result<TError>> TraceValueTaskAsync<TError>(
        this ActivitySource source,
        string operationName,
        Func<CancellationToken, ValueTask<Result<TError>>> work,
        ActivityKind kind = ActivityKind.Internal,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentNullException.ThrowIfNull(work);
        if (ct.IsCancellationRequested)
            return ValueTask.FromCanceled<Result<TError>>(ct);
        if (IsTelemetryDisabled(source))
            return work(ct);
        return CoreAsync(source, operationName, kind, work, ct);

        static async ValueTask<Result<TError>> CoreAsync(
            ActivitySource source,
            string operationName,
            ActivityKind kind,
            Func<CancellationToken, ValueTask<Result<TError>>> work,
            CancellationToken ct)
        {
            using var activity = source.StartActivity(operationName, kind);
            bool recordDuration = DurationMs.Enabled;
            long start = recordDuration ? Stopwatch.GetTimestamp() : 0;
            string outcome = "error";
            try
            {
                var result = (await work(ct).ConfigureAwait(false)).RecordTelemetry(operationName, activity);
                outcome = result.IsOk ? "ok" : "error";
                return result;
            }
            catch (Exception ex)
            {
                outcome = "exception";
                RecordException(ex, operationName, activity);
                throw;
            }
            finally
            {
                if (recordDuration)
                    RecordDuration(start, operationName, outcome);
            }
        }
    }
}
