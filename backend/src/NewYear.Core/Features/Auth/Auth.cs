using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using NewYear.Core.Common;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;
using NewYear.Core.Features.Qr;

namespace NewYear.Core.Features.Auth;

/// <summary>Username = รหัสพนักงาน, Password = เลขบัตรประชาชน 13 หลัก หรือเบอร์โทรศัพท์</summary>
public sealed record LoginRequest([Required] string Username, [Required] string Password);
public sealed record LinkRequest([Required] string Token);
public sealed record DevLoginRequest([Required] string Username);

public sealed record AuthUser(string UserName, string? EmpCode, string FullName, string? Department, IReadOnlyList<string> Roles);
public sealed record LoginResult(string Token, AuthUser User);

/// <summary>แปลงเลขบัตรประชาชนเป็น HMAC (กุญแจลับอยู่ที่ API) ฐานข้อมูลไม่เคยเห็นเลขจริง</summary>
public interface ICitizenHasher
{
    byte[] Hash(string citizenId);
}

/// <summary>จำกัดการเดารหัสผ่าน: ผิดหลายครั้งติดกันจะถูกล็อกชั่วคราว</summary>
public interface ILoginThrottle
{
    /// <summary>คืนจำนวนนาทีที่ต้องรอ ถ้ายังถูกล็อกอยู่</summary>
    int? LockedMinutes(string key);
    void Fail(string key);
    void Reset(string key);
}

public interface ITokenService
{
    string Create(AuthUser user);
}

public interface IMailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string to, string subject, string html, CancellationToken ct);
}

/// <summary>ส่ง SMS (ThaiBulkSMS) คืนเครดิตคงเหลือถ้าผู้ให้บริการบอกมา</summary>
public interface ISmsSender
{
    bool IsConfigured { get; }
    Task<decimal?> SendAsync(string msisdn, string message, CancellationToken ct);
}

/// <summary>ข้อความ SMS บัตรเข้างาน: แม่แบบตั้งที่ Sms:Message ใช้ {link} และ {name} ได้</summary>
public static class SmsText
{
    // สั้นพอให้ข้อความภาษาไทยไม่เกิน 70 ตัว = 1 เครดิต (ลิงก์สั้นยาวราว 52 ตัว)
    public const string DefaultTemplate = "บัตรเข้างาน: {link}";

    public static string Build(string? template, string name, string link) =>
        (string.IsNullOrWhiteSpace(template) ? DefaultTemplate : template).Replace("{name}", name).Replace("{link}", link);

    /// <summary>จำนวนข้อความ (เครดิต) ต่อ 1 คน: อังกฤษล้วน 160/153 ตัวอักษร, มีภาษาไทย 70/67</summary>
    public static int Segments(string text)
    {
        var unicode = text.Any(c => c > 127);
        int single = unicode ? 70 : 160, multi = unicode ? 67 : 153;
        return text.Length <= single ? 1 : (int)Math.Ceiling(text.Length / (double)multi);
    }
}

public static class Channels
{
    public const string Email = "EMAIL";
    public const string Sms = "SMS";
    public static string Norm(string? c) => string.Equals(c, Sms, StringComparison.OrdinalIgnoreCase) ? Sms : Email;
}

public static class Identity
{
    public static string Digits(string? s) => new((s ?? "").Where(char.IsAsciiDigit).ToArray());

    /// <summary>เลขบัตรประชาชนไทย 13 หลัก ตรวจหลักสุดท้ายด้วย mod 11</summary>
    public static bool IsCitizenId(string digits)
    {
        if (digits.Length != 13) return false;
        var sum = 0;
        for (var i = 0; i < 12; i++) sum += (digits[i] - '0') * (13 - i);
        return (11 - sum % 11) % 10 == digits[12] - '0';
    }

    /// <summary>เบอร์มือถือเป็นรูปแบบ 0xxxxxxxxx (แปลง +66 / 66 ข้างหน้าเป็น 0)</summary>
    public static string Phone(string? s)
    {
        var d = Digits(s);
        if (d.StartsWith("66") && d.Length == 11) d = "0" + d[2..];
        if (d.Length == 9 && d[0] != '0') d = "0" + d;  // Excel ตัด 0 ข้างหน้า
        return d;
    }

    public static string EmpCode(string? s)
    {
        var t = (s ?? "").Trim();
        return t.Length is > 0 and < 6 && t.All(char.IsAsciiDigit) ? t.PadLeft(6, '0') : t.ToUpperInvariant();
    }
}

