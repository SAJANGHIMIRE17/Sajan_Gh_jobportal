using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class RegisterViewModel
    {
        [Required, StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required, EmailAddress]
        public string Email { get; set; } = "";

        [Required, DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; } = "";

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The two passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";

        [Required]
        [Display(Name = "I am a")]
        public string Role { get; set; } = "JobSeeker";

        [Display(Name = "Company name")]
        public string? CompanyName { get; set; }

        [Display(Name = "City")]
        public int? LocationId { get; set; }

        [ValidateNever]
        public List<SelectListItem> Cities { get; set; } = new();
    }
}