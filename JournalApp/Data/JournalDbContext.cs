// File: Data/JournalDbContext.cs
using Microsoft.EntityFrameworkCore;
using JournalApp.Data.Models;

namespace JournalApp.Data
{
    // Database context class managing entity configurations and data access for the journal application
    public class JournalDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<JournalEntry> JournalEntries { get; set; }

        public JournalDbContext(DbContextOptions<JournalDbContext> options)
            : base(options)
        {
        }

        // Configures entity relationships, constraints, and database schema
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureUserEntity(modelBuilder);
            ConfigureJournalEntryEntity(modelBuilder);
        }

        // Initializes database with default records if no data exists
        public void SeedDefaultData()
        {
            try
            {
                if (!CheckAdminUserExists())
                {
                    var adminAccount = CreateDefaultAdminUser();
                    Users.Add(adminAccount);
                    SaveChanges();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error seeding default data: {ex.Message}");
            }
        }

        // Private utility: Sets up User table schema and constraints
        private void ConfigureUserEntity(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.UserId);

                // Enforce unique username constraint
                entity.HasIndex(e => e.Username).IsUnique();

                // Set automatic timestamp for record creation
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            });
        }

        // Private utility: Sets up JournalEntry table schema and relationships
        private void ConfigureJournalEntryEntity(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<JournalEntry>(entity =>
            {
                entity.HasKey(e => e.EntryId);

                // Enforce constraint: only one entry allowed per user per date
                entity.HasIndex(e => new { e.UserId, e.EntryDate }).IsUnique();

                // Configure automatic timestamps
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

                // Define foreign key relationship between User and JournalEntry
                entity.HasOne(e => e.User)
                    .WithMany(u => u.JournalEntries)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        // Private utility: Verifies if admin account already exists in database
        private bool CheckAdminUserExists()
        {
            return Users.Any(u => u.Username == "admin");
        }

        // Private utility: Creates a new admin user object with default credentials
        private User CreateDefaultAdminUser()
        {
            return new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                FullName = "Admin User",
                Email = "admin@journal.app",
                CreatedAt = DateTime.Now,
                Theme = "Light",
                IsActive = true
            };
        }
    }
}
