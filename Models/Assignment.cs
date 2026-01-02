using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassStudyManagement.Models
{
    public class Assignment
    {
        [Key]
        public int AssignmentID { get; set; }

        [Required]
        public int SubjectID { get; set; }

        [Required]
        public int ClassID { get; set; }

        [Required]
        public int TeacherID { get; set; }

        [Required, MaxLength(255)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        public DateTime DueDate { get; set; }

        public double MaxScore { get; set; } = 10;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // AI-generated flag
        public bool IsAIGenerated { get; set; } = false;

        // Navigation properties
        [ForeignKey("SubjectID")]
        public Subject Subject { get; set; }

        [ForeignKey("ClassID")]
        public Classroom Class { get; set; }

        [ForeignKey("TeacherID")]
        public User Teacher { get; set; }

        public ICollection<Submission> Submissions { get; set; }
    }
}
