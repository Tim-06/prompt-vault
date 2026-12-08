using System.ComponentModel.DataAnnotations;
using PromptVault.Api.Models;

namespace PromptVault.Api.Dtos;

/// <summary>
/// 回傳給前端的 Snippet DTO，避免直接暴露資料庫 Entity 結構。
/// </summary>
public record SnippetResponse(
    int Id,
    string Title,
    string Content,
    string Category,
    IReadOnlyList<string> Tags,
    int CopyCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static SnippetResponse FromEntity(Snippet entity) => new(
        entity.Id,
        entity.Title,
        entity.Content,
        entity.Category,
        entity.Tags.AsReadOnly(),
        entity.CopyCount,
        entity.CreatedAt,
        entity.UpdatedAt);
}

/// <summary>
/// 新增 Snippet 的請求 DTO，只開放呼叫端填寫必要欄位。
/// </summary>
public class CreateSnippetRequest : IValidatableObject
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    public List<string?>? Tags { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tags is not null && Tags.Any(tag => tag is null))
        {
            yield return new ValidationResult("Tags 不可包含 null 元素。", [nameof(Tags)]);
        }
    }
}

/// <summary>
/// 更新 Snippet 的請求 DTO，避免呼叫端覆蓋 Id、CopyCount 或時間戳記。
/// </summary>
public class UpdateSnippetRequest : IValidatableObject
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    public List<string?>? Tags { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Tags is not null && Tags.Any(tag => tag is null))
        {
            yield return new ValidationResult("Tags 不可包含 null 元素。", [nameof(Tags)]);
        }
    }
}
