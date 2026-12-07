using System.Net;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;

namespace NewYear.Core.Features.Auth;

/// <summary>
/// อีเมลบัตรเข้างาน (ลิงก์ส่วนตัว) เขียนแบบตาราง + inline style เพื่อให้ Outlook / Gmail / มือถือแสดงเหมือนกัน
/// สี: ฟ้า #1e7be6, น้ำเงิน #174a8c, ฟ้าอ่อน #4cb4f5, เหลือง #ffc83d (ตรงกับธีมของหน้าเว็บ)
/// </summary>
public static class LinkMail
{
    private static readonly string[] Months = ["มกราคม", "กุมภาพันธ์", "มีนาคม", "เมษายน", "พฤษภาคม", "มิถุนายน", "กรกฎาคม", "สิงหาคม", "กันยายน", "ตุลาคม", "พฤศจิกายน", "ธันวาคม"];
    private static readonly string[] MonthsShort = ["ม.ค.", "ก.พ.", "มี.ค.", "เม.ย.", "พ.ค.", "มิ.ย.", "ก.ค.", "ส.ค.", "ก.ย.", "ต.ค.", "พ.ย.", "ธ.ค."];
    private static readonly string[] Weekdays = ["อาทิตย์", "จันทร์", "อังคาร", "พุธ", "พฤหัสบดี", "ศุกร์", "เสาร์"];

    private const string Font = "'Sarabun','Leelawadee UI','Leelawadee','Tahoma',sans-serif";

    public static string SiteText(string? site) => site switch { "FAC" => "โรงงาน", "HQ" => "สำนักงานใหญ่", _ => "-" };

    public static string Subject(EventDto? ev) =>
        ev is null ? "บัตรเข้างานปีใหม่ของคุณ" : $"บัตรเข้างานของคุณ: {ev.EventName}";

