using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Services;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // The mypet Assistant ("Ask mypet AI" at the bottom of every customer page): questions about the services,
    // prices, the shop, adoption and pet care, answered by Ollama (Services/OllamaService.cs).
    //   GET  /Assistant     an empty chat with suggested questions
    //   POST /Assistant     a question: the AI's answer is added to the chat
    // Open to everyone, signed in or not (visitors ask about prices too).
    public class AssistantController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OllamaService _ollama;
        private readonly IWebHostEnvironment _env;

        // the page keeps the last 12 messages (6 questions and their answers)
        private const int MaxLines = 12;

        // the buttons under the welcome message
        private readonly string[] _suggestions =
        {
            "Which vets are in Irbid, and how much is a visit?",
            "How does adoption work?",
            "Is there a discount code?",
            "My dog ate chocolate. What should I do?",
            "كم سعر مشي الكلب؟"
        };

        public AssistantController(ApplicationDbContext context, OllamaService ollama, IWebHostEnvironment env)
        {
            _context = context;
            _ollama = ollama;
            _env = env;           // _env.ContentRootPath = the project folder (where Prompts/ is)
        }

        // GET: /Assistant
        public IActionResult Index()
        {
            ViewBag.Suggestions = _suggestions;
            ViewBag.AiModel = _ollama.Model;
            return View(new AssistantViewModel());
        }

        // POST: /Assistant   (Question = the new question, History = the chat so far)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AssistantViewModel model)
        {
            ViewBag.Suggestions = _suggestions;
            ViewBag.AiModel = _ollama.Model;
            KeepLastLines(model.History);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // the conversation for the AI: the rules and the facts first ("system"), then the chat, then the question
            var messages = new List<OllamaMessage>();
            messages.Add(new OllamaMessage { Role = "system", Content = await BuildInstructionsAsync() });
            foreach (var line in model.History)
            {
                // a line from the page can only be "user" or "assistant": a "system" line typed into the form is not accepted
                string role = line.Role == "assistant" ? "assistant" : "user";
                messages.Add(new OllamaMessage { Role = role, Content = line.Text });
            }
            messages.Add(new OllamaMessage { Role = "user", Content = model.Question! });

            string? answer = await _ollama.ChatAsync(messages);
            if (answer == null)
            {
                ViewBag.Error = "The AI is not answering right now. Make sure Ollama is running on this computer, then send your question again.";
                return View(model);                 // the question stays in the box
            }

            // the question and the answer join the chat
            model.History.Add(new ChatLine { Role = "user", Text = model.Question! });
            model.History.Add(new ChatLine { Role = "assistant", Text = answer.Replace("**", "") });     // no bold marks in plain text
            KeepLastLines(model.History);

            // an empty box for the next question: without Clear() the box would show the posted question again
            ModelState.Clear();
            model.Question = null;
            return View(model);
        }

        // ---------------------------------------------------------------------------------------------

        // keeps only the last MaxLines messages of the chat
        private void KeepLastLines(List<ChatLine> history)
        {
            while (history.Count > MaxLines)
            {
                history.RemoveAt(0);
            }
        }

        // What the AI knows: the rules (Prompts/assistant.txt) + today's lists from the database,
        // so it always answers with the real providers, prices, products and pets.
        private async Task<string> BuildInstructionsAsync()
        {
            var lines = new List<string>();

            // 1) how to answer and mypet's rules (change them in the text file, no code needed)
            string path = Path.Combine(_env.ContentRootPath, "Prompts", "assistant.txt");
            lines.Add(await System.IO.File.ReadAllTextAsync(path));

            // 2) the providers that can be booked: a price, and an Active account (as on the Services pages)
            var providers = await _context.Providers
                .Include(p => p.Area)
                .ThenInclude(a => a.Governorate)
                .Where(p => p.ProviderType != "Shelter" && p.Price != null)
                .Where(p => _context.UserProfiles.Any(u => u.UserId == p.UserId && u.Status == "Active"))
                .OrderBy(p => p.ProviderType)
                .ThenBy(p => p.BusinessName)
                .ToListAsync();
            lines.Add("SERVICES ON MYPET NOW (service: name, area, price, rating):");
            foreach (var p in providers)
            {
                string line = "- " + p.ServiceName + ": " + p.BusinessName;
                if (p.Specialty != null)
                {
                    line += " (" + p.Specialty + ")";
                }
                line += ", " + p.Area.Name + ", " + p.Area.Governorate.Name + ", " + p.PriceText;
                if (p.ReviewCount > 0)
                {
                    line += ", rated " + p.AvgRating.ToString("0.0") + " of 5";
                }
                lines.Add(line);
            }

            // 3) the products in the shop
            var products = await _context.Products
                .Where(p => p.Status == "Active")
                .OrderBy(p => p.Name)
                .ToListAsync();
            lines.Add("");
            lines.Add("PRODUCTS IN THE SHOP (name, for which pet, price):");
            foreach (var p in products)
            {
                lines.Add("- " + p.Name + " (" + p.PetType + "): " + p.Price.ToString("0.##") + " JD" + (p.Stock == 0 ? ", out of stock" : ""));
            }

            // 4) the pets waiting for a family
            var pets = await _context.ShelterPets
                .Include(s => s.Shelter)
                .Where(s => s.Status != "Adopted")
                .OrderBy(s => s.Name)
                .ToListAsync();
            lines.Add("");
            lines.Add("PETS FOR ADOPTION NOW (name: type, breed, age, gender, energy 1 = very calm to 5 = very active, good with kids / dogs / cats, shelter, status):");
            foreach (var s in pets)
            {
                lines.Add("- " + s.Name + ": " + s.PetType + ", " + (s.Breed ?? "mixed breed") + ", " + s.AgeText + ", " + s.Gender
                          + (s.EnergyLevel != null ? ", energy " + s.EnergyLevel + " of 5" : "")
                          + ", kids: " + s.GoodWithKids + ", dogs: " + s.GoodWithDogs + ", cats: " + s.GoodWithCats
                          + ", at " + s.Shelter.BusinessName + " (" + s.Status + ")");
            }

            // 5) the blog
            var articles = await _context.Articles
                .Where(a => a.Status == "Published")
                .OrderByDescending(a => a.PublishedAt)
                .ToListAsync();
            lines.Add("");
            lines.Add("ARTICLES ON THE BLOG:");
            foreach (var a in articles)
            {
                lines.Add("- " + a.Title + " (" + a.Category + ")");
            }

            return string.Join("\n", lines);
        }
    }
}
