namespace Sajan_Gh_jobportal.Models.ViewModels
{
    public class RecommendedJobViewModel : JobCardViewModel
    {
        public int MatchPercent { get; set; }
        public string Reason { get; set; } = "";
    }

    public class RecommendedPageViewModel
    {
        public bool HasProfileInfo { get; set; }
        public List<RecommendedJobViewModel> Items { get; set; } = new();
    }
}
