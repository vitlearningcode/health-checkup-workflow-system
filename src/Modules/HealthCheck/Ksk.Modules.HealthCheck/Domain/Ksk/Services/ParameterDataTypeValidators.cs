using System.Globalization;
using System.Text.Json;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Services;

public sealed class NumericParameterDataTypeValidator : IParameterDataTypeValidator
{
    public string DataType => ClinicalParameterDataTypes.Numeric;

    public Result<ValidatedObservationResult> ValidateValue(
        ClinicalParameterDef parameterDef,
        string patientGender,
        ParameterObservationInput input)
    {
        if (!input.ValueNumeric.HasValue ||
            input.ValueText is not null ||
            input.ValueBool.HasValue ||
            input.ValueCode is not null)
        {
            return Error.Unprocessable(
                "ClinicalObservation.TypeMismatch",
                $"Tham số '{parameterDef.ParamName}' ({parameterDef.ParamCode}) có kiểu NUMERIC, chỉ được phép nhập giá trị số.");
        }

        var value = input.ValueNumeric.Value;
        if (parameterDef.ValidMin.HasValue && value < parameterDef.ValidMin.Value)
        {
            return Error.Unprocessable(
                "ClinicalObservation.OutOfValidRange",
                $"Giá trị {FormatDecimal(value)} của '{parameterDef.ParamName}' nhỏ hơn ngưỡng hợp lệ tối thiểu ({FormatDecimal(parameterDef.ValidMin.Value)}).");
        }

        if (parameterDef.ValidMax.HasValue && value > parameterDef.ValidMax.Value)
        {
            return Error.Unprocessable(
                "ClinicalObservation.OutOfValidRange",
                $"Giá trị {FormatDecimal(value)} của '{parameterDef.ParamName}' vượt quá ngưỡng hợp lệ tối đa ({FormatDecimal(parameterDef.ValidMax.Value)}).");
        }

        var (normalMin, normalMax) = patientGender == PatientGenders.Female
            ? (parameterDef.NormalMinFemale ?? parameterDef.NormalMinMale,
               parameterDef.NormalMaxFemale ?? parameterDef.NormalMaxMale)
            : (parameterDef.NormalMinMale, parameterDef.NormalMaxMale);

        string abnormalFlag = ClinicalAbnormalFlags.Normal;
        if (normalMin.HasValue && value < normalMin.Value)
        {
            abnormalFlag = ClinicalAbnormalFlags.Low;
        }
        else if (normalMax.HasValue && value > normalMax.Value)
        {
            abnormalFlag = ClinicalAbnormalFlags.High;
        }

        if (!string.IsNullOrWhiteSpace(input.AbnormalFlag))
        {
            var requested = input.AbnormalFlag.Trim().ToUpperInvariant();
            if (!ClinicalAbnormalFlags.All.Contains(requested))
            {
                return Error.Validation(
                    "ClinicalObservation.InvalidAbnormalFlag",
                    $"Cờ bất thường '{input.AbnormalFlag}' không hợp lệ.");
            }

            if (requested == ClinicalAbnormalFlags.Critical)
            {
                abnormalFlag = ClinicalAbnormalFlags.Critical;
            }
        }

        return new ValidatedObservationResult(
            parameterDef.Id,
            value,
            null,
            null,
            null,
            abnormalFlag,
            abnormalFlag != ClinicalAbnormalFlags.Normal,
            TrimOrNull(input.Note));
    }

