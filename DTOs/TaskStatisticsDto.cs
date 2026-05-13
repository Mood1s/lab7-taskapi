namespace Lab6.DTOs
{
    public class TaskStatisticsDto
    {
        public int TotalTasks { get; set; }
        public int PendingTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int DoneTasks { get; set; }
        public double CompletionRate { get; set; }
        public int OverdueTasks { get; set; }
        public TimeSpan AverageCompletionTime { get; set; }
    }
}


