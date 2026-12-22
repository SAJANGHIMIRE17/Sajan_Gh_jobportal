namespace Sajan_Gh_jobportal.Models.Entities
{
    public class SeekerSkill : BaseEntity
    {
        public int SeekerProfileId { get; set; }
        public SeekerProfile? SeekerProfile { get; set; }

        public int SkillId { get; set; }
        public Skill? Skill { get; set; }
    }
}
