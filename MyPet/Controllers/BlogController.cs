using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The blog: anyone can read it. Only Published articles show (a Draft is still being written by the admin).
    //   /Blog?category=Health                    the list
    //   /Blog/Details/basic-obedience-training   one article: the id here is the Slug (a short name for the URL)
    public class BlogController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BlogController(ApplicationDbContext context)
        {
            _context = context;
        }

        // the 6 categories (the same list as the CHECK constraint CK_Articles_Category)
        private readonly string[] _categories = { "Cat care", "Dog care", "Health", "Home & safety", "Nutrition", "Training" };

        // GET: /Blog?category=Health
        public async Task<IActionResult> Index(string? category)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            // published, and the publish date has come
            IQueryable<Article> query = _context.Articles
                .Where(a => a.Status == "Published" && a.PublishedAt <= today);

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(a => a.Category == category);
            }

            ViewBag.Category = category;
            ViewBag.Categories = _categories;
            return View(await query.OrderByDescending(a => a.PublishedAt).ToListAsync());
        }

        // GET: /Blog/Details/basic-obedience-training
        public async Task<IActionResult> Details(string id)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            var article = await _context.Articles
                .FirstOrDefaultAsync(a => a.Slug == id && a.Status == "Published" && a.PublishedAt <= today);
            if (article == null)
            {
                return NotFound();
            }

            // 3 more articles: the same category first (true comes before false), then the newest
            ViewBag.Related = await _context.Articles
                .Where(a => a.ArticleId != article.ArticleId && a.Status == "Published" && a.PublishedAt <= today)
                .OrderByDescending(a => a.Category == article.Category)
                .ThenByDescending(a => a.PublishedAt)
                .Take(3)
                .ToListAsync();

            return View(article);
        }
    }
}
