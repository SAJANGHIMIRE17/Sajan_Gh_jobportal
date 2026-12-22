namespace Sajan_Gh_jobportal.Models.Entities
{
    public class Location : BaseEntity
    {
        public string City { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        // Other names for the same place, separated by commas. Example: "ktm,kathmandu valley"
        public string Aliases { get; set; } = string.Empty;
    }
}