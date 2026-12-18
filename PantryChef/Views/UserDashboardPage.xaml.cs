using PantryChef.Services;

namespace PantryChef.Views;

public partial class UserDashboardPage : ContentPage
{
    private readonly AuthService _authService;

    public UserDashboardPage(AuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    private async void OnIngredientsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//IngredientsPage");
    }

    private async void OnRecipesClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//RecipesPage");
    }

    private async void OnGroceryListClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//GroceryListPage");
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        _authService.Logout();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}