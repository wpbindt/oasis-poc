using Oasis.Identity.Contracts;
using Oasis.Repository;
using Oasis.Server.Messaging;

namespace Oasis.Identity.Handlers;

public sealed class CreateUserHandler(
    IRepository<Guid, User> users,
    UnitOfWork<Guid> uow
) : IRequestHandler<CreateUser, CreateUserResponse>
{
    public async Task<CreateUserResponse> Handle(CreateUser request, CancellationToken cancellationToken)
    {
        var user = new User(Guid.NewGuid(), request.Name);
        users.Add(user);
        await uow.Commit(cancellationToken);
        return new CreateUserResponse(user.Id, user.Name);
    }
}

public sealed class GetUserHandler(
    IRepository<Guid, User> users
) : IRequestHandler<GetUser, GetUserResponse>
{
    public async Task<GetUserResponse> Handle(GetUser request, CancellationToken cancellationToken)
    {
        var user = await Known(request.Id);
        return new GetUserResponse(user.Id, user.Name);
    }

    // ArgumentException is the service's rejection channel: in process the communicator
    // turns it into RequestRejected, over HTTP it becomes a 400 that the communicator
    // turns back into the same RequestRejected. UnknownEntity would escape as a 500.
    async Task<User> Known(Guid id)
    {
        try
        {
            return await users.Get(id);
        }
        catch (UnknownEntity)
        {
            throw new ArgumentException("No such user.", nameof(GetUser.Id));
        }
    }
}
