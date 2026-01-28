// File: Data/Models/JournalEntry.cs

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace JournalApp.Data.Models
{
    /// <summary>
    /// Stores a daily journal record for a user.
    /// Each user can have only one entry per day.
    /// </summary>
    public class JournalEntry
    {
        [Key]
        public int EntryId { get; set; }

        // Owner of the journal entry
        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public virtual User? User { get; set; }

        // Entry heading/title
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        // Main body content (HTML / Markdown)
        [Required]
        public string Content { get; set; } = string.Empty;

        // Date this entry belongs to
        [Required]
        public DateTime EntryDate { get; set; }

        // Audit fields
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Main emotional state
        [Required]
        [MaxLength(50)]
        public string PrimaryMood { get; set; } = string.Empty;

        // Additional moods (stored as CSV)
        [MaxLength(150)]
        public string? SecondaryMoods { get; set; }

        // Optional classification
        [MaxLength(100)]
        public string? Category { get; set; }

        // Custom labels (CSV)
        [MaxLength(500)]
        public string? Tags { get; set; }

        // Cached word count for reports
        public int WordCount { get; set; }

        // Converts Tags string to List<string>
        [NotMapped]
        public List<string> TagList
        {
            get
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(Tags))
                        return new List<string>();

                    return Tags
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(t => t.Trim())
                        .ToList();
                }
                catch
                {
                    // Fail-safe: return empty list if parsing fails
                    return new List<string>();
                }
            }
            set
            {
                try
                {
                    Tags = value != null && value.Any()
                        ? string.Join(",", value.Select(v => v.Trim()))
                        : null;
                }
                catch
                {
                    Tags = null;
                }
            }
        }

        // Converts secondary moods CSV into a list (max 2)
        [NotMapped]
        public List<string> SecondaryMoodList
        {
            get
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(SecondaryMoods))
                        return new List<string>();

                    return SecondaryMoods
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(m => m.Trim())
                        .ToList();
                }
                catch
                {
                    return new List<string>();
                }
            }
            set
            {
                try
                {
                    SecondaryMoods = value != null && value.Any()
                        ? string.Join(",", value.Take(2).Select(v => v.Trim()))
                        : null;
                }
                catch
                {
                    SecondaryMoods = null;
                }
            }
        }
    }
}
