using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnidadPastoral.Api.Data;
using UnidadPastoral.Api.Models;
using UnidadPastoral.Api.Services;

namespace UnidadPastoral.Api.Controllers;

[ApiController]
[Route("api/posts")]
public class PostsController(
    AppDbContext db,
    UploadService uploads,
    IPublisherAccessService publisherAccess) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] PostType? type,
        [FromQuery] int? parishId,
        CancellationToken cancellationToken)
    {
        var query = db.Posts.Include(p => p.Parish).AsQueryable();
        if (type is not null)
        {
            query = query.Where(p => p.Type == type);
        }

        if (parishId is not null)
        {
            query = query.Where(p => p.ParishId == parishId);
        }

        var items = await query.OrderByDescending(p => p.PublishedAt).ToListAsync(cancellationToken);
        var linkedEvents = await db.CalendarEvents
            .Where(calendarEvent => calendarEvent.PostId != null)
            .Select(calendarEvent => new
            {
                PostId = calendarEvent.PostId!.Value,
                calendarEvent.IsWeeklyRecurring,
                calendarEvent.RecurrenceEndDate,
                calendarEvent.Location
            })
            .ToDictionaryAsync(calendarEvent => calendarEvent.PostId, cancellationToken);
        foreach (var item in items)
        {
            if (linkedEvents.TryGetValue(item.Id, out var calendarEvent))
            {
                item.IsInCalendar = true;
                item.IsWeeklyRecurring = calendarEvent.IsWeeklyRecurring;
                item.RecurrenceEndDate = calendarEvent.RecurrenceEndDate;
                item.CalendarLocation = calendarEvent.Location;
            }
        }

        return Ok(items);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Get(string slug)
    {
        var post = await db.Posts.Include(p => p.Parish).FirstOrDefaultAsync(p => p.Slug == slug);
        if (post is null)
        {
            return NotFound();
        }

        var calendarEvent = await db.CalendarEvents
            .Where(item => item.PostId == post.Id)
            .Select(item => new { item.IsWeeklyRecurring, item.RecurrenceEndDate, item.Location })
            .FirstOrDefaultAsync();
        if (calendarEvent is not null)
        {
            post.IsInCalendar = true;
            post.IsWeeklyRecurring = calendarEvent.IsWeeklyRecurring;
            post.RecurrenceEndDate = calendarEvent.RecurrenceEndDate;
            post.CalendarLocation = calendarEvent.Location;
        }

        return Ok(post);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromForm] PostForm form, CancellationToken cancellationToken)
    {
        if (!await publisherAccess.CanManageParishAsync(User, form.ParishId, cancellationToken))
        {
            return Forbid();
        }

        if ((form.RepeatWeekly && !form.AddToCalendar) ||
            (form.AddToCalendar && (form.Type != PostType.Event || form.ParishId is null || form.EventStartsAt is null)))
        {
            return BadRequest("Un événement avec une paroisse et une date est nécessaire pour l’ajouter au calendrier.");
        }

        if (form.RepeatWeekly && form.RecurrenceEndDate is null)
        {
            return BadRequest("Une date de fin est nécessaire pour une répétition hebdomadaire.");
        }

        if (form.RepeatWeekly &&
            form.RecurrenceEndDate!.Value <
            CalendarTimeZones.ToLocalDate(UtcDateTime.Normalize(form.EventStartsAt!.Value), CalendarTimeZones.DefaultId))
        {
            return BadRequest("La date de fin doit être égale ou postérieure à la première occurrence.");
        }

        var slug = Slug.From(form.Title);
        if (await db.Posts.AnyAsync(p => p.Slug == slug, cancellationToken))
        {
            slug = $"{slug}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        }

        var post = new Post
        {
            ParishId = form.ParishId,
            Type = form.Type,
            Title = form.Title,
            Slug = slug,
            Body = form.Body ?? "",
            PublishedAt = DateTime.UtcNow,
            EventStartsAt = form.EventStartsAt is null ? null : UtcDateTime.Normalize(form.EventStartsAt.Value)
        };

        if (form.Cover is not null)
        {
            post.CoverImagePath = await uploads.SaveAsync(form.Cover, "covers");
        }

        if (form.Attachment is not null)
        {
            post.AttachmentPath = await uploads.SaveAsync(form.Attachment, "documents");
            post.AttachmentName = form.Attachment.FileName;
        }

        if (form.AddToCalendar)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            db.Posts.Add(post);
            await db.SaveChangesAsync(cancellationToken);
            db.CalendarEvents.Add(CreateCalendarEvent(post, form.RepeatWeekly, form.RecurrenceEndDate, form.Location));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            db.Posts.Add(post);
            await db.SaveChangesAsync(cancellationToken);
        }

        post.IsInCalendar = form.AddToCalendar;
        post.IsWeeklyRecurring = form.AddToCalendar && form.RepeatWeekly;
        post.RecurrenceEndDate = form.AddToCalendar && form.RepeatWeekly ? form.RecurrenceEndDate : null;
        post.CalendarLocation = form.AddToCalendar ? form.Location ?? "" : null;
        return CreatedAtAction(nameof(Get), new { slug = post.Slug }, post);
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromForm] PostUpdateForm form,
        CancellationToken cancellationToken)
    {
        var post = await db.Posts.FindAsync([id], cancellationToken);
        if (post is null)
        {
            return NotFound();
        }

        if (!await publisherAccess.CanManageParishAsync(User, post.ParishId, cancellationToken) ||
            (form.ParishId is not null &&
             !await publisherAccess.CanManageParishAsync(User, form.ParishId, cancellationToken)))
        {
            return Forbid();
        }

        if (form.ParishId is not null)
        {
            post.ParishId = form.ParishId;
        }

        if (form.Type is not null)
        {
            post.Type = form.Type.Value;
        }

        if (!string.IsNullOrWhiteSpace(form.Title))
        {
            var baseSlug = Slug.From(form.Title);
            var slug = baseSlug;
            if (await db.Posts.AnyAsync(p => p.Id != id && p.Slug == slug, cancellationToken))
            {
                slug = $"{slug}-{DateTime.UtcNow:yyyyMMddHHmmss}";
            }

            post.Title = form.Title;
            post.Slug = slug;
        }

        if (form.Body is not null)
        {
            post.Body = form.Body;
        }

        if (form.EventStartsAt is not null)
        {
            post.EventStartsAt = UtcDateTime.Normalize(form.EventStartsAt.Value);
        }

        if ((form.RepeatWeekly && !form.AddToCalendar) ||
            (form.AddToCalendar && (post.Type != PostType.Event || post.ParishId is null || post.EventStartsAt is null)))
        {
            return BadRequest("Un événement avec une paroisse et une date est nécessaire pour l’ajouter au calendrier.");
        }

        if (form.RepeatWeekly && form.RecurrenceEndDate is null)
        {
            return BadRequest("Une date de fin est nécessaire pour une répétition hebdomadaire.");
        }

        if (form.RepeatWeekly &&
            form.RecurrenceEndDate!.Value <
            CalendarTimeZones.ToLocalDate(post.EventStartsAt!.Value, CalendarTimeZones.DefaultId))
        {
            return BadRequest("La date de fin doit être égale ou postérieure à la première occurrence.");
        }

        if (form.Cover is not null)
        {
            post.CoverImagePath = await uploads.SaveAsync(form.Cover, "covers");
        }

        if (form.Attachment is not null)
        {
            post.AttachmentPath = await uploads.SaveAsync(form.Attachment, "documents");
            post.AttachmentName = form.Attachment.FileName;
        }

        var linkedCalendarEvent = await db.CalendarEvents
            .FirstOrDefaultAsync(calendarEvent => calendarEvent.PostId == post.Id, cancellationToken);
        if (form.AddToCalendar)
        {
            if (linkedCalendarEvent is null)
            {
                linkedCalendarEvent = CreateCalendarEvent(post, form.RepeatWeekly, form.RecurrenceEndDate, form.Location);
                db.CalendarEvents.Add(linkedCalendarEvent);
            }
            else
            {
                UpdateCalendarEvent(linkedCalendarEvent, post, form.Location);
            }
            linkedCalendarEvent.IsWeeklyRecurring = form.RepeatWeekly;
            linkedCalendarEvent.RecurrenceEndDate = form.RepeatWeekly ? form.RecurrenceEndDate : null;
        }
        else if (linkedCalendarEvent is not null)
        {
            db.CalendarEvents.Remove(linkedCalendarEvent);
        }

        await db.SaveChangesAsync();
        post.IsInCalendar = form.AddToCalendar;
        post.IsWeeklyRecurring = form.AddToCalendar && form.RepeatWeekly;
        post.RecurrenceEndDate = form.AddToCalendar && form.RepeatWeekly ? form.RecurrenceEndDate : null;
        post.CalendarLocation = form.AddToCalendar ? linkedCalendarEvent?.Location : null;
        return Ok(post);
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var post = await db.Posts.FindAsync([id], cancellationToken);
        if (post is null)
        {
            return NotFound();
        }

        if (!await publisherAccess.CanManageParishAsync(User, post.ParishId, cancellationToken))
        {
            return Forbid();
        }

        db.Posts.Remove(post);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static CalendarEvent CreateCalendarEvent(
        Post post,
        bool repeatWeekly,
        DateOnly? recurrenceEndDate,
        string? location) => new()
    {
        PostId = post.Id,
        ParishId = post.ParishId!.Value,
        Title = post.Title,
        Description = post.Body,
        StartsAt = post.EventStartsAt!.Value,
        Location = location ?? "",
        IsWeeklyRecurring = repeatWeekly,
        TimeZoneId = CalendarTimeZones.DefaultId,
        RecurrenceEndDate = repeatWeekly ? recurrenceEndDate : null
    };

    private static void UpdateCalendarEvent(CalendarEvent calendarEvent, Post post, string? location)
    {
        calendarEvent.ParishId = post.ParishId!.Value;
        calendarEvent.Title = post.Title;
        calendarEvent.Description = post.Body;
        calendarEvent.StartsAt = post.EventStartsAt!.Value;
        if (location is not null)
        {
            calendarEvent.Location = location;
        }
    }
}

public class PostForm
{
    public int? ParishId { get; set; }
    public PostType Type { get; set; }
    public string Title { get; set; } = "";
    public string? Body { get; set; }
    public DateTime? EventStartsAt { get; set; }
    public string? Location { get; set; }
    public bool AddToCalendar { get; set; }
    public bool RepeatWeekly { get; set; }
    public DateOnly? RecurrenceEndDate { get; set; }
    public IFormFile? Cover { get; set; }
    public IFormFile? Attachment { get; set; }
}

public class PostUpdateForm
{
    public int? ParishId { get; set; }
    public PostType? Type { get; set; }
    public string? Title { get; set; }
    public string? Body { get; set; }
    public DateTime? EventStartsAt { get; set; }
    public string? Location { get; set; }
    public bool AddToCalendar { get; set; }
    public bool RepeatWeekly { get; set; }
    public DateOnly? RecurrenceEndDate { get; set; }
    public IFormFile? Cover { get; set; }
    public IFormFile? Attachment { get; set; }
}
