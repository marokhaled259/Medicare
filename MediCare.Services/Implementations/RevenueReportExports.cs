using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using MediCare.Services.DTOs.Reports;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services.Implementations;

public static class RevenueReportExports
{
    private static IEnumerable<object[]> Rows(RevenueReportDto r)
    {
        yield return new object[] { "MediCare Revenue Report" };
        yield return new object[] { "Period", r.FromDate.ToString("yyyy-MM-dd"), r.ToDate.ToString("yyyy-MM-dd") };
        yield return new object[] { "Currency", r.Currency };
        yield return new object[] { "Doctor filter", r.DoctorId?.ToString() ?? "All", "Specialization filter", r.SpecializationId?.ToString() ?? "All" };
        yield return new object[] { "Completed appointments", r.CompletedAppointments };
        yield return new object[] { "Total revenue", r.TotalRevenue };
        yield return new object[] { "Average per appointment", r.AverageRevenuePerAppointment };
        yield return Array.Empty<object>();
        yield return new object[] { "By doctor", "Specialization", "Completed", "Revenue", "Average" };
        foreach (var d in r.RevenueByDoctor)
            yield return new object[] { d.DoctorName, d.SpecializationName, d.CompletedAppointments, d.TotalRevenue, d.AverageRevenuePerAppointment };
        yield return Array.Empty<object>();
        yield return new object[] { "By specialization", "Completed", "Revenue", "Average" };
        foreach (var s in r.RevenueBySpecialization)
            yield return new object[] { s.SpecializationName, s.CompletedAppointments, s.TotalRevenue, s.AverageRevenuePerAppointment };
        yield return Array.Empty<object>();
        yield return new object[] { "By day", "Completed", "Revenue", "Average" };
        foreach (var d in r.DailyRevenue)
            yield return new object[] { d.Date.ToString("yyyy-MM-dd"), d.CompletedAppointments, d.TotalRevenue, d.AverageRevenuePerAppointment };
    }

    public static byte[] Pdf(RevenueReportDto report)
    {
        // The project already uses the QuestPDF Community license for student work.
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(t => t.FontSize(10));
            page.Header().Text("MediCare | Revenue Report").FontSize(19).Bold();
            page.Content().PaddingVertical(12).Column(col =>
            {
                col.Spacing(5);
                foreach (var row in Rows(report).Skip(1))
                {
                    if (row.Length == 0) { col.Item().PaddingVertical(5).LineHorizontal(1); continue; }
                    col.Item().Text(string.Join("  |  ", row.Select(x => x is decimal d ?
                        d.ToString("N2", CultureInfo.InvariantCulture) : Convert.ToString(x, CultureInfo.InvariantCulture))));
                }
            });
            page.Footer().AlignCenter().Text(t => { t.Span("Page "); t.CurrentPageNumber(); });
        })).GeneratePdf();
    }

    // Standard Office Open XML workbook; no extra NuGet package. Strings are inline
    // strings (not formulas) and amounts/counts are stored as numeric cells.
    public static byte[] Excel(RevenueReportDto report)
    {
        XNamespace s = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        XNamespace p = "http://schemas.openxmlformats.org/package/2006/relationships";
        XNamespace c = "http://schemas.openxmlformats.org/package/2006/content-types";
        var sheetRows = new XElement(s + "sheetData");
        int rowNumber = 0;
        foreach (var row in Rows(report))
        {
            rowNumber++;
            var xmlRow = new XElement(s + "row", new XAttribute("r", rowNumber));
            for (int i = 0; i < row.Length; i++)
            {
                var cell = new XElement(s + "c", new XAttribute("r", $"{(char)('A' + i)}{rowNumber}"));
                if (row[i] is int or decimal)
                    cell.Add(new XElement(s + "v", Convert.ToString(row[i], CultureInfo.InvariantCulture)));
                else
                {
                    cell.Add(new XAttribute("t", "inlineStr"));
                    var value = Convert.ToString(row[i], CultureInfo.InvariantCulture) ?? "";
                    // XML 1.0 does not allow some control characters.
                    value = string.Concat(value.Where(ch => ch >= 32 || ch is '\t' or '\r' or '\n'));
                    cell.Add(new XElement(s + "is", new XElement(s + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), value)));
                }
                xmlRow.Add(cell);
            }
            sheetRows.Add(xmlRow);
        }
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            Write(zip, "[Content_Types].xml", new XElement(c + "Types",
                new XElement(c + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(c + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                new XElement(c + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                new XElement(c + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"))));
            Write(zip, "_rels/.rels", new XElement(p + "Relationships", Rel(p, "officeDocument", "xl/workbook.xml")));
            Write(zip, "xl/workbook.xml", new XElement(s + "workbook", new XAttribute(XNamespace.Xmlns + "r", r),
                new XElement(s + "sheets", new XElement(s + "sheet", new XAttribute("name", "Revenue"), new XAttribute("sheetId", 1), new XAttribute(r + "id", "rId1")))));
            Write(zip, "xl/_rels/workbook.xml.rels", new XElement(p + "Relationships", Rel(p, "worksheet", "worksheets/sheet1.xml")));
            Write(zip, "xl/worksheets/sheet1.xml", new XElement(s + "worksheet",
                new XElement(s + "cols", new XElement(s + "col", new XAttribute("min", 1), new XAttribute("max", 5), new XAttribute("width", 28), new XAttribute("customWidth", 1))), sheetRows));
        }
        return buffer.ToArray();
    }

    private static XElement Rel(XNamespace p, string type, string target) => new(p + "Relationship",
        new XAttribute("Id", "rId1"), new XAttribute("Type", $"http://schemas.openxmlformats.org/officeDocument/2006/relationships/{type}"), new XAttribute("Target", target));

    private static void Write(ZipArchive zip, string path, XElement xml)
    {
        using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
        writer.Write(xml.ToString(SaveOptions.DisableFormatting));
    }
}
