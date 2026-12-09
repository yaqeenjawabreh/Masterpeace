using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;

namespace MyPet.Controllers
{
    // Shows a photo that is stored in the database: <img src="/Images/Show/5">.
    // The browser asks for the photo like for a file; this action reads its bytes from the Images table and sends them.
    public class ImagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ImagesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Images/Show/5
        // [ResponseCache]: the browser keeps the photo for a week instead of asking again on every page
        // (a photo never changes: a new photo is a new ImageID). Client = only the user's own browser keeps it.
        [ResponseCache(Duration = 604800, Location = ResponseCacheLocation.Client)]
        public async Task<IActionResult> Show(int id)
        {
            var image = await _context.Images.FindAsync(id);
            if (image == null)
            {
                return NotFound();
            }

            // a photo sent in a walker chat is private: only the pet's owner, the walker and the admin see it
            var message = await _context.Messages
                .Include(m => m.Conversation)
                .ThenInclude(c => c.Booking)
                .ThenInclude(b => b.Pet)
                .Include(m => m.Conversation)
                .ThenInclude(c => c.Booking)
                .ThenInclude(b => b.Provider)
                .FirstOrDefaultAsync(m => m.ImageId == id);
            if (message != null)
            {
                string? userId = _userManager.GetUserId(User);
                var booking = message.Conversation.Booking;
                if (userId != booking.Pet.OwnerId && userId != booking.Provider.UserId && !User.IsInRole("Admin"))
                {
                    return NotFound();
                }
            }

            // File(bytes, type): sends the bytes with their type, so the browser shows them as a picture
            return File(image.Data, image.ContentType);
        }
    }
}
