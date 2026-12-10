
using System.ComponentModel.DataAnnotations;

namespace FreelancingPlatform.Models
{
    public class ClientRegisterRequest
    {
        [Required, MaxLength(50)]
        public string Firstname { get; set; } = "";

        [Required, MaxLength(50)]
        public string Lastname { get; set; } = "";

        [Required, MaxLength(50)]
        public string Username { get; set; } = "";

        [Required, EmailAddress, MaxLength(100)]
        public string Email { get; set; } = "";

        [Required, MinLength(8), MaxLength(128)]
        public string Password { get; set; } = "";

        [Required, Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = "";

        [MaxLength(20)]
        public string? ContactNumber { get; set; }

        [MaxLength(2000)]
        public string? Description { get; set; }
    }
}
