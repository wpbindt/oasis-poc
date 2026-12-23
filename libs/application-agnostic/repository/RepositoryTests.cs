using Xunit;

namespace Oasis.Repository;

public abstract class RepositoryTests<TTenantId, TPlatformEntity, TTenantScopedEntity>
where TTenantId : notnull
where TPlatformEntity : class, HasId<int>
where TTenantScopedEntity : class, HasId<int>, ITenantScoped<TTenantId>
{
    protected abstract TTenantId TenantA { get; }
    protected abstract TTenantId TenantB { get; }

    protected abstract UnitOfWork<TTenantId> Open(TTenantId tenant);

    static IRepository<int, TEntity> RepositoryFor<TEntity>(UnitOfWork<TTenantId> unitOfWork)
    where TEntity : class, HasId<int>
    {
        return unitOfWork.Repository<int, TEntity>();
    }

    protected abstract TPlatformEntity PlatformEntity(int id);
    protected abstract TTenantScopedEntity TenantScopedEntity(int id);

    [Fact]
    public async Task ItThrowsOnUnknownEntity()
    {
        var unitOfWork = Open(TenantA);
        var repository = RepositoryFor<TPlatformEntity>(unitOfWork);

        await Assert.ThrowsAsync<UnknownEntity>(() => repository.Get(1));
    }

    [Fact]
    public async Task ItGivesBackStoredEntity()
    {
        var unitOfWork = Open(TenantA);
        var repository = RepositoryFor<TPlatformEntity>(unitOfWork);

        repository.Add(PlatformEntity(9));
        var retrievedEntity = await repository.Get(9);

        Assert.Equal(9, retrievedEntity.Id);
    }

    [Fact]
    public async Task ItDoesNotShareUncommittedEntitiesWithOtherUnitsOfWork()
    {
        var unitOfWork = Open(TenantA);
        RepositoryFor<TPlatformEntity>(unitOfWork).Add(PlatformEntity(9));

        var otherUnitOfWork = Open(TenantA);
        var otherRepository = RepositoryFor<TPlatformEntity>(otherUnitOfWork);

        await Assert.ThrowsAsync<UnknownEntity>(() => otherRepository.Get(9));
    }

    [Fact]
    public async Task ItSharesCommittedEntitiesWithOtherUnitsOfWork()
    {
        var unitOfWork = Open(TenantA);
        RepositoryFor<TPlatformEntity>(unitOfWork).Add(PlatformEntity(9));
        await unitOfWork.Commit(CancellationToken.None);

        var otherUnitOfWork = Open(TenantA);
        var otherRepository = RepositoryFor<TPlatformEntity>(otherUnitOfWork);

        var retrievedEntity = await otherRepository.Get(9);

        Assert.Equal(9, retrievedEntity.Id);
    }

    [Fact]
    public async Task ItListsEntitiesAddedInTheSameUnitOfWork()
    {
        var unitOfWork = Open(TenantA);
        var repository = RepositoryFor<TPlatformEntity>(unitOfWork);

        repository.Add(PlatformEntity(1));
        repository.Add(PlatformEntity(2));

        var entities = await repository.All();

        Assert.Equal([1, 2], entities.Select(entity => entity.Id).Order());
    }

    [Fact]
    public async Task ItDoesNotListEntitiesTwiceAfterCommitting()
    {
        var unitOfWork = Open(TenantA);
        var repository = RepositoryFor<TPlatformEntity>(unitOfWork);

        repository.Add(PlatformEntity(9));
        await unitOfWork.Commit(CancellationToken.None);

        var entities = await repository.All();

        Assert.Equal([9], entities.Select(entity => entity.Id));
    }

    [Fact]
    public async Task ItRefusesToCommitTwice()
    {
        var unitOfWork = Open(TenantA);
        RepositoryFor<TPlatformEntity>(unitOfWork).Add(PlatformEntity(9));
        await unitOfWork.Commit(CancellationToken.None);

        await Assert.ThrowsAsync<AlreadyCommitted>(() => unitOfWork.Commit(CancellationToken.None));
    }

    [Fact]
    public async Task ItPromisesNoParticularOrder()
    {
        var insertionOrder = Enumerable.Range(1, 20).Reverse().ToList();

        var unitOfWork = Open(TenantA);
        var repository = RepositoryFor<TPlatformEntity>(unitOfWork);
        foreach (var id in insertionOrder) repository.Add(PlatformEntity(id));
        await unitOfWork.Commit(CancellationToken.None);

        var otherUnitOfWork = Open(TenantA);
        var entities = await RepositoryFor<TPlatformEntity>(otherUnitOfWork).All();

        Assert.NotEqual(insertionOrder, entities.Select(entity => entity.Id));
    }

    [Fact]
    public async Task ItDoesNotListOtherTenantsEntities()
    {
        var unitOfWork = Open(TenantA);
        RepositoryFor<TTenantScopedEntity>(unitOfWork).Add(TenantScopedEntity(9));
        await unitOfWork.Commit(CancellationToken.None);

        var tenantAUnitOfWork = Open(TenantA);
        var tenantBUnitOfWork = Open(TenantB);

        var tenantAEntities = await RepositoryFor<TTenantScopedEntity>(tenantAUnitOfWork).All();
        var tenantBEntities = await RepositoryFor<TTenantScopedEntity>(tenantBUnitOfWork).All();

        Assert.Equal([9], tenantAEntities.Select(entity => entity.Id));
        Assert.Empty(tenantBEntities);
    }

    [Fact]
    public async Task ItSharesPlatformEntitiesBetweenTenants()
    {
        var unitOfWork = Open(TenantA);
        RepositoryFor<TPlatformEntity>(unitOfWork).Add(PlatformEntity(9));
        await unitOfWork.Commit(CancellationToken.None);

        var otherUnitOfWork = Open(TenantB);
        var otherRepository = RepositoryFor<TPlatformEntity>(otherUnitOfWork);

        var retrievedEntity = await otherRepository.Get(9);

        Assert.Equal(9, retrievedEntity.Id);
    }

    [Fact]
    public async Task ItIsolatesTenantScopedEntitiesBetweenTenants()
    {
        var unitOfWork = Open(TenantA);
        RepositoryFor<TTenantScopedEntity>(unitOfWork).Add(TenantScopedEntity(9));
        await unitOfWork.Commit(CancellationToken.None);

        var otherUnitOfWork = Open(TenantB);
        var otherRepository = RepositoryFor<TTenantScopedEntity>(otherUnitOfWork);

        await Assert.ThrowsAsync<UnknownEntity>(() => otherRepository.Get(9));
    }

    [Fact]
    public async Task ItCommitsPlatformAndTenantScopedEntitiesTogether()
    {
        var unitOfWork = Open(TenantA);
        RepositoryFor<TPlatformEntity>(unitOfWork).Add(PlatformEntity(42));
        RepositoryFor<TTenantScopedEntity>(unitOfWork).Add(TenantScopedEntity(42));

        await unitOfWork.Commit(CancellationToken.None);

        var otherUnitOfWork = Open(TenantA);

        var platformEntity = await RepositoryFor<TPlatformEntity>(otherUnitOfWork).Get(42);
        var tenantScopedEntity = await RepositoryFor<TTenantScopedEntity>(otherUnitOfWork).Get(42);

        Assert.Equal(42, platformEntity.Id);
        Assert.Equal(42, tenantScopedEntity.Id);
    }
}
