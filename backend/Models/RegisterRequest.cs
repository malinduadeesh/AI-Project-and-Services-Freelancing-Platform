
using System.ComponentModel.DataAnnotations;

namespace FreelancingPlatformAPI.Models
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
        public string Password { get; set; } = "";

        [MaxLength(20)]
        public string? ContactNumber { get; set; }

        [MaxLength(255)]
        public string? Git { get; set; }

        
        public string? Description { get; set; }
        
        public List<string> Skills { get; set; } = new();

        public List<string> Services { get; set; } = new();
    }
}
