using ClosedXML.Excel;
using Ksk.Modules.HealthCheck.Application.Reporting.Excel;

namespace Ksk.Modules.HealthCheck.Infrastructure.Excel;

internal sealed class ClosedXmlCorporateSummaryExcelService : ICorporateSummaryExcelService
{
    public byte[] GenerateSummaryReport(CorporateSummaryReportModel model)
    {
        using var workbook = new XLWorkbook();

        BuildSummarySheet(workbook, model);
        BuildEmployeeResultsSheet(workbook, model);

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildSummarySheet(XLWorkbook workbook, CorporateSummaryReportModel model)
    {
        var ws = workbook.Worksheets.Add("Tong_Hop");

        ws.Cell(1, 1).Value = "BÁO CÁO TỔNG HỢP KẾT QUẢ KHÁM SỨC KHỎE ĐOÀN";
        ws.Range(1, 1, 1, 4).Merge();
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#0F172A");

        var infoRows = new (string Label, string Value)[]
        {
            ("Mã hợp đồng", model.ContractCode),
            ("Tên doanh nghiệp", model.CompanyName),
            ("Mã số thuế", model.TaxCode),
            ("Người liên hệ", $"{model.ContactPerson} ({model.ContactPhone})"),
            ("Thời hạn hợp đồng", $"{model.StartDate:dd/MM/yyyy} - {model.EndDate:dd/MM/yyyy}")
        };

        for (var i = 0; i < infoRows.Length; i++)
        {
            ws.Cell(3 + i, 1).Value = infoRows[i].Label;
            ws.Cell(3 + i, 1).Style.Font.Bold = true;
            ws.Cell(3 + i, 2).Value = infoRows[i].Value;
            ws.Range(3 + i, 2, 3 + i, 4).Merge();
        }

        ws.Cell(9, 1).Value = "Chỉ tiêu tiến độ";
        ws.Cell(9, 2).Value = "Số lượng";
        ws.Range(9, 1, 9, 2).Style.Font.Bold = true;
        ws.Range(9, 1, 9, 2).Style.Font.FontColor = XLColor.White;
        ws.Range(9, 1, 9, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");

        var funnelRows = new (string Label, int Count)[]
        {
            ("Số lượng dự kiến theo hợp đồng", model.ExpectedHeadcount),
            ("Đã import / tiếp nhận hồ sơ", model.TotalImportedCases),
            ("Đã check-in ngày khám", model.CheckedInCount),
            ("Đang khám / chờ kết luận", model.InProgressCount),
            ("Đã kết luận (CONCLUDED_LOCKED)", model.ConcludedCount),
            ("Đã hủy (CANCELLED)", model.CancelledCount)
        };

        for (var i = 0; i < funnelRows.Length; i++)
        {
            ws.Cell(10 + i, 1).Value = funnelRows[i].Label;
            ws.Cell(10 + i, 2).Value = funnelRows[i].Count;
        }

        ws.Cell(9, 3).Value = "Phân loại sức khỏe";
        ws.Cell(9, 4).Value = "Số lượng";
        ws.Range(9, 3, 9, 4).Style.Font.Bold = true;
        ws.Range(9, 3, 9, 4).Style.Font.FontColor = XLColor.White;
        ws.Range(9, 3, 9, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");

        var classLabels = new[] { "Loại I", "Loại II", "Loại III", "Loại IV", "Loại V" };
        for (var cls = 1; cls <= 5; cls++)
        {
            ws.Cell(9 + cls, 3).Value = classLabels[cls - 1];
            ws.Cell(9 + cls, 4).Value = model.ClassificationCounts.GetValueOrDefault(cls, 0);
        }

        ws.Columns().AdjustToContents();
    }

    private static void BuildEmployeeResultsSheet(XLWorkbook workbook, CorporateSummaryReportModel model)
    {
        var ws = workbook.Worksheets.Add("Danh_Sach_Ket_Qua");

        string[] headers =
        [
            "STT",
            "Mã hồ sơ",
            "CCCD",
            "Họ tên",
            "Giới tính",
            "Ngày sinh",
            "Trạng thái",
            "Phân loại sức khỏe",
            "Kết luận bệnh tật",
            "Ngày kết luận",
            "Số phiên bản"
        ];

        for (var col = 1; col <= headers.Length; col++)
        {
            var cell = ws.Cell(1, col);
            cell.Value = headers[col - 1];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F766E");
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        ws.Row(1).Height = 24;
        ws.Column(3).Style.NumberFormat.Format = "@";

        for (var i = 0; i < model.Employees.Count; i++)
        {
            var r = i + 2;
            var emp = model.Employees[i];

            ws.Cell(r, 1).Value = emp.Index;
            ws.Cell(r, 2).Value = emp.CaseCode;
            ws.Cell(r, 3).Value = emp.CitizenId;
            ws.Cell(r, 4).Value = emp.FullName;
            ws.Cell(r, 5).Value = emp.Gender;
            ws.Cell(r, 6).Value = emp.DateOfBirth.ToString("dd/MM/yyyy");
            ws.Cell(r, 7).Value = emp.Status;
            ws.Cell(r, 8).Value = emp.FinalClassification.HasValue ? $"Loại {emp.FinalClassification.Value}" : string.Empty;
            ws.Cell(r, 9).Value = emp.CurrentDiseasesSummary ?? string.Empty;
            ws.Cell(r, 10).Value = emp.ConcludedAt.HasValue
                ? emp.ConcludedAt.Value.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm")
                : string.Empty;
            ws.Cell(r, 11).Value = emp.VersionCount;
        }

        ws.Columns().AdjustToContents();
    }
}