public sealed class AuthService(IEmployeeRepository employees, ITokenService tokens, IQrTokenService qr, ICitizenHasher citizen, ILoginThrottle throttle,
    NewYear.Core.Features.AppUser.IAppUserRepository appUsers, NewYear.Core.Features.AppUser.IPasswordHasher passwords)
{
    private const string Wrong = "รหัสพนักงานหรือรหัสผ่านไม่ถูกต้อง";

    public async Task<LoginResult> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        // บัญชีเจ้าหน้าที่ (ชื่อผู้ใช้ขึ้นต้นด้วยตัวอักษร) ตรวจกับรหัสผ่านของบัญชี ไม่เกี่ยวกับรายชื่อพนักงาน
        if (NewYear.Core.Features.AppUser.AppUserService.IsAccountName(r.Username))
        {
            var name = NewYear.Core.Features.AppUser.AppUserService.AccountName(r.Username);
            var akey = "login:" + name;
            if (throttle.LockedMinutes(akey) is { } aw)
                throw new AppException($"ใส่รหัสผิดหลายครั้ง กรุณารอ {aw} นาทีแล้วลองใหม่", 429);
            var a = await appUsers.AccountLoginAsync(name, ct);
            if (a is not null)
            {
                if (!passwords.Verify(r.Password, a.PasswordHash) || !a.IsActive)
                {
                    throttle.Fail(akey);
                    throw new AppException(Wrong, 401);
                }
                throttle.Reset(akey);
                var roles = a.Role == Roles.Admin ? new List<string> { Roles.Staff, Roles.Admin } : [Roles.Staff];
                var au = new AuthUser(a.UserName, null, a.FullName ?? a.UserName, null, roles);
                return new LoginResult(tokens.Create(au), au);
            }
        }

        var empCode = Identity.EmpCode(r.Username);
        var key = "login:" + empCode;
        if (throttle.LockedMinutes(key) is { } wait)
            throw new AppException($"ใส่รหัสผิดหลายครั้ง กรุณารอ {wait} นาทีแล้วลองใหม่", 429);

        var u = await employees.LoginAsync(empCode, ct);
        var pw = Identity.Digits(r.Password);
        var ok = u is not null && pw.Length >= 9 && (
            (pw.Length == 13 && u.CitizenHash is { Length: > 0 } h && CryptographicOperations.FixedTimeEquals(h, citizen.Hash(pw))) ||
            (!string.IsNullOrEmpty(u.Phone) && Identity.Phone(u.Phone) == Identity.Phone(pw)));
        if (!ok)
        {
            throttle.Fail(key);
            throw new AppException(Wrong, 401);
        }
        throttle.Reset(key);
        if (!u!.IsActive && u.Role is null) throw new AppException("บัญชีนี้ถูกปิดไม่ให้เข้าร่วมงาน กรุณาติดต่อ HR", 403);
        return Issue(u);
    }

    public async Task<LoginResult> LoginLinkAsync(LinkRequest r, CancellationToken ct)
    {
        var token = r.Token.Trim();
        // ลิงก์สั้นจาก SMS (…/s/{รหัส}) ค้นรหัสในฐานข้อมูล
        if (LinkService.IsShortCode(token))
        {
            var s = await employees.GetShortLinkAsync(token, ct) ?? throw new AppException("ลิงก์ไม่ถูกต้อง", 401);
            if (s.ExpiresAt < DateTime.Now) throw new AppException("ลิงก์หมดอายุแล้ว กรุณาเข้าสู่ระบบด้วยรหัสพนักงาน", 401);
            var su = await employees.LoginAsync(s.EmpCode, ct) ?? throw new AppException("ไม่พบข้อมูลพนักงาน", 403);
            su.Role = null;
            return Issue(su);
        }
        var t = qr.Read(token);
        if (t?.Kind != 'L') throw new AppException("ลิงก์ไม่ถูกต้อง", 401);
        if (t.Number < DateTimeOffset.UtcNow.ToUnixTimeSeconds()) throw new AppException("ลิงก์หมดอายุแล้ว กรุณาเข้าสู่ระบบด้วยรหัสพนักงาน", 401);
        var u = await employees.LoginAsync(t.Value, ct) ?? throw new AppException("ไม่พบข้อมูลพนักงาน", 403);
        // ลิงก์ส่วนตัวให้สิทธิ์แค่พนักงาน ไม่ให้สิทธิ์แอดมิน/staff
        u.Role = null;
        return Issue(u);
    }

    public async Task<LoginResult> LoginDevAsync(DevLoginRequest r, CancellationToken ct)
    {
        var u = await employees.LoginAsync(Identity.EmpCode(r.Username), ct) ?? throw new AppException("ไม่พบผู้ใช้", 404);
        return Issue(u);
    }

    private LoginResult Issue(LoginUser u)
    {
        var roles = new List<string> { Roles.Employee };
        if (u.Role == Roles.Admin) roles.AddRange([Roles.Staff, Roles.Admin]);
        else if (u.Role == Roles.Staff) roles.Add(Roles.Staff);

        var user = new AuthUser(u.EmpCode, u.EmpCode, u.FullName, u.Department, roles);
        return new LoginResult(tokens.Create(user), user);
    }
}

