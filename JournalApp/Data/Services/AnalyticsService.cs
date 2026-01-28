// File: Data/Services/AnalyticsService.cs
using JournalApp.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JournalApp.Data.Services
{
    // Analytics service handles all statistical operations and data insights for journal entries
    public class AnalyticsService
    {
        private readonly JournalDbContext _context;
        private readonly AuthService _authService;

        public AnalyticsService(JournalDbContext context, AuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        // Calculates the percentage breakdown of mood categories across journal entries
        public async Task<Dictionary<string, double>> GetMoodDistributionAsync(
            DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                var entriesList = await FetchUserEntriesByDateRange(startDate, endDate);

                if (entriesList.Count == 0)
                {
                    return CreateEmptyMoodDistribution();
                }

                var totalEntryCount = entriesList.Count;
                var positiveCount = CountEntriesByMoodType(entriesList, MoodEnums.PositiveMoods);
                var neutralCount = CountEntriesByMoodType(entriesList, MoodEnums.NeutralMoods);
                var negativeCount = CountEntriesByMoodType(entriesList, MoodEnums.NegativeMoods);

                return new Dictionary<string, double>
                {
                    { "Positive", CalculatePercentage(positiveCount, totalEntryCount) },
                    { "Neutral", CalculatePercentage(neutralCount, totalEntryCount) },
                    { "Negative", CalculatePercentage(negativeCount, totalEntryCount) }
                };
            }
            catch (Exception ex)
            {
                // Log error if logging service is available
                Console.WriteLine($"Error calculating mood distribution: {ex.Message}");
                return CreateEmptyMoodDistribution();
            }
        }

        // Identifies which mood appears most frequently in the entries
        public async Task<string> GetMostFrequentMoodAsync(
            DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                var entriesList = await FetchUserEntriesByDateRange(startDate, endDate);

                if (entriesList.Count == 0)
                {
                    return "No data";
                }

                var moodGroups = entriesList
                    .GroupBy(entry => entry.PrimaryMood)
                    .OrderByDescending(group => group.Count())
                    .FirstOrDefault();

                return moodGroups?.Key ?? "No data";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error finding most frequent mood: {ex.Message}");
                return "No data";
            }
        }

        // Determines how many consecutive days the user has written entries
        public async Task<int> GetCurrentStreakAsync()
        {
            try
            {
                if (_authService.CurrentUser == null)
                {
                    return 0;
                }

                var entryDates = await _context.JournalEntries
                    .Where(e => e.UserId == _authService.CurrentUser.UserId)
                    .OrderByDescending(e => e.EntryDate)
                    .Select(e => e.EntryDate.Date)
                    .ToListAsync();

                if (entryDates.Count == 0)
                {
                    return 0;
                }

                return CalculateStreakFromDates(entryDates);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating current streak: {ex.Message}");
                return 0;
            }
        }

        // Retrieves the maximum consecutive day streak achieved by the user
        public async Task<int> GetLongestStreakAsync()
        {
            try
            {
                if (_authService.CurrentUser == null)
                {
                    return 0;
                }

                var entryDates = await _context.JournalEntries
                    .Where(e => e.UserId == _authService.CurrentUser.UserId)
                    .OrderBy(e => e.EntryDate)
                    .Select(e => e.EntryDate.Date)
                    .ToListAsync();

                if (entryDates.Count == 0)
                {
                    return 0;
                }

                return FindLongestStreakInDates(entryDates);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating longest streak: {ex.Message}");
                return 0;
            }
        }

        // Counts days without journal entries within a specified time period
        public async Task<int> GetMissedDaysAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                if (_authService.CurrentUser == null)
                {
                    return 0;
                }

                var rangeStart = startDate ?? DateTime.Today.AddMonths(-1);
                var rangeEnd = endDate ?? DateTime.Today;

                var datesWithEntries = await _context.JournalEntries
                    .Where(e => e.UserId == _authService.CurrentUser.UserId &&
                        e.EntryDate >= rangeStart && e.EntryDate <= rangeEnd)
                    .Select(e => e.EntryDate.Date)
                    .ToListAsync();

                var daysInRange = (rangeEnd - rangeStart).Days + 1;
                var missedDays = daysInRange - datesWithEntries.Count;

                return missedDays;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating missed days: {ex.Message}");
                return 0;
            }
        }

        // Returns the most frequently used tags along with their usage frequency
        public async Task<Dictionary<string, int>> GetMostUsedTagsAsync(
            int topN = 10, DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                var entriesList = await FetchUserEntriesByDateRange(startDate, endDate);
                var tagFrequencyMap = BuildTagFrequencyMap(entriesList);

                return tagFrequencyMap
                    .OrderByDescending(pair => pair.Value)
                    .Take(topN)
                    .ToDictionary(pair => pair.Key, pair => pair.Value);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error retrieving most used tags: {ex.Message}");
                return new Dictionary<string, int>();
            }
        }

        // Computes the mean word count across all entries in the specified range
        public async Task<double> GetAverageWordCountAsync(
            DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                var entriesList = await FetchUserEntriesByDateRange(startDate, endDate);

                if (entriesList.Count == 0)
                {
                    return 0;
                }

                var averageWords = entriesList.Average(e => e.WordCount);
                return Math.Round(averageWords, 1);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating average word count: {ex.Message}");
                return 0;
            }
        }

        // Analyzes word count trends grouped by month over a specified period
        public async Task<Dictionary<string, double>> GetWordCountTrendAsync(int months = 6)
        {
            try
            {
                if (_authService.CurrentUser == null)
                {
                    return new Dictionary<string, double>();
                }

                var startingDate = DateTime.Today.AddMonths(-months);

                var relevantEntries = await _context.JournalEntries
                    .Where(e => e.UserId == _authService.CurrentUser.UserId &&
                        e.EntryDate >= startingDate)
                    .ToListAsync();

                var monthlyTrends = relevantEntries
                    .GroupBy(e => e.EntryDate.ToString("MMM yyyy"))
                    .OrderBy(g => DateTime.ParseExact(g.Key, "MMM yyyy", null))
                    .ToDictionary(
                        g => g.Key,
                        g => Math.Round(g.Average(e => e.WordCount), 1)
                    );

                return monthlyTrends;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error calculating word count trend: {ex.Message}");
                return new Dictionary<string, double>();
            }
        }

        // Private utility: Retrieves user entries filtered by optional date boundaries
        private async Task<List<JournalEntry>> FetchUserEntriesByDateRange(
            DateTime? startDate, DateTime? endDate)
        {
            if (_authService.CurrentUser == null)
            {
                return new List<JournalEntry>();
            }

            var baseQuery = _context.JournalEntries
                .Where(e => e.UserId == _authService.CurrentUser.UserId);

            if (startDate.HasValue)
            {
                baseQuery = baseQuery.Where(e => e.EntryDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                baseQuery = baseQuery.Where(e => e.EntryDate <= endDate.Value);
            }

            return await baseQuery.ToListAsync();
        }

        // Private utility: Creates an empty mood distribution dictionary
        private Dictionary<string, double> CreateEmptyMoodDistribution()
        {
            return new Dictionary<string, double>
            {
                { "Positive", 0 },
                { "Neutral", 0 },
                { "Negative", 0 }
            };
        }

        // Private utility: Counts entries matching a specific mood category
        private int CountEntriesByMoodType(List<JournalEntry> entries, List<string> moodList)
        {
            return entries.Count(e => moodList.Contains(e.PrimaryMood));
        }

        // Private utility: Converts count to percentage with rounding
        private double CalculatePercentage(int count, int total)
        {
            return Math.Round((count * 100.0) / total, 1);
        }

        // Private utility: Calculates current streak from a list of entry dates
        private int CalculateStreakFromDates(List<DateTime> entryDates)
        {
            var today = DateTime.Today;
            var mostRecentEntry = entryDates.First();

            // Streak is broken if most recent entry is not today or yesterday
            if (mostRecentEntry != today && mostRecentEntry != today.AddDays(-1))
            {
                return 0;
            }

            int streakLength = 0;

            foreach (var entryDate in entryDates)
            {
                if (entryDate == today.AddDays(-streakLength))
                {
                    streakLength++;
                }
                else
                {
                    break;
                }
            }

            return streakLength;
        }

        // Private utility: Finds the longest consecutive streak in date list
        private int FindLongestStreakInDates(List<DateTime> entryDates)
        {
            int longestStreak = 1;
            int runningStreak = 1;

            for (int index = 1; index < entryDates.Count; index++)
            {
                var previousDate = entryDates[index - 1];
                var currentDate = entryDates[index];

                if (currentDate == previousDate.AddDays(1))
                {
                    runningStreak++;

                    if (runningStreak > longestStreak)
                    {
                        longestStreak = runningStreak;
                    }
                }
                else if (currentDate != previousDate)
                {
                    runningStreak = 1;
                }
            }

            return longestStreak;
        }

        // Private utility: Builds a frequency map of all tags across entries
        private Dictionary<string, int> BuildTagFrequencyMap(List<JournalEntry> entries)
        {
            var frequencyMap = new Dictionary<string, int>();

            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.Tags))
                {
                    continue;
                }

                var tagArray = entry.Tags.Split(',', StringSplitOptions.RemoveEmptyEntries);

                foreach (var tag in tagArray)
                {
                    var cleanedTag = tag.Trim();

                    if (frequencyMap.ContainsKey(cleanedTag))
                    {
                        frequencyMap[cleanedTag]++;
                    }
                    else
                    {
                        frequencyMap[cleanedTag] = 1;
                    }
                }
            }

            return frequencyMap;
        }
    }
}
