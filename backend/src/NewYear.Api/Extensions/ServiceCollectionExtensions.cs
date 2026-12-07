using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using NewYear.Api.Hubs;
using NewYear.Core.Common;
using NewYear.Infrastructure.Auth;

namespace NewYear.Api.Extensions;

public static class Policies
{
    public const string Staff = "Staff";
    public const string Admin = "Admin";
    public const string Employee = "Employee";
}

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJwtAuth(this IServiceCollection s, IConfiguration config)
    {
        var jwt = config.GetSection("Jwt");
        s.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt["Issuer"],
                ValidAudience = jwt["Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role,
                ClockSkew = TimeSpan.FromMinutes(2)
            };
            // SignalR ส่ง token มาทาง query string
            o.Events = new JwtBearerEvents
            {
                OnMessageReceived = ctx =>
                {
                    var token = ctx.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                        ctx.Token = token;
                    return Task.CompletedTask;
                }
            };
        });
        s.AddAuthorizationBuilder()
            .AddPolicy(Policies.Staff, p => p.RequireRole(Roles.Staff, Roles.Admin))
            .AddPolicy(Policies.Admin, p => p.RequireRole(Roles.Admin))
            .AddPolicy(Policies.Employee, p => p.RequireRole(Roles.Employee));
        return s;
    }

    public static IServiceCollection AddApi(this IServiceCollection s) => s
        .AddSingleton<IRealtime, SignalRRealtime>()
        .AddHostedService<NewYear.Api.Background.MailQueueWorker>();

    public static CurrentUser ToCurrentUser(this ClaimsPrincipal p) => new(
        p.Identity?.Name ?? "",
        p.FindFirst(ClaimNames.EmpCode)?.Value,
        p.FindFirst(ClaimNames.FullName)?.Value ?? "",
        p.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList());

    public static string UserName(this ClaimsPrincipal p) => p.Identity?.Name ?? "unknown";
}
