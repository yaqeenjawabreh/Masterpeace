using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyPet.Data;
using MyPet.Helpers;
using MyPet.Models;

namespace MyPet.Controllers
{
    // The walker's side of the chat (the owner's side is MessagesController). One chat per walking booking.
    //   /ProviderMessages?id=1010            open the chat of booking 1010
    //   POST /ProviderMessages/Send/1010     send a message
    //   POST /ProviderMessages/StartWalk/1010 and FinishWalk/1010: a line in the chat tells the owner
    // [Authorize(Roles = "Provider")] and the account checks come from ProviderBaseController
    public class ProviderMessagesController : ProviderBaseController
    {
        public ProviderMessagesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
            : base(context, userManager)       // the base class keeps _context and _userManager
        {
        }

        // GET: /ProviderMessages?id=1010
        public async Task<IActionResult> Index(int? id)
        {
            var provider = await GetWalkerAsync();
            if (provider == null)
            {
                return NotFound();                  // only dog walkers have chats
            }
            string userId = _userManager.GetUserId(User)!;

            // the walker's bookings (not cancelled), each with its chat and messages
            var walks = await _context.Bookings
                .Include(b => b.Pet)
                .Include(b => b.Conversation)
                .ThenInclude(c => c!.Messages)
                .Where(b => b.ProviderId == provider.ProviderId && b.Status != "Cancelled")
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            Booking? current = null;
            if (id != null)
            {
                current = walks.FirstOrDefault(b => b.BookingId == id);
                if (current == null)
                {
                    return NotFound();
                }
            }
            else if (walks.Count > 0)
            {
                current = walks[0];
            }

            // opening the chat marks the owner's messages as read
            if (current != null && current.Conversation != null)
            {
                bool changed = false;
                foreach (var m in current.Conversation.Messages)
                {
                    if (m.SenderUserId != null && m.SenderUserId != userId && m.ReadAt == null)
                    {
                        m.ReadAt = DateTime.Now;
                        changed = true;
                    }
                }
                if (changed)
                {
                    await _context.SaveChangesAsync();
                }
            }

            // the owners' names are in UserProfiles
            var ownerIds = walks.Select(b => b.Pet.OwnerId).ToList();
            ViewBag.Customers = await _context.UserProfiles.Where(u => ownerIds.Contains(u.UserId)).ToListAsync();

            ViewBag.Provider = provider;
            ViewBag.Current = current;
            ViewBag.UserId = userId;
            ViewBag.ChatOpened = id != null;
            return View(walks);
        }

        // POST: /ProviderMessages/Send/1010   (body = the message, photo = a photo of the walk, optional)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int id, string? body, IFormFile? photo)
        {
            var booking = await GetWalkAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            // a text, or a photo (with an optional text under it)
            if (photo == null && string.IsNullOrWhiteSpace(body))
            {
                TempData["Error"] = "Write a message or choose a photo.";
                return RedirectToAction(nameof(Index), new { id });
            }
            if (body != null && body.Length > 1000)
            {
                TempData["Error"] = "A message can be up to 1000 characters.";
                return RedirectToAction(nameof(Index), new { id });
            }
            if (photo != null && ImageHelper.Check(photo) != null)
            {
                TempData["Error"] = ImageHelper.Check(photo);
                return RedirectToAction(nameof(Index), new { id });
            }

            string? text = string.IsNullOrWhiteSpace(body) ? null : body.Trim();
            if (photo != null)
            {
                // a Photo message: the photo is saved in the Images table (CK_Messages_Kind needs its ImageID)
                AddMessage(booking, _userManager.GetUserId(User), "Photo", text, await ImageHelper.ToImageAsync(photo));
            }
            else
            {
                AddMessage(booking, _userManager.GetUserId(User), "Text", text, null);
            }
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index), new { id });
        }

        // POST: /ProviderMessages/StartWalk/1010   (on the day of the walk)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartWalk(int id)
        {
            var booking = await GetWalkAsync(id);
            if (booking == null)
            {
                return NotFound();
            }
            if (booking.Status != "Confirmed" || booking.BookingDate != DateOnly.FromDateTime(DateTime.Today) || HasEvent(booking, "Walk started"))
            {
                TempData["Error"] = "A walk can be started once, on its day.";
                return RedirectToAction(nameof(Index), new { id });
            }

            // an Event message has no sender: the CHECK constraint CK_Messages_Kind wants SenderUserID NULL
            AddMessage(booking, null, "Event", "Walk started at " + DateTime.Now.ToString("h:mm tt"), null);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index), new { id });
        }

        // POST: /ProviderMessages/FinishWalk/1010
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FinishWalk(int id)
        {
            var booking = await GetWalkAsync(id);
            if (booking == null)
            {
                return NotFound();
            }
            var started = booking.Conversation?.Messages.FirstOrDefault(m => m.Kind == "Event" && m.Body!.StartsWith("Walk started"));
            if (started == null || HasEvent(booking, "Walk finished"))
            {
                TempData["Error"] = "Start the walk first. A walk can be finished once.";
                return RedirectToAction(nameof(Index), new { id });
            }

            int minutes = (int)(DateTime.Now - started.SentAt).TotalMinutes;
            if (minutes < 1)
            {
                minutes = 1;
            }
            AddMessage(booking, null, "Event", "Walk finished at " + DateTime.Now.ToString("h:mm tt") + " - " + minutes + " minutes", null);
            await _context.SaveChangesAsync();

            TempData["Msg"] = "Walk finished. Mark it as completed on Appointments to get paid.";
            return RedirectToAction(nameof(Index), new { id });
        }

        // ---------------------------------------------------------------------------------------------

        // the signed-in provider, if they are a dog walker
        private async Task<Provider?> GetWalkerAsync()
        {
            string userId = _userManager.GetUserId(User)!;
            return await _context.Providers.FirstOrDefaultAsync(p => p.UserId == userId && p.ProviderType == "Walker");
        }

        // a booking of THIS walker that is not cancelled, with its chat
        private async Task<Booking?> GetWalkAsync(int id)
        {
            var provider = await GetWalkerAsync();
            if (provider == null)
            {
                return null;
            }
            return await _context.Bookings
                .Include(b => b.Conversation)
                .ThenInclude(c => c!.Messages)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.ProviderId == provider.ProviderId && b.Status != "Cancelled");
        }

        // is there already an event that starts with this text? ("Walk started", "Walk finished")
        private bool HasEvent(Booking booking, string text)
        {
            if (booking.Conversation == null)
            {
                return false;
            }
            return booking.Conversation.Messages.Any(m => m.Kind == "Event" && m.Body!.StartsWith(text));
        }

        // adds a message to the booking's chat (the first message opens the chat); image = the photo of a Photo message
        private void AddMessage(Booking booking, string? senderUserId, string kind, string? body, Image? image)
        {
            if (booking.Conversation == null)
            {
                booking.Conversation = new Conversation { BookingId = booking.BookingId, CreatedAt = DateTime.Now };
            }
            booking.Conversation.Messages.Add(new Message
            {
                SenderUserId = senderUserId,
                Kind = kind,
                Body = body,
                Image = image,
                SentAt = DateTime.Now
            });
        }
    }
}
