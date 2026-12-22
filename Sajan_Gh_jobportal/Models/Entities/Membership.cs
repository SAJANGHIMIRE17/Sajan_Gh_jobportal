namespace Sajan_Gh_jobportal.Models.Entities
{
    public class Membership : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public int MembershipPlanId { get; set; }
        public MembershipPlan? Plan { get; set; }

        public int? PaymentId { get; set; }
        public Payment? Payment { get; set; }

        public DateTime StartsAt { get; set; }
        public DateTime EndsAt { get; set; }
        public bool IsCancelled { get; set; }

        /// <summary>True when the membership is not cancelled and the date falls inside its period.</summary>
        public bool IsActiveAt(DateTime date)
        {
            return !IsCancelled && StartsAt <= date && EndsAt >= date;
        }
    }
}