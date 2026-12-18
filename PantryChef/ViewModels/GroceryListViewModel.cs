using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PantryChef.Models;
using PantryChef.Services;

namespace PantryChef.ViewModels;

public partial class GroceryListViewModel : ObservableObject
{
    private readonly GroceryPlannerService _plannerService;

    public GroceryListViewModel(GroceryPlannerService plannerService)
    {
        _plannerService = plannerService;
    }

    public ObservableCollection<SelectableRecipeItem> Recipes { get; } = [];
    public ObservableCollection<GroceryListItemDto> GroceryItems { get; } = [];

    [ObservableProperty]
    private bool isBusy;

    [RelayCommand]
    public async Task LoadRecipesAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var recipes = await _plannerService.GetRecipesAsync();
            Recipes.Clear();
            foreach (var r in recipes)
            {
                Recipes.Add(new SelectableRecipeItem
                {
                    RecipeId = r.Id,
                    Title = r.Title,
                    PrepMinutes = r.PrepMinutes,
                    IsSelected = false
                });
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task GenerateGroceryListAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var selectedIds = Recipes.Where(r => r.IsSelected).Select(r => r.RecipeId);
            var items = await _plannerService.BuildGroceryListAsync(selectedIds);

            GroceryItems.Clear();
            foreach (var item in items)
                GroceryItems.Add(item);
        }
        finally
        {
            IsBusy = false;
        }
    }
}