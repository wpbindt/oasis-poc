using Oasis.Identity.Contracts;
using Oasis.Repository;
using Oasis.Server.Communication;
using Oasis.Server.Messaging;
using Oasis.Server.Tenancy;

namespace Oasis.Todo.Handlers;

public sealed record CreateTodoList(Guid UserId, IReadOnlyList<string> Tasks) : IRequest<CreateTodoListResponse>;
public sealed record CreateTodoListResponse(Guid Id) : IResponse;

public sealed record GetTodoList(Guid Id) : IRequest<GetTodoListResponse>;
public sealed record GetTodoListResponse(string UserName, IReadOnlyList<string> Tasks) : IResponse;

public sealed class CreateTodoListHandler(
    IRepository<Guid, TodoList> todoLists,
    UnitOfWork<Guid> uow,
    IServiceCommunicator<Guid> identity,
    CurrentTenant<Guid> tenant
) : IRequestHandler<CreateTodoList, CreateTodoListResponse>
{
    public async Task<CreateTodoListResponse> Handle(CreateTodoList request, CancellationToken cancellationToken)
    {
        await identity.Send(tenant.Tenant, new GetUser(request.UserId), cancellationToken);

        var todoList = new TodoList(Guid.NewGuid(), request.UserId, request.Tasks);
        todoLists.Add(todoList);
        await uow.Commit(cancellationToken);

        return new CreateTodoListResponse(todoList.Id);
    }
}

public sealed class GetTodoListHandler(
    IRepository<Guid, TodoList> todoLists,
    IServiceCommunicator<Guid> identity,
    CurrentTenant<Guid> tenant
) : IRequestHandler<GetTodoList, GetTodoListResponse>
{
    public async Task<GetTodoListResponse> Handle(GetTodoList request, CancellationToken cancellationToken)
    {
        var todoList = await todoLists.Get(request.Id);
        var owner = await identity.Send(tenant.Tenant, new GetUser(todoList.UserId), cancellationToken);

        return new GetTodoListResponse(owner.Name, todoList.Tasks);
    }
}
