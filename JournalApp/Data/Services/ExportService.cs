// File: Data/Services/ExportService.cs
using JournalApp.Data.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PdfColors = QuestPDF.Helpers.Colors;

namespace JournalApp.Data.Services
{
    // Service handles PDF generation and export functionality for journal entries
    public class ExportService
    {
        private readonly JournalDbContext _context;
        private readonly AuthService _authService;

        public ExportService(JournalDbContext context, AuthService authService)
        {
            _context = context;
            _authService = authService;

            // Configure QuestPDF with Community license for free usage
            QuestPDF.Settings.License = LicenseType.Community;
        }

        // Generates a PDF document containing journal entries within specified date boundaries
        public async Task<(bool Success, string? FilePath, string Message)> ExportToPdfAsync(
            DateTime startDate, DateTime endDate, string? outputPath = null)
        {
            try
            {
                var authCheck = ValidateUserAuthentication();
                if (!authCheck.IsValid)
                {
                    return (false, null, authCheck.ErrorMessage);
                }

                var journalEntries = await FetchEntriesInDateRange(startDate, endDate);

                if (journalEntries.Count == 0)
                {
                    return (false, null, "No journal entries exist within the specified date range");
                }

                var targetFilePath = DetermineOutputPath(outputPath, startDate, endDate);

                var pdfDocument = BuildPdfDocument(journalEntries, startDate, endDate);

                GeneratePdfFile(pdfDocument, targetFilePath);

                return (true, targetFilePath, $"Successfully exported PDF to: {targetFilePath}");
            }
            catch (Exception ex)
            {
                return (false, null, $"Failed to export PDF: {ex.Message}");
            }
        }

        // Private utility: Confirms that a user is currently authenticated
        private (bool IsValid, string ErrorMessage) ValidateUserAuthentication()
        {
            if (_authService.CurrentUser == null)
            {
                return (false, "Authentication required to export entries");
            }

            return (true, string.Empty);
        }

        // Private utility: Retrieves journal entries between start and end dates
        private async Task<List<JournalEntry>> FetchEntriesInDateRange(
            DateTime startDate, DateTime endDate)
        {
            var userId = _authService.CurrentUser!.UserId;

            return await _context.JournalEntries
                .Where(e => e.UserId == userId &&
                    e.EntryDate >= startDate && e.EntryDate <= endDate)
                .OrderBy(e => e.EntryDate)
                .ToListAsync();
        }

        // Private utility: Constructs the output file path for the PDF
        private string DetermineOutputPath(string? customPath, DateTime startDate, DateTime endDate)
        {
            if (!string.IsNullOrEmpty(customPath))
            {
                return customPath;
            }

            var documentsFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var filename = $"Journal_{startDate:yyyy-MM-dd}_to_{endDate:yyyy-MM-dd}.pdf";

            return Path.Combine(documentsFolder, filename);
        }

        // Private utility: Creates the complete PDF document structure
        private IDocument BuildPdfDocument(List<JournalEntry> entries,
            DateTime startDate, DateTime endDate)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    ConfigurePageSettings(page);

                    page.Header().Row(row => BuildHeaderSection(row, startDate, endDate));

                    page.Content().Column(column => BuildContentSection(column, entries));

