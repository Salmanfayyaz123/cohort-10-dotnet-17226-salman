using Api.Data;
using Api.DTOs.Categories;
using Api.Middleware;
using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class CategoryService(AppDBContext db, ILogger<CategoryService> logger) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto { Id = c.Id, Name = c.Name })
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto> CreateCategoryAsync(string name, CancellationToken cancellationToken)
    {
        var trimmedName = name.Trim();

        if (await db.Categories.AnyAsync(c => c.Name == trimmedName, cancellationToken))
        {
            throw new ConflictException($"Category '{trimmedName}' already exists.");
        }

        var category = new Category { Name = trimmedName };
        db.Categories.Add(category);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two admins adding the same name at once: the unique index rejects the second one
            throw new ConflictException($"Category '{trimmedName}' already exists.");
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Category {CategoryId} ({Name}) created", category.Id, category.Name);
        }

        return new CategoryDto { Id = category.Id, Name = category.Name };
    }
}