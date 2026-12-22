using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.Entities
{
    public class Payment : BaseEntity
    {
        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public int MembershipPlanId { get; set; }
        public MembershipPlan? Plan { get; set; }

        public decimal AmountNpr { get; set; }
        public string Gateway { get; set; } = "Khalti";

        // Khalti's payment id, returned when the payment starts
        public string? Pidx { get; set; }
        public string? TransactionId { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
        public DateTime? PaidAt { get; set; }
        public string Remarks { get; set; } = string.Empty;
    }
}