using System.ComponentModel.DataAnnotations;

namespace MyEventApi.Core.Dtos
{
    public class RegisterRequestDto
    {
        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string StoreName { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^[a-z0-9-]+$", ErrorMessage = "O slug deve conter apenas letras minúsculas, números e hífens.")]
        [StringLength(80, MinimumLength = 3)]
        public string StoreSlug { get; set; } = string.Empty;

        [Required]
        [StringLength(150, MinimumLength = 2)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(254)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(128, MinimumLength = 8)]
        public string Password { get; set; } = string.Empty;
    }
}
