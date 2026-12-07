namespace NewYear.Core.Common;

public sealed record ApiResponse<T>(bool Success, T? Data, string? Message = null, object? Errors = null);

public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(T data, string? message = null) => new(true, data, message);
    public static ApiResponse<object> Fail(string message, object? errors = null) => new(false, null, message, errors);
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed class AppException(string message, int statusCode = 400) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public static class Roles
{
    public const string Employee = "EMP";
    public const string Staff = "STAFF";
    public const string Admin = "ADMIN";
}

public static class Sites
{
    public const string Factory = "FAC";
    public const string HeadOffice = "HQ";
    public const string None = "NONE";
    public static readonly string[] All = [Factory, HeadOffice, None];
}

/// <summary>ส่งข้อมูลเรียลไทม์ไปทุกจอที่เปิดงานนั้นอยู่ (ทำใน Api ด้วย SignalR)</summary>
public interface IRealtime
{
    Task SendAsync(int eventId, string type, object payload);
}

/// <summary>ผู้ใช้ปัจจุบัน (อ่านจาก JWT)</summary>
public sealed record CurrentUser(string UserName, string? EmpCode, string FullName, IReadOnlyList<string> Roles);
