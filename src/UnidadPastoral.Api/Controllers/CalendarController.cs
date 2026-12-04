using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnidadPastoral.Api.Data;
using UnidadPastoral.Api.Models;
using UnidadPastoral.Api.Services;

namespace UnidadPastoral.Api.Controllers;

[ApiController]
[Route("api/calendar")]
public class CalendarController(AppDbContext db, IPublisherAccessService publisherAccess) : ControllerBase
{
    private const int MaximumExpandedRangeDays = 731;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int? parishId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        if (from.HasValue != to.HasValue)
        {
            return BadRequest("Les dates de début et de fin doivent être fournies ensemble.");
        }

        var expandRecurring = from.HasValue;
        var fromUtc = expandRecurring ? UtcDateTime.Normalize(from!.Value) : (DateTime?)null;
        var toUtc = expandRecurring ? UtcDateTime.Normalize(to!.Value) : (DateTime?)null;
        var fromUtcValue = fromUtc.GetValueOrDefault();
        var toUtcValue = toUtc.GetValueOrDefault();
        if (expandRecurring &&
            (toUtcValue <= fromUtcValue || (toUtcValue - fromUtcValue).TotalDays > MaximumExpandedRangeDays))
        {
            return BadRequest($"La période demandée doit être comprise entre 0 et {MaximumExpandedRangeDays} jours.");
        }

        var query = db.CalendarEvents.Include(e => e.Parish).AsQueryable();
        if (parishId is not null)
        {
            query = query.Where(e => e.ParishId == parishId);
        }

        if (expandRecurring)
        {
            query = query.Where(e =>
                e.StartsAt <= toUtcValue &&
                (e.IsWeeklyRecurring || e.StartsAt >= fromUtcValue));
        }
        var items = await query.OrderBy(e => e.StartsAt).ToListAsync(cancellationToken);
        var linkedPostIds = items
            .Where(item => item.PostId is not null)
            .Select(item => item.PostId!.Value)
            .Distinct()
            .ToArray();
        if (linkedPostIds.Length > 0)
        {
            var linkedPosts = await db.Posts
                .Where(post => linkedPostIds.Contains(post.Id))
                .Select(post => new { post.Id, post.CoverImagePath, post.Slug })
                .ToDictionaryAsync(post => post.Id, cancellationToken);
            foreach (var item in items)
            {
                if (item.PostId is not null && linkedPosts.TryGetValue(item.PostId.Value, out var linkedPost))
                {
                    item.CoverImagePath = linkedPost.CoverImagePath;
                    item.PostSlug = linkedPost.Slug;
                }
            }
        }

        if (!expandRecurring)
        {
            return Ok(items);
        }

