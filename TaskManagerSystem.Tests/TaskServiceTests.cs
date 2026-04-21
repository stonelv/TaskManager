using Moq;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Models;
using TaskManagerSystem.Repositories;
using TaskManagerSystem.Services;
using TaskStatus = TaskManagerSystem.Models.TaskStatus;

namespace TaskManagerSystem.Tests;

public class TaskServiceTests
{
    private readonly Mock<IRepository<TaskItem>> _mockTaskRepository;
    private readonly TaskService _taskService;

    public TaskServiceTests()
    {
        _mockTaskRepository = new Mock<IRepository<TaskItem>>();
        _taskService = new TaskService(_mockTaskRepository.Object);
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

        _mockTaskRepository
            .Setup(r => r.AddAsync(It.IsAny<TaskItem>()))
            .ReturnsAsync((TaskItem task) =>
            {
                task.Id = 1;
                return task;
            });

        // Act
        var result = await _taskService.CreateTaskAsync(userId, createTaskDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test Task", result.Title);
        Assert.Equal("Test Description", result.Description);
        Assert.Equal(TaskStatus.Pending, result.Status);
        _mockTaskRepository.Verify(r => r.AddAsync(It.IsAny<TaskItem>()), Times.Once);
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

        TaskItem? capturedTask = null;
        _mockTaskRepository
            .Setup(r => r.AddAsync(It.IsAny<TaskItem>()))
            .Callback<TaskItem>(task => capturedTask = task)
            .ReturnsAsync((TaskItem task) =>
            {
                task.Id = 1;
                return task;
            });

        // Act
        await _taskService.CreateTaskAsync(userId, createTaskDto);

        // Assert
        Assert.NotNull(capturedTask);
        Assert.Equal(userId, capturedTask.UserId);
    }

    #endregion

    #region GetTaskByIdAsync Tests

    [Fact]
    public async Task GetTaskByIdAsync_TaskExistsAndBelongsToUser_ReturnsTask()
    {
        // Arrange
        var userId = 1;
        var taskId = 1;
        var task = new TaskItem
        {
            Id = taskId,
            Title = "Test Task",
            UserId = userId,
            Status = TaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem> { task });

        // Act
        var result = await _taskService.GetTaskByIdAsync(userId, taskId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(taskId, result.Id);
        Assert.Equal("Test Task", result.Title);
    }

    [Fact]
    public async Task GetTaskByIdAsync_TaskDoesNotExist_ReturnsNull()
    {
        // Arrange
        var userId = 1;
        var taskId = 999;

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem>());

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
        var taskId = 1;
        var task = new TaskItem
        {
            Id = taskId,
            Title = "Another User's Task",
            UserId = taskOwnerId
        };

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync((System.Linq.Expressions.Expression<System.Func<TaskItem, bool>> expr) =>
            {
                var func = expr.Compile();
                return func(task) ? new List<TaskItem> { task } : new List<TaskItem>();
            });

        // Act
        var result = await _taskService.GetTaskByIdAsync(requestingUserId, taskId);

        // Assert
        Assert.Null(result);
    }

    #endregion

    #region GetTasksAsync Tests

    [Fact]
    public async Task GetTasksAsync_ReturnsOnlyUserTasks()
    {
        // Arrange
        var userId = 1;
        var request = new TaskPagedRequestDto
        {
            PageIndex = 0,
            PageSize = 10
        };

        var userTasks = new List<TaskItem>
        {
            new() { Id = 1, Title = "Task 1", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow },
            new() { Id = 2, Title = "Task 2", UserId = userId, Status = TaskStatus.Completed, CreatedAt = DateTime.UtcNow }
        };

        _mockTaskRepository
            .Setup(r => r.CountAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(2);

        _mockTaskRepository
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(userTasks);

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("Task 1", result.Items[0].Title);
        Assert.Equal("Task 2", result.Items[1].Title);
    }

    [Fact]
    public async Task GetTasksAsync_WithStatusFilter_FiltersByStatus()
    {
        // Arrange
        var userId = 1;
        var request = new TaskPagedRequestDto
        {
            PageIndex = 0,
            PageSize = 10,
            Status = TaskStatus.Completed
        };

        var completedTasks = new List<TaskItem>
        {
            new() { Id = 1, Title = "Completed Task", UserId = userId, Status = TaskStatus.Completed, CreatedAt = DateTime.UtcNow }
        };

        _mockTaskRepository
            .Setup(r => r.CountAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(1);

        _mockTaskRepository
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(completedTasks);

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(TaskStatus.Completed, result.Items[0].Status);
    }

    [Fact]
    public async Task GetTasksAsync_PaginationWorksCorrectly()
    {
        // Arrange
        var userId = 1;
        var request = new TaskPagedRequestDto
        {
            PageIndex = 1,
            PageSize = 2
        };

        var page2Tasks = new List<TaskItem>
        {
            new() { Id = 3, Title = "Task 3", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow },
            new() { Id = 4, Title = "Task 4", UserId = userId, Status = TaskStatus.Pending, CreatedAt = DateTime.UtcNow }
        };

        _mockTaskRepository
            .Setup(r => r.CountAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(5);

        _mockTaskRepository
            .Setup(r => r.GetPagedAsync(
                request.PageIndex,
                request.PageSize,
                It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(page2Tasks);

        // Act
        var result = await _taskService.GetTasksAsync(userId, request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, request.PageIndex);
        Assert.Equal(2, request.PageSize);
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

        _mockTaskRepository
            .Setup(r => r.CountAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(0);

        _mockTaskRepository
            .Setup(r => r.GetPagedAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem>());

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
        var taskId = 1;
        var existingTask = new TaskItem
        {
            Id = taskId,
            Title = "Original Title",
            Description = "Original Description",
            UserId = userId,
            Status = TaskStatus.Pending,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var updateTaskDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Description = "Updated Description",
            Status = TaskStatus.InProgress,
            DueDate = DateTime.UtcNow.AddDays(7)
        };

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem> { existingTask });

        _mockTaskRepository
            .Setup(r => r.UpdateAsync(It.IsAny<TaskItem>()))
            .ReturnsAsync((TaskItem task) => task);

        // Act
        var result = await _taskService.UpdateTaskAsync(userId, taskId, updateTaskDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Updated Title", result.Title);
        Assert.Equal("Updated Description", result.Description);
        Assert.Equal(TaskStatus.InProgress, result.Status);
        _mockTaskRepository.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Once);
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

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem>());

        // Act
        var result = await _taskService.UpdateTaskAsync(userId, taskId, updateTaskDto);

        // Assert
        Assert.Null(result);
        _mockTaskRepository.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task UpdateTaskAsync_TaskBelongsToAnotherUser_ReturnsNull()
    {
        // Arrange
        var requestingUserId = 1;
        var taskOwnerId = 2;
        var taskId = 1;
        var existingTask = new TaskItem
        {
            Id = taskId,
            Title = "Original Title",
            UserId = taskOwnerId,
            Status = TaskStatus.Pending
        };

        var updateTaskDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Status = TaskStatus.InProgress
        };

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync((System.Linq.Expressions.Expression<System.Func<TaskItem, bool>> expr) =>
            {
                var func = expr.Compile();
                return func(existingTask) ? new List<TaskItem> { existingTask } : new List<TaskItem>();
            });

        // Act
        var result = await _taskService.UpdateTaskAsync(requestingUserId, taskId, updateTaskDto);

        // Assert
        Assert.Null(result);
        _mockTaskRepository.Verify(r => r.UpdateAsync(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task UpdateTaskAsync_SetsUpdatedAt()
    {
        // Arrange
        var userId = 1;
        var taskId = 1;
        var originalUpdatedAt = DateTime.UtcNow.AddDays(-2);
        var existingTask = new TaskItem
        {
            Id = taskId,
            Title = "Original Title",
            UserId = userId,
            Status = TaskStatus.Pending,
            UpdatedAt = originalUpdatedAt,
            CreatedAt = DateTime.UtcNow.AddDays(-5)
        };

        var updateTaskDto = new UpdateTaskDto
        {
            Title = "Updated Title",
            Status = TaskStatus.InProgress
        };

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem> { existingTask });

        TaskItem? capturedTask = null;
        _mockTaskRepository
            .Setup(r => r.UpdateAsync(It.IsAny<TaskItem>()))
            .Callback<TaskItem>(task => capturedTask = task)
            .ReturnsAsync((TaskItem task) => task);

        // Act
        await _taskService.UpdateTaskAsync(userId, taskId, updateTaskDto);

        // Assert
        Assert.NotNull(capturedTask);
        Assert.NotNull(capturedTask.UpdatedAt);
        Assert.True(capturedTask.UpdatedAt > originalUpdatedAt);
    }

    #endregion

    #region DeleteTaskAsync Tests

    [Fact]
    public async Task DeleteTaskAsync_TaskExistsAndBelongsToUser_ReturnsTrue()
    {
        // Arrange
        var userId = 1;
        var taskId = 1;
        var existingTask = new TaskItem
        {
            Id = taskId,
            Title = "Task to Delete",
            UserId = userId
        };

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem> { existingTask });

        _mockTaskRepository
            .Setup(r => r.DeleteAsync(It.IsAny<TaskItem>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _taskService.DeleteTaskAsync(userId, taskId);

        // Assert
        Assert.True(result);
        _mockTaskRepository.Verify(r => r.DeleteAsync(It.IsAny<TaskItem>()), Times.Once);
    }

    [Fact]
    public async Task DeleteTaskAsync_TaskDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var userId = 1;
        var taskId = 999;

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync(new List<TaskItem>());

        // Act
        var result = await _taskService.DeleteTaskAsync(userId, taskId);

        // Assert
        Assert.False(result);
        _mockTaskRepository.Verify(r => r.DeleteAsync(It.IsAny<TaskItem>()), Times.Never);
    }

    [Fact]
    public async Task DeleteTaskAsync_TaskBelongsToAnotherUser_ReturnsFalse()
    {
        // Arrange
        var requestingUserId = 1;
        var taskOwnerId = 2;
        var taskId = 1;
        var existingTask = new TaskItem
        {
            Id = taskId,
            Title = "Another User's Task",
            UserId = taskOwnerId
        };

        _mockTaskRepository
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<TaskItem, bool>>>()))
            .ReturnsAsync((System.Linq.Expressions.Expression<System.Func<TaskItem, bool>> expr) =>
            {
                var func = expr.Compile();
                return func(existingTask) ? new List<TaskItem> { existingTask } : new List<TaskItem>();
            });

        // Act
        var result = await _taskService.DeleteTaskAsync(requestingUserId, taskId);

        // Assert
        Assert.False(result);
        _mockTaskRepository.Verify(r => r.DeleteAsync(It.IsAny<TaskItem>()), Times.Never);
    }

    #endregion
}
