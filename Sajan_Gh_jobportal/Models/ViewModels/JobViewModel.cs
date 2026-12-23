using System.Text.RegularExpressions;
using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class JobFilter
    {
        public string? Keyword { get; set; }
        public string? City { get; set; }
        public decimal? MinSalary { get; set; }
        public List<JobType> JobTypes { get; set; } = new();
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

        // A short message shown above the results, for example "Showing jobs in Kathmandu and nearby cities"
        public string? Note { get; set; }
    }

    public class JobCardViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public JobType JobType { get; set; }
        public decimal SalaryMin { get; set; }
        public decimal SalaryMax { get; set; }
        public DateTime PostedAt { get; set; }
        public bool IsFeatured { get; set; }

        // Set only when the job is in a nearby city, not in the searched city
        public double? DistanceKm { get; set; }

        public string JobTypeText => Regex.Replace(JobType.ToString(), "(?<!^)([A-Z])", " $1");
        public string SalaryText => SalaryMax <= 0 ? "Negotiable" : $"NPR {SalaryMin:N0} - {SalaryMax:N0}";
        public string? DistanceText => DistanceKm.HasValue && DistanceKm.Value > 0.5 ? $"Nearby, {DistanceKm.Value:0} km away" : null;
    }

    public class JobDetailsViewModel : JobCardViewModel
    {
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string CompanyDescription { get; set; } = string.Empty;
        public DateTime Deadline { get; set; }
        public int Openings { get; set; }
        public bool IsOpen { get; set; }
        public List<string> Skills { get; set; } = new();
    }

    public class JobListViewModel
    {
        public JobFilter Filter { get; set; } = new();
        public PagedResult<JobCardViewModel> Result { get; set; } = new();
    }

    public class HomeViewModel
    {
        public List<JobCardViewModel> LatestJobs { get; set; } = new();
    }
}

