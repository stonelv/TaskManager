using Microsoft.EntityFrameworkCore;
using TaskManagerSystem.Data;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Models;
using TaskManagerSystem.Repositories;
using TaskStatus = TaskManagerSystem.Models.TaskStatus;
using TaskItem = TaskManagerSystem.Models.TaskItem;

namespace TaskManagerSystem.Services;

public class TaskService : ITaskService
{
    private readonly IRepository<TaskItem> _taskRepository;
    private readonly IRepository<Tag> _tagRepository;
    private readonly AppDbContext _context;

    public TaskService(
        IRepository<TaskItem> taskRepository,
        IRepository<Tag> tagRepository,
        AppDbContext context)
    {
        _taskRepository = taskRepository;
        _tagRepository = tagRepository;
        _context = context;
    }

    public async Task<TaskResponseDto> CreateTaskAsync(long userId, CreateTaskDto createTaskDto)
    {
        if (createTaskDto.TagIds != null && createTaskDto.TagIds.Any())
        {
            var validTags = await _tagRepository.FindAsync(t => createTaskDto.TagIds.Contains(t.Id) && t.UserId == userId);
            var validTagIds = validTags.Select(t => t.Id).ToHashSet();

            var invalidTagIds = createTaskDto.TagIds.Where(id => !validTagIds.Contains(id)).ToList();
            if (invalidTagIds.Any())
            {
                throw new InvalidOperationException($"标签 ID {string.Join(", ", invalidTagIds)} 不存在或不属于当前用户");
            }
        }

        var task = new TaskItem
        {
            Title = createTaskDto.Title,
            Description = createTaskDto.Description,
            DueDate = createTaskDto.DueDate,
            UserId = userId,
            Status = TaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        var createdTask = await _taskRepository.AddAsync(task);

        if (createTaskDto.TagIds != null && createTaskDto.TagIds.Any())
        {
            foreach (var tagId in createTaskDto.TagIds)
            {
                _context.TaskTags.Add(new TaskTag { TaskId = createdTask.Id, TagId = tagId });
            }
            await _context.SaveChangesAsync();
        }

        var taskWithTags = await GetTaskWithTagsByIdAsync(createdTask.Id);
        return MapToTaskResponseDto(taskWithTags!);
    }

    public async Task<TaskResponseDto?> GetTaskByIdAsync(long userId, long taskId)
    {
        var task = await GetTaskWithTagsByIdAsync(taskId, userId);
        return task == null ? null : MapToTaskResponseDto(task);
    }

    public async Task<PagedResponseDto<TaskResponseDto>> GetTasksAsync(long userId, TaskPagedRequestDto request)
    {
        var query = _context.Tasks
            .Include(t => t.TaskTags)
            .ThenInclude(tt => tt.Tag)
            .Where(t => t.UserId == userId);

        if (request.Status.HasValue)
        {
            query = query.Where(t => t.Status == request.Status.Value);
        }

        if (request.TagIds != null && request.TagIds.Any())
        {
            foreach (var tagId in request.TagIds)
            {
                query = query.Where(t => t.TaskTags.Any(tt => tt.TagId == tagId));
            }
        }

        var totalCount = await query.CountAsync();
        var tasks = await query
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync();

        return new PagedResponseDto<TaskResponseDto>
        {
            Items = tasks.Select(MapToTaskResponseDto).ToList(),
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }

    public async Task<TaskResponseDto?> UpdateTaskAsync(long userId, long taskId, UpdateTaskDto updateTaskDto)
    {
        var tasks = await _taskRepository.FindAsync(t => t.Id == taskId && t.UserId == userId);
        var task = tasks.FirstOrDefault();

        if (task == null)
        {
            return null;
        }

        task.Title = updateTaskDto.Title;
        task.Description = updateTaskDto.Description;
        task.Status = updateTaskDto.Status;
        task.DueDate = updateTaskDto.DueDate;
        task.UpdatedAt = DateTime.UtcNow;

        await _taskRepository.UpdateAsync(task);

        var taskWithTags = await GetTaskWithTagsByIdAsync(taskId, userId);
        return MapToTaskResponseDto(taskWithTags!);
    }

    public async Task<bool> DeleteTaskAsync(long userId, long taskId)
    {
        var tasks = await _taskRepository.FindAsync(t => t.Id == taskId && t.UserId == userId);
        var task = tasks.FirstOrDefault();

        if (task == null)
        {
            return false;
        }

        await _taskRepository.DeleteAsync(task);
        return true;
    }

    private async Task<TaskItem?> GetTaskWithTagsByIdAsync(long taskId, long? userId = null)
    {
        var query = _context.Tasks
            .Include(t => t.TaskTags)
            .ThenInclude(tt => tt.Tag)
            .Where(t => t.Id == taskId);

        if (userId.HasValue)
        {
            query = query.Where(t => t.UserId == userId.Value);
        }

        return await query.FirstOrDefaultAsync();
    }

    private TaskResponseDto MapToTaskResponseDto(TaskItem task)
    {
        return new TaskResponseDto
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status,
            DueDate = task.DueDate,
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt,
            Tags = task.TaskTags.Select(tt => new TagResponseDto
            {
                Id = tt.Tag.Id,
                Name = tt.Tag.Name,
                Color = tt.Tag.Color,
                CreatedAt = tt.Tag.CreatedAt,
                UpdatedAt = tt.Tag.UpdatedAt
            }).ToList()
        };
    }
}
