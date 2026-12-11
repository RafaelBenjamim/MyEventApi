using System.ComponentModel.DataAnnotations;

namespace MyEventApi.Core.Dtos
{
    public class CreateRegistrationRequest
    {
        [Required]
        public Guid EventId { get; set; }

        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(254)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(25)]
        public string Phone { get; set; } = string.Empty;

        public bool AgreedToTerms { get; set; }
        public DateOnly? BirthDate { get; set; }
        public string? InstagramUser { get; set; }
        public string? FoodAllergies { get; set; }
    }
}
