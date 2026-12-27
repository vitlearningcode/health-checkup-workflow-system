using System.Globalization;
using ClosedXML.Excel;
using Ksk.Modules.HealthCheck.Application.Corporate.Abstractions;
using Ksk.Modules.HealthCheck.Domain.Ksk;

namespace Ksk.Modules.HealthCheck.Infrastructure.Excel;

internal sealed class ClosedXmlCorporateBatchExcelService : ICorporateBatchExcelService
{
    private static readonly string[] DateFormats =
    [
        "dd/MM/yyyy",
        "d/M/yyyy",
        "dd-MM-yyyy",
        "d-M-yyyy",
        "yyyy-MM-dd",
        "MM/dd/yyyy"
    ];

    public byte[] GenerateImportTemplate()
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("DanhSachNhanSu");

        string[] headers =
        [
            "Số CCCD (12 số)*",
            "Họ và tên*",
            "Ngày sinh (dd/MM/yyyy)*",
            "Giới tính (MALE/FEMALE)*",
            "Số điện thoại",
            "Tỉnh/Thành phố*",
            "Xã/Phường*",
            "Địa chỉ chi tiết",
            "Nghề nghiệp / Bộ phận"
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

        ws.Row(1).Height = 26;

        // Keep CCCD and phone columns formatted as text so leading zeros are never stripped.
        ws.Column(1).Style.NumberFormat.Format = "@";
        ws.Column(5).Style.NumberFormat.Format = "@";

        // Add 2 illustrative sample rows matching Mẫu 03 format.
        ws.Cell(2, 1).Value = "089195001122";
        ws.Cell(2, 2).Value = "Nguyễn Văn An";
        ws.Cell(2, 3).Value = "15/05/1995";
        ws.Cell(2, 4).Value = "MALE";
        ws.Cell(2, 5).Value = "0912345678";
        ws.Cell(2, 6).Value = "Tỉnh An Giang";
        ws.Cell(2, 7).Value = "Phường Mỹ Bình";
        ws.Cell(2, 8).Value = "12 Đường Tôn Đức Thắng";
        ws.Cell(2, 9).Value = "Kỹ sư vận hành";

        ws.Cell(3, 1).Value = "089198002233";
        ws.Cell(3, 2).Value = "Lê Thị Bích";
        ws.Cell(3, 3).Value = "20/10/1998";
        ws.Cell(3, 4).Value = "FEMALE";
        ws.Cell(3, 5).Value = "0987654321";
        ws.Cell(3, 6).Value = "Tỉnh An Giang";
        ws.Cell(3, 7).Value = "Phường Mỹ Quý";
        ws.Cell(3, 8).Value = "45 Đường Thoại Ngọc Hầu";
        ws.Cell(3, 9).Value = "Nhân viên QC";

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public IReadOnlyList<ParsedCorporateExcelRow> ParseEmployeeSheet(Stream xlsxStream)
    {
        using var workbook = new XLWorkbook(xlsxStream);
        var ws = workbook.Worksheets.FirstOrDefault()
            ?? throw new InvalidDataException("Tệp Excel không chứa trang tính (worksheet) nào.");

        const int maxImportRows = 5000;
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow <= 1)
        {
            return [];
        }

        if (lastRow - 1 > maxImportRows)
        {
            throw new InvalidDataException(
                $"Tệp Excel vượt quá giới hạn tối đa {maxImportRows:N0} dòng nhân sự cho mỗi lần nhập.");
        }

        var rows = new List<ParsedCorporateExcelRow>();
        var logicalRowNumber = 0;

        for (var r = 2; r <= lastRow; r++)
        {
            if (logicalRowNumber >= maxImportRows)
            {
                throw new InvalidDataException(
                    $"Tệp Excel vượt quá giới hạn tối đa {maxImportRows:N0} dòng nhân sự cho mỗi lần nhập.");
            }
            var citizenId = ReadTextCell(ws.Cell(r, 1));
            var fullName = ReadTextCell(ws.Cell(r, 2));
            var dobCell = ws.Cell(r, 3);
            var dobRaw = ReadTextCell(dobCell);
            var genderRaw = ReadTextCell(ws.Cell(r, 4));
            var phone = ReadTextCell(ws.Cell(r, 5));
            var province = ReadTextCell(ws.Cell(r, 6));
            var ward = ReadTextCell(ws.Cell(r, 7));
            var street = ReadTextCell(ws.Cell(r, 8));
            var occupation = ReadTextCell(ws.Cell(r, 9));

            if (string.IsNullOrWhiteSpace(citizenId) &&
                string.IsNullOrWhiteSpace(fullName) &&
                string.IsNullOrWhiteSpace(dobRaw) &&
                string.IsNullOrWhiteSpace(genderRaw) &&
                string.IsNullOrWhiteSpace(phone) &&
                string.IsNullOrWhiteSpace(province) &&
                string.IsNullOrWhiteSpace(ward))
            {
                continue;
            }

            logicalRowNumber++;
            var parsedDob = TryParseDateOnly(dobCell, dobRaw);
            var normalizedGender = NormalizeGender(genderRaw);

            rows.Add(new ParsedCorporateExcelRow(
                RowNumber: logicalRowNumber,
                CitizenId: citizenId,
                FullName: fullName,
                DateOfBirthRaw: dobRaw,
                DateOfBirth: parsedDob,
                GenderRaw: genderRaw,
                NormalizedGender: normalizedGender,
                PhoneNumber: phone,
                CurrentProvince: province,
                CurrentWard: ward,
                CurrentStreetAddress: street,
                Occupation: occupation));
        }

        return rows;
    }

