namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class MembershipStatusViewModel
    {
        public int FreeUsed { get; set; }
        public int FreeLimit { get; set; }
        public string? ActivePlanName { get; set; }
        public DateTime? EndsAt { get; set; }
        public int ActiveJobs { get; set; }
        public int? MaxActiveJobs { get; set; }
        public bool CanFeature { get; set; }

        public int FreeRemaining => Math.Max(0, FreeLimit - FreeUsed);
    }

    // The answer to "can this company post another job right now?"
    public record PostPermission(bool Allowed, bool IsFree, bool CanFeature, string Message);
}
