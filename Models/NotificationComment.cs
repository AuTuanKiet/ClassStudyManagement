using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class NotificationComment
    {
        [Key]
        public int CommentID { get; set; }

        [Required]
        public int NotificationID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public string Content { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public Notification Notification { get; set; }
        public User User { get; set; }
    }
}