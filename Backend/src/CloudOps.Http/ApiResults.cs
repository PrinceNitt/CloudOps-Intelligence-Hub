using CloudOps.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CloudOps.Http;

/// <summary>
/// Maps application service <see cref="Result"/> outcomes to HTTP <see cref="IResult"/>
/// responses using consistent HTTP status codes and RFC 7807 ProblemDetails.
/// </summary>
public static class ApiResults
{
    /// <summary>Maps a successful typed result to 200 OK.</summary>
    public static IResult Ok<T>(T value) => Results.Ok(value);

    /// <summary>Maps a successful create result to 201 Created with a Location header.</summary>
    public static IResult Created<T>(string location, T value) => Results.Created(location, value);

    /// <summary>Maps a successful state-transition result to 204 No Content.</summary>
    public static IResult NoContent() => Results.NoContent();

    /// <summary>
    /// Maps a failed result to a ProblemDetails response with the appropriate status code:
    /// 404 for NotFound errors, 409 for state-transition conflicts, 400 otherwise.
    /// </summary>
    public static IResult Problem(Error error, int statusCode)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(statusCode),
            Detail = error.Message,
            Type = $"https://api.cloudops.example/problems/{error.Code}",
        };
        problem.Extensions["code"] = error.Code;
        return Results.Problem(problem);
    }

    /// <summary>Maps a validation failure to 400 Bad Request ProblemDetails.</summary>
    public static IResult ValidationProblem(string title, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = title,
            Detail = detail,
            Type = "https://api.cloudops.example/problems/validation",
        };
        problem.Extensions["code"] = "Validation.Error";
        return Results.Problem(problem);
    }

    private static string GetTitle(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Validation error",
        StatusCodes.Status404NotFound => "Not found",
        StatusCodes.Status409Conflict => "Conflict",
        _ => "Error",
    };
}
