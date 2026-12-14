using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class CategoryEndpoints
{
    public static void MapCategoryEndpoints(this WebApplication app) =>
        app.MapGet("/api/categories", async (CategoryRepository repository) =>
            Results.Ok(await repository.GetAll()));
}
