using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Oasis.Repository;

sealed class EFTable<TTenantId, TEntityId, TEntity>(DbContext context, TTenantId tenant)
    : IEntityTable<TEntityId, TEntity>
where TTenantId : notnull
where TEntityId : notnull
where TEntity : class, HasId<TEntityId>
{
    public async Task<TEntity?> Find(TEntityId id)
    {
        var entity = await context.Set<TEntity>().FindAsync(id);
        if (entity is null) return null;
        return BelongsToTenant(entity) ? entity : null;
    }

    public async Task<IReadOnlyList<TEntity>> All()
    {
        var query = context.Set<TEntity>().AsQueryable();
        if (IsTenantScoped) query = query.Where(OwnedByTenant());

        return await query.ToListAsync();
    }

    public Task Insert(IReadOnlyCollection<TEntity> entities)
    {
        foreach (var entity in entities)
        {
            var entry = context.Add(entity);
            if (IsTenantScoped) entry.Property<TTenantId>(EFStore<TTenantId>.TenantProperty).CurrentValue = tenant;
        }

        return Task.CompletedTask;
    }

    Expression<Func<TEntity, bool>> OwnedByTenant()
    {
        var entity = Expression.Parameter(typeof(TEntity), "entity");
        var owner = Expression.Call(
            typeof(EF),
            nameof(EF.Property),
            [typeof(TTenantId)],
            entity,
            Expression.Constant(EFStore<TTenantId>.TenantProperty));

        return Expression.Lambda<Func<TEntity, bool>>(
            Expression.Equal(owner, Expression.Constant(tenant, typeof(TTenantId))), entity);
    }

    bool BelongsToTenant(TEntity entity)
    {
        if (!IsTenantScoped) return true;
        var owner = context.Entry(entity).Property<TTenantId>(EFStore<TTenantId>.TenantProperty).CurrentValue;
        return EqualityComparer<TTenantId>.Default.Equals(owner, tenant);
    }

    static bool IsTenantScoped => typeof(ITenantScoped<TTenantId>).IsAssignableFrom(typeof(TEntity));
}
