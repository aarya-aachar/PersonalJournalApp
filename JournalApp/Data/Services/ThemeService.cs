// File: Data/Services/ThemeService.cs
namespace JournalApp.Data.Services
{
    // Service manages application theme state and notifies subscribers of theme changes
    public class ThemeService
    {
        private string _activeTheme = "Light";

        // Gets or sets the currently active theme and triggers change notifications
        public string CurrentTheme
        {
            get => _activeTheme;
            set
            {
                try
                {
                    if (HasThemeChanged(value))
                    {
                        UpdateTheme(value);
                        NotifyThemeChangeSubscribers();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error updating theme: {ex.Message}");
                }
            }
        }

        // Event raised when theme value changes to notify all subscribers
        public event Action? OnThemeChanged;

        // Private utility: Checks if the new theme differs from current theme
        private bool HasThemeChanged(string newTheme)
        {
            return _activeTheme != newTheme;
        }

        // Private utility: Updates the internal theme state
        private void UpdateTheme(string newTheme)
        {
            _activeTheme = newTheme;
        }

        // Private utility: Invokes the theme change event for all listeners
        private void NotifyThemeChangeSubscribers()
        {
            OnThemeChanged?.Invoke();
        }
    }
}
