// File: Data/Models/MoodEnums.cs

using System;
using System.Collections.Generic;
using System.Linq;

namespace JournalApp.Data.Models
{
    /// <summary>
    /// Central lookup class for moods, categories, and common journal tags.
    /// Designed for UI binding and validation helpers.
    /// </summary>
    public static class MoodEnums
    {
        // Emotion groups that represent positive feelings
        public static readonly List<string> PositiveMoods = new()
        {
            "Happy", "Excited", "Relaxed", "Grateful", "Confident"
        };

        // Emotion groups that are emotionally neutral
        public static readonly List<string> NeutralMoods = new()
        {
            "Calm", "Thoughtful", "Curious", "Nostalgic", "Bored"
        };

        // Emotion groups that represent negative feelings
        public static readonly List<string> NegativeMoods = new()
        {
            "Sad", "Angry", "Stressed", "Lonely", "Anxious"
        };

        // Combined list of every available mood
        public static List<string> AllMoods
        {
            get
            {
                try
                {
                    return PositiveMoods
                        .Concat(NeutralMoods)
                        .Concat(NegativeMoods)
                        .ToList();
                }
                catch
                {
                    // Fallback to empty list if something unexpected happens
                    return new List<string>();
                }
            }
        }

        // Determines which category a mood belongs to
        public static string GetMoodCategory(string mood)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(mood))
                    return "Unknown";

                if (PositiveMoods.Contains(mood)) return "Positive";
                if (NeutralMoods.Contains(mood)) return "Neutral";
                if (NegativeMoods.Contains(mood)) return "Negative";

                return "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        // Frequently used tags to help users organize entries
        public static readonly List<string> PreBuiltTags = new()
        {
            "Work", "Career", "Studies", "Family", "Friends",
            "Relationships", "Health", "Fitness", "Personal Growth",
            "Self-care", "Hobbies", "Travel", "Nature", "Finance",
            "Spirituality", "Birthday", "Holiday", "Vacation",
            "Celebration", "Exercise", "Reading", "Writing",
            "Cooking", "Meditation", "Yoga", "Music", "Shopping",
            "Parenting", "Projects", "Planning", "Reflection"
        };

        // High-level categories for grouping journal entries
        public static readonly List<string> Categories = new()
        {
            "Personal", "Work", "Health", "Relationships",
            "Travel", "Hobbies", "Goals", "Reflection", "Other"
        };
    }
}
