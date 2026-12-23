using Microsoft.EntityFrameworkCore;

namespace Oasis.Repository;

public class EFRepositoryTests
    : RepositoryTests<Guid, EFTestEntity, EFTenantScopedTestEntity>
{
    const string ConnectionString =
        "Server=localhost,1434;Database=OasisRepositoryTests;User Id=sa;Password=Oasis1234!;TrustServerCertificate=True";

    public EFRepositoryTests()
    {
        using var context = NewContext();
        context.Database.EnsureCreated();
        context.Database.ExecuteSqlRaw($"delete from {nameof(EFTestEntity)}; delete from {nameof(EFTenantScopedTestEntity)};");
    }

    protected override Guid TenantA => new("aaaaaaaa-0000-0000-0000-000000000000");
    protected override Guid TenantB => new("bbbbbbbb-0000-0000-0000-000000000000");

    protected override UnitOfWork<Guid> Open(Guid tenant)
    {
        return new UnitOfWork<Guid>(new EFStore<Guid>(NewContext(), tenant));
    }

    protected override EFTestEntity PlatformEntity(int id)
    {
        return new EFTestEntity(id);
    }

    protected override EFTenantScopedTestEntity TenantScopedEntity(int id)
    {
        return new EFTenantScopedTestEntity(id);
    }

    static TestDbContext NewContext()
    {
        return new TestDbContext(new DbContextOptionsBuilder<TestDbContext>().UseSqlServer(ConnectionString).Options);
    }
}


public sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EFTestEntity>().HasKey(entity => entity.Id);
        modelBuilder.Entity<EFTestEntity>().Property(entity => entity.Id).ValueGeneratedNever();

        modelBuilder.Entity<EFTenantScopedTestEntity>().HasKey(entity => entity.Id);
        modelBuilder.Entity<EFTenantScopedTestEntity>().Property(entity => entity.Id).ValueGeneratedNever();
        modelBuilder.Entity<EFTenantScopedTestEntity>().Property<Guid>(EFStore<Guid>.TenantProperty);
    }
}


public class EFTestEntity(int id) : HasId<int>
{
    public int Id { get; } = id;
}


public class EFTenantScopedTestEntity(int id) : HasId<int>, ITenantScoped<Guid>
{
    public int Id { get; } = id;
}
