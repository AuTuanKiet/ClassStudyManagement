using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassStudyManagement.Models
{
    [Table("VW_PendingSubmissions")]
    public class PendingSubmission
    {
        public int TeacherID { get; set; }

        [Key]
        public int AssignmentID { get; set; }

        public string AssignmentTitle { get; set; }

        public int TotalSubmissions { get; set; }

        public int Ungraded { get; set; }

        // Computed properties
        [NotMapped]
        public int GradedCount => TotalSubmissions - Ungraded;

        [NotMapped]
        public double GradedPercentage => TotalSubmissions > 0
            ? Math.Round((double)GradedCount / TotalSubmissions * 100, 2)
            : 0;

        [NotMapped]
        public string StatusClass
        {
            get
            {
                if (Ungraded == 0) 
                    return "success";
                else if (Ungraded == TotalSubmissions) 
                    return "danger";
                else 
                    return "warning"; 
            }
        }

        [NotMapped]
        public string StatusText
        {
            get
            {
                if (Ungraded == 0) 
                    return "Đã chấm xong";
                else if (Ungraded == TotalSubmissions) 
                    return "Chưa chấm bài nào";
                else 
                    return "Đang chấm dở"; 
            }
        }
    }
}
