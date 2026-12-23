namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int Providers { get; set; }
        public int Seekers { get; set; }
        public int ActiveJobs { get; set; }
        public int Applications { get; set; }
        public int CompletedPayments { get; set; }
        public decimal Revenue { get; set; }
    }

    public class AdminUserRow
    {
        public string Id { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
        public bool IsAdmin => Role == "Admin";
    }

    public class AdminCompanyRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string OwnerEmail { get; set; } = "";
        public string City { get; set; } = "";
        public bool IsVerified { get; set; }
        public int JobCount { get; set; }
    }
}
