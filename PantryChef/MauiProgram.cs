using Microsoft.Extensions.Logging;
using PantryChef.Services;
using PantryChef.ViewModels;
using PantryChef.Views;

namespace PantryChef;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<GroceryPlannerService>();
        builder.Services.AddSingleton<RecipeService>();

        builder.Services.AddTransient<AuthViewModel>();
        builder.Services.AddTransient<GroceryListViewModel>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<UserDashboardPage>();
        builder.Services.AddTransient<AdminDashboardPage>();
        builder.Services.AddTransient<IngredientsPage>();
        builder.Services.AddTransient<RecipesPage>();
        builder.Services.AddTransient<GroceryListPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}