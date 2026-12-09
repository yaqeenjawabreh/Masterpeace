using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;
using MyPet.Services;

namespace MyPet.Controllers
{
    // Reports on financial entitlements (the AIReports table), kept for the accounting records.
    // The figures always come from the database (WriteReportAsync). The admin chooses who writes the rest:
    //   Template = the figures only                          -> WrittenBy = 'Template', Model = NULL
    //   AI       = Ollama reads the figures and adds an       -> WrittenBy = 'AI', Model = 'llama3.1'
    //              "Analysis" paragraph (Services/OllamaService.cs)
    [Authorize(Roles = "Admin")]
    public class AdminReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly OllamaService _ollama;

        // the report types (CK_AIReports_Type) and their names
        private readonly string[] _types = { "entitlements", "outstanding", "provider", "mypet", "summary" };
        private readonly string[] _typeNames = { "Financial entitlements (all providers)", "Outstanding payouts", "One provider's statement", "mypet's commission income", "Short summary" };

        // what the AI is asked to do with the figures
        private const string ReportInstructions =
            "You are a financial analyst for mypet, a pet care website in Jordan. mypet keeps a 10% commission on every " +
            "completed booking and pays the rest (the payout) to the provider. You get a report with figures from the database. " +
            "Write a short analysis in English: 3 to 5 sentences in ONE paragraph of plain text (no Markdown, no lists, no headings). " +
            "Say what stands out: the totals, the biggest providers or services, and the payouts still due that mypet should pay soon. " +
            "If the report has the admin's note, focus on it. Use only the numbers in the report and never invent figures. Amounts are in JD.";

        public AdminReportsController(ApplicationDbContext context, UserManager<IdentityUser> userManager, OllamaService ollama)
        {
            _context = context;
            _userManager = userManager;
            _ollama = ollama;
        }

        // GET: /AdminReports   (the saved reports, and the form to write a new one)
        public async Task<IActionResult> Index()
        {
            var reports = await _context.Aireports
                .Include(r => r.Provider)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            // the last 12 months for the Month list: "2026-11" -> "November 2026"
            var months = new List<DateTime>();
            for (int i = 0; i < 12; i++)
            {
                DateTime m = DateTime.Today.AddMonths(-i);
                months.Add(new DateTime(m.Year, m.Month, 1));
            }
            ViewBag.Months = months;
            ViewBag.Types = _types;
            ViewBag.TypeNames = _typeNames;
            ViewBag.Providers = await _context.Providers.Where(p => p.ProviderType != "Shelter").OrderBy(p => p.BusinessName).ToListAsync();
            ViewBag.AiModel = _ollama.Model;
            return View(reports);
        }

        // GET: /AdminReports/Details/3
        public async Task<IActionResult> Details(int id)
        {
            var report = await _context.Aireports.Include(r => r.Provider).FirstOrDefaultAsync(r => r.ReportId == id);
            if (report == null)
            {
                return NotFound();
            }
            ViewBag.TypeName = _typeNames[Array.IndexOf(_types, report.ReportType)];
            return View(report);
        }

