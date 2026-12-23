using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public record StartPaymentResult(bool Success, string? PaymentUrl, string? Error);

    public record PaymentVerifyResult(PaymentOutcome Outcome, string Message, string? PlanName, DateTime? MembershipEndsAt);

    public interface IPaymentService
    {
        Task<StartPaymentResult> StartPaymentAsync(int companyId, int planId, string returnUrl,
                                                   string websiteUrl, string customerName, string customerEmail);
        Task<PaymentVerifyResult> VerifyPaymentAsync(string pidx, int companyId);
        Task<List<PaymentRowViewModel>> GetHistoryAsync(int companyId);
    }
}
