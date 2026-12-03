using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UnidadPastoral.Api.Data;
using UnidadPastoral.Api.Dtos;
using UnidadPastoral.Api.Models;
using UnidadPastoral.Api.Services;

namespace UnidadPastoral.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/publisher-accounts")]
public sealed class PublisherAccountsController(
    AppDbContext db,
    IPublisherAccessService access) : ControllerBase
{
    [HttpPost("me")]
    [ProducesResponseType(typeof(PublisherAccountResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PublisherAccountResponse>> RegisterCurrent(
        CurrentPublisherProfileRequest request,
        CancellationToken cancellationToken)
    {
        var account = await access.GetOrRegisterCurrentAsync(
            User,
            request.Email,
            request.DisplayName,
            cancellationToken);
        return Ok(ToResponse(account));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PublisherAccountResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PublisherAccountResponse>>> List(
        CancellationToken cancellationToken)
    {
        if (!await access.IsSuperAdminAsync(User, cancellationToken))
        {
            return Forbid();
        }

        var accounts = await db.PublisherAccounts
            .Include(account => account.ParishAssignments)
            .ThenInclude(assignment => assignment.Parish)
            .OrderBy(account => account.DisplayName)
            .ThenBy(account => account.Email)
            .ToListAsync(cancellationToken);
        return Ok(accounts.Select(ToResponse).ToList());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(PublisherAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PublisherAccountResponse>> Update(
        int id,
        UpdatePublisherAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!await access.IsSuperAdminAsync(User, cancellationToken))
        {
            return Forbid();
        }

        var account = await db.PublisherAccounts
            .Include(item => item.ParishAssignments)
            .ThenInclude(assignment => assignment.Parish)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (account is null)
        {
            return NotFound();
        }

        if (!Enum.IsDefined(request.Status))
        {
            return BadRequest("Le statut est invalide.");
        }

        var requestedParishIds = request.ParishIds ?? [];
        var parishIds = requestedParishIds.Distinct().ToArray();
        if (parishIds.Length != requestedParishIds.Count)
        {
            return BadRequest("Une paroisse ne peut être attribuée qu’une seule fois.");
        }

        if (request.Status == PublisherAccountStatus.Active &&
            parishIds.Length == 0)
        {
            return BadRequest("Un gestionnaire actif doit avoir au moins une paroisse attribuée.");
        }

        var existingParishIds = await db.Parishes
            .Where(parish => parishIds.Contains(parish.Id))
            .Select(parish => parish.Id)
            .ToListAsync(cancellationToken);
        if (existingParishIds.Count != parishIds.Length)
        {
            return BadRequest("Une ou plusieurs paroisses sont introuvables.");
        }

        account.Role = PublisherRole.ParishManager;
        account.Status = request.Status;
        account.ParishAssignments.Clear();
        foreach (var parishId in parishIds)
        {
            account.ParishAssignments.Add(new PublisherParishAssignment
            {
                PublisherAccountId = account.Id,
                ParishId = parishId
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await db.Entry(account)
            .Collection(item => item.ParishAssignments)
            .Query()
            .Include(assignment => assignment.Parish)
            .LoadAsync(cancellationToken);
        return Ok(ToResponse(account));
    }

    private static PublisherAccountResponse ToResponse(PublisherAccount account) =>
        new(
            account.Id,
            account.Email,
            account.DisplayName,
            account.Role,
            account.Status,
            account.ParishAssignments
                .OrderBy(assignment => assignment.Parish.Name)
                .Select(assignment => new PublisherParishResponse(
                    assignment.ParishId,
                    assignment.Parish.Name))
                .ToList());
}
