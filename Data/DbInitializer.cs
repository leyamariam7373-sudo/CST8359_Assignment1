using CST8359_Assignment1.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CST8359_Assignment1.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();

            await context.Database.MigrateAsync();

            foreach (var roleName in new[] { "Organizer", "Attendee" })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                    EnsureSucceeded(result, $"Create the {roleName} role");
                }

                await SeedUserAsync(context, userManager, configuration, roleName);
            }

            // Find the seeded Organizer so seeded events can belong to them
            var organizerEmail = configuration["LabSeed:OrganizerEmail"]!;
            var organizer = await userManager.FindByEmailAsync(organizerEmail)
                ?? throw new InvalidOperationException("Seeded Organizer not found.");

            // Backfill: events that existed before Assignment 3 have no owner
            await context.Events
                .Where(e => e.OrganizerUserId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.OrganizerUserId, organizer.Id));

            if (await context.Events.AnyAsync())
            {
                return;
            }

            var events = new List<Event>
            {
                new Event
                {
                    Title = "Career Fair",
                    Description = "Meet employers and explore career opportunities.",
                    Date = new DateTime(2027, 2, 1),
                    Location = "Gym",
                    OrganizerUserId = organizer.Id,
                    Attendees = new List<Attendee>
                    {
                        new Attendee { Name = "John", Email = "john@example.com" },
                        new Attendee { Name = "Emma", Email = "emma@example.com" }
                    }
                },
                new Event
                {
                    Title = "Tech Talk",
                    Description = "Learn about new developments in technology.",
                    Date = new DateTime(2027, 2, 8),
                    Location = "Auditorium",
                    OrganizerUserId = organizer.Id,
                    Attendees = new List<Attendee>
                    {
                        new Attendee { Name = "Daniel", Email = "daniel@example.com" },
                        new Attendee { Name = "Sarah", Email = "sarah@example.com" }
                    }
                },
                new Event
                {
                    Title = "Hack Night",
                    Description = "Work together on creative programming projects.",
                    Date = new DateTime(2027, 2, 15),
                    Location = "Library",
                    OrganizerUserId = organizer.Id,
                    Attendees = new List<Attendee>
                    {
                        new Attendee { Name = "Alex", Email = "alex@example.com" },
                        new Attendee { Name = "Maya", Email = "maya@example.com" }
                    }
                }
            };

            context.Events.AddRange(events);
            await context.SaveChangesAsync();
        }

        private static async Task SeedUserAsync(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IConfiguration configuration,
            string roleName)
        {
            var email = configuration[$"LabSeed:{roleName}Email"];
            var password = configuration[$"LabSeed:{roleName}Password"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    $"Set LabSeed:{roleName}Email and LabSeed:{roleName}Password before running the app.");
            }

            var existingUser = await userManager.FindByEmailAsync(email);

            if (existingUser is not null)
            {
                if (!await userManager.IsInRoleAsync(existingUser, roleName))
                {
                    throw new InvalidOperationException(
                        $"The configured {roleName} email belongs to an existing account without that role. Use a different email for the seed account.");
                }

                return;
            }

            await using var transaction = await context.Database.BeginTransactionAsync();

            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, $"Create the {roleName} test account");

            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            EnsureSucceeded(roleResult, $"Assign the {roleName} role");

            await transaction.CommitAsync();
        }

        private static void EnsureSucceeded(IdentityResult result, string operation)
        {
            if (result.Succeeded)
            {
                return;
            }

            var errors = string.Join(", ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"{operation} failed. {errors}");
        }
    }
}