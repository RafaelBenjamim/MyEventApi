using System.ComponentModel.DataAnnotations;

namespace MyEventApi.Core.Dtos
{
    public class UpdateEventRequestDto
    {
        [Required]
        [StringLength(150, MinimumLength = 3)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal Price { get; set; }

        [Range(1, 100000)]
        public int MaxAttendees { get; set; }
        public string? Location { get; set; }
        public string? ImageUrl { get; set; }
        [Range(0, 100)]
        public decimal DiscountPercentage { get; set; }
    }
}
