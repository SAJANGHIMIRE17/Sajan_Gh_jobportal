using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface ISeekerProfileService
    {
        Task<SeekerProfileViewModel?> GetAsync(string userId);
        Task PrepareAsync(string userId, SeekerProfileViewModel vm);
        Task<ServiceResult> SaveAsync(string userId, SeekerProfileViewModel vm);
    }
}
