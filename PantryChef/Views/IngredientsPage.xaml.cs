
using PantryChef.Models;
using PantryChef.Services;

namespace PantryChef.Views;

public partial class IngredientsPage : ContentPage
{
    private readonly GroceryPlannerService _plannerService;
    private readonly AuthService _authService;

    private int _editingIngredientId = 0;

    public IngredientsPage(
        GroceryPlannerService plannerService,
        AuthService authService)
    {
        InitializeComponent();

        _plannerService = plannerService;
        _authService = authService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        IngredientsList.ItemsSource =
            await _plannerService.GetIngredientsAsync();

        RecommendationsList.ItemsSource =
            await _plannerService.GetRecipeRecommendationsAsync();
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            await DisplayAlert("Invalid Input",
                "Please enter an ingredient name.", "OK");
            return;
        }

        if (!double.TryParse(QtyEntry.Text, out double qty) || qty < 0)
        {
            await DisplayAlert("Invalid Quantity",
                "Please enter a valid quantity of zero or greater.", "OK");
            return;
        }

        await _plannerService.SaveIngredientAsync(new Ingredient
        {
            Id = _editingIngredientId,
            Name = NameEntry.Text.Trim(),
            Unit = string.IsNullOrWhiteSpace(UnitEntry.Text)
                ? "pcs"
                : UnitEntry.Text.Trim(),
            StockQuantity = qty
        });

        await DisplayAlert("Success",
            _editingIngredientId == 0
                ? "Ingredient added successfully."
                : "Ingredient updated successfully.",
            "OK");

        ClearForm();
        await ReloadAsync();
    }

    private void OnEditClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Ingredient item })
        {
            _editingIngredientId = item.Id;

            NameEntry.Text = item.Name;
            UnitEntry.Text = item.Unit;
            QtyEntry.Text = item.StockQuantity.ToString();

            FormTitle.Text = "Edit Ingredient";

            NameEntry.Focus();
        }
    }

    private void OnCancelEditClicked(object? sender, EventArgs e)
    {
        ClearForm();
    }

    private void ClearForm()
    {
        _editingIngredientId = 0;

        NameEntry.Text = string.Empty;
        UnitEntry.Text = string.Empty;
        QtyEntry.Text = string.Empty;

        FormTitle.Text = "Add Ingredient";
    }

    private async void OnIncrementClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Ingredient item })
        {
            item.StockQuantity += 1;

            await _plannerService.SaveIngredientAsync(item);
            await ReloadAsync();
        }
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: int id })
        {
            bool confirm = await DisplayAlert(
                "Delete Ingredient",
                "Are you sure you want to permanently delete this ingredient?",
                "Delete",
                "Cancel");

            if (!confirm)
                return;

            await _plannerService.DeleteIngredientAsync(id);

            if (_editingIngredientId == id)
                ClearForm();

            await ReloadAsync();
        }
    }

    private async void OnBackToDashboardClicked(object? sender, EventArgs e)
    {
        string route = _authService.CurrentUser?.Role == "Admin"
            ? "//AdminDashboardPage"
            : "//UserDashboardPage";

        await Shell.Current.GoToAsync(route);
    }
}
