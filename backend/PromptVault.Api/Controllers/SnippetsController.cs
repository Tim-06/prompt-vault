using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Data;
using PromptVault.Api.Dtos;
using PromptVault.Api.Models;

namespace PromptVault.Api.Controllers;

/// <summary>
/// 提供 Snippets 的 CRUD 與複製次數累加 API。
/// </summary>
[ApiController]
[Route("api/v1/snippets")]
public class SnippetsController(AppDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// 取得所有 Snippet 清單，依最近更新時間降冪排序。
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SnippetResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<SnippetResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var snippets = await dbContext.Snippets
            .AsNoTracking()
            .OrderByDescending(s => s.UpdatedAt)
            .ThenByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

        return Ok(snippets.Select(SnippetResponse.FromEntity));
    }

    /// <summary>
    /// 依 Id 取得單筆 Snippet。
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SnippetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SnippetResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var snippet = await dbContext.Snippets
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (snippet is null)
        {
            return NotFound();
        }

        return Ok(SnippetResponse.FromEntity(snippet));
    }

    /// <summary>
    /// 新增一筆 Snippet。
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(SnippetResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SnippetResponse>> Create(
        [FromBody] CreateSnippetRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var snippet = new Snippet
        {
            Title = request.Title.Trim(),
            Content = request.Content,
            Category = request.Category.Trim(),
            Tags = NormalizeTags(request.Tags),
            CopyCount = 0,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Snippets.Add(snippet);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = SnippetResponse.FromEntity(snippet);
        return CreatedAtAction(nameof(GetById), new { id = snippet.Id }, response);
    }

    /// <summary>
    /// 更新既有的 Snippet 內容（保留原本的 CreatedAt 與 CopyCount）。
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(SnippetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SnippetResponse>> Update(
        int id,
        [FromBody] UpdateSnippetRequest request,
        CancellationToken cancellationToken)
    {
        var existing = await dbContext.Snippets.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        existing.Title = request.Title.Trim();
        existing.Content = request.Content;
        existing.Category = request.Category.Trim();
        existing.Tags = NormalizeTags(request.Tags);
        existing.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // 若資料在更新期間已被其他請求刪除，回傳 404 而非 500
            var stillExists = await dbContext.Snippets.AnyAsync(s => s.Id == id, cancellationToken);
            if (!stillExists)
            {
                return NotFound();
            }

            throw;
        }

        return Ok(SnippetResponse.FromEntity(existing));
    }

    /// <summary>
    /// 累加指定 Snippet 的複製次數（不更動 UpdatedAt，避免影響編輯排序）。
    /// </summary>
    [HttpPost("{id:int}/copy")]
    [ProducesResponseType(typeof(SnippetResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SnippetResponse>> IncrementCopyCount(int id, CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsRelational())
        {
            // 關聯式資料庫（PostgreSQL）使用單一原子 UPDATE，避免並發複製時漏計次數
            var affectedRows = await dbContext.Snippets
                .Where(s => s.Id == id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(s => s.CopyCount, s => s.CopyCount + 1),
                    cancellationToken);

            if (affectedRows == 0)
            {
                return NotFound();
            }

            var updated = await dbContext.Snippets
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

            return updated is null ? NotFound() : Ok(SnippetResponse.FromEntity(updated));
        }

        // InMemory Provider 不支援 ExecuteUpdateAsync，單元測試環境沿用實體追蹤更新
        var existing = await dbContext.Snippets.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        existing.CopyCount += 1;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(SnippetResponse.FromEntity(existing));
    }

    /// <summary>
    /// 刪除指定 Id 的 Snippet。
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsRelational())
        {
            var affectedRows = await dbContext.Snippets
                .Where(s => s.Id == id)
                .ExecuteDeleteAsync(cancellationToken);

            return affectedRows == 0 ? NotFound() : NoContent();
        }

        var existing = await dbContext.Snippets.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        dbContext.Snippets.Remove(existing);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            var stillExists = await dbContext.Snippets.AnyAsync(s => s.Id == id, cancellationToken);
            if (!stillExists)
            {
                return NotFound();
            }

            throw;
        }

        return NoContent();
    }

    /// <summary>
    /// 清理標籤：過濾 null、去除前後空白、移除空字串並去重（忽略大小寫）。
    /// </summary>
    private static List<string> NormalizeTags(IEnumerable<string?>? tags)
    {
        if (tags is null)
        {
            return [];
        }

        return tags
            .Where(tag => tag is not null)
            .Select(tag => tag!.Trim())
            .Where(tag => !string.IsNullOrEmpty(tag))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
