using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NewYear.Core.Features.AppUser;
using NewYear.Core.Features.Auth;
using NewYear.Core.Features.Checkin;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;
using NewYear.Core.Features.Qr;
using NewYear.Infrastructure.Auth;
using NewYear.Infrastructure.Data;
using NewYear.Infrastructure.Repositories;

namespace NewYear.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection s, IConfiguration config) => s
        .AddSingleton<ISqlExecutor, SqlExecutor>()
        .AddSingleton<IQrTokenService, QrTokenService>()
        .AddSingleton<ITokenService, TokenService>()
        .AddMemoryCache()
        .AddSingleton<ICitizenHasher, CitizenHasher>()
        .AddSingleton<ILoginThrottle, LoginThrottle>()
        .AddSingleton<IPasswordHasher, PasswordHasher>()
        .AddSingleton<IMailSender, NewYear.Infrastructure.Mail.GraphMailSender>()
        .AddSingleton<ISmsSender, NewYear.Infrastructure.Sms.ThaiBulkSmsSender>()
        .AddScoped<IEventRepository, EventRepository>()
        .AddScoped<IEmployeeRepository, EmployeeRepository>()
        .AddScoped<NewYear.Core.Features.Auth.IMailQueueRepository, MailQueueRepository>()
        .AddScoped<ICheckinRepository, CheckinRepository>()
        .AddScoped<IDrawRepository, DrawRepository>()
        .AddScoped<IAppUserRepository, AppUserRepository>();
}