    private static string FormatDecimal(decimal value) =>
        value.ToString("0.####", CultureInfo.InvariantCulture);

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class TextParameterDataTypeValidator : IParameterDataTypeValidator
{
    public string DataType => ClinicalParameterDataTypes.Text;

    public Result<ValidatedObservationResult> ValidateValue(
        ClinicalParameterDef parameterDef,
        string patientGender,
        ParameterObservationInput input)
    {
        if (string.IsNullOrWhiteSpace(input.ValueText) ||
            input.ValueNumeric.HasValue ||
            input.ValueBool.HasValue ||
            input.ValueCode is not null)
        {
            return Error.Unprocessable(
                "ClinicalObservation.TypeMismatch",
                $"Tham số '{parameterDef.ParamName}' ({parameterDef.ParamCode}) có kiểu TEXT, chỉ được phép nhập giá trị văn bản khác rỗng.");
        }

        var flagResult = ResolveOptionalFlag(input.AbnormalFlag);
        if (flagResult.IsFailure)
        {
            return flagResult.Error;
        }

        var flag = flagResult.Value;
        return new ValidatedObservationResult(
            parameterDef.Id,
            null,
            input.ValueText.Trim(),
            null,
            null,
            flag,
            flag != ClinicalAbnormalFlags.Normal,
            TrimOrNull(input.Note));
    }

    internal static Result<string> ResolveOptionalFlag(string? requestedFlag)
    {
        if (string.IsNullOrWhiteSpace(requestedFlag))
        {
            return ClinicalAbnormalFlags.Normal;
        }

        var normalized = requestedFlag.Trim().ToUpperInvariant();
        if (!ClinicalAbnormalFlags.All.Contains(normalized))
        {
            return Error.Validation(
                "ClinicalObservation.InvalidAbnormalFlag",
                $"Cờ bất thường '{requestedFlag}' không hợp lệ.");
        }

        return normalized;
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class BooleanParameterDataTypeValidator : IParameterDataTypeValidator
{
    public string DataType => ClinicalParameterDataTypes.Boolean;

    public Result<ValidatedObservationResult> ValidateValue(
        ClinicalParameterDef parameterDef,
        string patientGender,
        ParameterObservationInput input)
    {
        if (!input.ValueBool.HasValue ||
            input.ValueNumeric.HasValue ||
            input.ValueText is not null ||
            input.ValueCode is not null)
        {
            return Error.Unprocessable(
                "ClinicalObservation.TypeMismatch",
                $"Tham số '{parameterDef.ParamName}' ({parameterDef.ParamCode}) có kiểu BOOLEAN, chỉ được phép nhập giá trị true/false.");
        }

        var flagResult = TextParameterDataTypeValidator.ResolveOptionalFlag(input.AbnormalFlag);
        if (flagResult.IsFailure)
        {
            return flagResult.Error;
        }

        var flag = flagResult.Value;
        return new ValidatedObservationResult(
            parameterDef.Id,
            null,
            null,
            input.ValueBool.Value,
            null,
            flag,
            flag != ClinicalAbnormalFlags.Normal,
            string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim());
    }
}

public sealed class EnumParameterDataTypeValidator : IParameterDataTypeValidator
{
    public string DataType => ClinicalParameterDataTypes.Enum;

    public Result<ValidatedObservationResult> ValidateValue(
        ClinicalParameterDef parameterDef,
        string patientGender,
        ParameterObservationInput input)
    {
        if (string.IsNullOrWhiteSpace(input.ValueCode) ||
            input.ValueNumeric.HasValue ||
            input.ValueText is not null ||
            input.ValueBool.HasValue)
        {
            return Error.Unprocessable(
                "ClinicalObservation.TypeMismatch",
                $"Tham số '{parameterDef.ParamName}' ({parameterDef.ParamCode}) có kiểu ENUM, chỉ được phép nhập mã lựa chọn (valueCode).");
        }

        var code = input.ValueCode.Trim();
        if (code.Length > 64)
        {
            return Error.Validation(
                "ClinicalObservation.ValueCodeTooLong",
                $"Mã lựa chọn của tham số '{parameterDef.ParamName}' không được vượt quá 64 ký tự.");
        }

        var allowedCodes = ParseAllowedCodes(parameterDef.EnumOptionsJson);
        if (allowedCodes.Count == 0)
        {
            return Error.Unprocessable(
                "ClinicalObservation.EnumOptionsMissing",
                $"Tham số ENUM '{parameterDef.ParamName}' ({parameterDef.ParamCode}) chưa có danh sách tùy chọn hợp lệ.");
        }

        if (!allowedCodes.Contains(code))
        {
            return Error.Unprocessable(
                "ClinicalObservation.InvalidEnumOption",
                $"Giá trị '{code}' không nằm trong danh sách tùy chọn hợp lệ của tham số '{parameterDef.ParamName}'.");
        }

        string flag;
        if (!string.IsNullOrWhiteSpace(input.AbnormalFlag))
        {
            var flagResult = TextParameterDataTypeValidator.ResolveOptionalFlag(input.AbnormalFlag);
            if (flagResult.IsFailure)
            {
                return flagResult.Error;
            }

            flag = flagResult.Value;
        }
        else if (string.Equals(code, "NORMAL", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(code, "10/10", StringComparison.OrdinalIgnoreCase))
        {
            flag = ClinicalAbnormalFlags.Normal;
        }
        else if (allowedCodes.Contains("NORMAL"))
        {
            flag = ClinicalAbnormalFlags.Abnormal;
        }
        else
        {
            flag = ClinicalAbnormalFlags.Normal;
        }

        return new ValidatedObservationResult(
            parameterDef.Id,
            null,
            null,
            null,
            code,
            flag,
            flag != ClinicalAbnormalFlags.Normal,
            string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim());
    }

    private static HashSet<string> ParseAllowedCodes(string? enumOptionsJson)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(enumOptionsJson))
        {
            return result;
        }

        try
        {
            using var doc = JsonDocument.Parse(enumOptionsJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return result;
            }

            foreach (var element in doc.RootElement.EnumerateArray())
            {
                if (element.ValueKind == JsonValueKind.String)
                {
                    var text = element.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        result.Add(text);
                    }
                }
                else if (element.ValueKind == JsonValueKind.Object &&
                         element.TryGetProperty("code", out var codeProp) &&
                         codeProp.ValueKind == JsonValueKind.String)
                {
                    var code = codeProp.GetString();
                    if (!string.IsNullOrWhiteSpace(code))
                    {
                        result.Add(code);
                    }
                }
            }
        }
        catch (JsonException)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        return result;
    }
}

public sealed class CompositeParameterValueValidator(
    IEnumerable<IParameterDataTypeValidator> dataTypeValidators) : IParameterValueValidator
{
    private readonly Dictionary<string, IParameterDataTypeValidator> _validators =
        dataTypeValidators.ToDictionary(v => v.DataType, StringComparer.OrdinalIgnoreCase);

    public Result<ValidatedObservationResult> Validate(
        ClinicalParameterDef parameterDef,
        Guid expectedTemplateVersionId,
        Guid expectedSpecialtyId,
        string patientGender,
        ParameterObservationInput input)
    {
        if (parameterDef.TemplateVersionId != expectedTemplateVersionId)
        {
            return Error.Unprocessable(
                "ClinicalObservation.TemplateMismatch",
                $"Tham số '{parameterDef.ParamCode}' không thuộc phiên bản biểu mẫu của hồ sơ khám.");
        }

        if (parameterDef.SpecialtyId != expectedSpecialtyId)
        {
            return Error.Unprocessable(
                "ClinicalObservation.SpecialtyMismatch",
                $"Tham số '{parameterDef.ParamCode}' không thuộc chuyên khoa của trạm khám hiện tại.");
        }

        var normalizedGender = patientGender.Trim().ToUpperInvariant();
        if (parameterDef.ApplicableGender != ApplicableGenders.All &&
            parameterDef.ApplicableGender != normalizedGender)
        {
            return Error.Unprocessable(
                "ClinicalObservation.GenderMismatch",
                $"Tham số '{parameterDef.ParamName}' chỉ áp dụng cho giới tính '{parameterDef.ApplicableGender}', không phù hợp với bệnh nhân '{normalizedGender}'.");
        }

        if (!_validators.TryGetValue(parameterDef.DataType, out var validator))
        {
            return Error.Unprocessable(
                "ClinicalObservation.UnsupportedDataType",
                $"Kiểu dữ liệu tham số '{parameterDef.DataType}' chưa được hỗ trợ.");
        }

        return validator.ValidateValue(parameterDef, normalizedGender, input);
    }
}
