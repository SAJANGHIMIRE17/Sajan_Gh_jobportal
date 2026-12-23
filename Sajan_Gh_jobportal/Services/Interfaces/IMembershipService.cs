using Sajan_Gh_jobportal.Models.Entities;
using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface IMembershipService
    {
        Task<List<MembershipPlan>> GetPlansAsync();
        Task<Membership?> GetActiveMembershipAsync(int companyId);
        Task<MembershipStatusViewModel> GetStatusAsync(int companyId);
        Task<PostPermission> CanPostJobAsync(int companyId);
        Task ActivateAsync(Payment payment);
    }
}
