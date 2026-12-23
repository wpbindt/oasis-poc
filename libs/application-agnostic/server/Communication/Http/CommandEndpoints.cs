using Oasis.Server.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Oasis.Server.Communication.Http;

public static class CommandEndpoints
{
    public static IEndpointRouteBuilder MapCommand<TTenant, TRequest, TResponse>(this IEndpointRouteBuilder app)
        where TRequest : IRequest<TResponse>
        where TResponse : IResponse
    {
        app.MapPost($"/{typeof(TRequest).Name}", async (
                TRequest request,
                RequestDispatcher dispatcher,
                IServiceProvider scope,
                CancellationToken cancellationToken) =>
            {
                return await dispatcher.Dispatch(scope, request, cancellationToken);
            }
        ).WithName(typeof(TRequest).Name)
         .RequiresTenant<TTenant>();

        return app;
    }
}
