namespace Lab6.Commands
{
    public class CommentCreateCommand
    {
        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int TaskId { get; set; }

        [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
        public int? AuthorId { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.StringLength(1000, MinimumLength = 1)]
        public string Text { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.EmailAddress]
        public string? AuthorEmail { get; set; }

        [Lab6.Logging.SensitiveData]
        public string? ApiKey { get; set; }
    }
}


