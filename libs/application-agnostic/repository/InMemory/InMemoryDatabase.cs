using System.Collections.Immutable;

namespace Oasis.Repository;

public sealed class InMemoryDatabase
{
    readonly object gate = new();
    readonly Dictionary<Partition, object> tables = new();

    internal ImmutableDictionary<TEntityId, TEntity> Read<TEntityId, TEntity>(Partition partition)
    where TEntityId : notnull
    {
        lock (gate)
        {
            if (!tables.TryGetValue(partition, out var table))
            {
                return ImmutableDictionary<TEntityId, TEntity>.Empty;
            }

            return (ImmutableDictionary<TEntityId, TEntity>)table;
        }
    }

    internal void Merge<TEntityId, TEntity>(Partition partition, Dictionary<TEntityId, TEntity> entities)
    where TEntityId : notnull
    {
        lock (gate)
        {
            var stored = tables.TryGetValue(partition, out var table)
                ? (ImmutableDictionary<TEntityId, TEntity>)table
                : ImmutableDictionary<TEntityId, TEntity>.Empty;

            tables[partition] = stored.SetItems(entities);
        }
    }
}

internal readonly record struct Partition(Type EntityType, object? Tenant);
