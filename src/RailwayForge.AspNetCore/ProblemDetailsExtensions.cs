using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace RailwayForge.AspNetCore;

internal readonly record struct ProblemErrorItem(string Code, string Message);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ProblemErrorItem[]))]
[JsonSerializable(typeof(string[]))]
internal sealed partial class ProblemErrorJsonContext : JsonSerializerContext;

/// <summary>
/// Optional interface custom error types can implement for automatic RFC 9457 ProblemDetails conversion.
/// </summary>
public interface IHttpError : IForgeError
{
    /// <summary>HTTP status code emitted in the RFC 9457 ProblemDetails payload (100–599).</summary>
    int StatusCode { get; }

    /// <summary>Short, human-readable ProblemDetails title.</summary>
    string Title { get; }

    /// <summary>Optional URI reference identifying the problem type (RFC 9457 <c>type</c>).</summary>
    string? Type => null;

    /// <summary>Optional URI reference identifying the specific occurrence (RFC 9457 <c>instance</c>).</summary>
    string? Instance => null;

    /// <summary>Optional extension properties included in the ProblemDetails response.</summary>
    IDictionary<string, object?>? Extensions => null;
}

/// <summary>
/// Minimal API and RFC 9457 ProblemDetails adapters for <see cref="Result{T, TError}"/>,
/// <see cref="Result{TError}"/>, and <see cref="ForgeError"/>.
/// </summary>
public static class ProblemDetailsExtensions
{

