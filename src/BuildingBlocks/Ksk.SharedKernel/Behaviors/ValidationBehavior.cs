using System.Reflection;
using FluentValidation;
using Ksk.SharedKernel.Results;
using MediatR;

namespace Ksk.SharedKernel.Behaviors;

/// <summary>
/// MediatR pipeline behavior that executes FluentValidation validators and maps failures to <see cref="Result"/>.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await next(cancellationToken);
        }

        var errorsByProperty = failures
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(
                group => string.IsNullOrWhiteSpace(group.Key) ? "request" : group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray(),
                StringComparer.Ordinal);

        var validationError = Error.Validation(
            "Validation.Failed",
            "Dữ liệu đầu vào không hợp lệ.",
            errorsByProperty);

        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)(object)Result.Failure(validationError);
        }

        if (typeof(TResponse).IsGenericType &&
            typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            var valueType = typeof(TResponse).GetGenericArguments()[0];
            var failureMethod = typeof(Result)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .First(method => method.Name == nameof(Result.Failure) && method.IsGenericMethodDefinition)
                .MakeGenericMethod(valueType);

            return (TResponse)failureMethod.Invoke(null, [validationError])!;
        }

        throw new ValidationException(failures);
    }
}
