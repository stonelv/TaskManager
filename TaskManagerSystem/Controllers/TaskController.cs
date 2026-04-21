using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Security.Claims;
using TaskManagerSystem.Common;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Services;

namespace TaskManagerSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class TaskController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ILogger<TaskController> _logger;

    public TaskController(ITaskService taskService, ILogger<TaskController> logger)
    {
        _taskService = taskService;
        _logger = logger;
    }

    private long GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return long.Parse(userIdClaim!.Value);
    }

    /// <summary>
    /// 创建新任务
    /// </summary>
    /// <param name="createTaskDto">任务信息</param>
    /// <returns>创建的任务</returns>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<TaskResponseDto>>> CreateTask([FromBody] CreateTaskDto createTaskDto)
    {
        var userId = GetUserId();
        var stopwatch = Stopwatch.StartNew();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = userId,
            ["Operation"] = "CreateTask"
        }))
        {
            _logger.LogInformation("开始创建任务 - Title: {Title}", createTaskDto.Title);

            try
            {
                var result = await _taskService.CreateTaskAsync(userId, createTaskDto);
                stopwatch.Stop();

                _logger.LogInformation(
                    "任务创建成功 - TaskId: {TaskId}, 耗时: {ElapsedMilliseconds}ms",
                    result.Id,
                    stopwatch.ElapsedMilliseconds);

                return Ok(ApiResponse<TaskResponseDto>.Ok(result, "任务创建成功"));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "任务创建失败 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    /// <summary>
    /// 获取任务列表（支持分页和状态筛选）
    /// </summary>
    /// <param name="request">分页和筛选参数</param>
    /// <returns>任务列表</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResponseDto<TaskResponseDto>>>> GetTasks(
        [FromQuery] TaskPagedRequestDto request)
    {
        var userId = GetUserId();
        var stopwatch = Stopwatch.StartNew();

        var statusValue = request.Status.HasValue ? (object)request.Status.Value : "None";
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = userId,
            ["Operation"] = "GetTasks",
            ["PageIndex"] = request.PageIndex,
            ["PageSize"] = request.PageSize,
            ["StatusFilter"] = statusValue
        }))
        {
            _logger.LogInformation("开始获取任务列表");

            try
            {
                var result = await _taskService.GetTasksAsync(userId, request);
                stopwatch.Stop();

                _logger.LogInformation(
                    "获取任务列表成功 - 任务数: {TaskCount}, 总任务数: {TotalCount}, 耗时: {ElapsedMilliseconds}ms",
                    result.Items.Count,
                    result.TotalCount,
                    stopwatch.ElapsedMilliseconds);

                return Ok(ApiResponse<PagedResponseDto<TaskResponseDto>>.Ok(result, "获取任务列表成功"));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "获取任务列表失败 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    /// <summary>
    /// 根据ID获取任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>任务详情</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<TaskResponseDto>>> GetTaskById(long id)
    {
        var userId = GetUserId();
        var stopwatch = Stopwatch.StartNew();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = userId,
            ["TaskId"] = id,
            ["Operation"] = "GetTaskById"
        }))
        {
            _logger.LogInformation("开始获取任务详情");

            try
            {
                var result = await _taskService.GetTaskByIdAsync(userId, id);
                stopwatch.Stop();

                if (result == null)
                {
                    _logger.LogWarning(
                        "任务不存在或无权限访问 - 耗时: {ElapsedMilliseconds}ms",
                        stopwatch.ElapsedMilliseconds);
                    return NotFound(ApiResponse<TaskResponseDto>.Error("任务不存在", 404));
                }

                _logger.LogInformation(
                    "获取任务详情成功 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);

                return Ok(ApiResponse<TaskResponseDto>.Ok(result, "获取任务成功"));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "获取任务详情失败 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    /// <summary>
    /// 更新任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <param name="updateTaskDto">更新的任务信息</param>
    /// <returns>更新后的任务</returns>
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<TaskResponseDto>>> UpdateTask(
        long id,
        [FromBody] UpdateTaskDto updateTaskDto)
    {
        var userId = GetUserId();
        var stopwatch = Stopwatch.StartNew();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = userId,
            ["TaskId"] = id,
            ["Operation"] = "UpdateTask",
            ["NewStatus"] = updateTaskDto.Status
        }))
        {
            _logger.LogInformation("开始更新任务 - Title: {Title}", updateTaskDto.Title);

            try
            {
                var result = await _taskService.UpdateTaskAsync(userId, id, updateTaskDto);
                stopwatch.Stop();

                if (result == null)
                {
                    _logger.LogWarning(
                        "任务更新失败 - 任务不存在或无权限访问, 耗时: {ElapsedMilliseconds}ms",
                        stopwatch.ElapsedMilliseconds);
                    return NotFound(ApiResponse<TaskResponseDto>.Error("任务不存在", 404));
                }

                _logger.LogInformation(
                    "任务更新成功 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);

                return Ok(ApiResponse<TaskResponseDto>.Ok(result, "任务更新成功"));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "任务更新失败 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    /// <summary>
    /// 删除任务
    /// </summary>
    /// <param name="id">任务ID</param>
    /// <returns>删除结果</returns>
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteTask(long id)
    {
        var userId = GetUserId();
        var stopwatch = Stopwatch.StartNew();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = userId,
            ["TaskId"] = id,
            ["Operation"] = "DeleteTask"
        }))
        {
            _logger.LogInformation("开始删除任务");

            try
            {
                var result = await _taskService.DeleteTaskAsync(userId, id);
                stopwatch.Stop();

                if (!result)
                {
                    _logger.LogWarning(
                        "任务删除失败 - 任务不存在或无权限访问, 耗时: {ElapsedMilliseconds}ms",
                        stopwatch.ElapsedMilliseconds);
                    return NotFound(ApiResponse<bool>.Error("任务不存在", 404));
                }

                _logger.LogInformation(
                    "任务删除成功 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);

                return Ok(ApiResponse<bool>.Ok(true, "任务删除成功"));
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(
                    ex,
                    "任务删除失败 - 耗时: {ElapsedMilliseconds}ms",
                    stopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }
}
