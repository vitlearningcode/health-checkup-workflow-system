using System.Text.Json;
using Ksk.SharedKernel.Results;

namespace Ksk.Modules.Diagnostics.Domain.Entities;

/// <summary>
/// Maps to <c>diagnostics.diagnostic_orders</c>.
/// Keeps <see cref="ExamCaseId"/>, <see cref="OrderedFromStationId"/>, <see cref="OrderedBy"/>,
/// and <see cref="ResultedBy"/> strictly as scalar identifiers (0 Cross-Schema FK).
/// </summary>
public sealed class DiagnosticOrder
{
    public Guid Id { get; set; }

    public Guid ExamCaseId { get; set; }

    public Guid? OrderedFromStationId { get; set; }

    public Guid DiagnosticServiceId { get; set; }

    public string ServiceNameSnapshot { get; set; } = string.Empty;

    public decimal PriceSnapshot { get; set; }

    public string? UnitSnapshot { get; set; }

    public string? RefRangeSnapshot { get; set; }

    public string OrderSource { get; set; } = DiagnosticOrderSources.PackageMandatory;

    public bool IsRequired { get; set; } = true;

    public string Status { get; set; } = DiagnosticOrderStatuses.Ordered;

    public decimal? ResultNumeric { get; set; }

    public string? ResultText { get; set; }

    public string? ResultDetailsJson { get; set; }

    public string AbnormalFlag { get; set; } = DiagnosticAbnormalFlags.Normal;

    public string? AttachmentUrl { get; set; }

    public Guid OrderedBy { get; set; }

    public DateTimeOffset OrderedAt { get; set; }

    public Guid? ResultedBy { get; set; }

    public DateTimeOffset? ResultedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int RowVersion { get; set; } = 1;

    public DiagnosticService? DiagnosticService { get; set; }

    public void Cancel(DateTimeOffset utcNow)
    {
        if (Status != DiagnosticOrderStatuses.Ordered)
        {
            return;
        }

        Status = DiagnosticOrderStatuses.Cancelled;
        UpdatedAt = utcNow;
        RowVersion++;
    }

