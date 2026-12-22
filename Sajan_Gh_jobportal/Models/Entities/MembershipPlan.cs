namespace Sajan_Gh_jobportal.Models.Entities
{
    public class MembershipPlan : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public decimal PriceNpr { get; set; }
        public int DurationDays { get; set; }

        // null means unlimited active jobs
        public int? MaxActiveJobs { get; set; }
        public bool IncludesFeatured { get; set; }
    }
}