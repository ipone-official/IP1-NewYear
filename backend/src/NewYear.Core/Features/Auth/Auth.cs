using System.ComponentModel.DataAnnotations;
using NewYear.Core.Common;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;
using NewYear.Core.Features.Qr;

namespace NewYear.Core.Features.Auth;

public sealed record LoginRequest([Required] string Username, [Required] string Password);
public sealed record LinkRequest([Required] string Token);
public sealed record DevLoginRequest([Required] string Username);

public sealed record AuthUser(string UserName, string? EmpCode, string FullName, string? Department, IReadOnlyList<string> Roles);
public sealed record LoginResult(string Token, AuthUser User);

public interface IAdAuthenticator
{
    /// <summary>ตรวจรหัสผ่านกับ AD คืนค่า sAMAccountName ที่ถูกต้อง หรือ null ถ้าผิด</summary>
    Task<AdIdentity?> ValidateAsync(string username, string password, CancellationToken ct);
}

/// <summary>ผู้ใช้ AD ที่ผ่านการตรวจรหัสแล้ว (EmpCode จาก AD ถ้ามี ใช้หาพนักงานเมื่อหาด้วยชื่อบัญชีไม่เจอ)</summary>
public sealed record AdIdentity(string Sam, string? EmpCode);

public interface ITokenService
{
    string Create(AuthUser user);
}

public interface IMailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string to, string subject, string html, CancellationToken ct);
}

public sealed class AuthService(IAdAuthenticator ad, IEmployeeRepository employees, ITokenService tokens, IQrTokenService qr)
{
    public async Task<LoginResult> LoginAdAsync(LoginRequest r, CancellationToken ct)
    {
        var username = r.Username.Trim();
        if (username.Contains('\\')) username = username[(username.IndexOf('\\') + 1)..];
        if (username.Contains('@')) username = username[..username.IndexOf('@')];

        var id = await ad.ValidateAsync(username, r.Password, ct) ?? throw new AppException("ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง", 401);
        var u = await employees.LoginAsync(id.Sam, null, ct)
            ?? (id.EmpCode is null ? null : await employees.LoginAsync(null, id.EmpCode, ct))
            ?? throw new AppException("ไม่พบข้อมูลพนักงานของบัญชีนี้ในระบบงานปีใหม่", 403);
        return Issue(u);
    }

    public async Task<LoginResult> LoginLinkAsync(LinkRequest r, CancellationToken ct)
    {
        var t = qr.Read(r.Token.Trim());
        if (t?.Kind != 'L') throw new AppException("ลิงก์ไม่ถูกต้อง", 401);
        if (t.Number < DateTimeOffset.UtcNow.ToUnixTimeSeconds()) throw new AppException("ลิงก์หมดอายุแล้ว กรุณา Login ด้วย AD", 401);
        var u = await employees.LoginAsync(null, t.Value, ct) ?? throw new AppException("ไม่พบข้อมูลพนักงาน", 403);
        // ลิงก์ส่วนตัวให้สิทธิ์แค่พนักงาน ไม่ให้สิทธิ์แอดมิน/staff
        u.Role = null;
        return Issue(u);
    }

    public async Task<LoginResult> LoginDevAsync(DevLoginRequest r, CancellationToken ct)
    {
        var key = r.Username.Trim();
        var u = await employees.LoginAsync(key, null, ct) ?? await employees.LoginAsync(null, key, ct)
                ?? throw new AppException("ไม่พบผู้ใช้", 404);
        return Issue(u);
    }

    private LoginResult Issue(LoginUser u)
    {
        var roles = new List<string>();
        if (u.EmpCode is not null) roles.Add(Roles.Employee);
        if (u.Role == Roles.Admin) roles.AddRange([Roles.Staff, Roles.Admin]);
        else if (u.Role == Roles.Staff) roles.Add(Roles.Staff);
        if (roles.Count == 0) throw new AppException("บัญชีนี้ไม่มีสิทธิ์ใช้งาน", 403);

        var user = new AuthUser(u.SamAccount ?? u.EmpCode!, u.EmpCode, u.FullName, u.Department, roles);
        return new LoginResult(tokens.Create(user), user);
    }
}

