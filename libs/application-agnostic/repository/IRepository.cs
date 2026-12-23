namespace Oasis.Repository;

public class UnknownEntity : Exception;

public interface HasId<TEntityId>
{
    TEntityId Id { get; }
}

public interface IRepository<TEntityId, TEntity>
where TEntity : HasId<TEntityId>
{
    Task<TEntity> Get(TEntityId id);
    Task<IReadOnlyList<TEntity>> All();
    void Add(TEntity entity);
}
