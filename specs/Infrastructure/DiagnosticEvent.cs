namespace WebAppTest.Specs.Infrastructure;

/// <summary>What the browser reported while a test was running.</summary>
public enum DiagnosticKind
{
    /// <summary>An HTTP response with status >= 400.</summary>
    HttpError,

    /// <summary>A request that never got a response (connection reset, CORS, DNS, ...).</summary>
    RequestFailed,

    /// <summary>An uncaught JavaScript exception in the page.</summary>
    PageError,

    ConsoleError,
    ConsoleWarning
}

/// <param name="Status">HTTP status for <see cref="DiagnosticKind.HttpError"/>, otherwise null.</param>
public sealed record DiagnosticEvent(
    DateTime Time,
    DiagnosticKind Kind,
    string Message,
    string? Method = null,
    string? Url = null,
    int? Status = null)
{
    public override string ToString() => Kind switch
    {
        DiagnosticKind.HttpError => $"{Time:HH:mm:ss.fff} {Status} {Method} {Url}",
        DiagnosticKind.RequestFailed => $"{Time:HH:mm:ss.fff} FAILED {Method} {Url} — {Message}",
        DiagnosticKind.PageError => $"{Time:HH:mm:ss.fff} [uncaught] {Message}",
        DiagnosticKind.ConsoleError => $"{Time:HH:mm:ss.fff} [error] {Message}",
        _ => $"{Time:HH:mm:ss.fff} [warning] {Message}"
    };
}
