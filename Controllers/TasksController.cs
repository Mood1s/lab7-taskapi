using Microsoft.AspNetCore.Mvc;
using Lab6.Commands;
using Lab6.DTOs;
using Lab6.Models;
using Lab6.Repositories;
using Lab6.Services;

namespace Lab6.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TasksController : ControllerBase
    {
        private readonly ITaskRepository _repository;
        private readonly ITaskService _taskService;

        public TasksController(ITaskRepository repository, ITaskService taskService)
        {
            _repository = repository;
            _taskService = taskService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskItem>>> GetTasks() => await _repository.GetAllAsync();

        [HttpGet("filter")]
        public async Task<ActionResult<IEnumerable<TaskItem>>> GetFilteredTasks([FromQuery] TaskItemFilterQuery query)
        {
            var tasks = await _taskService.GetFilteredAsync(query);
            return Ok(tasks);
        }

        [HttpGet("statistics")]
        public async Task<ActionResult<TaskStatisticsDto>> GetStatistics()
        {
            var statistics = await _taskService.GetStatisticsAsync();
            return Ok(statistics);
        }

        [HttpGet("priority-distribution")]
        public async Task<ActionResult<PriorityDistributionDto>> GetPriorityDistribution()
        {
            var distribution = await _taskService.GetPriorityDistributionAsync();
            return Ok(distribution);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TaskItem>> GetTask(int id)
        {
            var task = await _repository.GetByIdAsync(id);
            return task == null ? NotFound() : task;
        }

        [HttpGet("{id}/with-comments")]
        public async Task<ActionResult<TaskItemDto>> GetTaskWithComments(int id)
        {
            var task = await _taskService.GetByIdWithCommentsAsync(id);
            return task == null ? NotFound() : Ok(task);
        }

        [HttpGet("{id}/history")]
        public async Task<ActionResult<List<TaskHistoryEntryDto>>> GetTaskHistory(int id)
        {
            var history = await _taskService.GetTaskHistoryByTaskIdAsync(id);
            return history == null ? NotFound() : Ok(history);
        }

        [HttpPost]
        public async Task<ActionResult<TaskItem>> CreateTask([FromBody] TaskCreateRequest request)
        {
            var actor = ResolveActor();
            var newTask = await _taskService.CreateTaskAsync(request, actor);
            return CreatedAtAction(nameof(GetTask), new { id = newTask.Id }, newTask);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, [FromBody] TaskUpdateRequest request)
        {
            var actor = ResolveActor();
            var updated = await _taskService.UpdateTaskAsync(id, request, actor);
            return updated == null ? NotFound() : NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var actor = ResolveActor();
            var deleted = await _taskService.DeleteTaskAsync(id, "deleted via API", actor);
            return deleted ? NoContent() : NotFound();
        }

        [HttpPost("bulk-update-status")]
        public async Task<ActionResult<BulkOperationResult>> BulkUpdateStatus([FromBody] BulkUpdateStatusCommand command)
        {
            if (string.IsNullOrWhiteSpace(command.ChangedBy))
            {
                command.ChangedBy = ResolveActor();
            }

            var result = await _taskService.BulkUpdateStatusAsync(command);
            return Ok(result);
        }

        [HttpPost("bulk-delete")]
        public async Task<ActionResult<BulkOperationResult>> BulkDelete([FromBody] BulkDeleteCommand command)
        {
            if (string.IsNullOrWhiteSpace(command.DeletedBy))
            {
                command.DeletedBy = ResolveActor();
            }

            var result = await _taskService.BulkDeleteAsync(command);
            return Ok(result);
        }

        private string ResolveActor()
        {
            if (HttpContext.Items.TryGetValue("UserId", out var userIdObj)
                && userIdObj is string userId
                && !string.IsNullOrWhiteSpace(userId))
            {
                return userId;
            }

            return "system";
        }
    }
}


