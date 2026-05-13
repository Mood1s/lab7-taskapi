using Lab6.Commands;
using Lab6.DTOs;
using Lab6.Attributes;
using Lab6.Logging;
using Lab6.Models;
using Lab6.Repositories;
using Microsoft.Extensions.Logging;

namespace Lab6.Services
{
    [LogMethod(Level = LogLevel.Information)]
    [MeasureTime(WarningThresholdMs = 500, ErrorThresholdMs = 2000)]
    public class CommentService : ICommentService
    {
        private readonly ICommentRepository _commentRepository;
        private readonly ITaskRepository _taskRepository;
        private readonly ILogger<CommentService> _logger;

        public CommentService(
            ICommentRepository commentRepository,
            ITaskRepository taskRepository,
            ILogger<CommentService> logger)
        {
            _commentRepository = commentRepository;
            _taskRepository = taskRepository;
            _logger = logger;
        }

        public async Task<CommentDto> CreateAsync(CommentCreateCommand command)
        {
            _ = await _taskRepository.GetByIdAsync(command.TaskId)
                ?? throw new KeyNotFoundException($"Task with Id={command.TaskId} was not found.");

            var comment = new Comment
            {
                TaskItemId = command.TaskId,
                Text = command.Text,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _commentRepository.AddAsync(comment);

            var safePayload = SensitiveDataMaskingHelper.ToSanitizedDictionary(command);
            _logger.LogInformation(
                "Comment created for task: {TaskId}; payload: {@Payload}",
                command.TaskId,
                safePayload);

            return MapToDto(created);
        }

        public async Task<List<CommentDto>> GetByTaskIdAsync(int taskId)
        {
            var comments = await _commentRepository.GetByTaskIdAsync(taskId);
            _logger.LogInformation("Comments requested for task: {TaskId}; count: {Count}", taskId, comments.Count);
            return comments.Select(MapToDto).ToList();
        }

        public async Task<DeleteCommentResponse> DeleteAsync(int id)
        {
            var isDeleted = await _commentRepository.DeleteAsync(id);

            if (isDeleted)
            {
                _logger.LogWarning("Comment deleted: {CommentId}", id);
            }
            else
            {
                _logger.LogWarning("Comment deletion skipped because not found: {CommentId}", id);
            }

            return new DeleteCommentResponse
            {
                Id = id,
                IsDeleted = isDeleted
            };
        }

        private static CommentDto MapToDto(Comment c) => new()
        {
            Id = c.Id,
            Text = c.Text,
            CreatedAt = c.CreatedAt,
            TaskItemId = c.TaskItemId
        };
    }
}


