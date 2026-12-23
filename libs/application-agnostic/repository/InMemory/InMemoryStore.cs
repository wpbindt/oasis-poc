namespace Oasis.Repository;

public sealed class InMemoryStore<TTenantId>(InMemoryDatabase database, TTenantId tenant) : IEntityTables<TTenantId>
where TTenantId : notnull
{
    public IEntityTable<TEntityId, TEntity> Table<TEntityId, TEntity>()
    where TEntityId : notnull
    where TEntity : class, HasId<TEntityId>
    {
        return new InMemoryTable<TTenantId, TEntityId, TEntity>(database, tenant);
    }

    public Task Save(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
