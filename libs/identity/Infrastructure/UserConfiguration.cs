using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oasis.Repository;

namespace Oasis.Identity.Infrastructure;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> user)
    {
        user.ToTable("Users");
        user.HasKey(u => u.Id);
        user.Property(u => u.Id).ValueGeneratedNever();
        user.Property(u => u.Name).IsRequired();

        // The tenant lives in a shadow property, so User carries no TenantId field and
        // the domain stays unaware that it is partitioned at all.
        user.Property<Guid>(EFStore<Guid>.TenantProperty).IsRequired();
        user.HasIndex(EFStore<Guid>.TenantProperty);
    }
}
