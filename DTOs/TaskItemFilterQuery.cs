using System.ComponentModel.DataAnnotations;

namespace Lab6.DTOs
{
    public class TaskItemFilterQuery
    {
        public string? Status { get; set; }
        public string? Priority { get; set; }
        public string? Search { get; set; }
        public DateTime? CreatedAfter { get; set; }
        public DateTime? CreatedBefore { get; set; }
        public bool? IsOverdue { get; set; }
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 100)]
        public int PageSize { get; set; } = 10;
    }
}


