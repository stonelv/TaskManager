using TaskManagerSystem.Dtos;
using TaskStatus = TaskManagerSystem.Models.TaskStatus;
using TaskItem = TaskManagerSystem.Models.TaskItem;
using TaskManagerSystem.Repositories;

namespace TaskManagerSystem.Services;

public class TaskService : ITaskService
{
    private readonly IRepository<TaskItem> _taskRepository;

    public TaskService(IRepository<TaskItem> taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<TaskResponseDto> CreateTaskAsync(long userId, CreateTaskDto createTaskDto)
    {
        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            Title = createTaskDto.Title,
            Description = createTaskDto.Description,
            DueDate = ConvertToUtc(createTaskDto.DueDate),
            UserId = userId,
            Status = TaskStatus.Pending,
            CreatedAt = now
        };

        var createdTask = await _taskRepository.AddAsync(task);
        return MapToTaskResponseDto(createdTask, now);
    }

    private DateTime? ConvertToUtc(DateTime? dateTime)
    {
        if (!dateTime.HasValue)
        {
            return null;
        }

        if (dateTime.Value.Kind == DateTimeKind.Unspecified)
        {
            return DateTime.SpecifyKind(dateTime.Value, DateTimeKind.Utc);
        }

        return dateTime.Value.ToUniversalTime();
    }

    public async Task<TaskResponseDto?> GetTaskByIdAsync(long userId, long taskId)
    {
        var now = DateTime.UtcNow;
        var tasks = await _taskRepository.FindAsync(t => t.Id == taskId && t.UserId == userId);
        var task = tasks.FirstOrDefault();
        return task == null ? null : MapToTaskResponseDto(task, now);
    }

    public async Task<PagedResponseDto<TaskResponseDto>> GetTasksAsync(long userId, TaskPagedRequestDto request)
    {
        var now = DateTime.UtcNow;
        var twentyFourHoursFromNow = now.AddHours(24);

        var predicate = PredicateBuilder.True<TaskItem>();
        predicate = predicate.And(t => t.UserId == userId);

        if (request.Status.HasValue)
        {
            predicate = predicate.And(t => t.Status == request.Status.Value);
        }

        if (request.DueSoonOnly)
        {
            predicate = predicate.And(t =>
                t.Status != TaskStatus.Completed &&
                t.DueDate != null &&
                t.DueDate >= now &&
                t.DueDate <= twentyFourHoursFromNow);
        }

        var totalCount = await _taskRepository.CountAsync(predicate);
        var tasks = await _taskRepository.GetPagedAsync(request.PageIndex, request.PageSize, predicate);

        return new PagedResponseDto<TaskResponseDto>
        {
            Items = tasks.Select(t => MapToTaskResponseDto(t, now)).ToList(),
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }

    public async Task<TaskResponseDto?> UpdateTaskAsync(long userId, long taskId, UpdateTaskDto updateTaskDto)
    {
        var now = DateTime.UtcNow;
        var tasks = await _taskRepository.FindAsync(t => t.Id == taskId && t.UserId == userId);
        var task = tasks.FirstOrDefault();

        if (task == null)
        {
            return null;
        }

        task.Title = updateTaskDto.Title;
        task.Description = updateTaskDto.Description;
        task.Status = updateTaskDto.Status;
        task.DueDate = ConvertToUtc(updateTaskDto.DueDate);
        task.UpdatedAt = now;

        var updatedTask = await _taskRepository.UpdateAsync(task);
        return MapToTaskResponseDto(updatedTask, now);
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

    public async Task<PagedResponseDto<TaskResponseDto>> GetDueSoonTasksAsync(long userId)
    {
        return await GetTasksAsync(userId, new TaskPagedRequestDto
        {
            DueSoonOnly = true,
            PageIndex = 0,
            PageSize = int.MaxValue
        });
    }

    private TaskResponseDto MapToTaskResponseDto(TaskItem task, DateTime now)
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
            IsDueSoon = IsTaskDueSoon(task, now)
        };
    }

    private bool IsTaskDueSoon(TaskItem task, DateTime now)
    {
        if (task.Status == TaskStatus.Completed)
        {
            return false;
        }

        if (!task.DueDate.HasValue)
        {
            return false;
        }

        var timeUntilDue = task.DueDate.Value - now;

        return timeUntilDue <= TimeSpan.FromHours(24) && timeUntilDue >= TimeSpan.Zero;
    }
}

public static class PredicateBuilder
{
    public static System.Linq.Expressions.Expression<Func<T, bool>> True<T>() { return f => true; }
    public static System.Linq.Expressions.Expression<Func<T, bool>> False<T>() { return f => false; }

    public static System.Linq.Expressions.Expression<Func<T, bool>> And<T>(
        this System.Linq.Expressions.Expression<Func<T, bool>> expr1,
        System.Linq.Expressions.Expression<Func<T, bool>> expr2)
    {
        var parameter = System.Linq.Expressions.Expression.Parameter(typeof(T));
        var body = System.Linq.Expressions.Expression.AndAlso(
            System.Linq.Expressions.Expression.Invoke(expr1, parameter),
            System.Linq.Expressions.Expression.Invoke(expr2, parameter));
        return System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(body, parameter);
    }
}
