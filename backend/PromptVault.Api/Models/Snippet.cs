using System.ComponentModel.DataAnnotations;

namespace PromptVault.Api.Models;

/// <summary>
/// 對應資料表 Snippets 的核心領域模型，存放 Prompt、指令與程式碼片段。
/// </summary>
public class Snippet
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 標籤清單，於 PostgreSQL 對應原生 text[] 陣列欄位。
    /// </summary>
    public List<string> Tags { get; set; } = [];

    /// <summary>
    /// 累計被複製的次數。
    /// </summary>
    public int CopyCount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
