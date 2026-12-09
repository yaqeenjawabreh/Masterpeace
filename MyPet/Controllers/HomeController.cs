using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Models;
using System.Diagnostics;

namespace MyPet.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /   (the home page: its pets and articles come from the database, with their photos)
        public async Task<IActionResult> Index()
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);

            // 4 pets still looking for a home, the ones with a photo first
            ViewBag.Pets = await _context.ShelterPets
                .Where(p => p.Status != "Adopted")
                .OrderByDescending(p => p.ImageId != null)
                .ThenBy(p => p.Name)
                .Take(4)
                .ToListAsync();

            // the 3 newest published articles
            ViewBag.Articles = await _context.Articles
                .Where(a => a.Status == "Published" && a.PublishedAt <= today)
                .OrderByDescending(a => a.PublishedAt)
                .Take(3)
                .ToListAsync();

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
