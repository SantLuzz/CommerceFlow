using ErrorOr;
using Microsoft.AspNetCore.Http;

namespace CommerceFlow.Common.Http;

public static class ErrorOrHttpMapper
{
    public static IResult ToHttpResult(List<Error> errors)
    {
        if (errors.All(error => error.Type == ErrorType.Validation))
        {
            var validationErrors = errors
                .GroupBy(error => error.Code)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
            return Results.ValidationProblem(validationErrors);
        }

        if (errors.Any(error => error.Type == ErrorType.NotFound))
        {
            var notFound = errors.First(error => error.Type == ErrorType.NotFound);
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Resource not found", detail: notFound.Description);
        }

        if (errors.Any(error => error.Type == ErrorType.Conflict))
        {
            var conflict = errors.First(error => error.Type == ErrorType.Conflict);
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: conflict.Description);
        }

        return Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Unexpected error");
    }
}
