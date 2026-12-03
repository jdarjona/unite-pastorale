using System.ComponentModel.DataAnnotations;
using UnidadPastoral.Api.Models;

namespace UnidadPastoral.Api.Dtos;

/// <summary>Profile details returned by Auth0 for the currently authenticated user.</summary>
public sealed record CurrentPublisherProfileRequest
{
    [MaxLength(320)]
    public string? Email { get; init; }

    [MaxLength(200)]
    public string? DisplayName { get; init; }
}

/// <summary>Parish access granted to a publisher account.</summary>
public sealed record PublisherParishResponse(int Id, string Name);

/// <summary>Publisher account and its application-level access.</summary>
public sealed record PublisherAccountResponse(
    int Id,
    string Email,
    string DisplayName,
    PublisherRole Role,
    PublisherAccountStatus Status,
    IReadOnlyList<PublisherParishResponse> Parishes);

/// <summary>Parish access changes made by a superuser.</summary>
public sealed record UpdatePublisherAccountRequest
{
    public required PublisherAccountStatus Status { get; init; }
    public IReadOnlyList<int> ParishIds { get; init; } = [];
}
