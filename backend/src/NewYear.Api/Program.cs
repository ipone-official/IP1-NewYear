using NewYear.Api.Extensions;
using NewYear.Api.Hubs;
using NewYear.Api.Middleware;
using NewYear.Core;
using NewYear.Infrastructure;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.SetIsOriginAllowed(_ => true).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddJwtAuth(builder.Configuration);
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.AddSignalR();
builder.Services.AddApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddCore();

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();
app.UseResponseCompression();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger(o => o.RouteTemplate = "openapi/{documentName}.json");
app.MapScalarApiReference(); // /scalar/v1

app.MapControllers();
app.MapHub<EventHub>("/hubs/event");

// หน้าเว็บ Vue (history mode) ที่ build ไว้ใน wwwroot
app.MapFallbackToFile("index.html");

app.Run();
