using PantryChef.Models;

namespace PantryChef.Services;

public class GroceryPlannerService
{
    private readonly DatabaseService _dbService;

    public GroceryPlannerService(DatabaseService dbService)
    {
        _dbService = dbService;
    }

    public async Task<List<Recipe>> GetRecipesAsync()
    {
        await _dbService.InitializeAsync();
        return await _dbService.Connection.Table<Recipe>().OrderBy(r => r.Title).ToListAsync();
    }

    public async Task<List<Ingredient>> GetIngredientsAsync()
    {
        await _dbService.InitializeAsync();
        return await _dbService.Connection.Table<Ingredient>().OrderBy(i => i.Name).ToListAsync();
    }

    public async Task<List<RecipeIngredientSelection>> GetRecipeIngredientsAsync(int recipeId)
    {
        await _dbService.InitializeAsync();

        var db = _dbService.Connection;

        var links = await db.Table<RecipeIngredient>()
            .Where(x => x.RecipeId == recipeId)
            .ToListAsync();

        var ingredients = await db.Table<Ingredient>().ToListAsync();

        return links
            .Where(link => ingredients.Any(i => i.Id == link.IngredientId))
            .Select(link =>
            {
                var ingredient = ingredients.First(i => i.Id == link.IngredientId);

                return new RecipeIngredientSelection
                {
                    IngredientId = ingredient.Id,
                    Name = ingredient.Name,
                    Unit = ingredient.Unit,
                    Quantity = link.QuantityRequired
                };
            })
            .ToList();
    }

    public async Task<List<UserAccount>> GetUsersAsync()
    {
        await _dbService.InitializeAsync();
        return await _dbService.Connection.Table<UserAccount>().OrderBy(u => u.Username).ToListAsync();
    }

    public async Task<Ingredient> SaveIngredientAsync(Ingredient item)
    {
        await _dbService.InitializeAsync();
        var db = _dbService.Connection;

        item.Name = item.Name.Trim();
        item.Unit = string.IsNullOrWhiteSpace(item.Unit) ? "pcs" : item.Unit.Trim();

        if (item.Id == 0)
        {
            var existing = await db.Table<Ingredient>()
                .FirstOrDefaultAsync(i => i.Name.ToLower() == item.Name.ToLower());

            if (existing is not null)
            {
                existing.Unit = item.Unit;
                existing.StockQuantity = item.StockQuantity;
                
                await db.UpdateAsync(existing);
                return existing;
            }

            await db.InsertAsync(item);
        }
        else
        {
            await db.UpdateAsync(item);
        }

        return item;
    }


    public async Task DeleteIngredientAsync(int ingredientId)
    {
        await _dbService.InitializeAsync();

        var db = _dbService.Connection;

        var ingredient = await db.FindAsync<Ingredient>(ingredientId);

        if (ingredient == null)
            return;

        // Remove recipe references to this ingredient first.
        var recipeLinks = await db.Table<RecipeIngredient>()
            .Where(x => x.IngredientId == ingredientId)
            .ToListAsync();

        foreach (var link in recipeLinks)
            await db.DeleteAsync(link);

        // Actually delete the ingredient.
        await db.DeleteAsync(ingredient);
    }


    public async Task<Recipe> SaveRecipeAsync(Recipe recipe, IEnumerable<(int IngredientId, double Quantity)> ingredients)
    {
        await _dbService.InitializeAsync();
        var db = _dbService.Connection;

        recipe.Title = recipe.Title.Trim();

        if (recipe.Id == 0)
            await db.InsertAsync(recipe);
        else
            await db.UpdateAsync(recipe);

        var existingLinks = await db.Table<RecipeIngredient>()
            .Where(x => x.RecipeId == recipe.Id)
            .ToListAsync();

        foreach (var link in existingLinks)
            await db.DeleteAsync(link);

        var newLinks = ingredients
            .Where(x => x.IngredientId > 0 && x.Quantity > 0)
            .Select(x => new RecipeIngredient
            {
                RecipeId = recipe.Id,
                IngredientId = x.IngredientId,
                QuantityRequired = x.Quantity
            })
            .ToList();

        if (newLinks.Count > 0)
            await db.InsertAllAsync(newLinks);

        return recipe;
    }

