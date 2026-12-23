using Microsoft.Extensions.DependencyInjection;

namespace Oasis.Server.Messaging;

public static class HandlerRegistration
{
    /// <summary>
    /// Registers a handler with the container and with the dispatcher at once, so the
    /// two cannot drift. Several composition extensions can call this against the same
    /// <see cref="IServiceCollection"/>; they all share one dispatcher.
    /// </summary>
    public static IServiceCollection AddHandler<TRequest, TResponse, THandler>(this IServiceCollection services)
        where THandler : class, IRequestHandler<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
        where TResponse : IResponse
    {
        services.AddScoped<THandler>();
        services.Dispatcher().Register<TRequest, TResponse, THandler>();
        return services;
    }

    static RequestDispatcher Dispatcher(this IServiceCollection services)
    {
        if (services.FirstOrDefault(service => service.ServiceType == typeof(RequestDispatcher))?.ImplementationInstance
            is RequestDispatcher existing)
        {
            return existing;
        }

        var created = new RequestDispatcher();
        services.AddSingleton(created);
        return created;
    }
}
