using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class ChatHistory
    {
        [Key]
        public int ChatID { get; set; }

        [Required]
        public int UserID { get; set; }

        public int? SubjectID { get; set; }

        [Required]
        public string Role { get; set; } = string.Empty; // User, Assistant

        [Required]
        public string Message { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation properties
        public User User { get; set; }
        public Subject? Subject { get; set; }
    }
}