using System.ComponentModel.DataAnnotations;

namespace TaskManagerSystem.Dtos;

public class CreateTagDto
{
    [Required(ErrorMessage = "标签名称不能为空")]
    [MaxLength(50, ErrorMessage = "标签名称长度不能超过50个字符")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(7, ErrorMessage = "颜色代码长度不能超过7个字符")]
    public string? Color { get; set; }
}

public class UpdateTagDto
{
    [Required(ErrorMessage = "标签名称不能为空")]
    [MaxLength(50, ErrorMessage = "标签名称长度不能超过50个字符")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(7, ErrorMessage = "颜色代码长度不能超过7个字符")]
    public string? Color { get; set; }
}

public class TagResponseDto
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Color { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class TagPagedRequestDto
{
    public int PageIndex { get; set; } = 0;
    public int PageSize { get; set; } = 10;
}

public class BindTagsDto
{
    [Required(ErrorMessage = "标签ID列表不能为空")]
    public List<long> TagIds { get; set; } = new List<long>();
}

public class TaskTagResponseDto
{
    public long TaskId { get; set; }
    public List<TagResponseDto> Tags { get; set; } = new List<TagResponseDto>();
}
