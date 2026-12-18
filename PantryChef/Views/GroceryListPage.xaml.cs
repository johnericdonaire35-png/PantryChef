
using PantryChef.ViewModels;
using PantryChef.Services;

namespace PantryChef.Views;

public partial class GroceryListPage : ContentPage
{
    private readonly AuthService _authService;

    public GroceryListPage(GroceryListViewModel viewModel, AuthService authService)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _authService = authService;
    }

    private async void OnBackToDashboardClicked(object? sender, EventArgs e)
    {
        string route = _authService.CurrentUser?.Role == "Admin"
            ? "//AdminDashboardPage"
            : "//UserDashboardPage";

        await Shell.Current.GoToAsync(route);
    }
}
