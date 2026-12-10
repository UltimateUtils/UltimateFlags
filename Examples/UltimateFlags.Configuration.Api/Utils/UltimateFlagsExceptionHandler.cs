using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using UltimateFlags.Abstraction.Exceptions;
using UltimateFlags.Abstraction.Exceptions.ClientFaults;

namespace UltimateFlags.Configuration.Api.Utils;

/// <summary>
///     Turns the library's exceptions into ProblemDetails responses with a matching status code: a ClientFault is the
///     caller's mistake (4xx), a ServerFault is ours (500). Any other exception is left to the default handling.
/// </summary>
internal sealed class UltimateFlagsExceptionHandler : IExceptionHandler
{
    private readonly ILogger<UltimateFlagsExceptionHandler> _logger;

    private readonly IProblemDetailsService _problemDetailsService;

    public UltimateFlagsExceptionHandler(
        ILogger<UltimateFlagsExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not UltimateFlagsExceptionBase ultimateFlagsException)
            return false;

        int statusCode = GetStatusCode(ultimateFlagsException);

        if (ultimateFlagsException is ServerFault)
        {
            _logger.LogError(exception, "{Reason} at {Area}", ultimateFlagsException.GetReason(), ultimateFlagsException.Area);
        }
        else
        {
            _logger.LogInformation("{Reason} at {Area}: {Message}", ultimateFlagsException.GetReason(), ultimateFlagsException.Area, exception.Message);
        }

        ProblemDetails problemDetails =
            new()
            {
                Status = statusCode,
                Title = ultimateFlagsException.GetReason(),
                // A server fault's message and inner exception may describe the database, so they stay in the log.
                Detail = ultimateFlagsException is ServerFault ? null : _GetMessage(exception),
            };

        if (ultimateFlagsException is ClientFault && ultimateFlagsException.Details is { Count: > 0 } details)
            problemDetails.Extensions["details"] = details;

        httpContext.Response.StatusCode = statusCode;

        return
            await _problemDetailsService.TryWriteAsync(
                new ProblemDetailsContext
                {
                    HttpContext = httpContext,
                    ProblemDetails = problemDetails,
                    Exception = exception,
                });
    }

    // Most of the library's exceptions are thrown without a message; .NET then makes one up from the type name, which
    // says no more than the title.
    private static string? _GetMessage(Exception exception)
    {
        return
            exception.Message == $"Exception of type '{exception.GetType().FullName}' was thrown."
                ? null
                : exception.Message;
    }

    internal static int GetStatusCode(UltimateFlagsExceptionBase exception)
    {
        return
            exception switch
            {
                FlagNotFound => StatusCodes.Status404NotFound,
                // The flag exists, but its state or a concurrent change does not allow the request.
                FlagDuplicateFound or ConcurrencyConflict or FlagDeleted or FlagNotDeleted => StatusCodes.Status409Conflict,
                // The configuration backend is read-only: its command methods are not available.
                NotSupported => StatusCodes.Status405MethodNotAllowed,
                // FlagParentNotFound, InvalidFlagName, InvalidPaginationInfo, InvalidTimeRange: the request itself is wrong.
                ClientFault => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError,
            };
    }
}
