using System.Security.Claims;
using CST8359_Assignment1.Data;
using CST8359_Assignment1.Hubs;
using CST8359_Assignment1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CST8359_Assignment1.Controllers
{
    [Authorize]   // any logged-in user
    public class EventRegistrationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IHubContext<EventHub> _hub;

        public EventRegistrationController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IHubContext<EventHub> hub)
        {
            _context = context;
            _userManager = userManager;
            _hub = hub;
        }

        // ---------------- Register ----------------
        [HttpPost("events/{eventId:int}/register")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register([FromRoute] int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                TempData["RegistrationMessage"] =
                    "Your account needs an email address to register for an event.";
                return RedirectToAction("Details", "Event", new { id = eventId });
            }

            var selectedEvent = await _context.Events
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (selectedEvent == null)
                return NotFound();

            // Duplicate check
            var alreadyRegistered = await _context.Attendees.AnyAsync(a =>
                a.EventId == eventId && a.UserId == userId);

            if (alreadyRegistered)
            {
                TempData["RegistrationMessage"] = "You’re already registered for this event.";
                return RedirectToAction("Details", "Event", new { id = eventId });
            }

            var attendeeName = user.UserName ?? user.Email;

            _context.Attendees.Add(new Attendee
            {
                EventId = eventId,
                UserId = userId,
                Name = attendeeName,
                Email = user.Email
            });

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Unique index caught a double-click or race
                TempData["RegistrationMessage"] = "You’re already registered for this event.";
                return RedirectToAction("Details", "Event", new { id = eventId });
            }

            // 1) Group broadcast: count + display names only (no emails)
            await BroadcastAttendeesAsync(eventId, AttendeeDisplay.PublicName(attendeeName));

            // 2) Private notification to the Organizer who owns the event (includes email)
            if (!string.IsNullOrEmpty(selectedEvent.OrganizerUserId))
            {
                await _hub.Clients.User(selectedEvent.OrganizerUserId)
                    .SendAsync("OrganizerNotification",
                        $"{user.Email} just registered for your {selectedEvent.Title}.");
            }

            TempData["RegistrationMessage"] = "You’re registered for the event.";
            return RedirectToAction("Details", "Event", new { id = eventId });
        }

        // ---------------- Unregister (own registration only) ----------------
        [HttpPost("events/{eventId:int}/unregister")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unregister([FromRoute] int eventId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();

            var attendee = await _context.Attendees
                .FirstOrDefaultAsync(a => a.EventId == eventId && a.UserId == userId);

            if (attendee == null)
            {
                TempData["RegistrationMessage"] = "You are not registered for this event.";
                return RedirectToAction("Details", "Event", new { id = eventId });
            }

            _context.Attendees.Remove(attendee);
            await _context.SaveChangesAsync();

            await BroadcastAttendeesAsync(eventId, null);

            TempData["RegistrationMessage"] = "You have been unregistered.";
            return RedirectToAction("Details", "Event", new { id = eventId });
        }

        // ---------------- Helper ----------------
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