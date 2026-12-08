using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace PromptVault.Api.Middleware;

/// <summary>
/// 全域例外處理器（.NET 8 IExceptionHandler），將未預期錯誤統一轉為 RFC 7807 ProblemDetails 格式。
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            "處理請求 {Method} {Path} 時發生未預期例外（TraceId: {TraceId}）",
            httpContext.Request.Method,
            httpContext.Request.Path,
            httpContext.TraceIdentifier);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "伺服器發生未預期的錯誤",
            // 僅在開發環境顯示詳細例外訊息，避免正式環境洩漏內部實作資訊
            Detail = environment.IsDevelopment()
                ? exception.Message
                : "請稍後再試，或聯繫系統管理員。",
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
