namespace MyEventApi.Core.Dtos
{
    public class CreateRegistrationRequest
    {
        public Guid EventId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public bool AgreedToTerms { get; set; }
        public DateOnly? BirthDate { get; set; }
        public string? InstagramUser { get; set; }
        public string? FoodAllergies { get; set; }
    }
}
