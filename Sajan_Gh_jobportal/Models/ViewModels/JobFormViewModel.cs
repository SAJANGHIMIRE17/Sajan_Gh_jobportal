using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class JobFormViewModel : IValidatableObject
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = "";

        [Required, StringLength(100)]
        public string Category { get; set; } = "";

        [Required, StringLength(4000, MinimumLength = 20, ErrorMessage = "Please write at least 20 characters.")]
        public string Description { get; set; } = "";

        [Range(1, int.MaxValue, ErrorMessage = "Please choose a city.")]
        [Display(Name = "City")]
        public int LocationId { get; set; }

        [Display(Name = "Job type")]
        public JobType JobType { get; set; }

        [Range(0, 10000000)]
        [Display(Name = "Minimum salary (NPR)")]
        public decimal SalaryMin { get; set; }

        [Range(0, 10000000)]
        [Display(Name = "Maximum salary (NPR)")]
        public decimal SalaryMax { get; set; }

        [Range(1, 100)]
        public int Openings { get; set; } = 1;

        [DataType(DataType.Date)]
        [Display(Name = "Application deadline")]
        public DateTime Deadline { get; set; } = DateTime.Today.AddDays(30);

        [Display(Name = "Show as a featured job")]
        public bool IsFeatured { get; set; }

        [Display(Name = "Skills needed")]
        public List<int> SelectedSkillIds { get; set; } = new();

        [ValidateNever] public List<SelectListItem> Cities { get; set; } = new();
        [ValidateNever] public List<SelectListItem> AllSkills { get; set; } = new();
        [ValidateNever] public string? QuotaText { get; set; }
        [ValidateNever] public bool CanFeature { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (SalaryMax > 0 && SalaryMax < SalaryMin)
                yield return new ValidationResult("Maximum salary cannot be lower than the minimum salary.",
                    new[] { nameof(SalaryMax) });

            if (Id == 0 && Deadline.Date < DateTime.UtcNow.Date)
                yield return new ValidationResult("The deadline cannot be in the past.",
                    new[] { nameof(Deadline) });
        }
    }
}
