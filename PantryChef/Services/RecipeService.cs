
using PantryChef.Models;

namespace PantryChef.Services;

public class RecipeService
{
    private readonly DatabaseService _databaseService;

    public RecipeService(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

   
    public async Task<List<Recipe>> GetRecipesAsync()
    {
        return await _databaseService.Connection
            .Table<Recipe>()
            .OrderBy(r => r.Title)
            .ToListAsync();
    }

    
    public async Task SaveRecipeAsync(Recipe recipe)
    {
        if (recipe.Id == 0)
        {
            await _databaseService.Connection.InsertAsync(recipe);
        }
        else
        {
            await _databaseService.Connection.UpdateAsync(recipe);
        }
    }

    
    public async Task DeleteRecipeAsync(int recipeId)
    {
        var db = _databaseService.Connection;

        await db.Table<RecipeIngredient>()
            .DeleteAsync(ri => ri.RecipeId == recipeId);

        await db.DeleteAsync<Recipe>(recipeId);
    }
}
