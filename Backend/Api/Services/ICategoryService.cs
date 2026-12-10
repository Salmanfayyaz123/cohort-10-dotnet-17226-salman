using Api.DTOs.Categories;

namespace Api.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<CategoryDto> CreateCategoryAsync(string name, CancellationToken cancellationToken);
}