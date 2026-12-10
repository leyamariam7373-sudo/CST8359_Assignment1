using System.Security.Claims;
using CST8359_Assignment1.Data;
using CST8359_Assignment1.Models;
using CST8359_Assignment1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CST8359_Assignment1.Controllers
{
    [Route("events")]
    public class EventController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly BlobStorageService _blobService;

        public EventController(
            ApplicationDbContext context,
            BlobStorageService blobService)
        {
            _context = context;
            _blobService = blobService;
        }

        [HttpGet("")]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var events = await _context.Events
                .OrderBy(e => e.Date)
                .ToListAsync();

            return View(events);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            IQueryable<Event> events = _context.Events;

            if (User.Identity?.IsAuthenticated == true)
            {
                events = events.Include(e => e.Attendees);
            }

            var selectedEvent = await events.FirstOrDefaultAsync(e => e.Id == id);

            if (selectedEvent == null)
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.IsRegistered = userId != null &&
                selectedEvent.Attendees.Any(a => a.UserId == userId);

            return View(selectedEvent);
        }

        [HttpGet("create")]
        [Authorize(Roles = "Organizer")]
        public IActionResult Create()
        {
            return View(new Event
            {
                Date = DateTime.Today
            });
        }

        [HttpPost("create")]
        [Authorize(Roles = "Organizer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Event model, IFormFile? bannerFile)
        {
            ModelState.Remove(nameof(Event.Attendees));

            if (!ModelState.IsValid)
                return View(model);

            if (bannerFile != null)
            {
                try
                {
                    model.BannerUrl =
                        await _blobService.UploadAsync(bannerFile);
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError("bannerFile", ex.Message);
                    return View(model);
                }
            }

            // Store which Organizer owns this event
            model.OrganizerUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            _context.Events.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("{id:int}/edit")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> Edit(int id)
        {
            var selectedEvent = await _context.Events.FindAsync(id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        [HttpPost("{id:int}/edit")]
        [Authorize(Roles = "Organizer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, Event model, IFormFile? bannerFile)
        {
            var selectedEvent = await _context.Events.FindAsync(id);

            if (selectedEvent == null)
                return NotFound();

            ModelState.Remove(nameof(Event.Attendees));

            if (!ModelState.IsValid)
                return View(model);

            string? newBannerUrl = null;

            if (bannerFile != null)
            {
                try
                {
                    newBannerUrl =
                        await _blobService.UploadAsync(bannerFile);
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError("bannerFile", ex.Message);
                    return View(model);
                }
            }

            selectedEvent.Title = model.Title;
            selectedEvent.Description = model.Description;
            selectedEvent.Date = model.Date;
            selectedEvent.Location = model.Location;

            if (newBannerUrl != null)
                selectedEvent.BannerUrl = newBannerUrl;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet("{id:int}/delete")]
        [Authorize(Roles = "Organizer")]
        public async Task<IActionResult> Delete(int id)
        {
            var selectedEvent = await _context.Events.FindAsync(id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        [HttpPost("{id:int}/delete")]
        [ActionName("Delete")]
        [Authorize(Roles = "Organizer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var selectedEvent = await _context.Events.FindAsync(id);

            if (selectedEvent == null)
                return NotFound();

            _context.Events.Remove(selectedEvent);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}