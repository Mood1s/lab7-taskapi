using Lab6.Commands;
using Lab6.DTOs;
using Lab6.Services;
using Microsoft.AspNetCore.Mvc;

namespace Lab6.Controllers
{
    [ApiController]
    [Route("api/tasks/{taskId}/comments")]
    public class CommentController : ControllerBase
    {
        private readonly ICommentService _commentService;

        public CommentController(ICommentService commentService)
        {
            _commentService = commentService;
        }

        [HttpGet]
        public async Task<ActionResult<List<CommentDto>>> GetByTaskId(int taskId)
        {
            var comments = await _commentService.GetByTaskIdAsync(taskId);
            return Ok(comments);
        }

        [HttpPost]
        public async Task<ActionResult<CommentDto>> Create(int taskId, [FromBody] CommentCreateCommand command)
        {
            if (taskId != command.TaskId)
            {
                return BadRequest("TaskId in route must match TaskId in request body.");
            }

            if (!command.AuthorId.HasValue
                && HttpContext.Items.TryGetValue("UserId", out var userIdObj)
                && int.TryParse(userIdObj?.ToString(), out var userId))
            {
                command.AuthorId = userId;
            }

            try
            {
                var created = await _commentService.CreateAsync(command);
                return CreatedAtAction(nameof(GetByTaskId), new { taskId }, created);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<DeleteCommentResponse>> Delete(int taskId, int id)
        {
            var result = await _commentService.DeleteAsync(id);
            return result.IsDeleted ? Ok(result) : NotFound(result);
        }
    }
}


