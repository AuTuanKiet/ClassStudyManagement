using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class DeadlineAlert
    {
        [Key]
        public int AlertID { get; set; }

        [Required]
        public int UserID { get; set; }

        [Required]
        public int AssignmentID { get; set; }

        [Required]
        public string AlertType { get; set; } = string.Empty; // Urgent, Warning, Info

        [Required]
        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? ReadAt { get; set; }

        // Navigation properties
        public User User { get; set; }
        public Assignment Assignment { get; set; }
    }
}