    private static string? NormalizeOptionalUri(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsReservedProblemKey(string key) =>
        key.Equals("type", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("title", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("status", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("detail", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("instance", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("code", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("errors", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Exhaustive C# 15 switch mapping closed <see cref="ForgeError"/> cases to RFC 9457 ProblemDetails.
    /// Internal exception details on <see cref="ForgeError.Unexpected"/> are redacted by default unless
    /// <paramref name="includeExceptionDetails"/> is <see langword="true"/>.
    /// </summary>
    public static IResult ToProblemDetails(this ForgeError error, bool includeExceptionDetails = false)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error switch
        {
            ForgeError.Validation e => HttpResults.Problem(
                title: "Validation Error",
                detail: e.Message,
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?>(2) { ["code"] = e.Code, ["field"] = e.Field }),
            ForgeError.NotFound e => HttpResults.Problem(
                title: "Not Found",
                detail: e.Message,
                statusCode: StatusCodes.Status404NotFound,
                extensions: new Dictionary<string, object?>(3) { ["code"] = e.Code, ["resource"] = e.Resource, ["id"] = e.Id }),
            ForgeError.Conflict e => HttpResults.Problem(
                title: "Conflict",
                detail: e.Message,
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?>(2) { ["code"] = e.Code, ["target"] = e.Target }),
            ForgeError.Unauthorized e => HttpResults.Problem(
                title: "Unauthorized",
                detail: e.Message,
                statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?>(1) { ["code"] = e.Code }),
            ForgeError.Forbidden e => HttpResults.Problem(
                title: "Forbidden",
                detail: e.Message,
                statusCode: StatusCodes.Status403Forbidden,
                extensions: new Dictionary<string, object?>(2) { ["code"] = e.Code, ["operation"] = e.Operation }),
            ForgeError.Unavailable e => HttpResults.Problem(
                title: "Service Unavailable",
                detail: e.Message,
                statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?>(2) { ["code"] = e.Code, ["dependency"] = e.Dependency }),
            ForgeError.Unexpected e => HttpResults.Problem(
                title: "Internal Server Error",
                detail: includeExceptionDetails ? e.Message : "An unexpected error occurred.",
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: includeExceptionDetails && e.ExceptionType is not null
                    ? new Dictionary<string, object?>(2) { ["code"] = e.Code, ["exceptionType"] = e.ExceptionType }
                    : new Dictionary<string, object?>(1) { ["code"] = e.Code }),
        };
    }

    /// <summary>Converts a custom <see cref="IHttpError"/> into an RFC 9457 ProblemDetails <see cref="IResult"/>.</summary>
    public static IResult ToProblemDetails<TError>(this TError error)
        where TError : IHttpError
    {
        if (error is null) throw new ArgumentNullException(nameof(error));
        if (error.StatusCode is < 100 or > 599)
            throw new ArgumentOutOfRangeException(nameof(error), error.StatusCode, "HTTP status code must be between 100 and 599.");

        var sourceExt = error.Extensions;
        int capacity = sourceExt is not null ? sourceExt.Count + 1 : 1;
        var ext = new Dictionary<string, object?>(capacity)
        {
            ["code"] = string.IsNullOrWhiteSpace(error.Code) ? "ERROR" : error.Code,
        };

        if (sourceExt is Dictionary<string, object?> concreteDict)
        {
            foreach (var (k, v) in concreteDict)
            {
                if (string.IsNullOrWhiteSpace(k) || IsReservedProblemKey(k))
                    continue;
                ext[k] = v;
            }
        }
        else if (sourceExt is not null)
        {
            foreach (var (k, v) in sourceExt)
            {
                if (string.IsNullOrWhiteSpace(k) || IsReservedProblemKey(k))
                    continue;
                ext[k] = v;
            }
        }

        return HttpResults.Problem(
            title: error.Title,
            detail: error.Message,
            statusCode: error.StatusCode,
            type: NormalizeOptionalUri(error.Type),
            instance: NormalizeOptionalUri(error.Instance),
            extensions: ext);
    }

    /// <summary>Converts a non-empty list of <see cref="ForgeError"/> values into an aggregated RFC 9457 ProblemDetails <see cref="IResult"/>.</summary>
    public static IResult ToProblemDetails(
        this IReadOnlyList<ForgeError> errors,
        bool includeExceptionDetails = false) =>
        MapErrorList(errors, includeExceptionDetails);

    /// <summary>
    /// Converts a <see cref="ContextualError{ForgeError}"/> into an RFC 9457 ProblemDetails <see cref="IResult"/>.
    /// Internal operational breadcrumbs are redacted by default unless <paramref name="includeContextDetails"/> is <see langword="true"/>.
    /// </summary>
    public static IResult ToProblemDetails(
        this ContextualError<ForgeError> error,
        bool includeExceptionDetails = false,
        bool includeContextDetails = false)
    {
        ArgumentNullException.ThrowIfNull(error.Cause);
        if (!includeContextDetails || !error.HasContext)
            return error.Cause.ToProblemDetails(includeExceptionDetails);

        var frames = error.ContextFrames;
        var contextItems = new string[frames.Count];
        for (int i = 0; i < frames.Count; i++)
            contextItems[i] = frames[i].FormatFrame();

        var serializedContext = JsonSerializer.SerializeToElement(
            contextItems, ProblemErrorJsonContext.Default.StringArray);

        return error.Cause switch
        {
            ForgeError.Validation e => HttpResults.Problem(
                title: "Validation Error",
                detail: e.Message,
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?>(3) { ["code"] = e.Code, ["field"] = e.Field, ["context"] = serializedContext }),
            ForgeError.NotFound e => HttpResults.Problem(
                title: "Not Found",
                detail: e.Message,
                statusCode: StatusCodes.Status404NotFound,
                extensions: new Dictionary<string, object?>(4) { ["code"] = e.Code, ["resource"] = e.Resource, ["id"] = e.Id, ["context"] = serializedContext }),
            ForgeError.Conflict e => HttpResults.Problem(
                title: "Conflict",
                detail: e.Message,
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?>(3) { ["code"] = e.Code, ["target"] = e.Target, ["context"] = serializedContext }),
            ForgeError.Unauthorized e => HttpResults.Problem(
                title: "Unauthorized",
                detail: e.Message,
                statusCode: StatusCodes.Status401Unauthorized,
                extensions: new Dictionary<string, object?>(2) { ["code"] = e.Code, ["context"] = serializedContext }),
            ForgeError.Forbidden e => HttpResults.Problem(
                title: "Forbidden",
                detail: e.Message,
                statusCode: StatusCodes.Status403Forbidden,
                extensions: new Dictionary<string, object?>(3) { ["code"] = e.Code, ["operation"] = e.Operation, ["context"] = serializedContext }),
            ForgeError.Unavailable e => HttpResults.Problem(
                title: "Service Unavailable",
                detail: e.Message,
                statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?>(3) { ["code"] = e.Code, ["dependency"] = e.Dependency, ["context"] = serializedContext }),
            ForgeError.Unexpected e => HttpResults.Problem(
                title: "Internal Server Error",
                detail: includeExceptionDetails ? e.Message : "An unexpected error occurred.",
                statusCode: StatusCodes.Status500InternalServerError,
                extensions: includeExceptionDetails && e.ExceptionType is not null
                    ? new Dictionary<string, object?>(3) { ["code"] = e.Code, ["exceptionType"] = e.ExceptionType, ["context"] = serializedContext }
                    : new Dictionary<string, object?>(2) { ["code"] = e.Code, ["context"] = serializedContext }),
        };
    }

    /// <summary>
    /// Converts a <see cref="ContextualError{TError}"/> whose cause implements <see cref="IHttpError"/> into an RFC 9457 ProblemDetails <see cref="IResult"/>.
    /// Internal operational breadcrumbs are redacted by default unless <paramref name="includeContextDetails"/> is <see langword="true"/>.
    /// </summary>
    public static IResult ToProblemDetails<TError>(
        this ContextualError<TError> error,
        bool includeContextDetails = false)
        where TError : IHttpError
    {
        var cause = error.Cause;
        if (cause is null) throw new ArgumentNullException(nameof(error));
        if (!includeContextDetails || !error.HasContext)
            return cause.ToProblemDetails();

        if (cause.StatusCode is < 100 or > 599)
            throw new ArgumentOutOfRangeException(nameof(error), cause.StatusCode, "HTTP status code must be between 100 and 599.");

        var sourceExt = cause.Extensions;
        int capacity = (sourceExt is not null ? sourceExt.Count : 0) + 2;
        var ext = new Dictionary<string, object?>(capacity)
        {
            ["code"] = string.IsNullOrWhiteSpace(cause.Code) ? "ERROR" : cause.Code,
        };

        if (sourceExt is not null)
        {
            foreach (var (k, v) in sourceExt)
            {
                if (string.IsNullOrWhiteSpace(k) || IsReservedProblemKey(k))
                    continue;
                ext[k] = v;
            }
        }

        var frames = error.ContextFrames;
        var contextItems = new string[frames.Count];
        for (int i = 0; i < frames.Count; i++)
            contextItems[i] = frames[i].FormatFrame();

        ext["context"] = JsonSerializer.SerializeToElement(
            contextItems, ProblemErrorJsonContext.Default.StringArray);

        return HttpResults.Problem(
            title: cause.Title,
            detail: cause.Message,
            statusCode: cause.StatusCode,
            type: NormalizeOptionalUri(cause.Type),
            instance: NormalizeOptionalUri(cause.Instance),
            extensions: ext);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> carrying <see cref="ContextualError{ForgeError}"/> to HTTP 200 OK or ProblemDetails.</summary>
    public static IResult ToHttpResult<T>(
        this Result<T, ContextualError<ForgeError>> result,
        Func<T, IResult>? onOk = null,
        bool includeExceptionDetails = false,
        bool includeContextDetails = false)
    {
        if (result.TryGetValue(out var value, out var error))
            return onOk is not null ? onOk(value) : HttpResults.Ok(value);
        return error.ToProblemDetails(includeExceptionDetails, includeContextDetails);
    }

    /// <summary>Converts a void-equivalent <see cref="Result{TError}"/> carrying <see cref="ContextualError{ForgeError}"/> to HTTP 204 No Content or ProblemDetails.</summary>
    public static IResult ToHttpResult(
        this Result<ContextualError<ForgeError>> result,
        Func<IResult>? onOk = null,
        bool includeExceptionDetails = false,
        bool includeContextDetails = false)
    {
        if (result.TryGetValue(out _, out var error))
            return onOk is not null ? onOk() : HttpResults.NoContent();
        return error.ToProblemDetails(includeExceptionDetails, includeContextDetails);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> carrying <see cref="ContextualError{TError}"/> of <see cref="IHttpError"/> to HTTP 200 OK or ProblemDetails.</summary>
    public static IResult ToHttpResult<T, TError>(
        this Result<T, ContextualError<TError>> result,
        Func<T, IResult>? onOk = null,
        bool includeContextDetails = false)
        where TError : IHttpError
    {
        if (result.TryGetValue(out var value, out var error))
            return onOk is not null ? onOk(value) : HttpResults.Ok(value);
        return error.ToProblemDetails(includeContextDetails);
    }

    /// <summary>Converts a void-equivalent <see cref="Result{TError}"/> carrying <see cref="ContextualError{TError}"/> of <see cref="IHttpError"/> to HTTP 204 No Content or ProblemDetails.</summary>
    public static IResult ToHttpResult<TError>(
        this Result<ContextualError<TError>> result,
        Func<IResult>? onOk = null,
        bool includeContextDetails = false)
        where TError : IHttpError
    {
        if (result.TryGetValue(out _, out var error))
            return onOk is not null ? onOk() : HttpResults.NoContent();
        return error.ToProblemDetails(includeContextDetails);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> carrying <see cref="ContextualError{ForgeError}"/> to HTTP 201 Created or ProblemDetails.</summary>
    public static IResult ToCreatedHttpResult<T>(
        this Result<T, ContextualError<ForgeError>> result,
        Func<T, string> uriFactory,
        bool includeExceptionDetails = false,
        bool includeContextDetails = false)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return error.ToProblemDetails(includeExceptionDetails, includeContextDetails);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> carrying <see cref="ContextualError{ForgeError}"/> to HTTP 201 Created or ProblemDetails.</summary>
    public static IResult ToCreatedHttpResult<T>(
        this Result<T, ContextualError<ForgeError>> result,
        Func<T, Uri> uriFactory,
        bool includeExceptionDetails = false,
        bool includeContextDetails = false)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return error.ToProblemDetails(includeExceptionDetails, includeContextDetails);
    }

    /// <summary>Converts a <see cref="Result{T, ForgeError}"/> to an HTTP 200 OK (or custom <paramref name="onOk"/>) or ProblemDetails response.</summary>
    public static IResult ToHttpResult<T>(
        this Result<T, ForgeError> result, Func<T, IResult>? onOk = null, bool includeExceptionDetails = false)
    {
        if (result.TryGetValue(out var value, out var error))
            return onOk is not null ? onOk(value) : HttpResults.Ok(value);
        return error.ToProblemDetails(includeExceptionDetails);
    }

    /// <summary>Converts a void-equivalent <see cref="Result{ForgeError}"/> to HTTP 204 No Content (or custom <paramref name="onOk"/>) or ProblemDetails.</summary>
    public static IResult ToHttpResult(
        this Result<ForgeError> result, Func<IResult>? onOk = null, bool includeExceptionDetails = false)
    {
        if (result.TryGetValue(out _, out var error))
            return onOk is not null ? onOk() : HttpResults.NoContent();
        return error.ToProblemDetails(includeExceptionDetails);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> to an <see cref="IResult"/> using <paramref name="mapError"/> on failure.</summary>
    public static IResult ToHttpResult<T, TError>(
        this Result<T, TError> result,
        Func<TError, IResult> mapError,
        Func<T, IResult>? onOk = null)
    {
        ArgumentNullException.ThrowIfNull(mapError);
        if (result.TryGetValue(out var value, out var error))
            return onOk is not null ? onOk(value) : HttpResults.Ok(value);
        return mapError(error);
    }

    /// <summary>Converts a void-equivalent <see cref="Result{TError}"/> to HTTP 204 No Content (or <paramref name="onOk"/>) using <paramref name="mapError"/> on failure.</summary>
    public static IResult ToHttpResult<TError>(
        this Result<TError> result,
        Func<TError, IResult> mapError,
        Func<IResult>? onOk = null)
    {
        ArgumentNullException.ThrowIfNull(mapError);
        if (result.TryGetValue(out _, out var error))
            return onOk is not null ? onOk() : HttpResults.NoContent();
        return mapError(error);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> whose error implements <see cref="IHttpError"/> to an <see cref="IResult"/>.</summary>
    public static IResult ToHttpResult<T, TError>(
        this Result<T, TError> result,
        Func<T, IResult>? onOk = null)
        where TError : IHttpError
    {
        if (result.TryGetValue(out var value, out var error))
            return onOk is not null ? onOk(value) : HttpResults.Ok(value);
        return error.ToProblemDetails();
    }

    /// <summary>Converts a void-equivalent <see cref="Result{TError}"/> whose error implements <see cref="IHttpError"/> to HTTP 204 No Content (or <paramref name="onOk"/>) or ProblemDetails.</summary>
    public static IResult ToHttpResult<TError>(
        this Result<TError> result,
        Func<IResult>? onOk = null)
        where TError : IHttpError
    {
        if (result.TryGetValue(out _, out var error))
            return onOk is not null ? onOk() : HttpResults.NoContent();
        return error.ToProblemDetails();
    }

    /// <summary>Converts a multi-error <see cref="Result{T, TError}"/> to HTTP 200 OK or an aggregated RFC 9457 ProblemDetails response.</summary>
    public static IResult ToHttpResult<T>(
        this Result<T, IReadOnlyList<ForgeError>> result, Func<T, IResult>? onOk = null, bool includeExceptionDetails = false)
    {
        if (result.TryGetValue(out var value, out var errors))
            return onOk is not null ? onOk(value) : HttpResults.Ok(value);
        return MapErrorList(errors, includeExceptionDetails);
    }

    /// <summary>Converts a multi-error void-equivalent <see cref="Result{TError}"/> to HTTP 204 No Content or an aggregated RFC 9457 ProblemDetails response.</summary>
    public static IResult ToHttpResult(
        this Result<IReadOnlyList<ForgeError>> result, Func<IResult>? onOk = null, bool includeExceptionDetails = false)
    {
        if (result.TryGetValue(out _, out var errors))
            return onOk is not null ? onOk() : HttpResults.NoContent();
        return MapErrorList(errors, includeExceptionDetails);
    }

    /// <summary>Converts a <see cref="Result{T, ForgeError}"/> to HTTP 201 Created at <paramref name="uriFactory"/> or ProblemDetails.</summary>
    public static IResult ToCreatedHttpResult<T>(
        this Result<T, ForgeError> result, Func<T, string> uriFactory, bool includeExceptionDetails = false)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return error.ToProblemDetails(includeExceptionDetails);
    }

    /// <summary>Converts a <see cref="Result{T, ForgeError}"/> to HTTP 201 Created at <paramref name="uriFactory"/> or ProblemDetails.</summary>
    public static IResult ToCreatedHttpResult<T>(
        this Result<T, ForgeError> result, Func<T, Uri> uriFactory, bool includeExceptionDetails = false)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return error.ToProblemDetails(includeExceptionDetails);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> to HTTP 201 Created using <paramref name="mapError"/> on failure.</summary>
    public static IResult ToCreatedHttpResult<T, TError>(
        this Result<T, TError> result,
        Func<T, string> uriFactory,
        Func<TError, IResult> mapError)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        ArgumentNullException.ThrowIfNull(mapError);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return mapError(error);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> to HTTP 201 Created using <paramref name="mapError"/> on failure.</summary>
    public static IResult ToCreatedHttpResult<T, TError>(
        this Result<T, TError> result,
        Func<T, Uri> uriFactory,
        Func<TError, IResult> mapError)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        ArgumentNullException.ThrowIfNull(mapError);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return mapError(error);
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> whose error implements <see cref="IHttpError"/> to HTTP 201 Created or ProblemDetails.</summary>
    public static IResult ToCreatedHttpResult<T, TError>(
        this Result<T, TError> result,
        Func<T, string> uriFactory)
        where TError : IHttpError
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return error.ToProblemDetails();
    }

    /// <summary>Converts a <see cref="Result{T, TError}"/> whose error implements <see cref="IHttpError"/> to HTTP 201 Created or ProblemDetails.</summary>
    public static IResult ToCreatedHttpResult<T, TError>(
        this Result<T, TError> result,
        Func<T, Uri> uriFactory)
        where TError : IHttpError
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var error))
            return HttpResults.Created(uriFactory(value), value);
        return error.ToProblemDetails();
    }

    /// <summary>Converts a multi-error <see cref="Result{T, TError}"/> to HTTP 201 Created or an aggregated ProblemDetails response.</summary>
    public static IResult ToCreatedHttpResult<T>(
        this Result<T, IReadOnlyList<ForgeError>> result,
        Func<T, string> uriFactory,
        bool includeExceptionDetails = false)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var errors))
            return HttpResults.Created(uriFactory(value), value);
        return MapErrorList(errors, includeExceptionDetails);
    }

    /// <summary>Converts a multi-error <see cref="Result{T, TError}"/> to HTTP 201 Created or an aggregated ProblemDetails response.</summary>
    public static IResult ToCreatedHttpResult<T>(
        this Result<T, IReadOnlyList<ForgeError>> result,
        Func<T, Uri> uriFactory,
        bool includeExceptionDetails = false)
    {
        ArgumentNullException.ThrowIfNull(uriFactory);
        if (result.TryGetValue(out var value, out var errors))
            return HttpResults.Created(uriFactory(value), value);
        return MapErrorList(errors, includeExceptionDetails);
    }

    private static IResult MapErrorList(IReadOnlyList<ForgeError> errors, bool includeExceptionDetails)
    {
        if (errors is null || errors.Count == 0)
            throw new InvalidOperationException("Error list in Result cannot be null or empty.");

        if (errors.Count == 1)
        {
            var single = errors[0] ?? throw new InvalidOperationException("Error list in Result contains a null element.");
            return single.ToProblemDetails(includeExceptionDetails);
        }

        var items = new ProblemErrorItem[errors.Count];
        for (int i = 0; i < errors.Count; i++)
        {
            var err = errors[i] ?? throw new InvalidOperationException("Error list in Result contains a null element.");
            string msg = !includeExceptionDetails && err is ForgeError.Unexpected
                ? "An unexpected error occurred."
                : err.Message;
            items[i] = new ProblemErrorItem(err.Code, msg);
        }

        var serializedItems = JsonSerializer.SerializeToElement(
            items, ProblemErrorJsonContext.Default.ProblemErrorItemArray);

        return HttpResults.Problem(
            title: "One or more validation errors occurred.",
            detail: $"{errors.Count} errors occurred.",
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?>(2)
            {
                ["code"] = "VALIDATION_MULTIPLE",
                ["errors"] = serializedItems,
            });
    }
}