    public async Task DeleteRecipeAsync(int recipeId)
    {
        await _dbService.InitializeAsync();
        var db = _dbService.Connection;

        var links = await db.Table<RecipeIngredient>()
            .Where(x => x.RecipeId == recipeId)
            .ToListAsync();

        foreach (var link in links)
            await db.DeleteAsync(link);

        await db.DeleteAsync<Recipe>(recipeId);
    }

    public async Task RestockShortfallsAsync(IEnumerable<GroceryListItemDto> items)
    {
        await _dbService.InitializeAsync();
        var db = _dbService.Connection;

        foreach (var item in items.Where(i => i.ShortfallQuantity > 0))
        {
            var ing = await db.FindAsync<Ingredient>(item.IngredientId);
            if (ing is null) continue;

            ing.StockQuantity += item.ShortfallQuantity;
            await db.UpdateAsync(ing);
        }
    }

    public async Task<List<GroceryListItemDto>> BuildGroceryListAsync(IEnumerable<int> recipeIds)
    {
        await _dbService.InitializeAsync();

        var ids = recipeIds.Distinct().ToList();
        if (ids.Count == 0)
            return new List<GroceryListItemDto>();

        var db = _dbService.Connection;
        var links = await db.Table<RecipeIngredient>()
            .Where(ri => ids.Contains(ri.RecipeId))
            .ToListAsync();

        if (links.Count == 0)
            return new List<GroceryListItemDto>();

        var ingredients = await db.Table<Ingredient>().ToListAsync();
        var ingredientMap = ingredients.ToDictionary(i => i.Id);

        return links
            .GroupBy(l => l.IngredientId)
            .Where(g => ingredientMap.ContainsKey(g.Key))
            .Select(g =>
            {
                var ing = ingredientMap[g.Key];
                var required = g.Sum(x => x.QuantityRequired);
                var shortfall = Math.Max(0, required - ing.StockQuantity);

                return new GroceryListItemDto
                {
                    IngredientId = ing.Id,
                    Name = ing.Name,
                    Unit = ing.Unit,
                    RequiredQuantity = required,
                    AvailableQuantity = ing.StockQuantity,
                    ShortfallQuantity = shortfall
                };
            })
            .OrderByDescending(item => item.ShortfallQuantity > 0)
            .ThenBy(item => item.Name)
            .ToList();
    }

    public async Task<List<RecipeRecommendation>> GetRecipeRecommendationsAsync()
    {
        await _dbService.InitializeAsync();

        var db = _dbService.Connection;

        var recipes = await db.Table<Recipe>().ToListAsync();
        var ingredients = await db.Table<Ingredient>().ToListAsync();
        var recipeIngredients = await db.Table<RecipeIngredient>().ToListAsync();

        var recommendations = new List<RecipeRecommendation>();

        foreach (var recipe in recipes)
        {
            var requiredIngredients = recipeIngredients
                .Where(ri => ri.RecipeId == recipe.Id)
                .ToList();

            if (requiredIngredients.Count == 0)
                continue;

            int availableCount = 0;
            var missingIngredients = new List<string>();

            foreach (var required in requiredIngredients)
            {
                var inventoryItem = ingredients.FirstOrDefault(
                    i => i.Id == required.IngredientId);

                if (inventoryItem != null &&
                    inventoryItem.StockQuantity >= required.QuantityRequired)
                {
                    availableCount++;
                }
                else if (inventoryItem != null)
                {
                    missingIngredients.Add(inventoryItem.Name);
                }
            }

            double percentage =
                (double)availableCount / requiredIngredients.Count * 100;

            recommendations.Add(new RecipeRecommendation
            {
                RecipeId = recipe.Id,
                Title = recipe.Title,
                PrepMinutes = recipe.PrepMinutes,
                Instructions = recipe.Instructions,
                MatchPercentage = Math.Round(percentage, 0),
                AvailableIngredientCount = availableCount,
                TotalIngredientCount = requiredIngredients.Count,
                MissingIngredients = missingIngredients
            });
        }

        return recommendations
            .OrderByDescending(r => r.MatchPercentage)
            .ThenBy(r => r.Title)
            .ToList();
    }
}

