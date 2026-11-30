using CST8359_Assignment1.Data;
using CST8359_Assignment1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CST8359_Assignment1.Controllers
{
    [Authorize(Roles = "Attendee")]
    [Route("events/{eventId:int}/register")]
    public class EventRegistrationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public EventRegistrationController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register([FromRoute] int eventId)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return Challenge();
            }

            if (string.IsNullOrWhiteSpace(user.Email))
            {
                TempData["RegistrationMessage"] =
                    "Your account needs an email address to register for an event.";
                return RedirectToAction("Index", "Event");
            }

            if (!await _context.Events.AnyAsync(e => e.Id == eventId))
            {
                return NotFound();
            }

            var alreadyRegistered = await _context.Attendees.AnyAsync(a =>
                a.EventId == eventId && a.IdentityUserId == user.Id);

            if (alreadyRegistered)
            {
                TempData["RegistrationMessage"] = "You’re already registered for this event.";
                return RedirectToAction("Index", "Event");
            }

            _context.Attendees.Add(new Attendee
            {
                EventId = eventId,
                IdentityUserId = user.Id,
                Name = user.UserName ?? user.Email,
                Email = user.Email
            });

            try
            {
                await _context.SaveChangesAsync();
                TempData["RegistrationMessage"] = "You’re registered for the event.";
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // Another request may have registered this account first.
                var registrationExists = await _context.Attendees.AnyAsync(a =>
                    a.EventId == eventId && a.IdentityUserId == user.Id);

                if (!registrationExists)
                {
                    throw;
                }

                TempData["RegistrationMessage"] = "You’re already registered for this event.";
            }

            return RedirectToAction("Index", "Event");
        }
    }
}