using System.Diagnostics;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SignalHelpdesk.Application;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Behaviors;
using SignalHelpdesk.Domain.Primitives;
using SignalHelpdesk.Infrastructure.Messaging;
using Xunit;

namespace SignalHelpdesk.UnitTests;

public sealed class CqrsPipelineTests
{
    public sealed record CreateSampleTicketCommand(string Title) : ICommand<Guid>;

    internal sealed class CreateSampleTicketValidator : AbstractValidator<CreateSampleTicketCommand>
    {
        public CreateSampleTicketValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty()
                .WithErrorCode("Ticket.TitleRequired")
                .WithMessage("Title is required.")
                .MinimumLength(5)
                .WithErrorCode("Ticket.TitleTooShort")
                .WithMessage("Title must be at least 5 characters.");
        }
    }

    internal sealed class CreateSampleTicketCommandHandler : ICommandHandler<CreateSampleTicketCommand, Guid>
    {
        public Task<Result<Guid>> HandleAsync(
            CreateSampleTicketCommand command,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success(Guid.NewGuid()));
    }

    public sealed record SampleTicketCreatedDomainEvent(Guid TicketId, DateTimeOffset OccurredOnUtc) : IDomainEvent;

    public sealed class EventSink
    {
        public List<Guid> ReceivedTicketIds { get; } = [];
    }

    internal sealed class FirstSampleEventHandler(EventSink sink)
        : IDomainEventHandler<SampleTicketCreatedDomainEvent>
    {
        public Task HandleAsync(SampleTicketCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            sink.ReceivedTicketIds.Add(domainEvent.TicketId);
            return Task.CompletedTask;
        }
    }

    internal sealed class SecondSampleEventHandler(EventSink sink)
        : IDomainEventHandler<SampleTicketCreatedDomainEvent>
    {
        public Task HandleAsync(SampleTicketCreatedDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            sink.ReceivedTicketIds.Add(domainEvent.TicketId);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CommandPipeline_WhenValidationFails_ShouldReturnValidationErrorWithoutCallingHandler()
    {
        using var provider = BuildTestProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<CreateSampleTicketCommand, Guid>>();

        var result = await handler.HandleAsync(new CreateSampleTicketCommand("Hi"));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<ValidationError>();
        var validationError = (ValidationError)result.Error;
        validationError.Errors.Should().ContainSingle(e => e.Code == "Ticket.TitleTooShort");
    }

    [Fact]
    public async Task CommandPipeline_WhenValid_ShouldExecuteHandlerAndEmitTelemetryActivity()
    {
        var recordedActivities = new List<string>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ApplicationTelemetry.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
            ActivityStopped = activity => recordedActivities.Add(activity.OperationName)
        };
        ActivitySource.AddActivityListener(listener);

        using var provider = BuildTestProvider();
        using var scope = provider.CreateScope();

        var handler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<CreateSampleTicketCommand, Guid>>();

        var result = await handler.HandleAsync(new CreateSampleTicketCommand("Database latency spike in production"));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
        recordedActivities.Should().Contain("Command CreateSampleTicketCommand");
    }

    [Fact]
    public async Task DomainEventDispatcher_ShouldInvokeAllRegisteredHandlersForEvent()
    {
        using var provider = BuildTestProvider();
        using var scope = provider.CreateScope();

        var dispatcher = scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>();
        var sink = scope.ServiceProvider.GetRequiredService<EventSink>();
        var ticketId = Guid.NewGuid();

        await dispatcher.DispatchAsync([new SampleTicketCreatedDomainEvent(ticketId, DateTimeOffset.UtcNow)]);

        sink.ReceivedTicketIds.Should().HaveCount(2).And.OnlyContain(id => id == ticketId);
    }

    private static ServiceProvider BuildTestProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<EventSink>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddApplication();
        services.AddApplicationFromAssembly(typeof(CqrsPipelineTests).Assembly);
        return services.BuildServiceProvider();
    }
}
