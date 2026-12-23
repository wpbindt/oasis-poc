namespace Oasis.Repository;

public interface IEntityTable<TEntityId, TEntity>
where TEntityId : notnull
where TEntity : class, HasId<TEntityId>
{
    Task<TEntity?> Find(TEntityId id);
    Task<IReadOnlyList<TEntity>> All();
    Task Insert(IReadOnlyCollection<TEntity> entities);
}

public sealed class Repository<TEntityId, TEntity>(IEntityTable<TEntityId, TEntity> table)
    : IRepository<TEntityId, TEntity>
where TEntityId : notnull
where TEntity : class, HasId<TEntityId>
{
    readonly Dictionary<TEntityId, TEntity> pending = new();

    public async Task<TEntity> Get(TEntityId id)
    {
        if (pending.TryGetValue(id, out var added)) return added;
        return await table.Find(id) ?? throw new UnknownEntity();
    }

    public async Task<IReadOnlyList<TEntity>> All()
    {
        var committed = await table.All();
        if (pending.Count == 0) return committed;

        return committed
            .Where(entity => !pending.ContainsKey(entity.Id))
            .Concat(pending.Values)
            .ToList();
    }

    public void Add(TEntity entity)
    {
        pending.Add(entity.Id, entity);
    }

    public Task Flush()
    {
        return table.Insert(pending.Values.ToList());
    }
}
