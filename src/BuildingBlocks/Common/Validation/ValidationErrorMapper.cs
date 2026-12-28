using ErrorOr;
using FluentValidation.Results;

namespace CommerceFlow.Common.Validation;

public static class ValidationErrorMapper
{
    public static List<Error> Map(ValidationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.Errors
            .Select(failure => Error.Validation(
                code: failure.PropertyName,
                description: failure.ErrorMessage))
            .ToList();
    }
}
