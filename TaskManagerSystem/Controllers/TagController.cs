using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagerSystem.Common;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Services;

namespace TaskManagerSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class TagController : ControllerBase
{
    private readonly ITagService _tagService;
    private readonly ILogger<TagController> _logger;

    public TagController(ITagService tagService, ILogger<TagController> logger)
    {
        _tagService = tagService;
        _logger = logger;
    }

    private long GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return long.Parse(userIdClaim!.Value);
    }

    /// <summary>
    /// 创建新标签
    /// </summary>
    /// <param name="createTagDto">标签信息</param>
    /// <returns>创建的标签</returns>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<TagResponseDto>>> CreateTag([FromBody] CreateTagDto createTagDto)
    {
        var userId = GetUserId();
        _logger.LogInformation("用户 {UserId} 创建新标签", userId);

        try
        {
            var result = await _tagService.CreateTagAsync(userId, createTagDto);
            return Ok(ApiResponse<TagResponseDto>.Ok(result, "标签创建成功"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<TagResponseDto>.Error(ex.Message, 400));
        }
    }

    /// <summary>
    /// 获取标签列表（支持分页）
    /// </summary>
    /// <param name="request">分页参数</param>
    /// <returns>标签列表</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResponseDto<TagResponseDto>>>> GetTags(
        [FromQuery] TagPagedRequestDto request)
    {
        var userId = GetUserId();
        _logger.LogInformation("用户 {UserId} 获取标签列表", userId);

        var result = await _tagService.GetTagsAsync(userId, request);
        return Ok(ApiResponse<PagedResponseDto<TagResponseDto>>.Ok(result, "获取标签列表成功"));
    }

    /// <summary>
    /// 获取所有标签（不分页）
    /// </summary>
    /// <returns>所有标签列表</returns>
    [HttpGet("all")]
    public async Task<ActionResult<ApiResponse<List<TagResponseDto>>>> GetAllTags()
    {
        var userId = GetUserId();
        _logger.LogInformation("用户 {UserId} 获取所有标签", userId);

        var result = await _tagService.GetAllTagsAsync(userId);
        return Ok(ApiResponse<List<TagResponseDto>>.Ok(result, "获取所有标签成功"));
    }

    /// <summary>
    /// 根据ID获取标签
    /// </summary>
    /// <param name="id">标签ID</param>
    /// <returns>标签详情</returns>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<TagResponseDto>>> GetTagById(long id)
    {
        var userId = GetUserId();
        _logger.LogInformation("用户 {UserId} 获取标签 {TagId}", userId, id);

        var result = await _tagService.GetTagByIdAsync(userId, id);

        if (result == null)
        {
            return NotFound(ApiResponse<TagResponseDto>.Error("标签不存在", 404));
        }

        return Ok(ApiResponse<TagResponseDto>.Ok(result, "获取标签成功"));
    }

    /// <summary>
    /// 更新标签
    /// </summary>
    /// <param name="id">标签ID</param>
    /// <param name="updateTagDto">更新的标签信息</param>
    /// <returns>更新后的标签</returns>
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<TagResponseDto>>> UpdateTag(
        long id,
        [FromBody] UpdateTagDto updateTagDto)
    {
        var userId = GetUserId();
        _logger.LogInformation("用户 {UserId} 更新标签 {TagId}", userId, id);

        try
        {
            var result = await _tagService.UpdateTagAsync(userId, id, updateTagDto);

            if (result == null)
            {
                return NotFound(ApiResponse<TagResponseDto>.Error("标签不存在", 404));
            }

            return Ok(ApiResponse<TagResponseDto>.Ok(result, "标签更新成功"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<TagResponseDto>.Error(ex.Message, 400));
        }
    }

    /// <summary>
    /// 删除标签
    /// </summary>
    /// <param name="id">标签ID</param>
    /// <returns>删除结果</returns>
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteTag(long id)
    {
        var userId = GetUserId();
        _logger.LogInformation("用户 {UserId} 删除标签 {TagId}", userId, id);

        var result = await _tagService.DeleteTagAsync(userId, id);

        if (!result)
        {
            return NotFound(ApiResponse<bool>.Error("标签不存在", 404));
        }

        return Ok(ApiResponse<bool>.Ok(true, "标签删除成功"));
    }
}
