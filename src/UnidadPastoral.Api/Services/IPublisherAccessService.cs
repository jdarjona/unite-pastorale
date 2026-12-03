using System.Security.Claims;
using UnidadPastoral.Api.Models;

namespace UnidadPastoral.Api.Services;

public interface IPublisherAccessService
{
    Task<PublisherAccount> GetOrRegisterCurrentAsync(
        ClaimsPrincipal principal,
        string? email,
        string? displayName,
        CancellationToken cancellationToken);

    Task<PublisherAccount?> FindCurrentAsync(ClaimsPrincipal principal, CancellationToken cancellationToken);
    Task<bool> IsSuperAdminAsync(ClaimsPrincipal principal, CancellationToken cancellationToken);
    Task<bool> CanManageParishAsync(ClaimsPrincipal principal, int? parishId, CancellationToken cancellationToken);
}
