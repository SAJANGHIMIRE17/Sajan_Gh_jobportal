using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;

namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class MembershipPageViewModel
    {
        public List<MembershipPlan> Plans { get; set; } = new();
        public MembershipStatusViewModel Status { get; set; } = new();
    }

    public class PaymentRowViewModel
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = "";
        public string PlanName { get; set; } = "";
        public decimal AmountNpr { get; set; }
        public PaymentStatus Status { get; set; }
        public string? Pidx { get; set; }
        public string? TransactionId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PaidAt { get; set; }
        public string Remarks { get; set; } = "";
    }

    public class PaymentResultViewModel
    {
        public PaymentOutcome Outcome { get; set; }
        public string Message { get; set; } = "";
        public string? PlanName { get; set; }
        public DateTime? EndsAt { get; set; }
        public string Pidx { get; set; } = "";
    }
}
