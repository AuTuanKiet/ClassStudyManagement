using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class Subject
    {
        [Key]
        public int SubjectID { get; set; }

        [Required(ErrorMessage = "Tên môn học là bắt buộc")]
        [MaxLength(200, ErrorMessage = "Tên môn học không được vượt quá 200 ký tự")]
        [Display(Name = "Tên môn học")]
        public string SubjectName { get; set; }

        [MaxLength(50, ErrorMessage = "Mã môn học không được vượt quá 50 ký tự")]
        [Display(Name = "Mã môn học")]
        public string? SubjectCode { get; set; }

        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Required]
        public int TeacherID { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation property
        public User? Teacher { get; set; }

        // Relationship với lớp học (nếu cần)
        public ICollection<ClassSubject>? ClassSubjects { get; set; }
    }
}