    public static string Build(EmployeeRow e, EventDto? ev, string link, DateTime expires)
    {
        static string H(string? s) => WebUtility.HtmlEncode(s ?? "");
        var name = H(e.FullName);
        var title = H(ev?.EventName ?? "งานปีใหม่ I.P. One");
        var site = H(SiteText(e.Site ?? ev?.Site));
        var href = H(link);
        var until = $"{expires.Day} {MonthsShort[expires.Month - 1]} {expires.Year + 543}";

        // ต้นขั้วบัตร: วันงาน
        string stub;
        if (ev?.EventDate is DateTime d)
        {
            stub = $"""
                <div style="font-size:13px;color:#a07400;font-weight:700">วัน{Weekdays[(int)d.DayOfWeek]}</div>
                <div style="font-size:48px;line-height:1.05;font-weight:800;color:#174a8c;margin:2px 0">{d.Day}</div>
                <div style="font-size:14px;color:#1b2b45;font-weight:700">{Months[d.Month - 1]}</div>
                <div style="font-size:13px;color:#7a6a3a">{d.Year + 543}</div>
                """;
        }
        else
        {
            stub = """
                <div style="font-size:13px;color:#a07400;font-weight:700">วันงาน</div>
                <div style="font-size:16px;line-height:1.4;font-weight:800;color:#174a8c;margin-top:6px">รอประกาศ</div>
                """;
        }
        var venue = string.IsNullOrWhiteSpace(ev?.Venue) ? "" : $"""
            <tr><td style="padding-top:10px;font-size:13px;color:#7a8aa5">สถานที่</td></tr>
            <tr><td style="font-size:15px;color:#1b2b45;font-weight:600">{H(ev!.Venue)}</td></tr>
            """;

        var dept = string.IsNullOrWhiteSpace(e.Department) ? "-" : H(e.Department);

        return $$"""
<!DOCTYPE html>
<html lang="th">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta name="color-scheme" content="light">
<meta name="supported-color-schemes" content="light">
<title>{{title}}</title>
<style>
  @media (max-width:620px) {
    .card { width:100% !important; }
    .px { padding-left:22px !important; padding-right:22px !important; }
    .hero h1 { font-size:26px !important; }
    .stack { display:block !important; width:100% !important; box-sizing:border-box; }
    .stub { border-left:0 !important; border-top:2px dashed #f0cf7a !important; border-radius:0 0 18px 18px !important; }
    .step { padding:0 0 14px 0 !important; }
  }
</style>
</head>
<body style="margin:0;padding:0;background:#eef5ff;-webkit-text-size-adjust:100%">
<div style="display:none;max-height:0;overflow:hidden;opacity:0;color:#eef5ff">สวัสดีคุณ {{name}} เปิดลิงก์นี้บนมือถือเพื่อแสดง QR ลงทะเบียน รับของขวัญ และดูผลรางวัล</div>
<table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background:#eef5ff">
<tr><td align="center" style="padding:28px 12px 36px">
<table role="presentation" class="card" width="600" cellpadding="0" cellspacing="0" border="0" style="width:600px;max-width:600px;font-family:{{Font}}">

  <!-- แบรนด์ -->
  <tr><td style="padding:0 6px 14px">
    <table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr>
      <td width="34" height="34" align="center" valign="middle" style="width:34px;height:34px;background:#1e7be6;border-radius:10px;color:#ffffff;font-weight:800;font-size:13px;font-family:{{Font}}">IP1</td>
      <td style="padding-left:10px;font-size:14px;font-weight:700;color:#174a8c;font-family:{{Font}}">I.P. One <span style="color:#7a8aa5;font-weight:400">ระบบลงทะเบียนงานปีใหม่</span></td>
    </tr></table>
  </td></tr>

  <!-- ส่วนหัว -->
  <tr><td class="hero px" bgcolor="#1e7be6" style="background:#1e7be6;background-image:linear-gradient(135deg,#4cb4f5 0%,#1e7be6 52%,#174a8c 100%);border-radius:24px 24px 0 0;padding:34px 36px 30px">
    <table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr>
      <td style="background:#ffc83d;border-radius:999px;padding:5px 14px;font-size:13px;font-weight:800;color:#3d2a00;font-family:{{Font}}">บัตรเข้างาน · {{site}}</td>
    </tr></table>
    <h1 style="margin:16px 0 8px;font-size:30px;line-height:1.3;font-weight:800;color:#ffffff;font-family:{{Font}}">{{title}}</h1>
    <p style="margin:0;font-size:16px;line-height:1.65;color:#e3f0ff;font-family:{{Font}}">สวัสดีคุณ {{name}} ลิงก์ในอีเมลนี้คือบัตรเข้างานส่วนตัวของคุณ เปิดบนมือถือแล้วแสดง QR ที่จุดลงทะเบียนได้เลย</p>
  </td></tr>

  <!-- เนื้อหา -->
  <tr><td class="px" bgcolor="#ffffff" style="background:#ffffff;border-radius:0 0 24px 24px;padding:30px 36px 32px">

    <!-- บัตร -->
    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="border:1px solid #dbe6f4;border-radius:18px;border-collapse:separate">
      <tr>
        <td class="stack" valign="top" style="padding:20px 22px">
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="font-family:{{Font}}">
            <tr><td style="font-size:13px;color:#7a8aa5">ชื่อ-นามสกุล</td></tr>
            <tr><td style="font-size:19px;line-height:1.4;color:#1b2b45;font-weight:800">{{name}}</td></tr>
            <tr><td style="padding-top:12px">
              <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="font-family:{{Font}}"><tr>
                <td style="padding-right:26px">
                  <div style="font-size:13px;color:#7a8aa5">รหัสพนักงาน</div>
                  <div style="font-size:15px;color:#1b2b45;font-weight:700;letter-spacing:.5px">{{H(e.EmpCode)}}</div>
                </td>
                <td>
                  <div style="font-size:13px;color:#7a8aa5">แผนก</div>
                  <div style="font-size:15px;color:#1b2b45;font-weight:600">{{dept}}</div>
                </td>
              </tr></table>
            </td></tr>
            {{venue}}
          </table>
        </td>
        <td class="stack stub" width="150" align="center" valign="middle" bgcolor="#fff6d9" style="width:150px;background:#fff6d9;border-left:2px dashed #f0cf7a;border-radius:0 18px 18px 0;padding:18px 12px;font-family:{{Font}}">
          {{stub}}
        </td>
      </tr>
    </table>

    <!-- ปุ่ม -->
    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-top:28px">
      <tr><td align="center">
        <table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr>
          <td align="center" bgcolor="#1e7be6" style="border-radius:999px;background:#1e7be6;box-shadow:0 10px 22px -10px rgba(30,123,230,.9)">
            <a href="{{href}}" target="_blank" style="display:inline-block;padding:16px 42px;font-size:17px;font-weight:800;color:#ffffff;text-decoration:none;border-radius:999px;font-family:{{Font}}">เปิดบัตรเข้างานของฉัน</a>
          </td>
        </tr></table>
      </td></tr>
      <tr><td align="center" style="padding-top:12px;font-size:13.5px;color:#7a8aa5;font-family:{{Font}}">ไม่ต้องใส่รหัสผ่าน · ใช้ได้ถึง {{until}}</td></tr>
    </table>

    <!-- ขั้นตอนในวันงาน -->
    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-top:30px;border-top:1px dashed #dbe6f4">
      <tr><td style="padding:22px 0 14px;font-size:15px;font-weight:800;color:#174a8c;font-family:{{Font}}">ในวันงาน</td></tr>
      <tr><td>
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="font-family:{{Font}}"><tr>
          <td class="stack step" width="33%" valign="top" style="padding-right:12px">
            <div style="width:30px;height:30px;line-height:30px;text-align:center;border-radius:10px;background:#ffc83d;color:#3d2a00;font-weight:800;font-size:15px">1</div>
            <div style="margin-top:8px;font-size:15px;font-weight:700;color:#1b2b45">เปิดบัตรบนมือถือ</div>
            <div style="font-size:13.5px;line-height:1.55;color:#5b6b85">กดปุ่มด้านบน QR ประจำตัวจะขึ้นทันที</div>
          </td>
          <td class="stack step" width="33%" valign="top" style="padding:0 6px">
            <div style="width:30px;height:30px;line-height:30px;text-align:center;border-radius:10px;background:#ffc83d;color:#3d2a00;font-weight:800;font-size:15px">2</div>
            <div style="margin-top:8px;font-size:15px;font-weight:700;color:#1b2b45">ให้เจ้าหน้าที่สแกน</div>
            <div style="font-size:13.5px;line-height:1.55;color:#5b6b85">ที่จุดลงทะเบียน แล้วรับของขวัญได้เลย</div>
          </td>
          <td class="stack step" width="33%" valign="top" style="padding-left:12px">
            <div style="width:30px;height:30px;line-height:30px;text-align:center;border-radius:10px;background:#ffc83d;color:#3d2a00;font-weight:800;font-size:15px">3</div>
            <div style="margin-top:8px;font-size:15px;font-weight:700;color:#1b2b45">ลุ้นรางวัล</div>
            <div style="font-size:13.5px;line-height:1.55;color:#5b6b85">ถ้าถูกรางวัล จะเห็นในหน้าเดียวกันนี้</div>
          </td>
        </tr></table>
      </td></tr>
    </table>

    <!-- ลิงก์สำรอง -->
    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-top:22px">
      <tr><td style="background:#f3f8ff;border-radius:14px;padding:14px 16px;font-family:{{Font}}">
        <div style="font-size:13px;color:#5b6b85">กดปุ่มไม่ได้? คัดลอกลิงก์นี้ไปเปิดในเบราว์เซอร์</div>
        <div style="margin-top:4px;font-size:12.5px;line-height:1.5;word-break:break-all"><a href="{{href}}" style="color:#1e7be6;text-decoration:underline">{{href}}</a></div>
      </td></tr>
    </table>
  </td></tr>

  <!-- ท้ายอีเมล -->
  <tr><td align="center" style="padding:20px 24px 0;font-size:12.5px;line-height:1.7;color:#7a8aa5;font-family:{{Font}}">
    ลิงก์นี้เป็นของคุณ {{name}} คนเดียว กรุณาอย่าส่งต่อให้ผู้อื่น<br>
    อีเมลนี้ส่งอัตโนมัติจากระบบลงทะเบียนงานปีใหม่ I.P. One ไม่ต้องตอบกลับ
  </td></tr>
</table>
</td></tr>
</table>
</body>
</html>
""";
    }
}
