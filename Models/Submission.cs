using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassStudyManagement.Models
{
    public class Submission
    {
        [Key]
        public int SubmissionID { get; set; }

        [Required]
        public int AssignmentID { get; set; }

        [Required]
        public int StudentID { get; set; }

        [Required]
        public string Content { get; set; }

        public string? FilePath { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public double? Score { get; set; }

        public string? Feedback { get; set; }

        public DateTime? GradedAt { get; set; }

        public string Status { get; set; } = "Submitted"; // Submitted, Graded, Late

        // Navigation properties
        [ForeignKey("AssignmentID")]
        public Assignment Assignment { get; set; }

        [ForeignKey("StudentID")]
        public User Student { get; set; }
    }
}
