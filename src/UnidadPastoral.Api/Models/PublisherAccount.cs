namespace UnidadPastoral.Api.Models;

public enum PublisherRole
{
    SuperAdmin,
    ParishManager
}

public enum PublisherAccountStatus
{
    Pending,
    Active,
    Suspended
}

public class PublisherAccount
{
    public int Id { get; set; }
    public string Auth0Subject { get; set; } = "";
    public string Email { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public PublisherRole Role { get; set; } = PublisherRole.ParishManager;
    public PublisherAccountStatus Status { get; set; } = PublisherAccountStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<PublisherParishAssignment> ParishAssignments { get; set; } = new List<PublisherParishAssignment>();
}
