using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Helpers;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // The blog's articles: CRUD, and Publish / back to Draft. Only Published articles show on the website.
    [Authorize(Roles = "Admin")]
    public class AdminBlogController : Controller
    {
        private readonly ApplicationDbContext _context;

        // the same list as the CHECK constraint CK_Articles_Category
        private readonly string[] _categories = { "Cat care", "Dog care", "Health", "Home & safety", "Nutrition", "Training" };

        public AdminBlogController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminBlog
        public async Task<IActionResult> Index()
        {
            var articles = await _context.Articles
                .OrderBy(a => a.Status)                       // Draft before Published (D before P)
                .ThenByDescending(a => a.PublishedAt)
                .ToListAsync();
            return View(articles);
        }

        // GET: /AdminBlog/Create
        public IActionResult Create()
        {
            ViewBag.Categories = _categories;
            return View(new ArticleViewModel());
        }

        // POST: /AdminBlog/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ArticleViewModel model)
        {
            string slug = MakeSlug(model.Title);
            await CheckModelAsync(model, slug, 0);
            // the cover photo: a JPG, PNG or WEBP of 2 MB at most (stored in the database)
            if (model.Photo != null)
            {
                string? photoProblem = ImageHelper.Check(model.Photo);
                if (photoProblem != null)
                {
                    ModelState.AddModelError("Photo", photoProblem);
                }
            }
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _categories;
                return View(model);
            }

            var article = new Article { Slug = slug };
            CopyToArticle(model, article);
            if (model.Photo != null)
            {
                article.Image = await ImageHelper.ToImageAsync(model.Photo);     // a new row of Images, saved with the article
            }
            _context.Articles.Add(article);
            await _context.SaveChangesAsync();

            TempData["Msg"] = "\"" + article.Title + "\" is saved" + (article.Status == "Published" ? " and on the blog now." : " as a draft.");
            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminBlog/Edit/2
        public async Task<IActionResult> Edit(int id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
            {
                return NotFound();
            }
            var model = new ArticleViewModel
            {
                Title = article.Title,
                Category = article.Category,
                AuthorName = article.AuthorName,
                Summary = article.Summary,
                Content = article.Content,
                Status = article.Status
            };
            ViewBag.ImageId = article.ImageId;          // the current cover (shown next to the file box)
            ViewBag.Categories = _categories;
            ViewBag.Article = article;
            return View(model);
        }

        // POST: /AdminBlog/Edit/2
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ArticleViewModel model)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
            {
                return NotFound();
            }

            string slug = MakeSlug(model.Title);
            await CheckModelAsync(model, slug, id);
            // the cover photo: a JPG, PNG or WEBP of 2 MB at most (stored in the database)
            if (model.Photo != null)
            {
                string? photoProblem = ImageHelper.Check(model.Photo);
                if (photoProblem != null)
                {
                    ModelState.AddModelError("Photo", photoProblem);
                }
            }
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = _categories;
                ViewBag.ImageId = article.ImageId;
                ViewBag.Article = article;
                return View(model);
            }

            article.Slug = slug;                // a new title = a new URL
            CopyToArticle(model, article);

            // the cover: a new file replaces the old one, "Remove the photo" takes it away
            int? oldImageId = article.ImageId;
            if (model.Photo != null)
            {
                article.Image = await ImageHelper.ToImageAsync(model.Photo);
            }
            else if (model.RemovePhoto)
            {
                article.ImageId = null;
            }
            await _context.SaveChangesAsync();
            if (oldImageId != article.ImageId)
            {
                await ImageHelper.DeleteAsync(_context, oldImageId);              // the old cover is not used any more
            }

            TempData["Msg"] = "\"" + article.Title + "\" is saved.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /AdminBlog/TogglePublish/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublish(int id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
            {
                return NotFound();
            }
            if (article.Status == "Draft")
            {
                article.Status = "Published";
                article.PublishedAt = DateOnly.FromDateTime(DateTime.Today);
                TempData["Msg"] = "\"" + article.Title + "\" is on the blog now.";
            }
            else
            {
                article.Status = "Draft";
                TempData["Msg"] = "\"" + article.Title + "\" is back to draft: hidden from the blog.";
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: /AdminBlog/Delete/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
            {
                return NotFound();
            }
            _context.Articles.Remove(article);
            await _context.SaveChangesAsync();
            await ImageHelper.DeleteAsync(_context, article.ImageId);      // its cover photo is not used any more
            TempData["Msg"] = "\"" + article.Title + "\" is deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------------------------------------

        // "5 Tips to Settle Your New Cat!" -> "5-tips-to-settle-your-new-cat": small letters and numbers, - between words
        private string MakeSlug(string title)
        {
            string slug = "";
            foreach (char ch in title.ToLower())
            {
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9'))
                {
                    slug = slug + ch;
                }
                else if (slug != "" && !slug.EndsWith("-"))
                {
                    slug = slug + "-";              // a space or a sign becomes one -
                }
            }
            return slug.Trim('-');
        }

        // the checks Data Annotations can't do
        private async Task CheckModelAsync(ArticleViewModel model, string slug, int articleId)
        {
            if (!_categories.Contains(model.Category)) { ModelState.AddModelError("Category", "Choose the category."); }
            if (model.Status != "Draft" && model.Status != "Published") { ModelState.AddModelError("Status", "Choose the status."); }
            if (slug == "") { ModelState.AddModelError("Title", "The title needs letters or numbers."); }

            // one article per title and per slug (UNIQUE)
            if (await _context.Articles.AnyAsync(a => (a.Title == model.Title || a.Slug == slug) && a.ArticleId != articleId))
            {
                ModelState.AddModelError("Title", "Another article already has this title.");
            }
        }

        // the form -> the table row; the first time it is published, it gets today's date
        private void CopyToArticle(ArticleViewModel model, Article article)
        {
            article.Title = model.Title.Trim();
            article.Category = model.Category;
            article.AuthorName = model.AuthorName.Trim();
            article.Summary = string.IsNullOrWhiteSpace(model.Summary) ? null : model.Summary.Trim();
            article.Content = model.Content.Trim();
            article.Status = model.Status;
            if (article.Status == "Published" && article.PublishedAt == null)
            {
                article.PublishedAt = DateOnly.FromDateTime(DateTime.Today);
            }
        }
    }
}
