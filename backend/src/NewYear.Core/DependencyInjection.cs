using Microsoft.Extensions.DependencyInjection;
using NewYear.Core.Features.AppUser;
using NewYear.Core.Features.Auth;
using NewYear.Core.Features.Checkin;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;

namespace NewYear.Core;

public static class DependencyInjection
{
    public static IServiceCollection AddCore(this IServiceCollection s) => s
        .AddScoped<EventService>()
        .AddScoped<EmployeeService>()
        .AddScoped<CheckinService>()
        .AddScoped<DrawService>()
        .AddScoped<AuthService>()
        .AddScoped<MeService>()
        .AddScoped<LinkService>()
        .AddScoped<MailQueueService>()
        .AddSingleton<MailQueueSignal>()
        .AddScoped<AppUserService>();
}
