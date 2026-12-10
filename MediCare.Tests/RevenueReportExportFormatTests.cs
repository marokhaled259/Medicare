using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using MediCare.Services.DTOs.Reports;
using MediCare.Services.Implementations;
using Xunit;

namespace MediCare.Tests;

public class RevenueReportExportFormatTests
{
    private static RevenueReportDto Sample() => new()
    {
        FromDate = new DateOnly(2026, 1, 1), ToDate = new DateOnly(2026, 1, 31),
        TotalRevenue = 750m, CompletedAppointments = 2, AverageRevenuePerAppointment = 375m,
        RevenueByDoctor = new() { new DoctorRevenueDto { DoctorName = "=Test", CompletedAppointments = 2, TotalRevenue = 750m } }
    };

    [Fact]
    public void Excel_ProducesWorkbookWithNumericRevenueAndNoFormulas()
    {
        using var stream = new MemoryStream(RevenueReportExports.Excel(Sample()));
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
        Assert.NotNull(zip.GetEntry("xl/workbook.xml"));
        using var sheet = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        var xml = XDocument.Load(sheet);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        Assert.Contains(xml.Descendants(ns + "v"), v => v.Value == "750");
        Assert.Contains(xml.Descendants(ns + "t"), t => t.Value == "=Test");
        Assert.Empty(xml.Descendants(ns + "f"));
    }

    [Fact]
    public void Pdf_ProducesPdfHeader()
    {
        var bytes = RevenueReportExports.Pdf(Sample());
        Assert.True(bytes.Length > 5);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }
}
