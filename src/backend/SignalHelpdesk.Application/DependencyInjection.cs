using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SignalHelpdesk.Application.Abstractions.Messaging;
using SignalHelpdesk.Application.Behaviors;

namespace SignalHelpdesk.Application;

/// <summary>
/// Registers the zero-dependency Custom CQRS pipeline (no MediatR).
/// Scans the Application assembly to register all command/query/domain-event handlers and wraps each
/// command/query handler in a deterministic decorator chain: LoggingDecorator -> ValidationDecorator -> Handler.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddApplicationFromAssembly(typeof(DependencyInjection).Assembly);

    public static IServiceCollection AddApplicationFromAssembly(
        this IServiceCollection services,
        Assembly assembly)
    {
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        var concreteTypes = assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && !IsDecoratorType(t))
            .ToArray();

        foreach (var implementationType in concreteTypes)
        {
            foreach (var serviceInterface in implementationType.GetInterfaces().Where(i => i.IsGenericType))
            {
                var genericDef = serviceInterface.GetGenericTypeDefinition();
                var genericArgs = serviceInterface.GetGenericArguments();

                if (genericDef == typeof(ICommandHandler<>))
                {
                    RegisterDecoratedHandler(
                        services,
                        serviceInterface,
                        implementationType,
                        typeof(ValidationDecorator.CommandBaseHandler<>).MakeGenericType(genericArgs),
                        typeof(LoggingDecorator.CommandBaseHandler<>).MakeGenericType(genericArgs));
                }
                else if (genericDef == typeof(ICommandHandler<,>))
                {
                    RegisterDecoratedHandler(
                        services,
                        serviceInterface,
                        implementationType,
                        typeof(ValidationDecorator.CommandHandler<,>).MakeGenericType(genericArgs),
                        typeof(LoggingDecorator.CommandHandler<,>).MakeGenericType(genericArgs));
                }
                else if (genericDef == typeof(IQueryHandler<,>))
                {
                    RegisterDecoratedHandler(
                        services,
                        serviceInterface,
                        implementationType,
                        typeof(ValidationDecorator.QueryHandler<,>).MakeGenericType(genericArgs),
                        typeof(LoggingDecorator.QueryHandler<,>).MakeGenericType(genericArgs));
                }
                else if (genericDef == typeof(IDomainEventHandler<>))
                {
                    services.AddScoped(serviceInterface, implementationType);
                }
            }
        }

        return services;
    }

    /// <summary>
    /// Registers the concrete handler and composes the outer-to-inner execution pipeline:
    /// LoggingDecorator (OpenTelemetry span + timing) -> ValidationDecorator (FluentValidation) -> Handler.
    /// </summary>
    private static void RegisterDecoratedHandler(
        IServiceCollection services,
        Type serviceInterface,
        Type implementationType,
        Type validationDecoratorType,
        Type loggingDecoratorType)
    {
        services.AddScoped(implementationType);
        services.AddScoped(serviceInterface, sp =>
        {
            var inner = sp.GetRequiredService(implementationType);
            var validated = ActivatorUtilities.CreateInstance(sp, validationDecoratorType, inner);
            var logged = ActivatorUtilities.CreateInstance(sp, loggingDecoratorType, validated);
            return logged;
        });
    }

    private static bool IsDecoratorType(Type type) =>
        type.DeclaringType == typeof(ValidationDecorator) ||
        type.DeclaringType == typeof(LoggingDecorator);
}
