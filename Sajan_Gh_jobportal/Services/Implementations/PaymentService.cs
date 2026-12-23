using Microsoft.EntityFrameworkCore;
using Sajan_Gh_jobportal.Data;
using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;
using Sajan_Gh_jobportal.Services.Interfaces;
using Sajan_Gh_jobportal.Services.Payments;

namespace Sajan_Gh_jobportal.Services.Implementations
{
    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _db;
        private readonly IPaymentGateway _gateway;
        private readonly IMembershipService _membership;
        private readonly IConfiguration _config;

        public PaymentService(AppDbContext db, IPaymentGateway gateway, IMembershipService membership, IConfiguration config)
        {
            _db = db;
            _gateway = gateway;
            _membership = membership;
            _config = config;
        }

        public async Task<StartPaymentResult> StartPaymentAsync(int companyId, int planId, string returnUrl,
                                                                string websiteUrl, string customerName, string customerEmail)
        {
            var plan = await _db.MembershipPlans.FirstOrDefaultAsync(p => p.Id == planId);
            if (plan == null || plan.PriceNpr <= 0)
                return new StartPaymentResult(false, null, "That membership plan cannot be bought.");

            // While testing in the sandbox a small fixed amount is sent instead of the plan price
            var sandboxPaisa = _config.GetValue<long?>("Khalti:SandboxAmountPaisa") ?? 0;
            var usingTestAmount = sandboxPaisa > 0;
            var charged = usingTestAmount ? sandboxPaisa / 100m : plan.PriceNpr;

            var payment = new Payment
            {
                CompanyId = companyId,
                MembershipPlanId = plan.Id,
                AmountNpr = charged,
                Gateway = _gateway.Name,
                Status = PaymentStatus.Pending,
                Remarks = usingTestAmount ? $"Sandbox test amount. The plan price is NPR {plan.PriceNpr:N0}." : ""
            };
            _db.Payments.Add(payment);
            await _db.SaveChangesAsync();

            var init = await _gateway.InitiateAsync(new GatewayInitRequest(
                charged, $"ELV-{payment.Id}", $"{plan.Name} membership",
                returnUrl, websiteUrl, customerName, customerEmail));

            if (!init.Success)
            {
                payment.Status = PaymentStatus.Failed;
                payment.Remarks = (payment.Remarks + " " + init.Error).Trim();
                await _db.SaveChangesAsync();
                return new StartPaymentResult(false, null, init.Error ?? "The payment could not be started.");
            }

            payment.Pidx = init.Pidx;
            await _db.SaveChangesAsync();
            return new StartPaymentResult(true, init.PaymentUrl, null);
        }

        public async Task<PaymentVerifyResult> VerifyPaymentAsync(string pidx, int companyId)
        {
            // The payment must belong to this company
            var payment = await _db.Payments.Include(p => p.Plan)
                .FirstOrDefaultAsync(p => p.Pidx == pidx && p.CompanyId == companyId);
            if (payment == null)
                return new PaymentVerifyResult(PaymentOutcome.NotFound, "We could not find this payment.", null, null);

            // Already confirmed: do nothing more. A page refresh must never create a second membership.
            if (payment.Status == PaymentStatus.Completed)
            {
                var existingEnd = await _db.Memberships.Where(m => m.PaymentId == payment.Id)
                    .Select(m => (DateTime?)m.EndsAt).FirstOrDefaultAsync();
                return new PaymentVerifyResult(PaymentOutcome.Completed,
                    "This payment was already confirmed.", payment.Plan?.Name, existingEnd);
            }

            // Ask Khalti. The return URL itself is never trusted.
            var lookup = await _gateway.VerifyAsync(pidx);

            if (lookup.Status == "Completed")
            {
                var expectedPaisa = (long)Math.Round(payment.AmountNpr * 100m);
                if (lookup.TotalAmountPaisa != expectedPaisa)
                {
                    payment.Status = PaymentStatus.Failed;
                    payment.Remarks = (payment.Remarks + " Amount mismatch: the paid amount was not the amount requested.").Trim();
                    await _db.SaveChangesAsync();
                    return new PaymentVerifyResult(PaymentOutcome.Failed,
                        "The paid amount did not match the amount requested, so no membership was activated.",
                        payment.Plan?.Name, null);
                }

                payment.Status = PaymentStatus.Completed;
                payment.TransactionId = lookup.TransactionId;
                payment.PaidAt = DateTime.UtcNow;
                await _membership.ActivateAsync(payment);   // creates the membership and saves everything
                await _db.SaveChangesAsync();

                var endsAt = await _db.Memberships.Where(m => m.PaymentId == payment.Id)
                    .Select(m => (DateTime?)m.EndsAt).FirstOrDefaultAsync();
                return new PaymentVerifyResult(PaymentOutcome.Completed,
                    "Payment successful. Your membership is now active.", payment.Plan?.Name, endsAt);
            }

            if (lookup.Status is "Expired" or "User canceled" or "Refunded" or "Partially Refunded")
            {
                payment.Status = PaymentStatus.Failed;
                payment.Remarks = (payment.Remarks + " Khalti status: " + lookup.Status + ".").Trim();
                await _db.SaveChangesAsync();
                return new PaymentVerifyResult(PaymentOutcome.Failed,
                    $"The payment was not completed (Khalti status: {lookup.Status}). You have not been charged for a membership.",
                    payment.Plan?.Name, null);
            }

            // Pending, Initiated or unknown: keep the payment Pending and let the provider check again
            return new PaymentVerifyResult(PaymentOutcome.Pending,
                "Your payment is not confirmed yet. Please wait a moment and check again.", payment.Plan?.Name, null);
        }

        public async Task<List<PaymentRowViewModel>> GetHistoryAsync(int companyId)
        {
            return await _db.Payments.AsNoTracking()
                .Where(p => p.CompanyId == companyId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PaymentRowViewModel
                {
                    Id = p.Id,
                    CompanyName = p.Company!.Name,
                    PlanName = p.Plan!.Name,
                    AmountNpr = p.AmountNpr,
                    Status = p.Status,
                    Pidx = p.Pidx,
                    TransactionId = p.TransactionId,
                    CreatedAt = p.CreatedAt,
                    PaidAt = p.PaidAt,
                    Remarks = p.Remarks
                })
                .ToListAsync();
        }
    }
}
