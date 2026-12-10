using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CST8359_Assignment1.Models
{
    public class Event
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; }

        [Required]
        public string Location { get; set; } = string.Empty;

        public string? BannerUrl { get; set; }

        // Identity Id of the Organizer who created this event
        [BindNever]
        public string? OrganizerUserId { get; set; }

        public List<Attendee> Attendees { get; set; } = new();
    }
}