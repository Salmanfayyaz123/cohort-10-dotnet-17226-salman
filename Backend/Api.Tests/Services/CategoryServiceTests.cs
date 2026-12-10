using Api.Data;
using Api.Middleware;
using Api.Models;
using Api.Services;
using Api.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests.Services;

public sealed class CategoryServiceTests : IDisposable
{
    private readonly AppDBContext _db = TestDb.Create();
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _db.Categories.AddRange(
            new Category { Id = 10, Name = "Work" },
            new Category { Id = 11, Name = "Personal" });
        _db.SaveChanges();

        _service = new CategoryService(_db, NullLogger<CategoryService>.Instance);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task GetCategoriesAsync_ReturnsCategoriesSortedByName()
    {
        // Act
        var result = await _service.GetCategoriesAsync(CancellationToken.None);

        // Assert
        Assert.Collection(result,
            c => Assert.Equal("Personal", c.Name),
            c => Assert.Equal("Work", c.Name));
    }

    [Fact]
    public async Task CreateCategoryAsync_NewName_SavesTrimmedName()
    {
        // Act
        var result = await _service.CreateCategoryAsync("  Shopping  ", CancellationToken.None);

        // Assert
        Assert.Equal("Shopping", result.Name);
        Assert.True(await _db.Categories.AnyAsync(c => c.Name == "Shopping"));
    }

    [Fact]
    public async Task CreateCategoryAsync_NameAlreadyExists_ThrowsConflict()
    {
        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateCategoryAsync("Work", CancellationToken.None));
    }
}