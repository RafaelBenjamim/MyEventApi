using System.ComponentModel.DataAnnotations;

namespace MyEventApi.Core.Dtos
{
    public class UpdateEventRequestDto
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Price { get; set; }
        public int MaxAttendees { get; set; }
        public string? Location { get; set; }
        public string? ImageUrl { get; set; }
        [Range(0, 100)]
        public decimal DiscountPercentage { get; set; }
    }
}
