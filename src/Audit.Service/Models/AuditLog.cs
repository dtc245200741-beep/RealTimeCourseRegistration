
namespace Audit.Service.Models;

public class AuditLog
{
    public long Id { get; set; }

    public int RegistrationId { get; set; }

    public int StudentId { get; set; }

    public int CourseSectionId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