public sealed record MeResult(MeRow Profile, string PersonalQr, IReadOnlyList<MyDrawDto> Draws);

public sealed class MeService(IEmployeeRepository employees, DrawService draws, IQrTokenService qr)
{
    public async Task<MeResult> GetAsync(CurrentUser me, CancellationToken ct)
    {
        if (me.EmpCode is null) throw new AppException("บัญชีนี้ไม่ใช่พนักงาน", 404);
        var profile = await employees.MeAsync(me.EmpCode, ct) ?? throw new AppException("ไม่พบข้อมูลพนักงาน", 404);
        var list = await draws.MyAsync(me.EmpCode, ct);
        return new MeResult(profile, qr.PersonalToken(me.EmpCode), list);
    }
}

public sealed class LinkService(IEmployeeRepository employees, IEventRepository events, IQrTokenService qr, IMailSender mail)
{
    public string BuildLink(string empCode, string publicUrl, int days) =>
        $"{publicUrl.TrimEnd('/')}/link?t={Uri.EscapeDataString(qr.MagicLinkToken(empCode, DateTimeOffset.UtcNow.AddDays(days)))}";

    /// <summary>ตัวอย่างอีเมลของพนักงานคนหนึ่ง (ไม่ส่งจริง)</summary>
    public async Task<string> PreviewAsync(string empCode, string publicUrl, int days, CancellationToken ct)
    {
        var e = (await employees.ListAsync(new EmployeeQuery(empCode, null, null, null, null, null, 1, 50), ct))
                .FirstOrDefault(x => x.EmpCode == empCode) ?? throw new AppException("ไม่พบพนักงาน", 404);
        var ev = PickEvent(await events.ListAsync(null, ct), e.Site);
        return LinkMail.Build(e, ev, BuildLink(e.EmpCode, publicUrl, days), DateTime.Today.AddDays(days));
    }

    /// <summary>ส่งลิงก์ส่วนตัวให้ทุกคนในฝั่งที่เลือกที่มีอีเมล คืนจำนวนที่ส่งสำเร็จ/ล้มเหลว</summary>
    public async Task<(int Sent, int Failed, int NoEmail)> SendAsync(string site, string? empCode, string publicUrl, int days, CancellationToken ct)
    {
        if (!mail.IsConfigured) throw new AppException("ยังไม่ได้ตั้งค่าการส่งอีเมล (Graph) ใน appsettings");
        var rows = await employees.ListAsync(new EmployeeQuery(empCode, empCode is null ? site : null, null, null, null, true, 1, 5000), ct);
        if (empCode is not null) rows = rows.Where(x => x.EmpCode == empCode).ToList();
        var allEvents = await events.ListAsync(null, ct);
        var expires = DateTime.Today.AddDays(days);

        var targets = rows.Where(x => !string.IsNullOrWhiteSpace(x.Email)).ToList();
        int sent = 0, failed = 0, noEmail = rows.Count - targets.Count;
        string? lastError = null;

        // ส่งพร้อมกันไม่เกิน 4 ฉบับ (ตามข้อจำกัดของ Graph ต่อกล่องเมล)
        await Parallel.ForEachAsync(targets, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = ct }, async (e, token) =>
        {
            var ev = PickEvent(allEvents, e.Site);
            var html = LinkMail.Build(e, ev, BuildLink(e.EmpCode, publicUrl, days), expires);
            try { await mail.SendAsync(e.Email!.Trim(), LinkMail.Subject(ev), html, token); Interlocked.Increment(ref sent); }
            catch (Exception ex) when (!token.IsCancellationRequested) { Interlocked.Increment(ref failed); lastError = ex.Message; }
        });
        if (failed > 0 && sent == 0) throw new AppException($"ส่งอีเมลไม่สำเร็จ: {lastError}");
        return (sent, failed, noEmail);
    }

    /// <summary>งานของฝั่งนั้น: ปีล่าสุดที่ยังไม่ปิด ถ้าไม่มีใช้ปีล่าสุด</summary>
    public static EventDto? PickEvent(IReadOnlyList<EventDto> all, string? site) =>
        all.Where(x => x.Site == site).OrderBy(x => x.Status == "CLOSED").ThenByDescending(x => x.EventYear).ThenByDescending(x => x.EventId).FirstOrDefault();
}
