
using System.Security.Cryptography;
using System.Text;
using PantryChef.Models;
using SQLite;

namespace PantryChef.Services;

public class DatabaseService
{
    private SQLiteAsyncConnection? _db;

    public async Task InitializeAsync()
    {
        if (_db is not null)
            return;

        var dbPath = Path.Combine(
            FileSystem.AppDataDirectory,
            "pantrychef.db3");

        _db = new SQLiteAsyncConnection(dbPath);

        await _db.CreateTableAsync<UserAccount>();
        await _db.CreateTableAsync<Ingredient>();
        await _db.CreateTableAsync<Recipe>();
        await _db.CreateTableAsync<RecipeIngredient>();

        await SeedAsync();
    }

    public SQLiteAsyncConnection Connection =>
        _db ?? throw new InvalidOperationException(
            "DatabaseService has not been initialized.");

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(password));

        return Convert.ToHexString(bytes);
    }

    private async Task SeedAsync()
    {
        var db = Connection;

        // Seed default accounts.
        if (await db.Table<UserAccount>().CountAsync() == 0)
        {
            await db.InsertAllAsync(new[]
            {
                new UserAccount
                {
                    Username = "admin",
                    PasswordHash = HashPassword("admin123"),
                    Role = "Admin"
                },
                new UserAccount
                {
                    Username = "chef",
                    PasswordHash = HashPassword("chef123"),
                    Role = "User"
                }
            });
        }

        // Seed initial inventory if the table is empty.
        if (await db.Table<Ingredient>().CountAsync() == 0)
        {
            await db.InsertAllAsync(new[]
            {
                new Ingredient
                {
                    Name = "Eggs",
                    Unit = "pcs",
                    StockQuantity = 6,
                    
                },
                new Ingredient
                {
                    Name = "Garlic",
                    Unit = "cloves",
                    StockQuantity = 4,
                },
                new Ingredient
                {
                    Name = "Pasta",
                    Unit = "g",
                    StockQuantity = 500,
                    
                },
                new Ingredient
                {
                    Name = "Butter",
                    Unit = "g",
                    StockQuantity = 120,
                    

                }
            });
        }

        // Add any missing ingredients needed by the recipes.
        // Existing inventory quantities will not be overwritten.
        await EnsureIngredientAsync("Eggs", "pcs");
        await EnsureIngredientAsync("Flour", "g");
        await EnsureIngredientAsync("Milk", "ml");
        await EnsureIngredientAsync("Sugar", "g");
        await EnsureIngredientAsync("Butter", "g");
        await EnsureIngredientAsync("Pasta", "g");
        await EnsureIngredientAsync("Garlic", "cloves");
        await EnsureIngredientAsync("Salt", "g");
        await EnsureIngredientAsync("Cheese", "g");
        await EnsureIngredientAsync("Bread", "slices");
        await EnsureIngredientAsync("Bananas", "pcs");

        // Seed the five built-in recipes.
        await SeedRecipeAsync(
            "Pancakes",
            15,
            "1. Mix flour, eggs, milk, and sugar in a bowl. " +
            "2. Melt butter in a pan. " +
            "3. Pour the batter into the pan. " +
            "4. Cook both sides until golden brown.",
            ("Flour", 120),
            ("Eggs", 1),
            ("Milk", 150),
            ("Sugar", 20),
            ("Butter", 15)
        );

        await SeedRecipeAsync(
            "Garlic Butter Pasta",
            20,
            "1. Boil pasta until tender. " +
            "2. Melt butter in a pan. " +
            "3. Saute garlic. " +
            "4. Add cooked pasta and salt. " +
            "5. Mix well and serve.",
            ("Pasta", 250),
            ("Garlic", 3),
            ("Butter", 60),
            ("Salt", 2)
        );

        await SeedRecipeAsync(
            "Cheese Omelette",
            10,
            "1. Beat eggs with milk and salt. " +
            "2. Pour the mixture into a heated pan. " +
            "3. Add cheese. " +
            "4. Fold the omelette and cook until done.",
            ("Eggs", 2),
            ("Cheese", 30),
            ("Milk", 30),
            ("Salt", 1)
        );

        await SeedRecipeAsync(
            "French Toast",
            15,
            "1. Beat eggs, milk, and sugar in a bowl. " +
            "2. Dip bread slices into the mixture. " +
            "3. Melt butter in a pan. " +
            "4. Cook bread on both sides until golden brown.",
            ("Bread", 2),
            ("Eggs", 1),
            ("Milk", 60),
            ("Sugar", 10),
            ("Butter", 10)
        );

        await SeedRecipeAsync(
            "Banana Muffins",
            30,
            "1. Mash the bananas. " +
            "2. Mix flour, eggs, butter, and sugar. " +
            "3. Add mashed bananas and combine. " +
            "4. Pour into muffin molds. " +
            "5. Bake at 180 degrees Celsius until cooked.",
            ("Flour", 120),
            ("Bananas", 2),
            ("Eggs", 1),
            ("Butter", 40),
            ("Sugar", 40)
        );
    }

    private async Task EnsureIngredientAsync(
        string name,
        string unit)
    {
        var db = Connection;

        var existing = await db.Table<Ingredient>()
            .Where(i => i.Name == name)
            .FirstOrDefaultAsync();

        if (existing is not null)
            return;

        await db.InsertAsync(new Ingredient
        {
            Name = name,
            Unit = unit,
            StockQuantity = 0,
            
        });
    }

    private async Task SeedRecipeAsync(
        string title,
        int prepMinutes,
        string instructions,
        params (string IngredientName, double Quantity)[] ingredients)
    {
        var db = Connection;

        var recipe = await db.Table<Recipe>()
            .Where(r => r.Title == title)
            .FirstOrDefaultAsync();

        // Create the recipe only if it does not already exist.
        if (recipe is null)
        {
            recipe = new Recipe
            {
                Title = title,
                PrepMinutes = prepMinutes,
                Instructions = instructions
            };

            await db.InsertAsync(recipe);
        }

        // Ensure all ingredient relationships exist.
        foreach (var item in ingredients)
        {
            var ingredient = await db.Table<Ingredient>()
                .Where(i => i.Name == item.IngredientName)
                .FirstOrDefaultAsync();

            if (ingredient is null)
                continue;

            var link = await db.Table<RecipeIngredient>()
                .Where(ri =>
                    ri.RecipeId == recipe.Id &&
                    ri.IngredientId == ingredient.Id)
                .FirstOrDefaultAsync();

            if (link is null)
            {
                await db.InsertAsync(new RecipeIngredient
                {
                    RecipeId = recipe.Id,
                    IngredientId = ingredient.Id,
                    QuantityRequired = item.Quantity
                });
            }
            else
            {
                link.QuantityRequired = item.Quantity;
                await db.UpdateAsync(link);
            }
        }
    }
}
