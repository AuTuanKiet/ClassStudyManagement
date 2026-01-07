using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassStudyManagement.Models
{
    [Table("VW_StudentAssignmentStatus")]
    public class StudentAssignmentStatus
    {
        public int StudentID { get; set; }

        [Key]
        public int AssignmentID { get; set; }

        public string AssignmentTitle { get; set; }

        public DateTime DueDate { get; set; }

        public DateTime? SubmittedAt { get; set; }

        public double? Score { get; set; }

        public string? Feedback { get; set; }

        public string Status { get; set; }

        public int ClassID { get; set; }

        // Computed properties
        [NotMapped]
        public bool IsGraded => Score.HasValue;

        [NotMapped]
        public string StatusBadgeClass
        {
            get
            {
                if (Score.HasValue)
                {
                    if (Score.Value >= 8)
                        return "success";
                    else if (Score.Value >= 6.5)
                        return "primary";
                    else if (Score.Value >= 5)
                        return "warning";
                    else
                        return "danger";
                }
                return "secondary";
            }
        }

        [NotMapped]
        public string StatusText
        {
            get
            {
                if (Score.HasValue)
                {
                    if (Score.Value >= 8)
                        return "Xuất sắc";
                    else if (Score.Value >= 6.5)
                        return "Tốt";
                    else if (Score.Value >= 5)
                        return "Trung bình";
                    else
                        return "Yếu";
                }
                return "Chưa chấm";
            }
        }

        [NotMapped]
        public string ScoreDisplay => Score.HasValue ? Score.Value.ToString("0.##") : "Chưa có";
    }
}
