using Microsoft.EntityFrameworkCore;
using TaskManagerSystem.Data;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Models;
using TaskManagerSystem.Repositories;
using TaskManagerSystem.Services;
using TaskStatus = TaskManagerSystem.Models.TaskStatus;

namespace TaskManagerSystem.Tests;

public class TaskServiceTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly Repository<TaskItem> _taskRepository;
    private readonly Repository<Tag> _tagRepository;
    private readonly TaskService _taskService;

    public TaskServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        _taskRepository = new Repository<TaskItem>(_context);
        _tagRepository = new Repository<Tag>(_context);
        _taskService = new TaskService(_taskRepository, _tagRepository, _context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region CreateTaskAsync Tests

    [Fact]
    public async Task CreateTaskAsync_ValidData_CreatesTask()
    {
        // Arrange
        var userId = 1;
        var createTaskDto = new CreateTaskDto
        {
            Title = "Test Task",
            Description = "Test Description",
            DueDate = DateTime.UtcNow.AddDays(7)
        };

        // Act
        var result = await _taskService.CreateTaskAsync(userId, createTaskDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test Task", result.Title);
        Assert.Equal("Test Description", result.Description);
        Assert.Equal(TaskStatus.Pending, result.Status);

        var taskInDb = await _context.Tasks.FindAsync(result.Id);
        Assert.NotNull(taskInDb);
        Assert.Equal(userId, taskInDb.UserId);
    }

    [Fact]
    public async Task CreateTaskAsync_SetsCorrectUserId()
    {
        // Arrange
        var userId = 5;
        var createTaskDto = new CreateTaskDto
        {
            Title = "Test Task"
        };

        // Act
        var result = await _taskService.CreateTaskAsync(userId, createTaskDto);

        // Assert
        var taskInDb = await _context.Tasks.FindAsync(result.Id);
        Assert.NotNull(taskInDb);
        Assert.Equal(userId, taskInDb.UserId);
    }

    [Fact]
    public async Task CreateTaskAsync_WithValidTags_BindsTagsToTask()
    {
        // Arrange
        var userId = 1;

        var tag1 = new Tag { Name = "Tag1", UserId = userId };
        var tag2 = new Tag { Name = "Tag2", UserId = userId };
        _context.Tags.AddRange(tag1, tag2);
        await _context.SaveChangesAsync();

        var createTaskDto = new CreateTaskDto
        {
            Title = "Test Task",
            TagIds = new List<long> { tag1.Id, tag2.Id }
        };

        // Act
        var result = await _taskService.CreateTaskAsync(userId, createTaskDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Tags.Count);
        Assert.Contains(result.Tags, t => t.Name == "Tag1");
        Assert.Contains(result.Tags, t => t.Name == "Tag2");
    }

    [Fact]
    public async Task CreateTaskAsync_WithInvalidTags_IgnoresInvalidTags()
    {
        // Arrange
        var userId = 1;

        var validTag = new Tag { Name = "ValidTag", UserId = userId };
        _context.Tags.Add(validTag);
        await _context.SaveChangesAsync();

        var createTaskDto = new CreateTaskDto
        {
            Title = "Test Task",
            TagIds = new List<long> { validTag.Id, 999 }
        };

        // Act
        var result = await _taskService.CreateTaskAsync(userId, createTaskDto);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.Tags);
        Assert.Equal("ValidTag", result.Tags[0].Name);
    }

    [Fact]
    public async Task CreateTaskAsync_WithOtherUserTags_IgnoresOtherUsersTags()
    {
        // Arrange
        var userId = 1;
        var otherUserId = 2;

        var validTag = new Tag { Name = "MyTag", UserId = userId };
        var otherUserTag = new Tag { Name = "OtherTag", UserId = otherUserId };
        _context.Tags.AddRange(validTag, otherUserTag);
        await _context.SaveChangesAsync();

        var createTaskDto = new CreateTaskDto
        {
            Title = "Test Task",
            TagIds = new List<long> { validTag.Id, otherUserTag.Id }
        };

        // Act
        var result = await _taskService.CreateTaskAsync(userId, createTaskDto);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.Tags);
        Assert.Equal("MyTag", result.Tags[0].Name);
    }

    #endregion

    #region GetTaskByIdAsync Tests

    [Fact]
    public async Task GetTaskByIdAsync_TaskExistsAndBelongsToUser_ReturnsTask()
    {
        // Arrange
        var userId = 1;
        var task = new TaskItem
        {
            Title = "Test Task",
            UserId = userId,
            Status = TaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Act
        var result = await _taskService.GetTaskByIdAsync(userId, task.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(task.Id, result.Id);
        Assert.Equal("Test Task", result.Title);
    }

    [Fact]
    public async Task GetTaskByIdAsync_TaskDoesNotExist_ReturnsNull()
    {
        // Arrange
        var userId = 1;
        var taskId = 999;

        // Act
        var result = await _taskService.GetTaskByIdAsync(userId, taskId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetTaskByIdAsync_TaskBelongsToAnotherUser_ReturnsNull()
    {
        // Arrange
        var requestingUserId = 1;
        var taskOwnerId = 2;
        var task = new TaskItem
        {
            Title = "Another User's Task",
            UserId = taskOwnerId,
            Status = TaskStatus.Pending
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Act
        var result = await _taskService.GetTaskByIdAsync(requestingUserId, task.Id);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetTaskByIdAsync_WithTags_ReturnsTaskWithTags()
    {
        // Arrange
        var userId = 1;

        var tag = new Tag { Name = "TestTag", UserId = userId };
        _context.Tags.Add(tag);

        var task = new TaskItem
        {
            Title = "Test Task",
            UserId = userId,
            Status = TaskStatus.Pending,
            TaskTags = new List<TaskTag>()
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        _context.TaskTags.Add(new TaskTag { TaskId = task.Id, TagId = tag.Id });
        await _context.SaveChangesAsync();

        // Act
        var result = await _taskService.GetTaskByIdAsync(userId, task.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result.Tags);
        Assert.Equal("TestTag", result.Tags[0].Name);
    }

    #endregion

    #region GetTasksAsync Tests

    [Fact]
    public async Task GetTasksAsync_ReturnsOnlyUserTasks()
    {
        // Arrange
        var userId = 1;
        var otherUserId = 2;

        var userTasks = new List<TaskItem>
        {
            new() { Title = "Task 1", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow },
            new() { Title = "Task 2", UserId = userId, Status = TaskStatus.Completed, CreatedAt = DateTime.UtcNow }
        };

        var otherUserTasks = new List<TaskItem>
        {
            new() { Title = "Other Task", UserId = otherUserId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow }
        };

        _context.Tasks.AddRange(userTasks);
        _context.Tasks.AddRange(otherUserTasks);
        await _context.SaveChangesAsync();

        var request = new TaskPagedRequestDto
        {
            PageIndex = 0,
            PageSize = 10
        };

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Contains(result.Items, t => t.Title == "Task 1");
        Assert.Contains(result.Items, t => t.Title == "Task 2");
    }

    [Fact]
    public async Task GetTasksAsync_WithStatusFilter_FiltersByStatus()
    {
        // Arrange
        var userId = 1;

        var tasks = new List<TaskItem>
        {
            new() { Title = "Pending Task", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow },
            new() { Title = "Completed Task", UserId = userId, Status = TaskStatus.Completed, CreatedAt = DateTime.UtcNow },
            new() { Title = "InProgress Task", UserId = userId, Status = TaskStatus.InProgress, CreatedAt = DateTime.UtcNow }
        };

        _context.Tasks.AddRange(tasks);
        await _context.SaveChangesAsync();

        var request = new TaskPagedRequestDto
        {
            PageIndex = 0,
            PageSize = 10,
            Status = TaskStatus.Completed
        };

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("Completed Task", result.Items[0].Title);
        Assert.Equal(TaskStatus.Completed, result.Items[0].Status);
    }

    [Fact]
    public async Task GetTasksAsync_WithTagFilter_FiltersByTags()
    {
        // Arrange
        var userId = 1;

        var tag1 = new Tag { Name = "Tag1", UserId = userId };
        var tag2 = new Tag { Name = "Tag2", UserId = userId };
        _context.Tags.AddRange(tag1, tag2);

        var taskWithTag1 = new TaskItem { Title = "Task with Tag1", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow };
        var taskWithTag2 = new TaskItem { Title = "Task with Tag2", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow };
        var taskWithBothTags = new TaskItem { Title = "Task with Both Tags", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow };
        var taskWithoutTags = new TaskItem { Title = "Task without Tags", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow };

        _context.Tasks.AddRange(taskWithTag1, taskWithTag2, taskWithBothTags, taskWithoutTags);
        await _context.SaveChangesAsync();

        _context.TaskTags.AddRange(
            new TaskTag { TaskId = taskWithTag1.Id, TagId = tag1.Id },
            new TaskTag { TaskId = taskWithTag2.Id, TagId = tag2.Id },
            new TaskTag { TaskId = taskWithBothTags.Id, TagId = tag1.Id },
            new TaskTag { TaskId = taskWithBothTags.Id, TagId = tag2.Id }
        );
        await _context.SaveChangesAsync();

        var request = new TaskPagedRequestDto
        {
            PageIndex = 0,
            PageSize = 10,
            TagIds = new List<long> { tag1.Id, tag2.Id }
        };

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("Task with Both Tags", result.Items[0].Title);
    }

    [Fact]
    public async Task GetTasksAsync_PaginationWorksCorrectly()
    {
        // Arrange
        var userId = 1;

        for (int i = 0; i < 5; i++)
        {
            _context.Tasks.Add(new TaskItem
            {
                Title = $"Task {i + 1}",
                UserId = userId,
                Status = TaskStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddMinutes(-i)
            });
        }
        await _context.SaveChangesAsync();

        var request = new TaskPagedRequestDto
        {
            PageIndex = 1,
            PageSize = 2
        };

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task GetTasksAsync_EmptyResult_ReturnsEmptyList()
    {
        // Arrange
        var userId = 1;
        var request = new TaskPagedRequestDto
        {
            PageIndex = 0,
            PageSize = 10
        };

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(0, result.TotalCount);
        Assert.Empty(result.Items);
    }

    #endregion

    #region UpdateTaskAsync Tests

    [Fact]
    public async Task UpdateTaskAsync_TaskExistsAndBelongsToUser_UpdatesTask()
    {
        // Arrange
        var userId = 1;
        var task = new TaskItem
        {
            Title = "Original Title",
            Description = "Original Description",
            UserId = userId,
            Status = TaskStatus.Pending,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var updateTaskDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Status = TaskStatus.InProgress,
            DueDate = DateTime.UtcNow.AddDays(7)
        };

        // Act
        var result = await _taskService.UpdateTaskAsync(userId, task.Id, updateTaskDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Updated Title", result.Title);
        Assert.Equal("Updated Description", result.Description);
        Assert.Equal(TaskStatus.InProgress, result.Status);
    }

    [Fact]
    public async Task UpdateTaskAsync_TaskDoesNotExist_ReturnsNull()
    {
        // Arrange
        var userId = 1;
        var taskId = 999;
        var updateTaskDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Status = TaskStatus.InProgress
        };

        // Act
        var result = await _taskService.UpdateTaskAsync(userId, taskId, updateTaskDto);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateTaskAsync_TaskBelongsToAnotherUser_ReturnsNull()
    {
        // Arrange
        var requestingUserId = 1;
        var taskOwnerId = 2;
        var task = new TaskItem
        {
            Title = "Original Title",
            UserId = taskOwnerId,
            Status = TaskStatus.Pending
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var updateTaskDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Status = TaskStatus.InProgress
        };

        // Act
        var result = await _taskService.UpdateTaskAsync(requestingUserId, task.Id, updateTaskDto);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateTaskAsync_SetsUpdatedAt()
    {
        // Arrange
        var userId = 1;
        var originalUpdatedAt = DateTime.UtcNow.AddDays(-2);
        var task = new TaskItem
        {
            Title = "Original Title",
            UserId = userId,
            Status = TaskStatus.Pending,
            UpdatedAt = originalUpdatedAt,
            CreatedAt = DateTime.UtcNow.AddDays(-5)
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var updateTaskDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Status = TaskStatus.InProgress
        };

        // Act
        await _taskService.UpdateTaskAsync(userId, task.Id, updateTaskDto);

        // Assert
        var taskInDb = await _context.Tasks.FindAsync(task.Id);
        Assert.NotNull(taskInDb);
        Assert.NotNull(taskInDb.UpdatedAt);
        Assert.True(taskInDb.UpdatedAt > originalUpdatedAt);
    }

    #endregion

    #region DeleteTaskAsync Tests

    [Fact]
    public async Task DeleteTaskAsync_TaskExistsAndBelongsToUser_ReturnsTrue()
    {
        // Arrange
        var userId = 1;
        var task = new TaskItem
        {
            Title = "Task to Delete",
            UserId = userId
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Act
        var result = await _taskService.DeleteTaskAsync(userId, task.Id);

        // Assert
        Assert.True(result);

        var taskInDb = await _context.Tasks.FindAsync(task.Id);
        Assert.Null(taskInDb);
    }

    [Fact]
    public async Task DeleteTaskAsync_TaskDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var userId = 1;
        var taskId = 999;

        // Act
        var result = await _taskService.DeleteTaskAsync(userId, taskId);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task DeleteTaskAsync_TaskBelongsToAnotherUser_ReturnsFalse()
    {
        // Arrange
        var requestingUserId = 1;
        var taskOwnerId = 2;
        var task = new TaskItem
        {
            Title = "Another User's Task",
            UserId = taskOwnerId
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        // Act
        var result = await _taskService.DeleteTaskAsync(requestingUserId, task.Id);

        // Assert
        Assert.False(result);

        var taskInDb = await _context.Tasks.FindAsync(task.Id);
        Assert.NotNull(taskInDb);
    }

    #endregion
}
