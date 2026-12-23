
namespace Registration.API.Events;

public class RegistrationCancelledEvent
{
    public int RegistrationId { get; set; }

    public int StudentId { get; set; }

    public int CourseSectionId { get; set; }

    public DateTime CancelledAt { get; set; }
}
