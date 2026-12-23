using Microsoft.AspNetCore.Http;
using Sajan_Gh_jobportal.Models.Enums;
using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface IApplicationService
    {
        Task<ApplyViewModel?> GetApplyFormAsync(int jobId, string seekerUserId);
        Task<ServiceResult> ApplyAsync(int jobId, string seekerUserId, string? coverNote, IFormFile? cv);
        Task<List<MyApplicationRow>> GetForSeekerAsync(string seekerUserId);
        Task<ApplicationsDashboardViewModel> GetForProviderAsync(string ownerUserId, int? jobId);
        Task<ServiceResult> UpdateStatusAsync(int applicationId, ApplicationStatus status, string ownerUserId);
        Task<CvAccess?> GetCvAccessAsync(int applicationId, string userId, bool isAdmin);
    }
}
