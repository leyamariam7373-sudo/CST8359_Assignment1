using CST8359_Assignment1.Data;
using CST8359_Assignment1.Hubs;
using CST8359_Assignment1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CST8359_Assignment1.Controllers
{
    [Authorize(Roles = "Organizer")]
    [Route("events/{eventId:int}/attendees")]
    public class AttendeesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<EventHub> _hub;

        public AttendeesController(ApplicationDbContext context, IHubContext<EventHub> hub)
        {
            _context = context;
            _hub = hub;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(int eventId)
        {
            var selectedEvent = await _context.Events
                .Include(e => e.Attendees)
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (selectedEvent == null)
                return NotFound();

            return View(selectedEvent);
        }

        [HttpGet("create")]
        public async Task<IActionResult> Create(int eventId)
        {
            if (!await _context.Events.AnyAsync(e => e.Id == eventId))
                return NotFound();

            ViewBag.EventId = eventId;

            return View(new Attendee { EventId = eventId });
        }

        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int eventId, Attendee attendee)
        {
            if (!await _context.Events.AnyAsync(e => e.Id == eventId))
                return NotFound();

            ModelState.Remove(nameof(Attendee.Event));

            if (!ModelState.IsValid)
            {
                ViewBag.EventId = eventId;
                return View(attendee);
            }

            attendee.Id = Guid.NewGuid().ToString();
            attendee.EventId = eventId;

            _context.Attendees.Add(attendee);
            await _context.SaveChangesAsync();

            await BroadcastAttendeesAsync(eventId, AttendeeDisplay.PublicName(attendee.Name));

            return RedirectToAction(nameof(Index), new { eventId });
        }

        [HttpGet("{id}/edit")]
        public async Task<IActionResult> Edit(int eventId, string id)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a => a.Id == id && a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            return View(attendee);
        }

        [HttpPost("{id}/edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int eventId, string id, Attendee model)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a => a.Id == id && a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            ModelState.Remove(nameof(Attendee.Event));

            if (!ModelState.IsValid)
            {
                model.Id = id;
                model.EventId = eventId;
                return View(model);
            }

            attendee.Name = model.Name;
            attendee.Email = model.Email;

            await _context.SaveChangesAsync();

            await BroadcastAttendeesAsync(eventId, null);

            return RedirectToAction(nameof(Index), new { eventId });
        }

        [HttpGet("{id}/delete")]
        public async Task<IActionResult> Delete(int eventId, string id)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a => a.Id == id && a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            return View(attendee);
        }

        [HttpPost("{id}/delete")]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int eventId, string id)
        {
            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a => a.Id == id && a.EventId == eventId);

            if (attendee == null)
                return NotFound();

            _context.Attendees.Remove(attendee);
            await _context.SaveChangesAsync();

            await BroadcastAttendeesAsync(eventId, null);

            return RedirectToAction(nameof(Index), new { eventId });
        }

        private async Task BroadcastAttendeesAsync(int eventId, string? newAttendeeName)
        {
            var names = await _context.Attendees
                .Where(a => a.EventId == eventId)
                .OrderBy(a => a.Name)
                .Select(a => a.Name)
                .ToListAsync();

            // Names only. Emails are never sent to the group.
            var attendees = names
                .Select(n => new { name = AttendeeDisplay.PublicName(n) })
                .ToList();

            await _hub.Clients.Group(EventHub.GroupName(eventId))
                .SendAsync("AttendeeCountUpdated", new
                {
                    eventId,
                    count = attendees.Count,
                    newAttendeeName,
                    attendees
                });
        }
    }
}