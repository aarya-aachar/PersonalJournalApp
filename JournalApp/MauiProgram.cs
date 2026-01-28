// File: MauiProgram.cs
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using JournalApp.Data;
using JournalApp.Data.Services;

namespace JournalApp
{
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
                });

            // Register Blazor services
            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            // Database path
            var dbPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "journal.db"
            );

            System.Diagnostics.Debug.WriteLine($"=== Database Path: {dbPath} ===");

            // CRITICAL: Register DbContext FIRST
            builder.Services.AddDbContext<JournalDbContext>(options =>
            {
                options.UseSqlite($"Data Source={dbPath}");
            });

            System.Diagnostics.Debug.WriteLine("=== DbContext Registered ===");

            // Register AuthService as Singleton to persist login state
            builder.Services.AddSingleton<AuthService>();

            System.Diagnostics.Debug.WriteLine("=== AuthService Registered (Singleton) ===");

            // Other services as Scoped
            builder.Services.AddScoped<JournalService>();
            builder.Services.AddScoped<AnalyticsService>();
            builder.Services.AddScoped<ExportService>();
            builder.Services.AddSingleton<ThemeService>();


            System.Diagnostics.Debug.WriteLine("=== All Services Registered ===");

            var app = builder.Build();

            System.Diagnostics.Debug.WriteLine("=== App Built ===");

            // Initialize database
            try
            {
                System.Diagnostics.Debug.WriteLine("=== Starting Database Init ===");

                using var scope = app.Services.CreateScope();
                var services = scope.ServiceProvider;

                System.Diagnostics.Debug.WriteLine("=== Scope Created ===");

                var context = services.GetRequiredService<JournalDbContext>();

                System.Diagnostics.Debug.WriteLine("=== DbContext Retrieved ===");

                context.Database.EnsureCreated();

                System.Diagnostics.Debug.WriteLine("=== Database Created ===");

                context.SeedDefaultData();

                System.Diagnostics.Debug.WriteLine("=== Data Seeded ===");
                System.Diagnostics.Debug.WriteLine($"=== Database Location: {dbPath} ===");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"=== DATABASE ERROR ===");
                System.Diagnostics.Debug.WriteLine($"Type: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"Message: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"=== INNER EXCEPTION ===");
                    System.Diagnostics.Debug.WriteLine($"Type: {ex.InnerException.GetType().Name}");
                    System.Diagnostics.Debug.WriteLine($"Message: {ex.InnerException.Message}");
                }
            }

            System.Diagnostics.Debug.WriteLine("=== MauiProgram Complete ===");

            return app;
        }
    }
}