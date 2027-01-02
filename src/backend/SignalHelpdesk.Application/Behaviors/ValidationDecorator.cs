using FluentValidation;
using FluentValidation.Results;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Behaviors;

/// <summary>
/// Inner CQRS pipeline decorator that executes all registered FluentValidation validators in parallel
/// and short-circuits invalid requests with a structured <see cref="ValidationError"/> before hitting persistence.
/// </summary>
public static class ValidationDecorator
{
    public sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler,
        IEnumerable<IValidator<TCommand>> validators)
        : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var failures = await ValidateAsync(command, validators, cancellationToken);
            if (failures.Count == 0)
            {
                return await innerHandler.HandleAsync(command, cancellationToken);
            }

            return Result.Failure(CreateValidationError(failures));
        }
    }

    public sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        IEnumerable<IValidator<TCommand>> validators)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var failures = await ValidateAsync(command, validators, cancellationToken);
            if (failures.Count == 0)
            {
                return await innerHandler.HandleAsync(command, cancellationToken);
            }

            return Result.Failure<TResponse>(CreateValidationError(failures));
        }
    }

    public sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> innerHandler,
        IEnumerable<IValidator<TQuery>> validators)
        : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
        {
            var failures = await ValidateAsync(query, validators, cancellationToken);
            if (failures.Count == 0)
            {
                return await innerHandler.HandleAsync(query, cancellationToken);
            }

            return Result.Failure<TResponse>(CreateValidationError(failures));
        }
    }

    private static async Task<List<ValidationFailure>> ValidateAsync<TRequest>(
        TRequest request,
        IEnumerable<IValidator<TRequest>> validators,
        CancellationToken cancellationToken)
    {
        var validatorList = validators as IValidator<TRequest>[] ?? validators.ToArray();
        if (validatorList.Length == 0)
        {
            return [];
        }

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            validatorList.Select(v => v.ValidateAsync(context, cancellationToken)));

        return validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();
    }

    private static ValidationError CreateValidationError(IEnumerable<ValidationFailure> failures) =>
        new(failures
            .Select(f => Error.Validation(
                string.IsNullOrWhiteSpace(f.ErrorCode) ? f.PropertyName : f.ErrorCode,
                f.ErrorMessage))
            .ToArray());
}
