using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface IJobService
    {
        Task<PagedResult<JobCardViewModel>> GetPagedJobsAsync(JobFilter filter, int page, int pageSize);
        Task<JobDetailsViewModel?> GetDetailsAsync(int id);
        Task<List<JobCardViewModel>> GetLatestAsync(int count);
    }
}

