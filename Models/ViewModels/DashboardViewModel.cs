namespace ClassStudyManagement.Models.ViewModels
{
    public class DashboardViewModel
    {
        // Common data
        public User CurrentUser { get; set; }
        public List<Classroom> Classes { get; set; }

        // Student specific
        public List<StudentDeadline> UpcomingDeadlines { get; set; }
        public List<Assignment> RecentAssignments { get; set; }
        public List<Notification> RecentNotifications { get; set; }
        public List<LearningMaterial> RecentMaterials { get; set; }
        public List<StudentAssignmentStatus> AssignmentStatusList { get; set; }
        public int CompletedAssignments { get; set; }
        public int PendingAssignments { get; set; }
        public int OverdueAssignments { get; set; }
        
        // Student performance statistics
        public double AverageScore { get; set; }
        public int ExcellentCount { get; set; }
        public int GoodCount { get; set; }
        public int AverageCount { get; set; }
        public int PoorCount { get; set; }

        // Teacher specific
        public int TotalStudents { get; set; }
        public int OpenAssignments { get; set; }
        public int UnmarkedSubmissions { get; set; }
        public int TotalNotifications { get; set; }
        public int TotalMaterials { get; set; }
        public List<Assignment> RecentTeacherAssignments { get; set; }
        public List<Submission> RecentSubmissions { get; set; }
        public List<PendingSubmission> PendingSubmissionsOverview { get; set; }

        // Statistics
        public Dictionary<string, int> ClassStudentCounts { get; set; }
        public Dictionary<string, int> SubjectAssignmentCounts { get; set; }
        public Dictionary<string, int> GradingProgress { get; set; }
        public Dictionary<string, int> PerformanceDistribution { get; set; }
    }
}
