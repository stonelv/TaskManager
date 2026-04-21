using TaskManagerSystem.Dtos;
using TaskManagerSystem.Models;

namespace TaskManagerSystem.Services;

public interface ITagService
{
    Task<TagResponseDto> CreateTagAsync(long userId, CreateTagDto createTagDto);
    Task<TagResponseDto?> GetTagByIdAsync(long userId, long tagId);
    Task<PagedResponseDto<TagResponseDto>> GetTagsAsync(long userId, TagPagedRequestDto request);
    Task<List<TagResponseDto>> GetAllTagsAsync(long userId);
    Task<TagResponseDto?> UpdateTagAsync(long userId, long tagId, UpdateTagDto updateTagDto);
    Task<bool> DeleteTagAsync(long userId, long tagId);
    Task<bool> BindTagsToTaskAsync(long userId, long taskId, List<long> tagIds);
    Task<bool> UnbindTagFromTaskAsync(long userId, long taskId, long tagId);
    Task<List<TagResponseDto>> GetTagsByTaskIdAsync(long userId, long taskId);
}
