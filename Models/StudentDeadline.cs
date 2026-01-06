using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassStudyManagement.Models
{
    [Table("VW_StudentDeadlines")]
    public class StudentDeadline
    {
        [Key]
        public int ID { get; set; }

        public int AssignmentID { get; set; }

        public string AssignmentTitle { get; set; }

        public DateTime DueDate { get; set; }

        public string ClassName { get; set; }

        public string SubjectName { get; set; }

        // Computed properties
        [NotMapped]
        public bool IsOverdue => DueDate < DateTime.Now;

        [NotMapped]
        public bool IsUpcoming => DueDate > DateTime.Now && DueDate <= DateTime.Now.AddDays(3);

        [NotMapped]
        public TimeSpan TimeRemaining => DueDate - DateTime.Now;

        [NotMapped]
        public string TimeRemainingText
        {
            get
            {
                if (IsOverdue) return "Đã quá hạn";

                var days = TimeRemaining.Days;
                var hours = TimeRemaining.Hours;

                if (days > 0) return $"Còn {days} ngày";
                else if (hours > 0) return $"Còn {hours} giờ";
                else return "Sắp hết hạn!";
            }
        }

        [NotMapped]
        public string UrgencyClass
        {
            get
            {
                if (IsOverdue) return "danger";
                else if (IsUpcoming) return "warning";
                else return "success";
            }
        }
    }
}
