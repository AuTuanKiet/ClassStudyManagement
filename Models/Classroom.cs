using System.Collections.Generic;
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
    }
}
