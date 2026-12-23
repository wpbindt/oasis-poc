using Oasis.Identity.Contracts;
using Oasis.Server.Communication;
using Oasis.Server.Messaging;
using Oasis.Server.Tenancy;
using Oasis.Todo.Handlers;

namespace Oasis.Legacy.Api;

/// <summary>
/// The legacy application's own public API, in the shape its callers already expect.
/// It is deliberately not the generic POST /{RequestName} protocol that services speak
/// to each other: that protocol is an internal detail of the seam, and the legacy app's
/// published contract must not move when the seam does.
/// </summary>
public static class LegacyEndpoints
{
    public static void MapLegacyApi(this IEndpointRouteBuilder app)
    {
        // Identity: forwarded straight across the seam. In process or over HTTP, this
        // code is identical.
        app.MapPost("/create-user", async (
            CreateUserRequest body,
            IServiceCommunicator<Guid> identity,
            CurrentTenant<Guid> tenant,
            CancellationToken cancellationToken) =>
                await identity.Send(tenant.Tenant, new CreateUser(body.Name), cancellationToken));

        app.MapGet("/get-user/{id:guid}", async (
            Guid id,
            IServiceCommunicator<Guid> identity,
            CurrentTenant<Guid> tenant,
            CancellationToken cancellationToken) =>
                await identity.Send(tenant.Tenant, new GetUser(id), cancellationToken));

        // Todo lists: handled here, by handlers that themselves reach across the seam
        // for the user.
        app.MapPost("/create-todo-list", async (
            CreateTodoListRequest body,
            RequestDispatcher dispatcher,
            IServiceProvider scope,
            CancellationToken cancellationToken) =>
                await dispatcher.Dispatch(scope, new CreateTodoList(body.UserId, body.Tasks), cancellationToken));

        app.MapGet("/get-todo-list/{id:guid}", async (
            Guid id,
            RequestDispatcher dispatcher,
            IServiceProvider scope,
            CancellationToken cancellationToken) =>
                await dispatcher.Dispatch(scope, new GetTodoList(id), cancellationToken));
    }
}

public sealed record CreateUserRequest(string Name);
public sealed record CreateTodoListRequest(Guid UserId, IReadOnlyList<string> Tasks);
