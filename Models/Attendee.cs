using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CST8359_Assignment1.Models
{
    public class Attendee
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public int EventId { get; set; }

        public Event? Event { get; set; }

        // Identity user who self-registered (null if an Organizer added them manually)
        [BindNever]
        public string? UserId { get; set; }
    }
}