using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface IAdminService
    {
        Task<AdminDashboardViewModel> GetDashboardAsync();
        Task<List<AdminUserRow>> GetUsersAsync(string? search);
        Task<ServiceResult> SetUserActiveAsync(string targetUserId, bool active, string adminUserId);
        Task<List<AdminCompanyRow>> GetCompaniesAsync();
        Task<ServiceResult> VerifyCompanyAsync(int companyId, bool verified);
        Task<List<PaymentRowViewModel>> GetPaymentsAsync();
    }
}