public sealed record MeResult(MeRow Profile, string PersonalQr, string PersonalBarcode, IReadOnlyList<MyDrawDto> Draws);

public sealed class MeService(IEmployeeRepository employees, DrawService draws, IQrTokenService qr)
{
    public async Task<MeResult> GetAsync(CurrentUser me, CancellationToken ct)
    {
        if (me.EmpCode is null) throw new AppException("บัญชีนี้ไม่ใช่พนักงาน", 404);
        var profile = await employees.MeAsync(me.EmpCode, ct) ?? throw new AppException("ไม่พบข้อมูลพนักงาน", 404);
        var list = await draws.MyAsync(me.EmpCode, ct);
        return new MeResult(profile, qr.PersonalToken(me.EmpCode), qr.PersonalBarcode(me.EmpCode), list);
    }
}

public sealed class LinkService(IEmployeeRepository employees, IEventRepository events, IQrTokenService qr, IMailSender mail, ISmsSender sms)
{
    public string BuildLink(string empCode, string publicUrl, int days) =>
        $"{publicUrl.TrimEnd('/')}/link?t={Uri.EscapeDataString(qr.MagicLinkToken(empCode, DateTimeOffset.UtcNow.AddDays(days)))}";

    // ตัวอักษรเล็ก + ตัวเลข ตัด l, o, 0, 1 ที่อ่านสับสน: 8 ตัว = 32^8 (~1 ล้านล้าน) เดาไม่ได้
    private const string CodeChars = "abcdefghijkmnpqrstuvwxyz23456789";
    public static bool IsShortCode(string s) => s.Length == 8 && s.All(CodeChars.Contains);

    public static string ShortUrl(string publicUrl, string code) => $"{publicUrl.TrimEnd('/')}/s/{code}";

    /// <summary>ลิงก์สั้นสำหรับ SMS: …/s/{รหัส 8 ตัว} เก็บรหัสในฐานข้อมูล ส่งซ้ำได้รหัสเดิม</summary>
    public async Task<string> BuildShortLinkAsync(string empCode, string publicUrl, int days, CancellationToken ct)
    {
        var code = new string(RandomNumberGenerator.GetItems<char>(CodeChars, 8));
        code = await employees.ShortLinkAsync(empCode, code, DateTime.Now.AddDays(days), ct);
        return ShortUrl(publicUrl, code);
    }

    public async Task<string> SmsMessageAsync(string? template, EmployeeRow e, string publicUrl, int days, CancellationToken ct) =>
        SmsText.Build(template, e.FullName, await BuildShortLinkAsync(e.EmpCode, publicUrl, days, ct));

    /// <summary>ส่งลิงก์ทาง SMS คนเดียว (ส่งทันที)</summary>
    public async Task<(string Phone, int Segments, decimal? Credit)> SendSmsAsync(string empCode, string? template, string publicUrl, int days, CancellationToken ct)
    {
        if (!sms.IsConfigured) throw new AppException("ยังไม่ได้ตั้งค่าการส่ง SMS (Sms) ใน appsettings");
        var e = (await employees.ListAsync(new EmployeeQuery(empCode, null, null, null, null, null, 1, 50), ct))
                .FirstOrDefault(x => x.EmpCode == empCode) ?? throw new AppException("ไม่พบพนักงาน", 404);
        if (string.IsNullOrWhiteSpace(e.Phone)) throw new AppException("พนักงานคนนี้ไม่มีเบอร์โทรในระบบ");
        var text = await SmsMessageAsync(template, e, publicUrl, days, ct);
        try { return (e.Phone, SmsText.Segments(text), await sms.SendAsync(e.Phone, text, ct)); }
        catch (Exception ex) when (ex is not AppException && !ct.IsCancellationRequested) { throw new AppException($"ส่ง SMS ไม่สำเร็จ: {ex.Message}"); }
    }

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
