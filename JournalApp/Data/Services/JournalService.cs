// File: Data/Services/JournalService.cs
using JournalApp.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JournalApp.Data.Services
{
    // Service responsible for all CRUD operations related to journal entries
    public class JournalService
    {
        private readonly JournalDbContext _context;
        private readonly AuthService _authService;

        public JournalService(JournalDbContext context, AuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        // Retrieves a journal entry for the authenticated user on a specified date
        public async Task<JournalEntry?> GetEntryByDateAsync(DateTime date)
        {
            try
            {
                if (_authService.CurrentUser == null)
                {
                    return null;
                }

                var normalizedDate = date.Date; // Extract date component only

                return await _context.JournalEntries
                    .FirstOrDefaultAsync(e =>
                        e.UserId == _authService.CurrentUser.UserId &&
                        e.EntryDate.Date == normalizedDate);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving entry by date: {ex.Message}");
                return null;
            }
        }

        // Adds a new journal entry to the database for the current user
        public async Task<(bool Success, string Message)> CreateEntryAsync(JournalEntry entry)
        {
            try
            {
                var authValidation = ValidateAuthentication();
                if (!authValidation.IsValid)
                {
                    return (false, authValidation.ErrorMessage);
                }

                var duplicateCheck = await GetEntryByDateAsync(entry.EntryDate);
                if (duplicateCheck != null)
                {
                    return (false, "An entry for this date already exists");
                }

                PrepareNewEntry(entry);

                _context.JournalEntries.Add(entry);
                await _context.SaveChangesAsync();

                return (true, "Journal entry has been created successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to create entry: {ex.Message}");
            }
        }

        // Modifies an existing journal entry with updated information
        public async Task<(bool Success, string Message)> UpdateEntryAsync(JournalEntry entry)
        {
            try
            {
                var authValidation = ValidateAuthentication();
                if (!authValidation.IsValid)
                {
                    return (false, authValidation.ErrorMessage);
                }

                var existingEntry = await FetchEntryById(entry.EntryId);

                if (existingEntry == null)
                {
                    return (false, "The requested entry could not be found");
                }

                var ownershipCheck = ValidateEntryOwnership(existingEntry);
                if (!ownershipCheck.IsValid)
                {
                    return (false, ownershipCheck.ErrorMessage);
                }

                ApplyEntryUpdates(existingEntry, entry);

                await _context.SaveChangesAsync();

                return (true, "Journal entry has been updated successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to update entry: {ex.Message}");
            }
        }

        // Removes a journal entry from the database permanently
        public async Task<(bool Success, string Message)> DeleteEntryAsync(int entryId)
        {
            try
            {
                var authValidation = ValidateAuthentication();
                if (!authValidation.IsValid)
                {
                    return (false, authValidation.ErrorMessage);
                }

                var targetEntry = await FetchEntryById(entryId);

                if (targetEntry == null)
                {
                    return (false, "The requested entry could not be found");
                }

                var ownershipCheck = ValidateEntryOwnership(targetEntry);
                if (!ownershipCheck.IsValid)
                {
                    return (false, ownershipCheck.ErrorMessage);
                }

                _context.JournalEntries.Remove(targetEntry);
                await _context.SaveChangesAsync();

                return (true, "Journal entry has been deleted successfully");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to delete entry: {ex.Message}");
            }
        }

        // Fetches a paginated list of entries with optional date filtering
        public async Task<(List<JournalEntry> Entries, int TotalCount)> GetEntriesAsync(
            int page = 1, int pageSize = 10, DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                if (_authService.CurrentUser == null)
                {
                    return (new List<JournalEntry>(), 0);
                }

                var baseQuery = BuildUserEntriesQuery();

                var filteredQuery = ApplyDateFilters(baseQuery, startDate, endDate);

                var totalRecords = await filteredQuery.CountAsync();

                var paginatedEntries = await ApplyPagination(filteredQuery, page, pageSize);

                return (paginatedEntries, totalRecords);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving entries: {ex.Message}");
                return (new List<JournalEntry>(), 0);
            }
        }

        // Searches through entries based on title or content matching
        public async Task<List<JournalEntry>> SearchEntriesAsync(string searchTerm)
        {
            try
            {
                if (_authService.CurrentUser == null || string.IsNullOrWhiteSpace(searchTerm))
                {
                    return new List<JournalEntry>();
                }

                var normalizedSearchTerm = searchTerm.ToLower();

                return await _context.JournalEntries
                    .Where(e => e.UserId == _authService.CurrentUser.UserId &&
                        (e.Title.ToLower().Contains(normalizedSearchTerm) ||
                         e.Content.ToLower().Contains(normalizedSearchTerm)))
                    .OrderByDescending(e => e.EntryDate)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error searching entries: {ex.Message}");
                return new List<JournalEntry>();
            }
        }

        // Filters entries based on mood categories and tag selections
        public async Task<List<JournalEntry>> FilterEntriesAsync(
            List<string>? moods = null, List<string>? tags = null)
        {
            try
            {
                if (_authService.CurrentUser == null)
                {
                    return new List<JournalEntry>();
                }

                var baseQuery = BuildUserEntriesQuery();

                var queryWithFilters = ApplyMoodAndTagFilters(baseQuery, moods, tags);

                return await queryWithFilters
                    .OrderByDescending(e => e.EntryDate)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error filtering entries: {ex.Message}");
                return new List<JournalEntry>();
            }
        }

        // Private utility: Validates that a user is authenticated
        private (bool IsValid, string ErrorMessage) ValidateAuthentication()
        {
            if (_authService.CurrentUser == null)
            {
                return (false, "Authentication is required");
            }

            return (true, string.Empty);
        }

        // Private utility: Retrieves an entry by its ID
        private async Task<JournalEntry?> FetchEntryById(int entryId)
        {
            return await _context.JournalEntries
                .FirstOrDefaultAsync(e => e.EntryId == entryId);
        }

        // Private utility: Verifies that the entry belongs to the current user
        private (bool IsValid, string ErrorMessage) ValidateEntryOwnership(JournalEntry entry)
        {
            if (entry.UserId != _authService.CurrentUser!.UserId)
            {
                return (false, "You do not have permission to access this entry");
            }

            return (true, string.Empty);
        }

        // Private utility: Initializes a new entry with required metadata
        private void PrepareNewEntry(JournalEntry entry)
        {
            entry.UserId = _authService.CurrentUser!.UserId;
            entry.CreatedAt = DateTime.Now;
            entry.UpdatedAt = DateTime.Now;
            entry.WordCount = CalculateWordCount(entry.Content);
        }

        // Private utility: Updates existing entry fields with new values
        private void ApplyEntryUpdates(JournalEntry existingEntry, JournalEntry updatedEntry)
        {
            existingEntry.Title = updatedEntry.Title;
            existingEntry.Content = updatedEntry.Content;
            existingEntry.PrimaryMood = updatedEntry.PrimaryMood;
            existingEntry.SecondaryMoods = updatedEntry.SecondaryMoods;
            existingEntry.Category = updatedEntry.Category;
            existingEntry.Tags = updatedEntry.Tags;
            existingEntry.UpdatedAt = DateTime.Now;
            existingEntry.WordCount = CalculateWordCount(updatedEntry.Content);
        }

        // Private utility: Creates base query for current user's entries
        private IQueryable<JournalEntry> BuildUserEntriesQuery()
        {
            return _context.JournalEntries
                .Where(e => e.UserId == _authService.CurrentUser!.UserId);
        }

        // Private utility: Applies date range filters to query
        private IQueryable<JournalEntry> ApplyDateFilters(
            IQueryable<JournalEntry> query, DateTime? startDate, DateTime? endDate)
        {
            if (startDate.HasValue)
            {
                query = query.Where(e => e.EntryDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(e => e.EntryDate <= endDate.Value);
            }

            return query;
        }

        // Private utility: Applies pagination to query results
        private async Task<List<JournalEntry>> ApplyPagination(
            IQueryable<JournalEntry> query, int page, int pageSize)
        {
            var skipCount = (page - 1) * pageSize;

            return await query
                .OrderByDescending(e => e.EntryDate)
                .Skip(skipCount)
                .Take(pageSize)
                .ToListAsync();
        }

        // Private utility: Applies mood and tag filters to query
        private IQueryable<JournalEntry> ApplyMoodAndTagFilters(
            IQueryable<JournalEntry> query, List<string>? moods, List<string>? tags)
        {
            if (moods != null && moods.Any())
            {
                query = query.Where(e =>
                    moods.Contains(e.PrimaryMood) ||
                    (e.SecondaryMoods != null && moods.Any(m => e.SecondaryMoods.Contains(m))));
            }

            if (tags != null && tags.Any())
            {
                query = query.Where(e =>
                    e.Tags != null && tags.Any(t => e.Tags.Contains(t)));
            }

            return query;
        }

        // Private utility: Counts words in the provided text content
        private int CalculateWordCount(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return 0;
            }

            var words = content.Split(new[] { ' ', '\n', '\r', '\t' },
                StringSplitOptions.RemoveEmptyEntries);

            return words.Length;
        }
    }
}
