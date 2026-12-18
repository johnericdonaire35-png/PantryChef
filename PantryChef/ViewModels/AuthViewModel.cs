using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PantryChef.Services;

namespace PantryChef.ViewModels;

public partial class AuthViewModel : ObservableObject
{
    private readonly AuthService _authService;

    public AuthViewModel(AuthService authService)
    {
        _authService = authService;
    }

    [ObservableProperty]
    private string username = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string selectedRole = "User";

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private bool isBusy;

    public List<string> Roles { get; } = ["User", "Admin"];

    [RelayCommand]
    public async Task LoginAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = string.Empty;

        try
        {
            var result = await _authService.LoginAsync(Username, Password);
            StatusMessage = result.Message;
            if (!result.Success) return;

            Password = string.Empty;
            var route = string.Equals(_authService.CurrentUser?.Role, "Admin", StringComparison.OrdinalIgnoreCase)
                ? "//AdminDashboardPage"
                : "//UserDashboardPage";
            await Shell.Current.GoToAsync(route);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task RegisterAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = string.Empty;

        try
        {
            var result = await _authService.RegisterAsync(Username, Password, SelectedRole);
            StatusMessage = result.Message;
            if (!result.Success) return;

            Password = string.Empty;
            var route = string.Equals(_authService.CurrentUser?.Role, "Admin", StringComparison.OrdinalIgnoreCase)
                ? "//AdminDashboardPage"
                : "//UserDashboardPage";
            await Shell.Current.GoToAsync(route);
        }
        finally
        {
            IsBusy = false;
        }
    }
}