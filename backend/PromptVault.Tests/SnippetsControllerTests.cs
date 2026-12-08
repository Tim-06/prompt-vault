using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Controllers;
using PromptVault.Api.Data;
using PromptVault.Api.Dtos;
using PromptVault.Api.Models;

namespace PromptVault.Tests;

/// <summary>
/// SnippetsController 單元測試：使用 EF Core InMemory 隔離真實資料庫，驗證 CRUD 與業務規則。
/// </summary>
public class SnippetsControllerTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        // 每個測試案例使用獨立資料庫名稱，避免平行測試互相污染
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"PromptVaultTest_{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task Create_TrimsFieldsNormalizesTagsAndInitializesCopyCount()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var controller = new SnippetsController(dbContext);
        var request = new CreateSnippetRequest
        {
            Title = "  Git 常用指令  ",
            Content = "git status -sb",
            Category = "  Git  ",
            Tags = ["  git ", "GIT", "", "   ", "cli"]
        };

        var actionResult = await controller.Create(request, CancellationToken.None);

        var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult.Result);
        var response = Assert.IsType<SnippetResponse>(createdResult.Value);
        Assert.True(response.Id > 0);
        Assert.Equal("Git 常用指令", response.Title);
        Assert.Equal("Git", response.Category);
        Assert.Equal(["git", "cli"], response.Tags);
        Assert.Equal(0, response.CopyCount);
        Assert.Equal(1, await dbContext.Snippets.CountAsync());
    }

    [Fact]
    public async Task GetAll_ReturnsSnippetsOrderedByUpdatedAtDescending()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var olderTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var newerTime = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero);

        dbContext.Snippets.AddRange(
            new Snippet
            {
                Title = "舊片段",
                Content = "old",
                Category = "Prompt",
                Tags = ["old"],
                CreatedAt = olderTime,
                UpdatedAt = olderTime
            },
            new Snippet
            {
                Title = "新片段",
                Content = "new",
                Category = "Prompt",
                Tags = ["new"],
                CreatedAt = newerTime,
                UpdatedAt = newerTime
            });
        await dbContext.SaveChangesAsync();

        var controller = new SnippetsController(dbContext);

        var actionResult = await controller.GetAll(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var snippets = Assert.IsAssignableFrom<IEnumerable<SnippetResponse>>(okResult.Value).ToList();
        Assert.Equal(2, snippets.Count);
        Assert.Equal("新片段", snippets[0].Title);
        Assert.Equal("舊片段", snippets[1].Title);
    }

    [Fact]
    public async Task Update_PreservesCreatedAtAndCopyCountWhileUpdatingContent()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var originalCreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var originalUpdatedAt = new DateTimeOffset(2026, 1, 1, 1, 0, 0, TimeSpan.Zero);

        var entity = new Snippet
        {
            Title = "原標題",
            Content = "原內容",
            Category = "Docker",
            Tags = ["docker"],
            CopyCount = 5,
            CreatedAt = originalCreatedAt,
            UpdatedAt = originalUpdatedAt
        };
        dbContext.Snippets.Add(entity);
        await dbContext.SaveChangesAsync();

        var controller = new SnippetsController(dbContext);
        var request = new UpdateSnippetRequest
        {
            Title = "  新標題  ",
            Content = "新內容",
            Category = "  DevOps ",
            Tags = ["docker", "DOCKER", "compose"]
        };

        var actionResult = await controller.Update(entity.Id, request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<SnippetResponse>(okResult.Value);
        Assert.Equal("新標題", response.Title);
        Assert.Equal("新內容", response.Content);
        Assert.Equal("DevOps", response.Category);
        Assert.Equal(["docker", "compose"], response.Tags);
        Assert.Equal(originalCreatedAt, response.CreatedAt);
        Assert.Equal(5, response.CopyCount);
        Assert.True(response.UpdatedAt > originalUpdatedAt);
    }

    [Fact]
    public async Task IncrementCopyCount_IncrementsCopyCountWithoutChangingUpdatedAt()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var originalUpdatedAt = new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero);

        var entity = new Snippet
        {
            Title = "Docker 啟動 DB",
            Content = "docker compose up -d db",
            Category = "Docker",
            Tags = ["docker"],
            CopyCount = 2,
            CreatedAt = originalUpdatedAt,
            UpdatedAt = originalUpdatedAt
        };
        dbContext.Snippets.Add(entity);
        await dbContext.SaveChangesAsync();

        var controller = new SnippetsController(dbContext);

        var actionResult = await controller.IncrementCopyCount(entity.Id, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<SnippetResponse>(okResult.Value);
        Assert.Equal(3, response.CopyCount);
        Assert.Equal(originalUpdatedAt, response.UpdatedAt);
    }

    [Fact]
    public async Task MissingId_ReturnsNotFoundForGetUpdateCopyAndDelete()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var controller = new SnippetsController(dbContext);
        const int missingId = 999;

        var getResult = await controller.GetById(missingId, CancellationToken.None);
        var updateResult = await controller.Update(
            missingId,
            new UpdateSnippetRequest { Title = "T", Content = "C", Category = "Cat" },
            CancellationToken.None);
        var copyResult = await controller.IncrementCopyCount(missingId, CancellationToken.None);
        var deleteResult = await controller.Delete(missingId, CancellationToken.None);

        Assert.IsType<NotFoundResult>(getResult.Result);
        Assert.IsType<NotFoundResult>(updateResult.Result);
        Assert.IsType<NotFoundResult>(copyResult.Result);
        Assert.IsType<NotFoundResult>(deleteResult);
    }

    [Fact]
    public async Task Delete_ExistingId_RemovesSnippetAndReturnsNoContent()
    {
        await using var dbContext = CreateInMemoryDbContext();
        var now = DateTimeOffset.UtcNow;
        var entity = new Snippet
        {
            Title = "待刪除片段",
            Content = "rm test",
            Category = "CLI",
            Tags = ["cli"],
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.Snippets.Add(entity);
        await dbContext.SaveChangesAsync();

        var controller = new SnippetsController(dbContext);

        var deleteResult = await controller.Delete(entity.Id, CancellationToken.None);

        Assert.IsType<NoContentResult>(deleteResult);
        Assert.Equal(0, await dbContext.Snippets.CountAsync());
    }

    [Fact]
    public void RequestDtoValidation_RejectsNullTagElements()
    {
        var createRequest = new CreateSnippetRequest
        {
            Title = "測試",
            Content = "echo hi",
            Category = "CLI",
            Tags = ["valid", null]
        };

        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        var isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
            createRequest,
            new System.ComponentModel.DataAnnotations.ValidationContext(createRequest),
            results,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(CreateSnippetRequest.Tags)));
    }
}
