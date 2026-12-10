
using Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
// Fixed date, because seed data must be the same every time a migration is created
    private static readonly DateTime SeedDate = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        // No two categories with the same name
        builder.HasIndex(c => c.Name).IsUnique();

        // Starting categories, created by the migration
        builder.HasData(
            new Category { Id = 1, Name = "Work", CreatedAt = SeedDate },
            new Category { Id = 2, Name = "Personal", CreatedAt = SeedDate },
            new Category { Id = 3, Name = "Study", CreatedAt = SeedDate },
            new Category { Id = 4, Name = "Other", CreatedAt = SeedDate });
    }
}
