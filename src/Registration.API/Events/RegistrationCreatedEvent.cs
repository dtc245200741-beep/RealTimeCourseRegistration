
namespace Registration.API.Events;

public class RegistrationCreatedEvent
{
    public int RegistrationId { get; set; }

    public int StudentId { get; set; }

    public int CourseSectionId { get; set; }

    public DateTime RegisteredAt { get; set; }
}
