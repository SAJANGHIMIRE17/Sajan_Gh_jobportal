using Sajan_Gh_jobportal.Models.ViewModels;

namespace Sajan_Gh_jobportal.Services.Interfaces
{
    public interface IJobService
    {
        // For everyone
        Task<PagedResult<JobCardViewModel>> GetPagedJobsAsync(JobFilter filter, int page, int pageSize);
        Task<JobDetailsViewModel?> GetDetailsAsync(int id);
        Task<List<JobCardViewModel>> GetLatestAsync(int count);

        // For job providers (always checked against the company that owns the job)
        Task GetFormOptionsAsync(JobFormViewModel form);
        Task<JobFormViewModel?> GetJobForEditAsync(int jobId, int companyId);
        Task<List<ProviderJobRow>> GetCompanyJobsAsync(int companyId);
        Task<ServiceResult> CreateJobAsync(int companyId, JobFormViewModel form);
        Task<ServiceResult> UpdateJobAsync(int companyId, JobFormViewModel form);
        Task<ServiceResult> CloseJobAsync(int jobId, int companyId);
        Task<ServiceResult> DeleteJobAsync(int jobId, int companyId);
    }
}
