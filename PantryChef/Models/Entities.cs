using SQLite;

namespace PantryChef.Models;

[Table("Users")]
public class UserAccount
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, NotNull]
    public string Username { get; set; } = string.Empty;

    [NotNull]
    public string PasswordHash { get; set; } = string.Empty;

    [NotNull]
    public string Role { get; set; } = "User";
}

[Table("Ingredients")]
public class Ingredient
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, NotNull]
    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = "pcs";
    public double StockQuantity { get; set; }
   
}

[Table("Recipes")]
public class Recipe
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Title { get; set; } = string.Empty;

    public int PrepMinutes { get; set; } = 15;
    public string Instructions { get; set; } = string.Empty;
}

[Table("RecipeIngredients")]
public class RecipeIngredient
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int RecipeId { get; set; }

    [Indexed]
    public int IngredientId { get; set; }

    public double QuantityRequired { get; set; } = 1;
}

public class SelectableRecipeItem
{
    public int RecipeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int PrepMinutes { get; set; }
    public bool IsSelected { get; set; }
}

public class GroceryListItemDto
{
    public int IngredientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "pcs";
    public double RequiredQuantity { get; set; }
    public double AvailableQuantity { get; set; }
    public double ShortfallQuantity { get; set; }
}

public class RecipeIngredientSelection
{
    public int IngredientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "pcs";
    public double Quantity { get; set; }
}


public class RecipeRecommendation
{
    public int RecipeId { get; set; }

    public string Title { get; set; } = string.Empty;

    public int PrepMinutes { get; set; }

    public string Instructions { get; set; } = string.Empty;

    public double MatchPercentage { get; set; }

    public int AvailableIngredientCount { get; set; }

    public int TotalIngredientCount { get; set; }

    public List<string> MissingIngredients { get; set; } = new();

    public string MissingIngredientsText =>
    MissingIngredients.Count == 0
        ? "None"
        : string.Join(", ", MissingIngredients);
}
