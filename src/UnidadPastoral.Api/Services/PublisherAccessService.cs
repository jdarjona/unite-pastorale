using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using UnidadPastoral.Api.Data;
using UnidadPastoral.Api.Models;

namespace UnidadPastoral.Api.Services;

public sealed class PublisherAccessService(AppDbContext db) : IPublisherAccessService
{
    public async Task<PublisherAccount> GetOrRegisterCurrentAsync(
        ClaimsPrincipal principal,
        string? email,
        string? displayName,
        CancellationToken cancellationToken)
    {
        var subject = GetSubject(principal);
        var hasSuperAdminPermission = HasSuperAdminPermission(principal);
        var account = await db.PublisherAccounts
            .Include(item => item.ParishAssignments)
            .ThenInclude(assignment => assignment.Parish)
            .SingleOrDefaultAsync(item => item.Auth0Subject == subject, cancellationToken);

        if (account is null)
        {
            account = new PublisherAccount
            {
                Auth0Subject = subject,
                Email = NormalizeProfileValue(email, 320),
                DisplayName = NormalizeProfileValue(displayName, 200),
                Role = hasSuperAdminPermission ? PublisherRole.SuperAdmin : PublisherRole.ParishManager,
                Status = hasSuperAdminPermission ? PublisherAccountStatus.Active : PublisherAccountStatus.Pending
            };
            db.PublisherAccounts.Add(account);
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            var updated = false;
            var normalizedEmail = NormalizeProfileValue(email, 320, account.Email);
            var normalizedDisplayName = NormalizeProfileValue(displayName, 200, account.DisplayName);
            if (account.Email != normalizedEmail)
            {
                account.Email = normalizedEmail;
                updated = true;
            }

            if (account.DisplayName != normalizedDisplayName)
            {
                account.DisplayName = normalizedDisplayName;
                updated = true;
            }

            if (hasSuperAdminPermission)
            {
                if (account.Role != PublisherRole.SuperAdmin)
                {
                    account.Role = PublisherRole.SuperAdmin;
                    updated = true;
                }

                if (account.Status != PublisherAccountStatus.Active)
                {
                    account.Status = PublisherAccountStatus.Active;
                    updated = true;
                }
            }
            else if (account.Role == PublisherRole.SuperAdmin)
            {
                account.Role = PublisherRole.ParishManager;
                updated = true;
            }

            if (updated)
            {
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return account;
    }

    public async Task<PublisherAccount?> FindCurrentAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var subject = GetSubject(principal);
        return await db.PublisherAccounts
            .Include(account => account.ParishAssignments)
            .ThenInclude(assignment => assignment.Parish)
            .SingleOrDefaultAsync(account => account.Auth0Subject == subject, cancellationToken);
    }

    public Task<bool> IsSuperAdminAsync(ClaimsPrincipal principal, CancellationToken cancellationToken) =>
        Task.FromResult(HasSuperAdminPermission(principal));

    public async Task<bool> CanManageParishAsync(
        ClaimsPrincipal principal,
        int? parishId,
        CancellationToken cancellationToken)
    {
        if (HasSuperAdminPermission(principal))
        {
            return true;
        }

        var subject = GetSubject(principal);
        var account = await db.PublisherAccounts
            .Include(item => item.ParishAssignments)
            .SingleOrDefaultAsync(item => item.Auth0Subject == subject, cancellationToken);
        if (account?.Status != PublisherAccountStatus.Active ||
            account.Role != PublisherRole.ParishManager)
        {
            return false;
        }

        return parishId is not null &&
               account.ParishAssignments.Any(assignment => assignment.ParishId == parishId.Value);
    }

    public static string GetSubject(ClaimsPrincipal principal)
    {
        var subject = principal.FindFirst("sub")?.Value ??
                      principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new InvalidOperationException("The authenticated token does not contain a subject.");
        }

        return subject;
    }

    private static string NormalizeProfileValue(string? value, int maxLength, string fallback = "")
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            return fallback;
        }

        return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
    }

    public static bool HasSuperAdminPermission(ClaimsPrincipal principal) =>
        principal.FindAll("permissions")
            .Any(claim => string.Equals(
                claim.Value,
                AuthorizationPolicies.SuperAdminPermission,
                StringComparison.Ordinal));
}