        // POST: /AdminReports/Create   (month = "2026-10", writtenBy = "Template" or "AI")
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string? month, string? type, int? providerId, string? notes, string? writtenBy)
        {
            if (month == null || !DateTime.TryParse(month + "-01", out DateTime firstDay) || type == null || !_types.Contains(type))
            {
                TempData["Error"] = "Choose the month and the report.";
                return RedirectToAction(nameof(Index));
            }

            // a provider's statement needs the provider (CK_AIReports_Provider); the other reports have none
            Provider? provider = null;
            if (type == "provider")
            {
                provider = await _context.Providers.FirstOrDefaultAsync(p => p.ProviderId == providerId && p.ProviderType != "Shelter");
                if (provider == null)
                {
                    TempData["Error"] = "Choose the provider for a provider's statement.";
                    return RedirectToAction(nameof(Index));
                }
            }
            if (notes != null && notes.Length > 500)
            {
                notes = notes.Substring(0, 500);         // AdminNotes is NVARCHAR(500)
            }

            // the figures, written from the database (the same for both kinds of report)
            string figures = await WriteReportAsync(type, DateOnly.FromDateTime(firstDay), provider, notes);

            var report = new Aireport
            {
                PeriodMonth = DateOnly.FromDateTime(firstDay),
                ReportType = type,
                ProviderId = provider?.ProviderId,
                WrittenBy = "Template",
                AdminNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                CreatedByUserId = _userManager.GetUserId(User)!,
                CreatedAt = DateTime.Now
            };

            // AI: Ollama reads the figures and writes the analysis (the numbers themselves are never the AI's)
            string? analysis = null;
            if (writtenBy == "AI")
            {
                var messages = new List<OllamaMessage>();
                messages.Add(new OllamaMessage { Role = "system", Content = ReportInstructions });
                messages.Add(new OllamaMessage { Role = "user", Content = figures });
                analysis = await _ollama.ChatAsync(messages);
            }

            if (analysis != null)
            {
                // one paragraph: in the report every line is a title ("# "), a point ("- ") or a paragraph,
                // so the AI's new lines are joined and its Markdown marks are taken out
                analysis = analysis.Replace("\r", "").Replace("\n", " ").Replace("**", "").TrimStart('#', '-', ' ');

                report.WrittenBy = "AI";
                report.Model = _ollama.Model;           // CK_AIReports_By: an AI report must say its model
                report.Content = figures + "\n## Analysis\n" + analysis
                    + "\nThe figures come from the database; the analysis was written by AI (" + _ollama.Model + ") and can be wrong. Check the amounts against the bank statement before filing.";
                TempData["Msg"] = "The report is written (with the AI's analysis) and saved.";
            }
            else
            {
                report.Content = figures + "\nWritten by mypet from the database figures (template report). Check the amounts against the bank statement before filing.";
                if (writtenBy == "AI")
                {
                    TempData["Error"] = "The AI (Ollama) is not answering, so the report was written from the template only.";
                }
                else
                {
                    TempData["Msg"] = "The report is written and saved.";
                }
            }

            _context.Aireports.Add(report);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = report.ReportId });
        }

        // ---------------------------------------------------------------------------------------------

        // Writes the report in Markdown, one line at a time: "# " a title, "## " a section, "- " a point.
        private async Task<string> WriteReportAsync(string type, DateOnly firstDay, Provider? provider, string? notes)
        {
            DateOnly nextMonth = firstDay.AddMonths(1);
            string monthName = firstDay.ToString("MMMM yyyy");
            var lines = new List<string>();

            // the completed bookings of the month: each one is an invoice
            var invoices = await _context.Bookings
                .Include(b => b.Provider)
                .Include(b => b.Pet)
                .Where(b => b.Status == "Completed" && b.BookingDate >= firstDay && b.BookingDate < nextMonth)
                .OrderBy(b => b.BookingDate)
                .ToListAsync();

            // the payouts still due, from every month up to the end of this one
            var due = await _context.Bookings
                .Include(b => b.Provider)
                .Where(b => b.Status == "Completed" && b.PayoutStatus == "Due" && b.BookingDate < nextMonth)
                .OrderBy(b => b.BookingDate)
                .ToListAsync();

            if (type == "provider")
            {
                // one provider: their invoices of the month, then what is still due to them
                var mine = invoices.Where(b => b.ProviderId == provider!.ProviderId).ToList();
                var mineDue = due.Where(b => b.ProviderId == provider!.ProviderId).ToList();
                lines.Add("# Provider entitlement statement: " + provider!.BusinessName);
                lines.Add(monthName + " · " + provider.ServiceName);
                lines.Add("## The month");
                AddTotals(lines, mine);
                lines.Add("## Invoices");
                if (mine.Count == 0) { lines.Add("No completed bookings this month."); }
                foreach (var b in mine)
                {
                    lines.Add("- #" + b.BookingId + " · " + b.BookingDate.ToString("MMM d") + " · " + b.Pet.Name + ": "
                              + Jd(b.TotalPrice) + " - " + Jd(b.Commission) + " commission = " + Jd(b.Payout) + " (" + b.PayoutStatus + ")");
                }
                lines.Add("## Still due to " + provider.BusinessName);
                lines.Add(mineDue.Count == 0 ? "Nothing: every completed booking is paid out." : "- " + Jd(mineDue.Sum(b => b.Payout)) + " for " + mineDue.Count + " invoice(s), the oldest from " + mineDue[0].BookingDate.ToString("MMM d, yyyy") + ".");
            }
            else if (type == "outstanding")
            {
                // every provider mypet still owes money to
                lines.Add("# Outstanding payouts up to the end of " + monthName);
                if (due.Count == 0) { lines.Add("Nothing is due: every completed booking is paid out."); }
                foreach (var p in due.Select(b => b.Provider).Distinct())
                {
                    var theirs = due.Where(b => b.ProviderId == p.ProviderId).ToList();
                    lines.Add("- " + p.BusinessName + " (" + p.ServiceName + "): " + Jd(theirs.Sum(b => b.Payout)) + " for "
                              + theirs.Count + " invoice(s), the oldest from " + theirs[0].BookingDate.ToString("MMM d, yyyy"));
                }
                lines.Add("## Total due");
                lines.Add("- " + Jd(due.Sum(b => b.Payout)) + " to " + due.Select(b => b.ProviderId).Distinct().Count() + " provider(s)");
            }
            else if (type == "mypet")
            {
                // mypet's income = the 10 % commission, by service
                lines.Add("# mypet's commission income: " + monthName);
                lines.Add("## By service");
                string[] serviceTypes = { "Clinic", "DayCare", "Trainer", "Walker" };
                string[] serviceNames = { "Clinics", "Day care", "Training", "Walking" };
                for (int i = 0; i < serviceTypes.Length; i++)
                {
                    var ofType = invoices.Where(b => b.Provider.ProviderType == serviceTypes[i]).ToList();
                    lines.Add("- " + serviceNames[i] + ": " + ofType.Count + " invoice(s), " + Jd(ofType.Sum(b => b.TotalPrice)) + " invoiced, " + Jd(ofType.Sum(b => b.Commission)) + " commission");
                }
                lines.Add("## Total");
                lines.Add("- mypet keeps " + Jd(invoices.Sum(b => b.Commission)) + " of " + Jd(invoices.Sum(b => b.TotalPrice)) + " paid by customers.");
            }
            else
            {
                // "entitlements" (all the providers) and "summary" (the short version)
                lines.Add(type == "summary" ? "# Summary: " + monthName : "# Financial entitlements: full report: " + monthName);
                lines.Add("## Totals");
                AddTotals(lines, invoices);
                lines.Add("- Still due from every month up to now: " + Jd(due.Sum(b => b.Payout)));

                if (type == "entitlements")
                {
                    lines.Add("## By provider");
                    if (invoices.Count == 0) { lines.Add("No completed bookings this month."); }
                    foreach (var p in invoices.Select(b => b.Provider).Distinct())
                    {
                        var theirs = invoices.Where(b => b.ProviderId == p.ProviderId).ToList();
                        int unpaid = theirs.Count(b => b.PayoutStatus == "Due");
                        lines.Add("- " + p.BusinessName + " (" + p.ServiceName + "): " + theirs.Count + " invoice(s), " + Jd(theirs.Sum(b => b.TotalPrice))
                                  + ", commission " + Jd(theirs.Sum(b => b.Commission)) + ", payout " + Jd(theirs.Sum(b => b.Payout))
                                  + (unpaid == 0 ? " (paid)" : " (" + unpaid + " due)"));
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(notes))
            {
                lines.Add("## The admin's note");
                lines.Add(notes.Trim());
            }
            return string.Join("\n", lines);           // Create adds the last line (template or AI)
        }

        // the 4 total lines of a list of invoices
        private void AddTotals(List<string> lines, List<Booking> invoices)
        {
            lines.Add("- Completed bookings (invoices): " + invoices.Count);
            lines.Add("- Paid by customers: " + Jd(invoices.Sum(b => b.TotalPrice)));
            lines.Add("- mypet commission (10%): " + Jd(invoices.Sum(b => b.Commission)));
            lines.Add("- Owed to providers: " + Jd(invoices.Sum(b => b.Payout)) + " (paid " + Jd(invoices.Where(b => b.PayoutStatus == "Paid").Sum(b => b.Payout))
                      + ", due " + Jd(invoices.Where(b => b.PayoutStatus == "Due").Sum(b => b.Payout)) + ")");
        }

        // 13.5 -> "13.50 JD"
        private string Jd(decimal amount)
        {
            return amount.ToString("0.00") + " JD";
        }
    }
}
