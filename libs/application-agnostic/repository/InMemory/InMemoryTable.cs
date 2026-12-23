namespace Oasis.Repository;

sealed class InMemoryTable<TTenantId, TEntityId, TEntity>(InMemoryDatabase database, TTenantId tenant)
    : IEntityTable<TEntityId, TEntity>
where TTenantId : notnull
where TEntityId : notnull
where TEntity : class, HasId<TEntityId>
{
    public Task<TEntity?> Find(TEntityId id)
    {
        var committed = database.Read<TEntityId, TEntity>(Partition);
        return Task.FromResult(committed.TryGetValue(id, out var stored) ? stored : null);
    }

    public Task<IReadOnlyList<TEntity>> All()
    {
        var committed = database.Read<TEntityId, TEntity>(Partition);
        return Task.FromResult<IReadOnlyList<TEntity>>(committed.Values.ToList());
    }

    public Task Insert(IReadOnlyCollection<TEntity> entities)
    {
        database.Merge(Partition, entities.ToDictionary(entity => entity.Id));
        return Task.CompletedTask;
    }

    Partition Partition
    {
        get
        {
            var isTenantScoped = typeof(ITenantScoped<TTenantId>).IsAssignableFrom(typeof(TEntity));
            return new Partition(typeof(TEntity), isTenantScoped ? tenant : null);
        }
    }
}
