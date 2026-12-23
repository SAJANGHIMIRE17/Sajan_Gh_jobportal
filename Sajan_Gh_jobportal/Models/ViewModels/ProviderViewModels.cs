using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class ProviderJobRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string City { get; set; } = "";
        public DateTime Deadline { get; set; }
        public JobStatus Status { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsFreeListing { get; set; }
        public int ApplicationCount { get; set; }

        public bool IsOpenNow => Status == JobStatus.Active && Deadline >= DateTime.UtcNow;
        public string StatusText => Status == JobStatus.Closed ? "Closed"
                                  : Deadline < DateTime.UtcNow ? "Expired" : "Active";
    }

    public class MyJobsViewModel
    {
        public string CompanyName { get; set; } = "";
        public MembershipStatusViewModel Status { get; set; } = new();
        public List<ProviderJobRow> Jobs { get; set; } = new();
    }

    public class CompanyProfileViewModel
    {
        [Required, StringLength(150)]
        [Display(Name = "Company name")]
        public string Name { get; set; } = "";

        [StringLength(100)]
        public string? Industry { get; set; }

        [StringLength(250)]
        public string? Address { get; set; }

        [Url, StringLength(250)]
        public string? Website { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please choose a city.")]
        [Display(Name = "City")]
        public int LocationId { get; set; }

        [ValidateNever] public bool IsVerified { get; set; }
        [ValidateNever] public List<SelectListItem> Cities { get; set; } = new();
    }
}
