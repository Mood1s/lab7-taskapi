namespace Lab6.DTOs
{
    public class BulkOperationResult
    {
        public int TotalProcessed { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
        public List<BulkOperationError> Errors { get; set; } = new();
    }
}