                    page.Footer().AlignCenter().Text(text => BuildFooterSection(text));
                });
            });
        }

        // Private utility: Sets up page dimensions and styling
        private void ConfigurePageSettings(PageDescriptor page)
        {
            page.Size(PageSizes.A4);
            page.Margin(50);
            page.PageColor(PdfColors.White);
            page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));
        }

        // Private utility: Constructs the header portion of the PDF
        private void BuildHeaderSection(RowDescriptor row, DateTime startDate, DateTime endDate)
        {
            row.RelativeItem().Column(column =>
            {
                var displayName = _authService.CurrentUser!.FullName ??
                                _authService.CurrentUser.Username;

                column.Item().Text($"{displayName}'s Journal")
                    .FontSize(20).Bold().FontColor(PdfColors.Blue.Darken2);

                column.Item().Text($"{startDate:MMMM dd, yyyy} - {endDate:MMMM dd, yyyy}")
                    .FontSize(12).FontColor(PdfColors.Grey.Darken1);
            });

            row.ConstantItem(100).AlignRight()
                .Text($"Exported: {DateTime.Now:yyyy-MM-dd}")
                .FontSize(9).FontColor(PdfColors.Grey.Medium);
        }

        // Private utility: Builds the main content area with all journal entries
        private void BuildContentSection(ColumnDescriptor column, List<JournalEntry> entries)
        {
            foreach (var entry in entries)
            {
                column.Item().PaddingVertical(15).Column(entryColumn =>
                {
                    RenderEntryTitle(entryColumn, entry);
                    RenderEntryDate(entryColumn, entry);
                    RenderEntryMood(entryColumn, entry);
                    RenderEntryTags(entryColumn, entry);
                    RenderEntryContent(entryColumn, entry);
                    RenderEntryWordCount(entryColumn, entry);
                    RenderEntrySeparator(entryColumn);
                });
            }
        }

        // Private utility: Displays entry title
        private void RenderEntryTitle(ColumnDescriptor column, JournalEntry entry)
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text(entry.Title)
                    .FontSize(16).Bold().FontColor(PdfColors.Blue.Darken1);
            });
        }

        // Private utility: Displays entry date
        private void RenderEntryDate(ColumnDescriptor column, JournalEntry entry)
        {
            column.Item().Text(entry.EntryDate.ToString("dddd, MMMM dd, yyyy"))
                .FontSize(10).Italic().FontColor(PdfColors.Grey.Darken1);
        }

        // Private utility: Displays mood information with color coding
        private void RenderEntryMood(ColumnDescriptor column, JournalEntry entry)
        {
            column.Item().PaddingTop(5).Text(text =>
            {
                text.Span("Mood: ").Bold();
                text.Span(entry.PrimaryMood).FontColor(DetermineMoodColor(entry.PrimaryMood));

                if (!string.IsNullOrEmpty(entry.SecondaryMoods))
                {
                    text.Span($" ({entry.SecondaryMoods})").FontSize(9);
                }
            });
        }

        // Private utility: Displays tags if they exist
        private void RenderEntryTags(ColumnDescriptor column, JournalEntry entry)
        {
            if (string.IsNullOrEmpty(entry.Tags))
            {
                return;
            }

            column.Item().Text(text =>
            {
                text.Span("Tags: ").Bold();
                text.Span(entry.Tags).FontColor(PdfColors.Blue.Medium);
            });
        }

        // Private utility: Displays the main entry text content
        private void RenderEntryContent(ColumnDescriptor column, JournalEntry entry)
        {
            column.Item().PaddingTop(10)
                .Text(entry.Content)
                .FontSize(11)
                .LineHeight(1.5f);
        }

        // Private utility: Displays word count statistics
        private void RenderEntryWordCount(ColumnDescriptor column, JournalEntry entry)
        {
            column.Item().PaddingTop(5)
                .Text($"{entry.WordCount} words")
                .FontSize(9).Italic().FontColor(PdfColors.Grey.Medium);
        }

        // Private utility: Adds a visual separator between entries
        private void RenderEntrySeparator(ColumnDescriptor column)
        {
            column.Item().PaddingTop(10).LineHorizontal(1)
                .LineColor(PdfColors.Grey.Lighten2);
        }

        // Private utility: Constructs the footer with page numbers
        private void BuildFooterSection(TextDescriptor text)
        {
            text.DefaultTextStyle(x => x.FontSize(9));
            text.Span("Page ");
            text.CurrentPageNumber();
            text.Span(" of ");
            text.TotalPages();
        }

        // Private utility: Writes the PDF document to the specified file path
        private void GeneratePdfFile(IDocument document, string filePath)
        {
            document.GeneratePdf(filePath);
        }

        // Private utility: Returns appropriate color code based on mood sentiment
        private string DetermineMoodColor(string mood)
        {
            if (MoodEnums.PositiveMoods.Contains(mood))
            {
                return PdfColors.Green.Darken1;
            }

            if (MoodEnums.NegativeMoods.Contains(mood))
            {
                return PdfColors.Red.Darken1;
            }

            return PdfColors.Grey.Darken1;
        }
    }
}
