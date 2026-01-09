using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassStudyManagement.Models
{
    public class LearningMaterial
    {
        [Key]
        public int MaterialID { get; set; }

        [Required]
        public int SubjectID { get; set; }

        [Required]
        public int ClassID { get; set; }

        [Required, MaxLength(255)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required, MaxLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [Required]
        public int UploadedBy { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.Now;

        // Navigation properties
        public Subject? Subject { get; set; }
        public Classroom? Class { get; set; }
        public User? Uploader { get; set; }

        // Computed property để lấy tên file
        [NotMapped]
        public string FileName => string.IsNullOrEmpty(FilePath) ? "" : Path.GetFileName(FilePath);

        // Computed property để lấy extension - THÊM NULL CHECK
        [NotMapped]
        public string FileExtension => string.IsNullOrEmpty(FilePath) ? "" : Path.GetExtension(FilePath);

        // Computed property để lấy icon theo loại file - THÊM NULL CHECK
        [NotMapped]
        public string FileIcon
        {
            get
            {
                // KIỂM TRA NULL/EMPTY TRƯỚC KHI GỌI ToLower()
                if (string.IsNullOrEmpty(FileExtension))
                {
                    return "bi-file-earmark text-muted";
                }

                return FileExtension.ToLower() switch
                {
                    ".pdf" => "bi-file-pdf text-danger",
                    ".doc" or ".docx" => "bi-file-word text-primary",
                    ".xls" or ".xlsx" => "bi-file-excel text-success",
                    ".ppt" or ".pptx" => "bi-file-ppt text-warning",
                    ".zip" or ".rar" => "bi-file-zip text-secondary",
                    ".jpg" or ".jpeg" or ".png" or ".gif" => "bi-file-image text-info",
                    ".mp4" or ".avi" or ".mov" => "bi-file-play text-danger",
                    ".txt" => "bi-file-text text-secondary",
                    _ => "bi-file-earmark text-muted"
                };
            }
        }
    }
}