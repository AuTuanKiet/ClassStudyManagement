using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class ClassSubject
    {
        [Key]
        public int ClassSubjectID { get; set; }

        [Required]
        public int ClassID { get; set; }

        [Required]
        public int SubjectID { get; set; }

        // Navigation properties
        public Classroom Class { get; set; }
        public Subject Subject { get; set; }
    }
}
