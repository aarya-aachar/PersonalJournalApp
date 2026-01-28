// File: Data/Models/User.cs

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace JournalApp.Data.Models
{
    /// <summary>
    /// Defines an application user who owns journal entries
    /// and authentication-related data.
    /// </summary>
    public class User
    {
        [Key]
        public int UserId { get; set; }

        // Unique login name used by the user
        [Required]
        [MaxLength(100)]
        public string Username { get; set; } = string.Empty;

        // Securely stored password hash (never store plain text)
        [Required]
        [MaxLength(500)]
        public string PasswordHash { get; set; } = string.Empty;

        // Optional contact email
        [MaxLength(200)]
        public string? Email { get; set; }

        // Display name shown in the UI
        [MaxLength(100)]
        public string? FullName { get; set; }

        // Account creation timestamp
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Last successful sign-in time
        public DateTime? LastLoginAt { get; set; }

        // User-selected interface theme (Light / Dark / Auto)
        [MaxLength(20)]
        public string Theme { get; set; } = "Light";

        // Indicates whether the account is enabled
        public bool IsActive { get; set; } = true;

        // Related journal entries owned by the user
        public virtual ICollection<JournalEntry> JournalEntries { get; set; }
            = new List<JournalEntry>();

        /// <summary>
        /// Updates last login timestamp safely.
        /// Call this after successful authentication.
        /// </summary>
        public void UpdateLastLogin()
        {
            try
            {
                LastLoginAt = DateTime.Now;
            }
            catch
            {
                // Intentionally ignored to avoid breaking login flow
            }
        }
    }
}
