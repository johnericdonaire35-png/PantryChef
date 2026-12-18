using PantryChef.Models;

namespace PantryChef.Services;

public class AuthService
{
    private readonly DatabaseService _dbService;

    public AuthService(DatabaseService dbService)
    {
        _dbService = dbService;
    }

    public UserAccount? CurrentUser { get; private set; }

    public async Task<(bool Success, string Message)> LoginAsync(string username, string password)
    {
        await _dbService.InitializeAsync();

        var normalized = username.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized) || string.IsNullOrWhiteSpace(password))
            return (false, "Username and password are required.");

        var hash = DatabaseService.HashPassword(password);
        var user = await _dbService.Connection
            .Table<UserAccount>()
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized && u.PasswordHash == hash);

        if (user is null)
            return (false, "Invalid username or password.");

        CurrentUser = user;
        return (true, $"Welcome back, {user.Username}.");
    }

    public async Task<(bool Success, string Message)> RegisterAsync(string username, string password, string role = "User")
    {
        await _dbService.InitializeAsync();

        var normalized = username.Trim().ToLowerInvariant();
        if (normalized.Length < 3)
            return (false, "Username must be at least 3 characters.");

        if (password.Length < 6)
            return (false, "Password must be at least 6 characters.");

        var existing = await _dbService.Connection
            .Table<UserAccount>()
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalized);

        if (existing is not null)
            return (false, "That username is already taken.");

        var normalizedRole = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "User";
        var account = new UserAccount
        {
            Username = normalized,
            PasswordHash = DatabaseService.HashPassword(password),
            Role = normalizedRole
        };

        await _dbService.Connection.InsertAsync(account);
        CurrentUser = account;
        return (true, "Account created.");
    }

    public void Logout()
    {
        CurrentUser = null;
    }
}