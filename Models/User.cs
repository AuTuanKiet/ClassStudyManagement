using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class User
    {
        [Key]
        public int ID { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; }

        [Required, MaxLength(100), EmailAddress]
        public string Email { get; set; }

        [Required]
        public string PasswordHash { get; set; }

        [Required]
        public string Role { get; set; } // e.g., "Student", "Teacher", "Admin"

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Classroom> Classes { get; set; }
    }
}
