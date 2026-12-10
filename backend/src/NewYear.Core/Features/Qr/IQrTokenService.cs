namespace NewYear.Core.Features.Qr;

/// <summary>
/// สร้าง/ตรวจ token ที่อยู่ใน QR และลิงก์ส่วนตัว (เซ็นด้วย HMAC ปลอมไม่ได้)
/// P = QR ประจำตัว, C = QR รับรางวัล, R = QR หน้างานแบบหมุนเวียน, L = ลิงก์ส่วนตัวทางอีเมล
/// </summary>
public interface IQrTokenService
{
    string PersonalToken(string empCode);
    /// <summary>
    /// บาร์โค้ดประจำตัว (Code 128) สำหรับเครื่องสแกนที่อ่าน QR ไม่ได้: รหัสพนักงาน + ลายเซ็นตัวเลข 10 หลัก
    /// เช่น 0037961234567890 (รหัสที่มีตัวอักษรจะคั่นด้วย -) อ่านกลับด้วย Read ได้ชนิด P เหมือน QR ประจำตัว
    /// </summary>
    string PersonalBarcode(string empCode);
    string ClaimToken(int drawId);
    string RotatingToken(int eventId, DateTimeOffset now);
    string MagicLinkToken(string empCode, DateTimeOffset expires);
    /// <summary>ลิงก์ส่วนตัวแบบสั้นสำหรับ SMS (อ่านกลับได้เป็นชนิด L เหมือนลิงก์อีเมล)</summary>
    string ShortLinkToken(string empCode, DateTimeOffset expires);

    QrToken? Read(string? token);
    int RotateSeconds { get; }
}

public sealed record QrToken(char Kind, string Value, long Number);
