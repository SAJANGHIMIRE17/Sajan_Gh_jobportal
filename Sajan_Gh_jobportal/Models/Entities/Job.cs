using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.Entities
{
    public class Job : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public int LocationId { get; set; }
        public Location? Location { get; set; }

        public JobType JobType { get; set; }
        public decimal SalaryMin { get; set; }
        public decimal SalaryMax { get; set; }
        public int Openings { get; set; } = 1;

        public DateTime PostedAt { get; set; } = DateTime.UtcNow;
        public DateTime Deadline { get; set; }
        public JobStatus Status { get; set; } = JobStatus.Active;

        public bool IsFeatured { get; set; }
        public bool IsFreeListing { get; set; }

        public ICollection<JobSkill> Skills { get; set; } = new List<JobSkill>();

        /// <summary>A job is open if it is Active and its deadline has not passed.</summary>
        public bool IsOpen(DateTime now)
        {
            return Status == JobStatus.Active && Deadline >= now;
        }

        /// <summary>Closes the job so nobody can apply any more.</summary>
        public void Close()
        {
            Status = JobStatus.Closed;
        }
    }
}