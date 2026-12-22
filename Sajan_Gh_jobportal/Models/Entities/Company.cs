namespace Sajan_Gh_jobportal.Models.Entities
{
    public class Company : BaseEntity
    {
        public string OwnerUserId { get; set; } = string.Empty;
        public ApplicationUser? Owner { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Industry { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Website { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsVerified { get; set; }

        public int LocationId { get; set; }
        public Location? Location { get; set; }
    }
}