    public Result CancelOrder(int? expectedRowVersion, DateTimeOffset utcNow)
    {
        if (Status == DiagnosticOrderStatuses.Resulted)
        {
            return Error.Unprocessable(
                "Diagnostics.CannotCancelResultedOrder",
                "Không thể hủy phiếu cận lâm sàng đã có kết quả.");
        }

        if (Status == DiagnosticOrderStatuses.Cancelled)
        {
            return Error.Conflict(
                "Diagnostics.OrderAlreadyCancelled",
                "Phiếu cận lâm sàng này đã bị hủy trước đó.");
        }

        if (expectedRowVersion.HasValue && RowVersion != expectedRowVersion.Value)
        {
            return Error.Conflict(
                "Diagnostics.ConcurrencyConflict",
                "Phiếu cận lâm sàng đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        Status = DiagnosticOrderStatuses.Cancelled;
        UpdatedAt = utcNow;
        RowVersion++;

        return Result.Success();
    }

    public Result EnterResult(
        DiagnosticService service,
        string patientGender,
        decimal? resultNumeric,
        string? resultText,
        string? resultDetailsJson,
        string? requestedAbnormalFlag,
        string? attachmentUrl,
        Guid resultedByPractitionerId,
        int expectedRowVersion,
        string? fallbackRefRangeSnapshot,
        DateTimeOffset utcNow)
    {
        if (Status == DiagnosticOrderStatuses.Cancelled)
        {
            return Error.Unprocessable(
                "Diagnostics.OrderCancelled",
                "Không thể nhập kết quả cho phiếu cận lâm sàng đã bị hủy.");
        }

        if (RowVersion != expectedRowVersion)
        {
            return Error.Conflict(
                "Diagnostics.ConcurrencyConflict",
                "Kết quả cận lâm sàng đã được người dùng khác cập nhật trước đó. Vui lòng tải lại dữ liệu mới nhất.");
        }

        var normalizedGender = patientGender.Trim().ToUpperInvariant();
        string? trimmedText = string.IsNullOrWhiteSpace(resultText) ? null : resultText.Trim();
        string? trimmedJson = string.IsNullOrWhiteSpace(resultDetailsJson) ? null : resultDetailsJson.Trim();
        string abnormalFlag = DiagnosticAbnormalFlags.Normal;

        if (!string.IsNullOrWhiteSpace(requestedAbnormalFlag))
        {
            var normalizedFlag = requestedAbnormalFlag.Trim().ToUpperInvariant();
            if (!DiagnosticAbnormalFlags.All.Contains(normalizedFlag))
            {
                return Error.Validation(
                    "Diagnostics.InvalidAbnormalFlag",
                    $"Cờ bất thường '{requestedAbnormalFlag}' không hợp lệ.");
            }

            abnormalFlag = normalizedFlag;
        }

        switch (service.ResultDataType)
        {
            case DiagnosticResultDataTypes.Numeric:
                if (!resultNumeric.HasValue || trimmedJson is not null)
                {
                    return Error.Unprocessable(
                        "Diagnostics.ResultTypeMismatch",
                        $"Dịch vụ '{service.ServiceName}' có kiểu NUMERIC, bắt buộc nhập giá trị số (resultNumeric) và không gửi resultDetailsJson.");
                }

                var (min, max) = normalizedGender == "FEMALE"
                    ? (service.RefMinFemale ?? service.RefMinMale, service.RefMaxFemale ?? service.RefMaxMale)
                    : (service.RefMinMale, service.RefMaxMale);

                var evaluatedFlag = DiagnosticAbnormalFlags.Normal;
                if (min.HasValue && resultNumeric.Value < min.Value)
                {
                    evaluatedFlag = DiagnosticAbnormalFlags.Low;
                }
                else if (max.HasValue && resultNumeric.Value > max.Value)
                {
                    evaluatedFlag = DiagnosticAbnormalFlags.High;
                }

                abnormalFlag = !string.IsNullOrWhiteSpace(requestedAbnormalFlag) &&
                               string.Equals(requestedAbnormalFlag.Trim(), DiagnosticAbnormalFlags.Critical, StringComparison.OrdinalIgnoreCase)
                    ? DiagnosticAbnormalFlags.Critical
                    : evaluatedFlag;

                if (string.IsNullOrWhiteSpace(RefRangeSnapshot))
                {
                    RefRangeSnapshot = string.IsNullOrWhiteSpace(fallbackRefRangeSnapshot)
                        ? "Theo ngưỡng tham chiếu phòng xét nghiệm"
                        : fallbackRefRangeSnapshot;
                }

                ResultNumeric = resultNumeric.Value;
                ResultText = trimmedText;
                ResultDetailsJson = null;
                break;

            case DiagnosticResultDataTypes.Text:
            case DiagnosticResultDataTypes.Enum:
                if (trimmedText is null || resultNumeric.HasValue)
                {
                    return Error.Unprocessable(
                        "Diagnostics.ResultTypeMismatch",
                        $"Dịch vụ '{service.ServiceName}' có kiểu {service.ResultDataType}, bắt buộc nhập kết quả văn bản (resultText) và không nhập resultNumeric.");
                }

                ResultNumeric = null;
                ResultText = trimmedText;
                ResultDetailsJson = trimmedJson is not null && IsValidJsonContainer(trimmedJson) ? trimmedJson : null;
                break;

            case DiagnosticResultDataTypes.PanelJson:
                if (trimmedJson is null || resultNumeric.HasValue)
                {
                    return Error.Unprocessable(
                        "Diagnostics.ResultTypeMismatch",
                        $"Dịch vụ '{service.ServiceName}' có kiểu PANEL_JSON, bắt buộc nhập kết quả JSON (resultDetailsJson) và không nhập resultNumeric.");
                }

                if (!IsValidJsonContainer(trimmedJson))
                {
                    return Error.Validation(
                        "Diagnostics.InvalidPanelJson",
                        "resultDetailsJson phải là đối tượng hoặc mảng JSON hợp lệ.");
                }

                if (string.IsNullOrWhiteSpace(requestedAbnormalFlag))
                {
                    abnormalFlag = HasAbnormalPanelItem(trimmedJson)
                        ? DiagnosticAbnormalFlags.Abnormal
                        : DiagnosticAbnormalFlags.Normal;
                }

                ResultNumeric = null;
                ResultText = trimmedText;
                ResultDetailsJson = trimmedJson;
                break;

            default:
                return Error.Unprocessable(
                    "Diagnostics.UnsupportedResultType",
                    $"Kiểu dữ liệu kết quả '{service.ResultDataType}' chưa được hỗ trợ.");
        }

        AbnormalFlag = abnormalFlag;
        AttachmentUrl = string.IsNullOrWhiteSpace(attachmentUrl) ? null : attachmentUrl.Trim();
        Status = DiagnosticOrderStatuses.Resulted;
        ResultedBy = resultedByPractitionerId;
        ResultedAt = utcNow;
        UpdatedAt = utcNow;
        RowVersion++;

        return Result.Success();
    }

    private static bool IsValidJsonContainer(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool HasAbnormalPanelItem(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Object &&
                    prop.Value.TryGetProperty("flag", out var flagProp) &&
                    flagProp.ValueKind == JsonValueKind.String)
                {
                    var flag = flagProp.GetString();
                    if (!string.IsNullOrWhiteSpace(flag) &&
                        !string.Equals(flag, DiagnosticAbnormalFlags.Normal, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
        }
        catch (JsonException)
        {
            return false;
        }

        return false;
    }
}
