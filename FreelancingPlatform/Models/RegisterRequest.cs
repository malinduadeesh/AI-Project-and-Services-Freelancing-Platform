using System.ComponentModel.DataAnnotations;

namespace FreelancingPlatform.Models
{
    public class RegisterRequest
    {
        [Required]
        [MaxLength(50)]
        public string Firstname { get; set; } = "";

        [Required]
        [MaxLength(50)]
        public string Lastname { get; set; } = "";

        [Required]
        [MaxLength(50)]
        public string Username { get; set; } = "";

        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = "";

        [Required]
        [MinLength(8)]
        [MaxLength(128)]
        public string Password { get; set; } = "";

        [MaxLength(20)]
        public string? ContactNumber { get; set; }

        [MaxLength(255)]
        [Url]
        public string? Git { get; set; }

        [MaxLength(2000)]
        public string? Description { get; set; }

        [MaxLength(50)]
        public List<string> Skills { get; set; } = new();

        [MaxLength(50)]
        public List<string> Services { get; set; } = new();
    }
}