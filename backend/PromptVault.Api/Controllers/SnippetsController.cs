using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Data;
using PromptVault.Api.Models;

namespace PromptVault.Api.Controllers;

/// <summary>
/// 提供 Snippets 的基本 CRUD API（Day 4 將進一步分離為 DTO 並補齊 /copy 等進階端點）。
/// </summary>
[ApiController]
[Route("api/v1/snippets")]
public class SnippetsController(AppDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// 取得所有 Snippet 清單，依最近更新時間降冪排序。
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Snippet>>> GetAll(CancellationToken cancellationToken)
    {
        var snippets = await dbContext.Snippets
            .AsNoTracking()
            .OrderByDescending(s => s.UpdatedAt)
            .ThenByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        return Ok(snippets);
    }

    /// <summary>
    /// 依 Id 取得單筆 Snippet。
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Snippet>> GetById(int id, CancellationToken cancellationToken)
    {
        var snippet = await dbContext.Snippets
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (snippet is null)
        {
            return NotFound();
        }

        return Ok(snippet);
    }

    /// <summary>
    /// 新增一筆 Snippet。
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<Snippet>> Create([FromBody] Snippet input, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        // 由後端統一控制 Id、CopyCount 與時間戳記，避免呼叫端寫入不合法初始值
        var snippet = new Snippet
        {
            Title = input.Title.Trim(),
            Content = input.Content,
            Category = input.Category.Trim(),
            Tags = NormalizeTags(input.Tags),
            CopyCount = 0,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Snippets.Add(snippet);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = snippet.Id }, snippet);
    }

    /// <summary>
    /// 更新既有的 Snippet 內容（保留原本的 CreatedAt 與 CopyCount）。
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<Snippet>> Update(int id, [FromBody] Snippet input, CancellationToken cancellationToken)
    {
        var existing = await dbContext.Snippets.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        existing.Title = input.Title.Trim();
        existing.Content = input.Content;
        existing.Category = input.Category.Trim();
        existing.Tags = NormalizeTags(input.Tags);
        existing.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(existing);
    }

    /// <summary>
    /// 刪除指定 Id 的 Snippet。
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var existing = await dbContext.Snippets.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        dbContext.Snippets.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// 清理標籤：去除前後空白、移除空字串並去重（忽略大小寫）。
    /// </summary>
    private static List<string> NormalizeTags(IEnumerable<string>? tags)
    {
        if (tags is null)
        {
            return [];
        }

        return tags
            .Select(tag => tag.Trim())
            .Where(tag => !string.IsNullOrEmpty(tag))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
