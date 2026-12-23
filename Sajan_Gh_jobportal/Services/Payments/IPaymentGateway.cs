namespace Sajan_Gh_jobportal.Services.Payments
{
    public record GatewayInitRequest(
        decimal AmountNpr, string OrderId, string OrderName,
        string ReturnUrl, string WebsiteUrl, string CustomerName, string CustomerEmail);

    public record GatewayInitResult(bool Success, string? Pidx, string? PaymentUrl, string? Error);

    public record GatewayVerifyResult(string Status, long TotalAmountPaisa, string? TransactionId);

    public interface IPaymentGateway
    {
        string Name { get; }
        Task<GatewayInitResult> InitiateAsync(GatewayInitRequest request);
        Task<GatewayVerifyResult> VerifyAsync(string pidx);
    }
}
