using System.ComponentModel;
using System.Runtime.CompilerServices;
using PantryChef.Services;

namespace PantryChef.Views;

public partial class AdminDashboardPage : ContentPage, INotifyPropertyChanged
{
    private readonly GroceryPlannerService _plannerService;
    private readonly AuthService _authService;

    private string _ingredientCount = "—";
    private string _recipeCount = "—";
    private string _lowStockCount = "—";

    public AdminDashboardPage(GroceryPlannerService plannerService, AuthService authService)
    {
        InitializeComponent();
        _plannerService = plannerService;
        _authService = authService;
        BindingContext = this;
    }

    public string IngredientCount
    {
        get => _ingredientCount;
        set => SetField(ref _ingredientCount, value);
    }

    public string RecipeCount
    {
        get => _recipeCount;
        set => SetField(ref _recipeCount, value);
    }

    public string LowStockCount
    {
        get => _lowStockCount;
        set => SetField(ref _lowStockCount, value);
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        var ingredients = await _plannerService.GetIngredientsAsync();
        var recipes = await _plannerService.GetRecipesAsync();
        var lowStock = ingredients.Count(i => i.StockQuantity <= 0);

        IngredientCount = ingredients.Count.ToString();
        RecipeCount = recipes.Count.ToString();
        LowStockCount = lowStock.ToString();
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private async void OnIngredientsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync("//IngredientsPage");

    private async void OnRecipesClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync("//RecipesPage");

    private async void OnGroceryListClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync("//GroceryListPage");

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        _authService.Logout();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}