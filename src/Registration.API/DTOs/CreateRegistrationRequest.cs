using System.ComponentModel.DataAnnotations;

namespace Registration.API.DTOs
{
    public class CreateRegistrationRequest
    {
        [Required]
        public int StudentId { get; set; }

        [Required]
        public int CourseSectionId { get; set; }
    }
}
