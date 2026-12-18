
using PantryChef.Models;
using PantryChef.Services;
using System.Collections.ObjectModel;

namespace PantryChef.Views;

public partial class RecipesPage : ContentPage
{
    private readonly AuthService _authService;
    private readonly GroceryPlannerService _groceryPlannerService;

    private int _selectedRecipeId = 0;

    private ObservableCollection<RecipeIngredientSelection> _selectedIngredients = new();

    public RecipesPage(
        AuthService authService,
        GroceryPlannerService groceryPlannerService)
    {
        InitializeComponent();

        _authService = authService;
        _groceryPlannerService = groceryPlannerService;

        SelectedIngredientsList.ItemsSource = _selectedIngredients;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadRecipesAsync();
        await LoadIngredientsAsync();
    }

    private async Task LoadRecipesAsync()
    {
        RecipesList.ItemsSource =
            await _groceryPlannerService.GetRecipesAsync();
    }

    private async Task LoadIngredientsAsync()
    {
        IngredientPicker.ItemsSource =
            await _groceryPlannerService.GetIngredientsAsync();
    }

    private async void OnAddIngredientClicked(object? sender, EventArgs e)
    {
        if (IngredientPicker.SelectedItem is not Ingredient ingredient)
        {
            await DisplayAlert("Required", "Please select an ingredient.", "OK");
            return;
        }

        if (!double.TryParse(QuantityEntry.Text, out double quantity) ||
            quantity <= 0)
        {
            await DisplayAlert("Invalid Quantity", "Please enter a quantity greater than zero.", "OK");
            return;
        }

        if (_selectedIngredients.Any(x => x.IngredientId == ingredient.Id))
        {
            await DisplayAlert("Already Added", "This ingredient is already in the recipe.", "OK");
            return;
        }

        _selectedIngredients.Add(new RecipeIngredientSelection
        {
            IngredientId = ingredient.Id,
            Name = ingredient.Name,
            Unit = ingredient.Unit,
            Quantity = quantity
        });

        IngredientPicker.SelectedItem = null;
        QuantityEntry.Text = string.Empty;
    }

    private void OnRemoveIngredientClicked(object? sender, EventArgs e)
    {
        if (sender is Button
            {
                CommandParameter: RecipeIngredientSelection item
            })
        {
            _selectedIngredients.Remove(item);
        }
    }

    private async void OnSaveRecipeClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text))
        {
            await DisplayAlert("Required", "Please enter a recipe name.", "OK");
            return;
        }

        if (_selectedIngredients.Count == 0)
        {
            await DisplayAlert("Required", "Please add at least one ingredient.", "OK");
            return;
        }

        int.TryParse(PrepEntry.Text, out int prepMinutes);

        if (prepMinutes <= 0)
            prepMinutes = 15;

        var recipe = new Recipe
        {
            Id = _selectedRecipeId,
            Title = TitleEntry.Text.Trim(),
            PrepMinutes = prepMinutes,
            Instructions = InstructionsEditor.Text?.Trim() ?? string.Empty
        };

        await _groceryPlannerService.SaveRecipeAsync(
            recipe,
            _selectedIngredients.Select(x =>
                (x.IngredientId, x.Quantity)));

        await DisplayAlert("Success", "Recipe saved successfully!", "OK");

        ClearForm();
        await LoadRecipesAsync();
    }

    private async void OnEditRecipeClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Recipe recipe })
        {
            _selectedRecipeId = recipe.Id;

            TitleEntry.Text = recipe.Title;
            PrepEntry.Text = recipe.PrepMinutes.ToString();
            InstructionsEditor.Text = recipe.Instructions;

            _selectedIngredients.Clear();

            var savedIngredients =
                await _groceryPlannerService.GetRecipeIngredientsAsync(recipe.Id);

            foreach (var item in savedIngredients)
                _selectedIngredients.Add(item);
        }
    }

    private async void OnDeleteRecipeClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int id })
        {
            bool confirm = await DisplayAlert(
                "Delete Recipe",
                "Are you sure you want to delete this recipe?",
                "Yes",
                "No");

            if (!confirm)
                return;

            await _groceryPlannerService.DeleteRecipeAsync(id);

            await DisplayAlert("Deleted", "Recipe deleted successfully.", "OK");

            ClearForm();
            await LoadRecipesAsync();
        }
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        ClearForm();
    }

    private void ClearForm()
    {
        _selectedRecipeId = 0;

        TitleEntry.Text = string.Empty;
        PrepEntry.Text = string.Empty;
        InstructionsEditor.Text = string.Empty;

        IngredientPicker.SelectedItem = null;
        QuantityEntry.Text = string.Empty;

        _selectedIngredients.Clear();
    }

    private async void OnBackToDashboardClicked(object? sender, EventArgs e)
    {
        string route = _authService.CurrentUser?.Role == "Admin"
            ? "//AdminDashboardPage"
            : "//UserDashboardPage";

        await Shell.Current.GoToAsync(route);
    }
}
