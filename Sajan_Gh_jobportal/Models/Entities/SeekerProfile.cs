namespace Sajan_Gh_jobportal.Models.Entities
{
    public class SeekerProfile : BaseEntity
    {
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public string DesiredTitle { get; set; } = string.Empty;
        public string Education { get; set; } = string.Empty;
        public int ExperienceYears { get; set; }
        public decimal ExpectedSalary { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string? CvFileName { get; set; }

        public int? PreferredLocationId { get; set; }
        public Location? PreferredLocation { get; set; }

        public ICollection<SeekerSkill> Skills { get; set; } = new List<SeekerSkill>();
    }
}