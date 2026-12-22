using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.Entities
{
    public class JobApplication : BaseEntity
    {
        public int JobId { get; set; }
        public Job? Job { get; set; }

        public string SeekerUserId { get; set; } = string.Empty;
        public ApplicationUser? Seeker { get; set; }

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Applied;
        public string CoverNote { get; set; } = string.Empty;
        public string? CvFileName { get; set; }
        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
    }
}