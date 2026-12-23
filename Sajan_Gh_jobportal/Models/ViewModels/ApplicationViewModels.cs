using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class ApplyViewModel
    {
        public int JobId { get; set; }

        [ValidateNever] public string JobTitle { get; set; } = "";
        [ValidateNever] public string CompanyName { get; set; } = "";
        [ValidateNever] public bool HasProfileCv { get; set; }
        [ValidateNever] public bool AlreadyApplied { get; set; }
        [ValidateNever] public bool IsOpen { get; set; }

        [StringLength(1000)]
        [Display(Name = "Cover note (optional)")]
        public string? CoverNote { get; set; }

        [Display(Name = "Upload a CV (PDF, DOC or DOCX, up to 5 MB)")]
        public IFormFile? CvFile { get; set; }
    }

    public class MyApplicationRow
    {
        public int ApplicationId { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = "";
        public string CompanyName { get; set; } = "";
        public string City { get; set; } = "";
        public DateTime AppliedAt { get; set; }
        public ApplicationStatus Status { get; set; }

        public string StatusText => Regex.Replace(Status.ToString(), "(?<!^)([A-Z])", " $1");
    }

    public class ApplicationRow
    {
        public int Id { get; set; }
        public int JobId { get; set; }
        public string JobTitle { get; set; } = "";
        public string SeekerName { get; set; } = "";
        public string SeekerEmail { get; set; } = "";
        public DateTime AppliedAt { get; set; }
        public ApplicationStatus Status { get; set; }
        public string CoverNote { get; set; } = "";
        public bool HasCv { get; set; }
    }

    public class ApplicationsDashboardViewModel
    {
        public string CompanyName { get; set; } = "";
        public int? SelectedJobId { get; set; }
        public List<SelectListItem> Jobs { get; set; } = new();
        public List<ApplicationRow> Rows { get; set; } = new();
    }

    // Who may download a CV and what the file is called
    public record CvAccess(string StoredName, string DownloadName);

    public class SeekerProfileViewModel
    {
        [StringLength(150)]
        [Display(Name = "Desired job title")]
        public string? DesiredTitle { get; set; }

        [StringLength(150)]
        public string? Education { get; set; }

        [Range(0, 60)]
        [Display(Name = "Years of experience")]
        public int ExperienceYears { get; set; }

        [Range(0, 10000000)]
        [Display(Name = "Expected salary (NPR per month)")]
        public decimal ExpectedSalary { get; set; }

        [StringLength(2000)]
        [Display(Name = "About me")]
        public string? Summary { get; set; }

        [Display(Name = "Preferred city")]
        public int? PreferredLocationId { get; set; }

        [Display(Name = "My skills")]
        public List<int> SelectedSkillIds { get; set; } = new();

        [Display(Name = "Upload a new CV (PDF, DOC or DOCX, up to 5 MB)")]
        public IFormFile? CvFile { get; set; }

        [ValidateNever] public bool HasCv { get; set; }
        [ValidateNever] public List<SelectListItem> Cities { get; set; } = new();
        [ValidateNever] public List<SelectListItem> AllSkills { get; set; } = new();
    }
}
