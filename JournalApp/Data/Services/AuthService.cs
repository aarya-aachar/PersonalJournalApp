// File: Data/Services/AuthService.cs
using JournalApp.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace JournalApp.Data.Services
{
    // Service responsible for managing user authentication and active sessions in Blazor Server
    public class AuthService
    {
        private readonly IServiceProvider _serviceProvider;

        // Stores the authenticated user for the current session instance
        private User? _currentUser;

        public AuthService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        // Returns the user who is currently logged into this session
        public User? CurrentUser => _currentUser;

        // Checks whether any user is currently authenticated in this session
        public bool IsAuthenticated => _currentUser != null;

        // Validates user credentials and establishes an authenticated session
        public async Task<(bool Success, string Message)> LoginAsync(
            string username,
            string password)
        {
            try
            {
                ValidateLoginInput(username, password);

                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<JournalDbContext>();

                var userRecord = await FetchUserByUsername(context, username);

                if (userRecord == null)
                {
                    return (false, "Invalid username or password");
                }

                bool passwordMatches = VerifyPasswordHash(password, userRecord.PasswordHash);

                if (!passwordMatches)
                {
                    return (false, "Invalid username or password");
                }

                await UpdateUserLastLogin(context, userRecord);

                _currentUser = userRecord;

                LogUserActivity($"=== USER LOGGED IN: {userRecord.Username} ===");

                return (true, "Login successful");
            }
            catch (ArgumentNullException)
            {
                return (false, "Username and password are required");
            }
            catch (Exception ex)
            {
                LogUserActivity($"=== LOGIN ERROR: {ex.Message} ===");
                return (false, $"Login error: {ex.Message}");
            }
        }

        // Creates a new user account in the system with validation
        public async Task<(bool Success, string Message)> RegisterAsync(
            string username,
            string password,
            string? email = null,
            string? fullName = null)
        {
            try
            {
                var validationResult = ValidateRegistrationInput(username, password);

                if (!validationResult.IsValid)
                {
                    return (false, validationResult.ErrorMessage);
                }

                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<JournalDbContext>();

                var usernameExists = await CheckUsernameExists(context, username);

                if (usernameExists)
                {
                    return (false, "Username already taken");
                }

                if (!string.IsNullOrWhiteSpace(email))
                {
                    var emailExists = await CheckEmailExists(context, email);

                    if (emailExists)
                    {
                        return (false, "Email already in use");
                    }
                }

                var newUser = CreateNewUser(username, password, email, fullName);

                context.Users.Add(newUser);
                await context.SaveChangesAsync();

                LogUserActivity($"=== USER REGISTERED: {newUser.Username} ===");

                return (true, "Registration successful! Please login.");
            }
            catch (Exception ex)
            {
                LogUserActivity($"=== REGISTRATION ERROR: {ex.Message} ===");
                return (false, $"Registration error: {ex.Message}");
            }
        }

        // Terminates the current user session and clears authentication state
        public void Logout()
        {
            try
            {
                if (_currentUser != null)
                {
                    LogUserActivity($"=== USER LOGGED OUT: {_currentUser.Username} ===");
                    _currentUser = null;
                }
            }
            catch (Exception ex)
            {
                LogUserActivity($"=== LOGOUT ERROR: {ex.Message} ===");
                _currentUser = null;
            }
        }

        // Modifies the theme setting for the currently authenticated user
        public async Task<bool> UpdateThemeAsync(string theme)
        {
            try
            {
                if (_currentUser == null)
                {
                    return false;
                }

                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<JournalDbContext>();

                var userEntity = await context.Users.FindAsync(_currentUser.UserId);

                if (userEntity == null)
                {
                    return false;
                }

                userEntity.Theme = theme;
                await context.SaveChangesAsync();

                // Synchronize the cached user object with database changes
                _currentUser.Theme = theme;

                return true;
            }
            catch (Exception ex)
            {
                LogUserActivity($"=== THEME UPDATE ERROR: {ex.Message} ===");
                return false;
            }
        }

        // Private utility: Ensures login credentials are not empty
        private void ValidateLoginInput(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentNullException(nameof(username));
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentNullException(nameof(password));
            }
        }

        // Private utility: Retrieves active user by username from database
        private async Task<User?> FetchUserByUsername(JournalDbContext context, string username)
        {
            return await context.Users
                .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);
        }

        // Private utility: Verifies if provided password matches stored hash
        private bool VerifyPasswordHash(string plainPassword, string storedHash)
        {
            return BCrypt.Net.BCrypt.Verify(plainPassword, storedHash);
        }

        // Private utility: Updates the last login timestamp for a user
        private async Task UpdateUserLastLogin(JournalDbContext context, User user)
        {
            user.LastLoginAt = DateTime.UtcNow;
            await context.SaveChangesAsync();
        }

        // Private utility: Validates registration data and returns result
        private (bool IsValid, string ErrorMessage) ValidateRegistrationInput(
            string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return (false, "Username is required");
            }

            if (username.Length < 3)
            {
                return (false, "Username must be at least 3 characters");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                return (false, "Password is required");
            }

            if (password.Length < 6)
            {
                return (false, "Password must be at least 6 characters");
            }

            return (true, string.Empty);
        }

        // Private utility: Checks if username is already registered
        private async Task<bool> CheckUsernameExists(JournalDbContext context, string username)
        {
            return await context.Users.AnyAsync(u => u.Username == username);
        }

        // Private utility: Checks if email address is already in use
        private async Task<bool> CheckEmailExists(JournalDbContext context, string email)
        {
            return await context.Users.AnyAsync(u => u.Email == email);
        }

        // Private utility: Constructs a new user object with provided details
        private User CreateNewUser(string username, string password,
            string? email, string? fullName)
        {
            return new User
            {
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Email = email,
                FullName = fullName,
                CreatedAt = DateTime.UtcNow,
                Theme = "Light",
                IsActive = true
            };
        }

        // Private utility: Writes activity information to debug output
        private void LogUserActivity(string message)
        {
            System.Diagnostics.Debug.WriteLine(message);
        }
    }
}
