using FluentValidation;
using FluentValidation.Results;
using FootyConnect.Application.Common.Results;

namespace FootyConnect.Application.Behaviors;

internal static class ValidationBehavior
{
    public static async Task<Error?> ValidateAsync(
        IServiceProvider provider,
        object command,
        CancellationToken cancellationToken)
    {
        foreach (object validator in ResolveValidators(provider, command.GetType()))
        {
            var validationResult = (ValidationResult)await ((dynamic)validator).ValidateAsync(
                (dynamic)command,
                cancellationToken);

            if (!validationResult.IsValid)
            {
                return CreateValidationError(validationResult);
            }
        }

        return null;
    }

    private static IEnumerable<object> ResolveValidators(IServiceProvider provider, Type commandType)
    {
        Type validatorType = typeof(IValidator<>).MakeGenericType(commandType);
        Type validatorCollectionType = typeof(IEnumerable<>).MakeGenericType(validatorType);

        return (IEnumerable<object>?)provider.GetService(validatorCollectionType) ?? [];
    }

    private static Error CreateValidationError(ValidationResult validationResult) =>
        new(
            ErrorType.ValidationError,
            string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage)));
}