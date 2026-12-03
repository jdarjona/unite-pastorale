namespace UnidadPastoral.Api.Models;

public class PublisherParishAssignment
{
    public int PublisherAccountId { get; set; }
    public PublisherAccount PublisherAccount { get; set; } = null!;
    public int ParishId { get; set; }
    public Parish Parish { get; set; } = null!;
}
