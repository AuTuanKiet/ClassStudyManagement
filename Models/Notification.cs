using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class Notification
    {
        [Key]
        public int NotificationID { get; set; }

        [Required]
        public int ClassID { get; set; }

        [Required, MaxLength(255)]
        public string Title { get; set; }

        [Required]
        public string Content { get; set; }

        [Required]
        public int TeacherID { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsImportant { get; set; } = false;

        // Navigation properties
        public Classroom Class { get; set; }
        public User Teacher { get; set; }
        public ICollection<NotificationComment> Comments { get; set; } = new List<NotificationComment>();
    }
}
