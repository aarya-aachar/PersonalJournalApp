// File: Data/JournalDbContextFactory.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace JournalApp.Data
{
    public class JournalDbContextFactory : IDesignTimeDbContextFactory<JournalDbContext>
    {
        public JournalDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<JournalDbContext>();

            // Use the same connection string as in your Program.cs
            optionsBuilder.UseSqlite("Data Source=journalapp.db");

            return new JournalDbContext(optionsBuilder.Options);
        }
    }
}
