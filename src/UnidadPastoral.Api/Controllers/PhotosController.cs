using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnidadPastoral.Api.Data;
using UnidadPastoral.Api.Models;
using UnidadPastoral.Api.Services;

namespace UnidadPastoral.Api.Controllers;

[ApiController]
[Route("api/photos")]
public class PhotosController(
    AppDbContext db,
    UploadService uploads,
    IPublisherAccessService publisherAccess) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? parishId, [FromQuery] int? albumId)
    {
        var query = db.Photos.Include(p => p.Parish).Include(p => p.Album).AsQueryable();

        if (parishId is not null)
        {
            query = query.Where(p => p.ParishId == parishId);
        }

        if (albumId is not null)
        {
            query = query.Where(p => p.AlbumId == albumId);
        }

        return Ok(await query.OrderByDescending(p => p.TakenAt).ToListAsync());
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromForm] PhotoForm form, CancellationToken cancellationToken)
    {
        if (form.File is null)
        {
            return BadRequest("Falta el archivo de la foto.");
        }

        PhotoAlbum? album = null;
        if (form.AlbumId is not null)
        {
            album = await db.PhotoAlbums.FindAsync([form.AlbumId.Value], cancellationToken);
            if (album is null)
            {
                return BadRequest("Album introuvable.");
            }
        }

        if (album is not null && form.ParishId is not null && album.ParishId != form.ParishId)
        {
            return BadRequest("La photo et son album doivent appartenir à la même paroisse.");
        }

        var parishId = form.ParishId ?? album?.ParishId;
        if (!await publisherAccess.CanManageParishAsync(User, parishId, cancellationToken) ||
            (album is not null &&
             !await publisherAccess.CanManageParishAsync(User, album.ParishId, cancellationToken)))
        {
            return Forbid();
        }

        var photo = new Photo
        {
            ParishId = parishId,
            AlbumId = form.AlbumId,
            Title = form.Title ?? form.File.FileName,
            Caption = form.Caption ?? "",
            FilePath = await uploads.SaveAsync(form.File, "photos"),
            TakenAt = form.TakenAt is null ? DateTime.UtcNow : UtcDateTime.Normalize(form.TakenAt.Value)
        };

        db.Photos.Add(photo);
        await db.SaveChangesAsync();
        return Ok(photo);
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var photo = await db.Photos
            .Include(item => item.Album)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (photo is null)
        {
            return NotFound();
        }

        var parishId = photo.ParishId ?? photo.Album?.ParishId;
        if (!await publisherAccess.CanManageParishAsync(User, parishId, cancellationToken) ||
            (photo.Album is not null &&
             !await publisherAccess.CanManageParishAsync(User, photo.Album.ParishId, cancellationToken)))
        {
            return Forbid();
        }

        db.Photos.Remove(photo);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

public class PhotoForm
{
    public int? ParishId { get; set; }
    public int? AlbumId { get; set; }
    public string? Title { get; set; }
    public string? Caption { get; set; }
    public DateTime? TakenAt { get; set; }
    public IFormFile? File { get; set; }
}
