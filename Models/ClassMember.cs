using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassStudyManagement.Models
{
    public class ClassMember
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public int ClassID { get; set; }
        [ForeignKey("ClassID")]
        public Classroom Classroom { get; set; }

        [Required]
        public int UserID { get; set; }

        [ForeignKey("UserID")]
        public User User { get; set; }

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }
}
