using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Data;
using PromptVault.Api.Middleware;

const string CorsPolicyName = "ConfiguredOrigins";

var builder = WebApplication.CreateBuilder(args);

// 容器與 Cloud Run 環境若注入 PORT，優先監聽該 Port（不影響本機 launchSettings.json）
var portEnv = Environment.GetEnvironmentVariable("PORT");
if (int.TryParse(portEnv, out var port) && port > 0)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// 註冊控制器、ProblemDetails 與全域例外處理器
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 由環境變數 CORS_ALLOWED_ORIGINS（逗號分隔）注入允許網域，禁止硬編碼 localhost
var rawCorsOrigins = builder.Configuration["CORS_ALLOWED_ORIGINS"]
    ?? builder.Configuration["Cors:AllowedOrigins"]
    ?? string.Empty;

var allowedOrigins = rawCorsOrigins
    .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Select(origin => origin.TrimEnd('/'))
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

// 啟動時驗證每個 CORS 來源皆為合法的 http/https Origin，拒絕 "*" 或帶路徑的無效值
foreach (var origin in allowedOrigins)
{
    var isValidOrigin =
        Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
        string.Equals(uri.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase);

    if (!isValidOrigin)
    {
        throw new InvalidOperationException(
            $"CORS_ALLOWED_ORIGINS 包含無效的來源設定：'{origin}'。請填入不含路徑與萬用字元的完整 http/https Origin。");
    }
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader();
        }
    });
});

// 註冊 EF Core + PostgreSQL (Npgsql)，連線字串由環境變數或 User Secrets 注入
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

// 全域錯誤處理放管線最前層，確保所有未捕捉例外都回傳一致的 ProblemDetails
app.UseExceptionHandler();

// 開發環境啟用 Swagger UI 方便手動點測
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsPolicyName);
app.UseAuthorization();

// 雲端與容器存活健康檢查端點
app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    timestamp = DateTimeOffset.UtcNow
}))
.WithName("HealthCheck")
.WithTags("System");

app.MapControllers();

app.Run();
