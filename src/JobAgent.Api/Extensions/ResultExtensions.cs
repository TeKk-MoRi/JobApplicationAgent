using JobAgent.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace JobAgent.Api.Extensions;

public static class ResultExtensions
{
    public static ProblemDetails MapToProblemDetails(this Result result)
    {
        var status = result.Error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

        return new ProblemDetails
        {
            Status = status,
            Title = GetTitle(result.Error.Type),
            Detail = result.Error.Message,
            Type = GetTypeUri(result.Error.Type),
            Extensions =
            {
                ["errorCode"] = result.Error.Code
            }
        };
    }

    private static string GetTitle(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.Validation => "Validation error",
            ErrorType.NotFound => "Resource not found",
            ErrorType.Conflict => "Conflict",
            ErrorType.Unauthorized => "Unauthorized",
            ErrorType.Forbidden => "Forbidden",
            _ => "Server error"
        };

    private static string GetTypeUri(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.Validation => "https://httpstatuses.com/400",
            ErrorType.Unauthorized => "https://httpstatuses.com/401",
            ErrorType.Forbidden => "https://httpstatuses.com/403",
            ErrorType.NotFound => "https://httpstatuses.com/404",
            ErrorType.Conflict => "https://httpstatuses.com/409",
            _ => "https://httpstatuses.com/500"
        };
}
