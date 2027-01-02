using System.Diagnostics;
using Microsoft.Extensions.Logging;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Domain.Primitives;

namespace SignalHelpdesk.Application.Behaviors;

/// <summary>
/// Outermost CQRS pipeline decorator that opens an OpenTelemetry <see cref="Activity"/> span,
/// measures execution latency, and emits structured logs for every command and query.
/// </summary>
public static class LoggingDecorator
{
    public sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> innerHandler,
        ILogger<CommandBaseHandler<TCommand>> logger)
        : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var requestName = typeof(TCommand).Name;
            using var activity = ApplicationTelemetry.ActivitySource.StartActivity($"Command {requestName}");
            var stopwatch = Stopwatch.StartNew();

            logger.LogInformation("Executing command {CommandName}", requestName);
            var result = await innerHandler.HandleAsync(command, cancellationToken);
            stopwatch.Stop();

            if (result.IsSuccess)
            {
                activity?.SetStatus(ActivityStatusCode.Ok);
                logger.LogInformation(
                    "Completed command {CommandName} in {ElapsedMs} ms",
                    requestName,
                    stopwatch.ElapsedMilliseconds);
            }
            else
            {
                activity?.SetStatus(ActivityStatusCode.Error, result.Error.Code);
                logger.LogWarning(
                    "Command {CommandName} failed with {ErrorCode} in {ElapsedMs} ms",
                    requestName,
                    result.Error.Code,
                    stopwatch.ElapsedMilliseconds);
            }

            return result;
        }
    }

    public sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> innerHandler,
        ILogger<CommandHandler<TCommand, TResponse>> logger)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var requestName = typeof(TCommand).Name;
            using var activity = ApplicationTelemetry.ActivitySource.StartActivity($"Command {requestName}");
            var stopwatch = Stopwatch.StartNew();

            logger.LogInformation("Executing command {CommandName}", requestName);
            var result = await innerHandler.HandleAsync(command, cancellationToken);
            stopwatch.Stop();

            if (result.IsSuccess)
            {
                activity?.SetStatus(ActivityStatusCode.Ok);
                logger.LogInformation(
                    "Completed command {CommandName} in {ElapsedMs} ms",
                    requestName,
                    stopwatch.ElapsedMilliseconds);
            }
            else
            {
                activity?.SetStatus(ActivityStatusCode.Error, result.Error.Code);
                logger.LogWarning(
                    "Command {CommandName} failed with {ErrorCode} in {ElapsedMs} ms",
                    requestName,
                    result.Error.Code,
                    stopwatch.ElapsedMilliseconds);
            }

            return result;
        }
    }

    public sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> innerHandler,
        ILogger<QueryHandler<TQuery, TResponse>> logger)
        : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
        {
            var requestName = typeof(TQuery).Name;
            using var activity = ApplicationTelemetry.ActivitySource.StartActivity($"Query {requestName}");
            var stopwatch = Stopwatch.StartNew();

            logger.LogDebug("Executing query {QueryName}", requestName);
            var result = await innerHandler.HandleAsync(query, cancellationToken);
            stopwatch.Stop();

            if (result.IsSuccess)
            {
                activity?.SetStatus(ActivityStatusCode.Ok);
                logger.LogDebug(
                    "Completed query {QueryName} in {ElapsedMs} ms",
                    requestName,
                    stopwatch.ElapsedMilliseconds);
            }
            else
            {
                activity?.SetStatus(ActivityStatusCode.Error, result.Error.Code);
                logger.LogWarning(
                    "Query {QueryName} failed with {ErrorCode} in {ElapsedMs} ms",
                    requestName,
                    result.Error.Code,
                    stopwatch.ElapsedMilliseconds);
            }

            return result;
        }
    }
}
