
using CST8359_Assignment1.Data;
using CST8359_Assignment1.Models;
using CST8359_Assignment1.Services;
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
        public async Task<IActionResult> Index()
        {
            var events = await _context.Events
                .OrderBy(e => e.Date)
                .ToListAsync();

            return View(events);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        [HttpGet("create")]
        public IActionResult Create()
        {
            return View(new Event
            {
                Date = DateTime.Today
            });
        }

        [HttpPost("create")]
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

            _context.Events.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("{id:int}/edit")]
        public async Task<IActionResult> Edit(int id)
        {
            var selectedEvent = await _context.Events.FindAsync(id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        [HttpPost("{id:int}/edit")]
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

            return RedirectToAction(nameof(Details),
                new { id });
        }

        [HttpGet("{id:int}/delete")]
        public async Task<IActionResult> Delete(int id)
        {
            var selectedEvent = await _context.Events.FindAsync(id);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        [HttpPost("{id:int}/delete")]
        [ActionName("Delete")]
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
