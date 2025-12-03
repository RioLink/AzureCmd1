using System.ComponentModel.DataAnnotations;

namespace AzureCmd1.Models
{
    public class RegisterModel
    {
        [Required]
        [MinLength(6)]
        public string Username { get; set; } = null!;

        [Required]
        [DataType(DataType.Password), RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!_?&$\-]).{8,}$", ErrorMessage = "Password must be at least 8 characters long, contain at least one uppercase/lowercase letter, one digit, and one special character (!_?&$-).")]
        public string Password { get; set; } = null!;

        [Required]
        [Display(Name = "Confirm password"), DataType(DataType.Password), Compare("Password", ErrorMessage = "Passwords don't match.")]
        public string ConfirmPassword { get; set; } = null!;
    }
}
