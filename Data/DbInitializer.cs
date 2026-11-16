
using CST8359_Assignment1.Models;
using Microsoft.EntityFrameworkCore;

namespace CST8359_Assignment1.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(
            ApplicationDbContext context)
        {
            await context.Database.MigrateAsync();

            if (await context.Events.AnyAsync())
                return;

            var events = new List<Event>
            {
                new Event
                {
                    Title = "Career Fair",
                    Description = "Meet employers and explore career opportunities.",
                    Date = new DateTime(2027, 2, 1),
                    Location = "Gym",
                    Attendees = new List<Attendee>
                    {
                        new Attendee
                        {
                            Name = "John",
                            Email = "john@example.com"
                        },
                        new Attendee
                        {
                            Name = "Emma",
                            Email = "emma@example.com"
                        }
                    }
                },
                new Event
                {
                    Title = "Tech Talk",
                    Description = "Learn about new developments in technology.",
                    Date = new DateTime(2027, 2, 8),
                    Location = "Auditorium",
                    Attendees = new List<Attendee>
                    {
                        new Attendee
                        {
                            Name = "Daniel",
                            Email = "daniel@example.com"
                        },
                        new Attendee
                        {
                            Name = "Sarah",
                            Email = "sarah@example.com"
                        }
                    }
                },
                new Event
                {
                    Title = "Hack Night",
                    Description = "Work together on creative programming projects.",
                    Date = new DateTime(2027, 2, 15),
                    Location = "Library",
                    Attendees = new List<Attendee>
                    {
                        new Attendee
                        {
                            Name = "Alex",
                            Email = "alex@example.com"
                        },
                        new Attendee
                        {
                            Name = "Maya",
                            Email = "maya@example.com"
                        }
                    }
                }
            };

            context.Events.AddRange(events);
            await context.SaveChangesAsync();
        }
    }
}