    public byte[] GenerateErrorReport(
        string contractCode,
        IReadOnlyList<BatchImportErrorReportRow> errorRows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("DongLoiImport");

        ws.Cell(1, 1).Value = $"Báo cáo dòng lỗi / trùng lặp — Hợp đồng {contractCode}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 12;

        string[] headers =
        [
            "STT Dòng",
            "Số CCCD",
            "Họ và tên",
            "Ngày sinh",
            "Giới tính",
            "Số điện thoại",
            "Tỉnh/Thành phố",
            "Xã/Phường",
            "Địa chỉ chi tiết",
            "Nghề nghiệp / Bộ phận",
            "Trạng thái",
            "Chi tiết lỗi"
        ];

        for (var col = 1; col <= headers.Length; col++)
        {
            var cell = ws.Cell(3, col);
            cell.Value = headers[col - 1];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#991B1B");
        }

        ws.Column(2).Style.NumberFormat.Format = "@";
        ws.Column(6).Style.NumberFormat.Format = "@";

        for (var i = 0; i < errorRows.Count; i++)
        {
            var rowIdx = i + 4;
            var item = errorRows[i];

            ws.Cell(rowIdx, 1).Value = item.RowNumber;
            ws.Cell(rowIdx, 2).Value = item.CitizenId ?? string.Empty;
            ws.Cell(rowIdx, 3).Value = item.FullName ?? string.Empty;
            ws.Cell(rowIdx, 4).Value = item.DateOfBirthRaw ?? string.Empty;
            ws.Cell(rowIdx, 5).Value = item.GenderRaw ?? string.Empty;
            ws.Cell(rowIdx, 6).Value = item.PhoneNumber ?? string.Empty;
            ws.Cell(rowIdx, 7).Value = item.CurrentProvince ?? string.Empty;
            ws.Cell(rowIdx, 8).Value = item.CurrentWard ?? string.Empty;
            ws.Cell(rowIdx, 9).Value = item.CurrentStreetAddress ?? string.Empty;
            ws.Cell(rowIdx, 10).Value = item.Occupation ?? string.Empty;
            ws.Cell(rowIdx, 11).Value = item.Status;
            ws.Cell(rowIdx, 12).Value = item.ErrorMessages;

            var bgColor = item.Status == BatchImportRowStatuses.SkippedDuplicate
                ? XLColor.FromHtml("#FEF3C7")
                : XLColor.FromHtml("#FEE2E2");
            ws.Range(rowIdx, 1, rowIdx, 12).Style.Fill.BackgroundColor = bgColor;
        }

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static string? ReadTextCell(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        if (cell.DataType == XLDataType.DateTime && cell.TryGetValue<DateTime>(out var dt))
        {
            return dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        var raw = cell.GetString();
        return string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
    }

    private static DateOnly? TryParseDateOnly(IXLCell cell, string? rawText)
    {
        if (cell.DataType == XLDataType.DateTime && cell.TryGetValue<DateTime>(out var dt))
        {
            return DateOnly.FromDateTime(dt);
        }

        if (string.IsNullOrWhiteSpace(rawText))
        {
            return null;
        }

        var trimmed = rawText.Trim();
        if (DateOnly.TryParseExact(trimmed, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
        {
            return exact;
        }

        if (double.TryParse(trimmed, NumberStyles.Any, CultureInfo.InvariantCulture, out var oaDate) &&
            oaDate > 1 && oaDate < 2958465)
        {
            return DateOnly.FromDateTime(DateTime.FromOADate(oaDate));
        }

        return null;
    }

    private static string? NormalizeGender(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return raw.Trim().ToUpperInvariant() switch
        {
            "MALE" or "M" or "NAM" => PatientGenders.Male,
            "FEMALE" or "F" or "NỮ" or "NU" => PatientGenders.Female,
            _ => null
        };
    }
}