        var occurrences = items
            .SelectMany(item => item.IsWeeklyRecurring
                ? ExpandWeekly(item, fromUtcValue, toUtcValue)
                : new[] { item })
            .OrderBy(item => item.StartsAt)
            .ToList();
        return Ok(occurrences);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CalendarForm form, CancellationToken cancellationToken)
    {
        if (!await db.Parishes.AnyAsync(p => p.Id == form.ParishId, cancellationToken))
        {
            return BadRequest("Parroquia no encontrada.");
        }

        if (!await publisherAccess.CanManageParishAsync(User, form.ParishId, cancellationToken))
        {
            return Forbid();
        }

        var timeZoneId = CalendarTimeZones.Resolve(form.TimeZoneId);
        if (timeZoneId is null)
        {
            return BadRequest("Le fuseau horaire est invalide.");
        }

        var startsAt = UtcDateTime.Normalize(form.StartsAt);
        if (form.IsWeeklyRecurring && form.RecurrenceEndDate is null)
        {
            return BadRequest("Une date de fin est nécessaire pour une répétition hebdomadaire.");
        }

        if (form.IsWeeklyRecurring &&
            form.RecurrenceEndDate!.Value < CalendarTimeZones.ToLocalDate(startsAt, timeZoneId))
        {
            return BadRequest("La date de fin doit être égale ou postérieure à la première occurrence.");
        }

        var item = new CalendarEvent
        {
            ParishId = form.ParishId,
            Title = form.Title,
            Description = form.Description ?? "",
            Location = form.Location ?? "",
            StartsAt = startsAt,
            EndsAt = form.EndsAt is null ? null : UtcDateTime.Normalize(form.EndsAt.Value),
            AllDay = form.AllDay,
            IsWeeklyRecurring = form.IsWeeklyRecurring,
            TimeZoneId = timeZoneId,
            RecurrenceEndDate = form.IsWeeklyRecurring ? form.RecurrenceEndDate : null
        };

        db.CalendarEvents.Add(item);
        await db.SaveChangesAsync();
        return Ok(item);
    }

    [Authorize]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] CalendarForm form,
        CancellationToken cancellationToken)
    {
        var item = await db.CalendarEvents.FindAsync([id], cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        if (!await db.Parishes.AnyAsync(p => p.Id == form.ParishId, cancellationToken))
        {
            return BadRequest("Parroquia no encontrada.");
        }

        if (!await publisherAccess.CanManageParishAsync(User, item.ParishId, cancellationToken) ||
            !await publisherAccess.CanManageParishAsync(User, form.ParishId, cancellationToken))
        {
            return Forbid();
        }

        var timeZoneId = CalendarTimeZones.Resolve(form.TimeZoneId);
        if (timeZoneId is null)
        {
            return BadRequest("Le fuseau horaire est invalide.");
        }

        var startsAt = UtcDateTime.Normalize(form.StartsAt);
        if (form.IsWeeklyRecurring && form.RecurrenceEndDate is null)
        {
            return BadRequest("Une date de fin est nécessaire pour une répétition hebdomadaire.");
        }

        if (form.IsWeeklyRecurring &&
            form.RecurrenceEndDate!.Value < CalendarTimeZones.ToLocalDate(startsAt, timeZoneId))
        {
            return BadRequest("La date de fin doit être égale ou postérieure à la première occurrence.");
        }

        item.ParishId = form.ParishId;
        item.Title = form.Title;
        item.Description = form.Description ?? "";
        item.Location = form.Location ?? "";
        item.StartsAt = startsAt;
        item.EndsAt = form.EndsAt is null ? null : UtcDateTime.Normalize(form.EndsAt.Value);
        item.AllDay = form.AllDay;
        item.IsWeeklyRecurring = form.IsWeeklyRecurring;
        item.TimeZoneId = timeZoneId;
        item.RecurrenceEndDate = form.IsWeeklyRecurring ? form.RecurrenceEndDate : null;

        if (item.PostId is not null)
        {
            var post = await db.Posts.FindAsync([item.PostId.Value], cancellationToken);
            if (post is not null)
            {
                post.ParishId = item.ParishId;
                post.Title = item.Title;
                post.Body = item.Description;
                post.EventStartsAt = item.StartsAt;
                post.RecurrenceEndDate = item.RecurrenceEndDate;
            }
        }

        await db.SaveChangesAsync();
        return Ok(item);
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var item = await db.CalendarEvents.FindAsync([id], cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        if (!await publisherAccess.CanManageParishAsync(User, item.ParishId, cancellationToken))
        {
            return Forbid();
        }

        db.CalendarEvents.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static IEnumerable<CalendarEvent> ExpandWeekly(CalendarEvent source, DateTime fromUtc, DateTime toUtc)
    {
        var timeZone = CalendarTimeZones.Find(source.TimeZoneId);
        var originalLocalStart = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(source.StartsAt, DateTimeKind.Utc),
            timeZone);
        var localFrom = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(fromUtc, DateTimeKind.Utc),
            timeZone);
        if (source.RecurrenceEndDate is not null &&
            DateOnly.FromDateTime(localFrom) > source.RecurrenceEndDate.Value)
        {
            return [];
        }

        var weeksToSkip = Math.Max(0, (int)((localFrom.Date - originalLocalStart.Date).TotalDays / 7));
        var localOccurrence = DateTime.SpecifyKind(originalLocalStart.AddDays(weeksToSkip * 7), DateTimeKind.Unspecified);
        var occurrenceStart = CalendarTimeZones.ToUtc(localOccurrence, timeZone);

        while (occurrenceStart < fromUtc)
        {
            localOccurrence = localOccurrence.AddDays(7);
            if (source.RecurrenceEndDate is not null &&
                DateOnly.FromDateTime(localOccurrence) > source.RecurrenceEndDate.Value)
            {
                return [];
            }

            occurrenceStart = CalendarTimeZones.ToUtc(localOccurrence, timeZone);
        }

        TimeSpan? duration = source.EndsAt is null ? null : source.EndsAt.Value - source.StartsAt;
        var results = new List<CalendarEvent>();
        while (occurrenceStart <= toUtc &&
               (source.RecurrenceEndDate is null ||
                DateOnly.FromDateTime(localOccurrence) <= source.RecurrenceEndDate.Value))
        {
            results.Add(new CalendarEvent
            {
                Id = source.Id,
                ParishId = source.ParishId,
                Parish = source.Parish,
                PostId = source.PostId,
                Title = source.Title,
                Description = source.Description,
                Location = source.Location,
                StartsAt = occurrenceStart,
                EndsAt = duration is null ? null : occurrenceStart + duration.Value,
                AllDay = source.AllDay,
                IsWeeklyRecurring = true,
                TimeZoneId = source.TimeZoneId,
                RecurrenceEndDate = source.RecurrenceEndDate,
                CoverImagePath = source.CoverImagePath,
                PostSlug = source.PostSlug
            });

            localOccurrence = localOccurrence.AddDays(7);
            occurrenceStart = CalendarTimeZones.ToUtc(localOccurrence, timeZone);
        }

        return results;
    }

}

public record CalendarForm(
    int ParishId,
    string Title,
    string? Description,
    string? Location,
    DateTime StartsAt,
    DateTime? EndsAt,
    bool AllDay,
    bool IsWeeklyRecurring = false,
    string? TimeZoneId = null,
    DateOnly? RecurrenceEndDate = null);
