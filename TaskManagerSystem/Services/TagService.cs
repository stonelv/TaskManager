using Microsoft.EntityFrameworkCore;
using TaskManagerSystem.Common;
using TaskManagerSystem.Data;
using TaskManagerSystem.Dtos;
using TaskManagerSystem.Models;
using TaskManagerSystem.Repositories;

namespace TaskManagerSystem.Services;

public class TagService : ITagService
{
    private readonly IRepository<Tag> _tagRepository;
    private readonly IRepository<TaskItem> _taskRepository;
    private readonly AppDbContext _context;

    public TagService(
        IRepository<Tag> tagRepository,
        IRepository<TaskItem> taskRepository,
        AppDbContext context)
    {
        _tagRepository = tagRepository;
        _taskRepository = taskRepository;
        _context = context;
    }

    public async Task<TagResponseDto> CreateTagAsync(long userId, CreateTagDto createTagDto)
    {
        var tagExists = await _tagRepository.ExistsAsync(t => t.UserId == userId && t.Name == createTagDto.Name);
        if (tagExists)
        {
            throw new InvalidOperationException($"标签名称 '{createTagDto.Name}' 已存在");
        }

        var tag = new Tag
        {
            Name = createTagDto.Name,
            Color = createTagDto.Color,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        var createdTag = await _tagRepository.AddAsync(tag);
        return MapToTagResponseDto(createdTag);
    }

    public async Task<TagResponseDto?> GetTagByIdAsync(long userId, long tagId)
    {
        var tags = await _tagRepository.FindAsync(t => t.Id == tagId && t.UserId == userId);
        var tag = tags.FirstOrDefault();
        return tag == null ? null : MapToTagResponseDto(tag);
    }

    public async Task<PagedResponseDto<TagResponseDto>> GetTagsAsync(long userId, TagPagedRequestDto request)
    {
        var predicate = PredicateBuilder.True<Tag>();
        predicate = predicate.And(t => t.UserId == userId);

        var totalCount = await _tagRepository.CountAsync(predicate);
        var tags = await _tagRepository.GetPagedAsync(request.PageIndex, request.PageSize, predicate);

        return new PagedResponseDto<TagResponseDto>
        {
            Items = tags.Select(MapToTagResponseDto).ToList(),
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }

    public async Task<List<TagResponseDto>> GetAllTagsAsync(long userId)
    {
        var tags = await _tagRepository.FindAsync(t => t.UserId == userId);
        return tags.Select(MapToTagResponseDto).ToList();
    }

    public async Task<TagResponseDto?> UpdateTagAsync(long userId, long tagId, UpdateTagDto updateTagDto)
    {
        var tags = await _tagRepository.FindAsync(t => t.Id == tagId && t.UserId == userId);
        var tag = tags.FirstOrDefault();

        if (tag == null)
        {
            return null;
        }

        var tagWithSameName = await _tagRepository.ExistsAsync(t => t.UserId == userId && t.Name == updateTagDto.Name && t.Id != tagId);
        if (tagWithSameName)
        {
            throw new InvalidOperationException($"标签名称 '{updateTagDto.Name}' 已存在");
        }

        tag.Name = updateTagDto.Name;
        tag.Color = updateTagDto.Color;
        tag.UpdatedAt = DateTime.UtcNow;

        var updatedTag = await _tagRepository.UpdateAsync(tag);
        return MapToTagResponseDto(updatedTag);
    }

    public async Task<bool> DeleteTagAsync(long userId, long tagId)
    {
        var tags = await _tagRepository.FindAsync(t => t.Id == tagId && t.UserId == userId);
        var tag = tags.FirstOrDefault();

        if (tag == null)
        {
            return false;
        }

        await _tagRepository.DeleteAsync(tag);
        return true;
    }

    public async Task<bool> BindTagsToTaskAsync(long userId, long taskId, List<long> tagIds)
    {
        var tasks = await _taskRepository.FindAsync(t => t.Id == taskId && t.UserId == userId);
        var task = tasks.FirstOrDefault();

        if (task == null)
        {
            return false;
        }

        var validTags = await _tagRepository.FindAsync(t => tagIds.Contains(t.Id) && t.UserId == userId);
        var validTagIds = validTags.Select(t => t.Id).ToHashSet();

        var invalidTagIds = tagIds.Where(id => !validTagIds.Contains(id)).ToList();
        if (invalidTagIds.Any())
        {
            throw new InvalidOperationException($"标签 ID {string.Join(", ", invalidTagIds)} 不存在或不属于当前用户");
        }

        var existingTaskTags = await _context.TaskTags
            .Where(tt => tt.TaskId == taskId)
            .ToListAsync();

        var existingTagIds = existingTaskTags.Select(tt => tt.TagId).ToHashSet();
        var newTagIds = tagIds.Where(id => !existingTagIds.Contains(id)).ToList();

        foreach (var tagId in newTagIds)
        {
            _context.TaskTags.Add(new TaskTag { TaskId = taskId, TagId = tagId });
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UnbindTagFromTaskAsync(long userId, long taskId, long tagId)
    {
        var tasks = await _taskRepository.FindAsync(t => t.Id == taskId && t.UserId == userId);
        var task = tasks.FirstOrDefault();

        if (task == null)
        {
            return false;
        }

        var tags = await _tagRepository.FindAsync(t => t.Id == tagId && t.UserId == userId);
        var tag = tags.FirstOrDefault();

        if (tag == null)
        {
            return false;
        }

        var taskTag = await _context.TaskTags
            .FirstOrDefaultAsync(tt => tt.TaskId == taskId && tt.TagId == tagId);

        if (taskTag == null)
        {
            return false;
        }

        _context.TaskTags.Remove(taskTag);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<TagResponseDto>> GetTagsByTaskIdAsync(long userId, long taskId)
    {
        var tasks = await _taskRepository.FindAsync(t => t.Id == taskId && t.UserId == userId);
        var task = tasks.FirstOrDefault();

        if (task == null)
        {
            return new List<TagResponseDto>();
        }

        var tags = await _context.TaskTags
            .Where(tt => tt.TaskId == taskId)
            .Include(tt => tt.Tag)
            .Select(tt => tt.Tag)
            .ToListAsync();

        return tags.Select(MapToTagResponseDto).ToList();
    }

    private TagResponseDto MapToTagResponseDto(Tag tag)
    {
        return new TagResponseDto
        {
            Id = tag.Id,
            Name = tag.Name,
            Color = tag.Color,
            CreatedAt = tag.CreatedAt,
            UpdatedAt = tag.UpdatedAt
        };
    }
}
