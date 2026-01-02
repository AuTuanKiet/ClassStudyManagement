using System.Collections.Generic; // Add this using directive
using System.ComponentModel.DataAnnotations;

namespace ClassStudyManagement.Models
{
    public class Classroom
    {
        [Key]
        public int ID { get; set; }

        [Required, MaxLength(150)]
        public string ClassName { get; set; }

        [Required, MaxLength(255)]
        public string Description { get; set; }

        [Required, MaxLength(20)]
        public string ClassCode { get; set; }

        public int TeacherID { get; set; }
        public User Teacher { get; set; }

        public ICollection<ClassMember> Members { get; set; }

        public ICollection<ClassSubject> ClassSubjects { get; set; }

        // The following line requires a 'Student' type to be defined and in scope.
        // If 'Student' is not defined, please provide its definition or clarify its intended location.
        public ICollection<Student> Students { get; set; } = new List<Student>();
    }

    // To fix CS0246, you must define the 'Student' class or reference the correct namespace where 'Student' is defined.
    // If 'Student' is a domain model in your project, create it as shown below (adjust properties as needed).
    // If 'Student' exists elsewhere, add the appropriate using directive at the top of this file.
    public class Student
    {
        public int ID { get; set; }
        // Add additional properties as needed
    }
}
