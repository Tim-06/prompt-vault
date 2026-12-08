using Microsoft.EntityFrameworkCore;
using PromptVault.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// 註冊控制器與 Swagger/OpenAPI
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 註冊 EF Core + PostgreSQL (Npgsql)，連線字串由環境變數或 User Secrets 注入
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

// 開發環境啟用 Swagger UI 方便手動點測
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
