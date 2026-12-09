using ClosedXML.Excel;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Employee;

namespace NewYear.Api.Excel;

/// <summary>สร้างไฟล์ Excel (.xlsx) ทุกแบบของระบบ: หัวตารางสีน้ำเงิน + ตัวกรอง + ตรึงแถวแรก</summary>
public static class ExcelReports
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly XLColor Navy = XLColor.FromHtml("#1E7BE6");
    private static readonly XLColor Ice = XLColor.FromHtml("#EEF6FF");
    private static readonly XLColor InputFill = XLColor.FromHtml("#FFF7DB");
    private static readonly XLColor Line = XLColor.FromHtml("#C9DBF7");

    private static readonly Dictionary<string, string> SiteTh = new() { ["FAC"] = "โรงงาน", ["HQ"] = "สำนักงานใหญ่", ["NONE"] = "ไม่เข้าร่วม" };
    private const string Unset = "ยังไม่จัด";
    private static string SiteName(string? s) => s != null && SiteTh.TryGetValue(s, out var t) ? t : Unset;

    // ---------- ไฟล์รายชื่อพนักงานสำหรับ HR ----------
    // คอลัมน์ต้องตรงกับที่หน้าเว็บอ่าน (frontend/src/utils/employeeImport.js)
    public static byte[] EmployeeTemplate(IReadOnlyList<EmployeeRow> emps)
    {
        using var wb = NewBook();
        var ws = wb.Worksheets.Add("พนักงาน");
        string[] head = ["รหัสพนักงาน", "ชื่อ-นามสกุล", "เลขบัตรประชาชน", "เบอร์โทร", "อีเมล", "ฝั่ง", "แผนก", "เลขบัตรในระบบ (4 ตัวท้าย)"];
        Header(ws, head);

        var r = 2;
        foreach (var e in emps)
        {
            ws.Cell(r, 1).Value = e.EmpCode;
            ws.Cell(r, 2).Value = e.FullName;
            Text(ws.Cell(r, 4), e.Phone);
            Text(ws.Cell(r, 5), e.Email);
            if (e.Site != null && SiteTh.TryGetValue(e.Site, out var st)) ws.Cell(r, 6).Value = st;
            Text(ws.Cell(r, 7), e.Department);
            if (e.CitizenLast4 != null) ws.Cell(r, 8).Value = "xxxxxxxxx" + e.CitizenLast4;
            r++;
        }
        var last = Math.Max(r - 1, 2) + 500;  // เผื่อแถวว่างให้เพิ่มคนใหม่
        foreach (var c in new[] { 1, 3, 4 }) ws.Column(c).Style.NumberFormat.Format = "@";

        ws.Range(2, 3, last, 3).Style.Fill.BackgroundColor = InputFill;
        var dv = ws.Range(2, 6, last, 6).CreateDataValidation();
        dv.List("\"โรงงาน,สำนักงานใหญ่,ไม่เข้าร่วม\"", true);
        dv.IgnoreBlanks = true;
        dv.ShowErrorMessage = true;
        dv.ErrorStyle = XLErrorStyle.Stop;
        dv.ErrorTitle = "ค่าไม่ถูกต้อง";
        dv.ErrorMessage = "เลือก: โรงงาน, สำนักงานใหญ่ หรือ ไม่เข้าร่วม";
        ws.Range(2, 8, last, 8).Style.Font.SetFontColor(XLColor.FromHtml("#94A3B8"));

        Finish(ws, head.Length, Math.Max(r - 1, 2), [13, 30, 18, 14, 28, 15, 22, 22]);
        EmployeeHelp(wb);
        ws.SetTabActive();
        return Save(wb);
    }

    private static void EmployeeHelp(XLWorkbook wb)
    {
        var ws = wb.Worksheets.Add("วิธีใช้");
        string[] lines =
        [
            "วิธีใช้ไฟล์รายชื่อพนักงาน",
            "",
            "1. ชีต \"พนักงาน\" มีรายชื่อที่อยู่ในระบบตอนนี้ เพิ่มคนใหม่ต่อท้ายได้เลย",
            "2. ต้องมี: รหัสพนักงาน, ชื่อ-นามสกุล และอย่างน้อยหนึ่งอย่างจาก เลขบัตรประชาชน / เบอร์โทร (พนักงานใช้เป็นรหัสผ่าน)",
            "3. ฝั่ง: เลือก โรงงาน / สำนักงานใหญ่ / ไม่เข้าร่วม จาก dropdown",
            "4. เลขบัตรประชาชน (ช่องสีเหลือง) ระบบไม่ได้เก็บเลขเต็มไว้ จึงว่างเสมอ",
            "     กรอกเฉพาะคนใหม่ หรือคนที่ต้องการแก้เลขบัตร  เว้นว่าง = ใช้เลขเดิมในระบบ",
            "     คอลัมน์สุดท้ายแสดง 4 ตัวท้ายของเลขที่อยู่ในระบบไว้ตรวจสอบ",
            "5. ช่องอื่นที่เว้นว่าง = คงค่าเดิมในระบบ",
            "6. บันทึกไฟล์ (.xlsx) แล้วกลับไปที่ระบบ เมนู พนักงาน > นำเข้าจากไฟล์",
            "",
            "ระบบตรวจทุกแถวก่อนบันทึก ถ้ามีแถวไหนผิด (เช่น เลขบัตรไม่ครบ 13 หลัก) จะไม่บันทึกเลยสักแถว และบอกว่าแถวไหนผิด",
            "ไฟล์นี้มีข้อมูลส่วนบุคคล เมื่อนำเข้าเสร็จแล้วควรลบทิ้ง"
        ];
        for (var i = 0; i < lines.Length; i++) Text(ws.Cell(i + 1, 1), lines[i]);
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Navy);
        ws.Column(1).Width = 110;
    }

    // ---------- รายชื่อ + เช็คอิน ----------
    public static byte[] Checkin(string title, IReadOnlyList<EmployeeRow> rows)
    {
        using var wb = NewBook();
        var ws = wb.Worksheets.Add("เช็คอิน");
        string[] head = ["รหัส", "ชื่อ-นามสกุล", "แผนก", "เบอร์โทร", "สถานะ", "เวลาเช็คอิน", "วิธี"];
        Header(ws, head);
        var r = 2;
        foreach (var e in rows)
        {
            ws.Cell(r, 1).Value = e.EmpCode;
            ws.Cell(r, 2).Value = e.FullName;
            Text(ws.Cell(r, 3), e.Department);
            Text(ws.Cell(r, 4), e.Phone);
            ws.Cell(r, 5).Value = e.CheckinAt != null ? "มาแล้ว" : "ยังไม่มา";
            if (e.CheckinAt is { } t) ws.Cell(r, 6).Value = t;
            Text(ws.Cell(r, 7), e.CheckinMethod switch { "SCAN" => "สแกน QR", "SELF" => "สแกนเอง", "MANUAL" => "ค้นชื่อ", _ => null });
            r++;
        }
        var last = Math.Max(r - 1, 2);
        ws.Column(1).Style.NumberFormat.Format = "@";
        ws.Column(6).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
        var status = ws.Range(2, 5, last, 5);
        status.AddConditionalFormat().WhenIsTrue("E2=\"มาแล้ว\"").Font.SetFontColor(XLColor.FromHtml("#15803D")).Font.SetBold();
        status.AddConditionalFormat().WhenIsTrue("E2=\"ยังไม่มา\"").Font.SetFontColor(XLColor.FromHtml("#94A3B8"));
        Finish(ws, head.Length, last, [11, 30, 24, 14, 12, 18, 12]);

        var sum = wb.Worksheets.Add("สรุป");
        sum.Cell(1, 1).Value = title;
        sum.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Navy);
        (string label, string formula)[] items =
        [
            ("ทั้งหมด", $"COUNTA('เช็คอิน'!A2:A{last})"),
            ("มาแล้ว", $"COUNTIF('เช็คอิน'!E2:E{last},\"มาแล้ว\")"),
            ("ยังไม่มา", $"COUNTIF('เช็คอิน'!E2:E{last},\"ยังไม่มา\")"),
            ("เปอร์เซ็นต์ที่มา", "IF(B3=0,0,B4/B3)")
        ];
        for (var i = 0; i < items.Length; i++)
        {
            sum.Cell(i + 3, 1).Value = items[i].label;
            sum.Cell(i + 3, 2).FormulaA1 = items[i].formula;
        }
        sum.Cell(6, 2).Style.NumberFormat.Format = "0.0%";
        sum.Range(3, 1, 6, 1).Style.Font.Bold = true;
        sum.Column(1).Width = 22;
        sum.Column(2).Width = 14;
        ws.SetTabActive();
        return Save(wb);
    }

    // ---------- ผู้ได้รับรางวัล ----------
    public static byte[] Draws(IEnumerable<DrawDto> rows)
    {
        using var wb = NewBook();
        var ws = wb.Worksheets.Add("รางวัล");
        string[] head = ["ประเภท", "รางวัล", "รหัส", "ชื่อ-นามสกุล", "แผนก", "สถานะ", "เวลาสุ่ม", "เวลารับ", "ผู้แจก", "เหตุผลยกเลิก"];
        Header(ws, head);
        var r = 2;
        foreach (var d in rows)
        {
            ws.Cell(r, 1).Value = d.PrizeType switch { "GIFT" => "ของขวัญ", "LUCKY" => "จับฉลาก", _ => "รางวัลใหญ่" };
            ws.Cell(r, 2).Value = d.PrizeName;
            ws.Cell(r, 3).Value = d.EmpCode;
            ws.Cell(r, 4).Value = d.FullName;
            Text(ws.Cell(r, 5), d.Department);
            ws.Cell(r, 6).Value = d.Status switch { "WON" => "รอรับ", "CLAIMED" => "รับแล้ว", _ => "ยกเลิก" };
            ws.Cell(r, 7).Value = d.DrawnAt;
            if (d.ClaimedAt is { } c) ws.Cell(r, 8).Value = c;
            Text(ws.Cell(r, 9), d.ClaimedBy);
            Text(ws.Cell(r, 10), d.VoidReason);
            r++;
        }
        var last = Math.Max(r - 1, 2);
        ws.Column(3).Style.NumberFormat.Format = "@";
        ws.Columns(7, 8).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
        var st = ws.Range(2, 6, last, 6);
        st.AddConditionalFormat().WhenIsTrue("F2=\"รับแล้ว\"").Font.SetFontColor(XLColor.FromHtml("#15803D")).Font.SetBold();
        st.AddConditionalFormat().WhenIsTrue("F2=\"รอรับ\"").Font.SetFontColor(XLColor.FromHtml("#C2410C")).Font.SetBold();
        st.AddConditionalFormat().WhenIsTrue("F2=\"ยกเลิก\"").Font.SetFontColor(XLColor.FromHtml("#94A3B8"));
        Finish(ws, head.Length, last, [12, 28, 10, 28, 22, 10, 17, 17, 14, 22]);
        return Save(wb);
    }

    // ---------- ส่วนกลาง ----------
    // ไม่เขียนค่าว่าง (เซลล์ว่างจริง อ่านกลับได้ทุกโปรแกรม)
    private static void Text(IXLCell cell, string? v) { if (!string.IsNullOrEmpty(v)) cell.Value = v; }

    private static XLWorkbook NewBook()
    {
        var wb = new XLWorkbook();
        wb.Style.Font.FontName = "Tahoma";
        wb.Style.Font.FontSize = 10;
        return wb;
    }

    private static void Header(IXLWorksheet ws, string[] head)
    {
        for (var c = 0; c < head.Length; c++) ws.Cell(1, c + 1).Value = head[c];
        StyleHeader(ws.Range(1, 1, 1, head.Length));
        ws.Row(1).Height = 24;
    }

    private static void StyleHeader(IXLRange r)
    {
        r.Style.Font.Bold = true;
        r.Style.Font.FontColor = XLColor.White;
        r.Style.Fill.BackgroundColor = Navy;
        r.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void Finish(IXLWorksheet ws, int cols, int last, int[] widths)
    {
        var body = ws.Range(2, 1, last, cols);
        body.Style.Border.BottomBorder = XLBorderStyleValues.Hair;
        body.Style.Border.BottomBorderColor = Line;
        ws.Range(1, 1, last, cols).SetAutoFilter();
        ws.SheetView.FreezeRows(1);
        for (var i = 0; i < widths.Length && i < cols; i++) ws.Column(i + 1).Width = widths[i];
    }

    private static byte[] Save(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
