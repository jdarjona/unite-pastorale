using System.ComponentModel.DataAnnotations.Schema;

namespace UnidadPastoral.Api.Models;

public class CalendarEvent
{
    public int Id { get; set; }
    public int ParishId { get; set; }
    public Parish Parish { get; set; } = null!;
    public int? PostId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Location { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
    public bool AllDay { get; set; }
    public bool IsWeeklyRecurring { get; set; }
    public string TimeZoneId { get; set; } = "Europe/Brussels";
    public DateOnly? RecurrenceEndDate { get; set; }
    [NotMapped]
    public string? CoverImagePath { get; set; }
    [NotMapped]
    public string? PostSlug { get; set; }
}
