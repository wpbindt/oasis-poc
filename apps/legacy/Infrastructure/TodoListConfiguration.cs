using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oasis.Repository;
using Oasis.Todo;

namespace Oasis.Legacy.Infrastructure;

internal sealed class TodoListConfiguration : IEntityTypeConfiguration<TodoList>
{
    public void Configure(EntityTypeBuilder<TodoList> todoList)
    {
        todoList.ToTable("TodoLists");
        todoList.HasKey(l => l.Id);
        todoList.Property(l => l.Id).ValueGeneratedNever();

        // No foreign key to a user: the user lives in another service's schema, and
        // after extraction in another database entirely.
        todoList.Property(l => l.UserId).IsRequired();

        // The tasks are plain text on the aggregate, so they are stored with it rather
        // than in a table of their own.
        todoList.Property(l => l.Tasks)
                .HasColumnName("Tasks")
                .IsRequired()
                .HasConversion(
                    tasks => JsonSerializer.Serialize(tasks, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null)!,
                    new ValueComparer<IReadOnlyList<string>>(
                        (left, right) => left!.SequenceEqual(right!),
                        tasks => tasks.Aggregate(0, (hash, task) => HashCode.Combine(hash, task.GetHashCode())),
                        tasks => tasks.ToList()));

        todoList.Property<Guid>(EFStore<Guid>.TenantProperty).IsRequired();
        todoList.HasIndex(EFStore<Guid>.TenantProperty);
    }
}
