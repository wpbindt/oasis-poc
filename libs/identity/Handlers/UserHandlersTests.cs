using Oasis.Identity.Contracts;
using Oasis.Repository;
using Xunit;

namespace Oasis.Identity.Handlers;

public class UserHandlersTests
{
    readonly InMemoryDatabase database = new();

    static readonly Guid TenantA = new("aaaaaaaa-0000-0000-0000-000000000000");
    static readonly Guid TenantB = new("bbbbbbbb-0000-0000-0000-000000000000");

    [Fact]
    public async Task ItReportsTheUserItCreated()
    {
        var uow = Open(TenantA);

        var created = await Create(uow, "Bob");

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal("Bob", created.Name);
    }

    [Fact]
    public async Task ItRemembersACreatedUser()
    {
        var created = await Create(Open(TenantA), "Bob");

        var found = await Get(Open(TenantA), created.Id);

        Assert.Equal(created.Id, found.Id);
        Assert.Equal("Bob", found.Name);
    }

    [Fact]
    public async Task ItGivesEachUserItsOwnId()
    {
        var uow = Open(TenantA);

        var first = await Create(uow, "Bob");
        var second = await Create(Open(TenantA), "Bob");

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public async Task ItRefusesToCreateAUserWithoutAName()
    {
        var uow = Open(TenantA);

        await Assert.ThrowsAsync<ArgumentException>(() => Create(uow, "  "));
    }

    [Fact]
    public async Task ItDoesNotRememberARefusedUser()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Create(Open(TenantA), "  "));

        var users = await Open(TenantA).Repository<Guid, User>().All();

        Assert.Empty(users);
    }

    // A caller that cannot distinguish "you asked for nonsense" from "the service
    // broke" cannot be moved across the seam: UnknownEntity would leave the service
    // as a 500, ArgumentException as the 400 the in-process path already produces.
    [Fact]
    public async Task ItRejectsARequestForAnUnknownUser()
    {
        var uow = Open(TenantA);

        var rejection = await Assert.ThrowsAsync<ArgumentException>(() => Get(uow, Guid.NewGuid()));

        Assert.Equal("No such user.", rejection.Message.Split(" (Parameter")[0]);
    }

    [Fact]
    public async Task ItDoesNotShowAUserToAnotherTenant()
    {
        var created = await Create(Open(TenantA), "Bob");

        await Assert.ThrowsAsync<ArgumentException>(() => Get(Open(TenantB), created.Id));
    }

    UnitOfWork<Guid> Open(Guid tenant)
    {
        return new UnitOfWork<Guid>(new InMemoryStore<Guid>(database, tenant));
    }

    static Task<CreateUserResponse> Create(UnitOfWork<Guid> uow, string name)
    {
        return new CreateUserHandler(uow.Repository<Guid, User>(), uow)
            .Handle(new CreateUser(name), TestContext.Current.CancellationToken);
    }

    static Task<GetUserResponse> Get(UnitOfWork<Guid> uow, Guid id)
    {
        return new GetUserHandler(uow.Repository<Guid, User>())
            .Handle(new GetUser(id), TestContext.Current.CancellationToken);
    }
}
