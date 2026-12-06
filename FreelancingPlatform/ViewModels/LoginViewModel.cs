using System.ComponentModel.DataAnnotations;

namespace FreelancingPlatform.ViewModels;

public sealed class LoginViewModel
{
    [Required]
    [StringLength(50)]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}
