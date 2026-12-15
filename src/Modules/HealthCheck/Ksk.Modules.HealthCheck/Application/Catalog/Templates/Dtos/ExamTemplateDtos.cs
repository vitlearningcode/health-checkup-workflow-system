using System.Text.Json;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.Iam.Contracts;

namespace Ksk.Modules.HealthCheck.Application.Catalog.Templates.Dtos;

public sealed record ClinicalParameterDefDto(
    Guid Id,
    Guid TemplateVersionId,
    Guid SpecialtyId,
    string? SpecialtyCode,
    string? SpecialtyName,
    string ParamCode,
    string ParamName,
    string? SubGroup,
    string DataType,
    string? Unit,
    string? EnumOptionsJson,
    decimal? ValidMin,
    decimal? ValidMax,
    decimal? NormalMinMale,
    decimal? NormalMaxMale,
    decimal? NormalMinFemale,
    decimal? NormalMaxFemale,
    bool IsRequired,
    string ApplicableGender,
    short DisplayOrder)
{
    internal static ClinicalParameterDefDto FromEntity(
        ClinicalParameterDef entity,
        SpecialtyLookupDto? specialty = null) =>
        new(
            entity.Id,
            entity.TemplateVersionId,
            entity.SpecialtyId,
            specialty?.Code,
            specialty?.Name,
            entity.ParamCode,
            entity.ParamName,
            entity.SubGroup,
            entity.DataType,
            entity.Unit,
            entity.EnumOptionsJson,
            entity.ValidMin,
            entity.ValidMax,
            entity.NormalMinMale,
            entity.NormalMaxMale,
            entity.NormalMinFemale,
            entity.NormalMaxFemale,
            entity.IsRequired,
            entity.ApplicableGender,
            entity.DisplayOrder);
}

public sealed record ExamTemplateSummaryDto(
    Guid Id,
    string FormCode,
    short VersionNo,
    string Title,
    string LegalBasis,
    short MinAgeYears,
    short? MaxAgeYears,
    string ConclusionMode,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string Status,
    int ParameterCount)
{
    internal static ExamTemplateSummaryDto FromEntity(
        ExamTemplateVersion entity,
        int parameterCount) =>
        new(
            entity.Id,
            entity.FormCode,
            entity.VersionNo,
            entity.Title,
            entity.LegalBasis,
            entity.MinAgeYears,
            entity.MaxAgeYears,
            entity.ConclusionMode,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.Status,
            parameterCount);
}

public sealed record ExamTemplateDetailDto(
    Guid Id,
    string FormCode,
    short VersionNo,
    string Title,
    string LegalBasis,
    short MinAgeYears,
    short? MaxAgeYears,
    string ConclusionMode,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string Status,
    IReadOnlyList<ClinicalParameterDefDto> Parameters)
{
    internal static ExamTemplateDetailDto FromEntity(
        ExamTemplateVersion entity,
        IReadOnlyDictionary<Guid, SpecialtyLookupDto>? specialtyMap = null,
        IEnumerable<ClinicalParameterDef>? filteredParameters = null)
    {
        var sourceParams = filteredParameters ?? entity.Parameters;
        var paramDtos = sourceParams
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.ParamCode)
            .Select(p =>
            {
                SpecialtyLookupDto? spec = null;
                specialtyMap?.TryGetValue(p.SpecialtyId, out spec);
                return ClinicalParameterDefDto.FromEntity(p, spec);
            })
            .ToList();

        return new ExamTemplateDetailDto(
            entity.Id,
            entity.FormCode,
            entity.VersionNo,
            entity.Title,
            entity.LegalBasis,
            entity.MinAgeYears,
            entity.MaxAgeYears,
            entity.ConclusionMode,
            entity.EffectiveFrom,
            entity.EffectiveTo,
            entity.Status,
            paramDtos);
    }
}

internal static class ClinicalParameterRuleValidator
{
    public static bool IsValidEnumOptionsJson(string? enumOptionsJson)
    {
        if (string.IsNullOrWhiteSpace(enumOptionsJson))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(enumOptionsJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
            {
                return false;
            }

            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    if (string.IsNullOrWhiteSpace(item.GetString()))
                    {
                        return false;
                    }

                    continue;
                }

                if (item.ValueKind == JsonValueKind.Object &&
                    item.TryGetProperty("code", out var codeProp) &&
                    codeProp.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(codeProp.GetString()))
                {
                    continue;
                }

                return false;
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string? ValidateTypeAndRanges(
        string dataType,
        string? enumOptionsJson,
        decimal? validMin,
        decimal? validMax,
        decimal? normalMinMale,
        decimal? normalMaxMale,
        decimal? normalMinFemale,
        decimal? normalMaxFemale)
    {
        var normalizedType = dataType.Trim().ToUpperInvariant();

        if (normalizedType == ClinicalParameterDataTypes.Enum)
        {
            if (!IsValidEnumOptionsJson(enumOptionsJson))
            {
                return "Tham số kiểu ENUM bắt buộc có enumOptionsJson là mảng JSON khác rỗng (các phần tử chuỗi hoặc đối tượng có trường 'code').";
            }
        }
        else if (!string.IsNullOrWhiteSpace(enumOptionsJson))
        {
            return "Chỉ tham số kiểu ENUM mới được phép khai báo enumOptionsJson.";
        }

        var hasAnyNumericBound =
            validMin.HasValue || validMax.HasValue ||
            normalMinMale.HasValue || normalMaxMale.HasValue ||
            normalMinFemale.HasValue || normalMaxFemale.HasValue;

        if (normalizedType != ClinicalParameterDataTypes.Numeric && hasAnyNumericBound)
        {
            return "Chỉ tham số kiểu NUMERIC mới được phép khai báo ngưỡng giá trị min/max.";
        }

        if (validMin.HasValue && validMax.HasValue && validMax.Value < validMin.Value)
        {
            return "Ngưỡng hợp lệ tối đa (validMax) phải lớn hơn hoặc bằng ngưỡng hợp lệ tối thiểu (validMin).";
        }

        if (normalMinMale.HasValue && normalMaxMale.HasValue && normalMaxMale.Value < normalMinMale.Value)
        {
            return "Ngưỡng bình thường tối đa Nam (normalMaxMale) phải lớn hơn hoặc bằng ngưỡng tối thiểu Nam (normalMinMale).";
        }

        if (normalMinFemale.HasValue && normalMaxFemale.HasValue && normalMaxFemale.Value < normalMinFemale.Value)
        {
            return "Ngưỡng bình thường tối đa Nữ (normalMaxFemale) phải lớn hơn hoặc bằng ngưỡng tối thiểu Nữ (normalMinFemale).";
        }

        if (validMin.HasValue)
        {
            if ((normalMinMale.HasValue && normalMinMale.Value < validMin.Value) ||
                (normalMaxMale.HasValue && normalMaxMale.Value < validMin.Value) ||
                (normalMinFemale.HasValue && normalMinFemale.Value < validMin.Value) ||
                (normalMaxFemale.HasValue && normalMaxFemale.Value < validMin.Value))
            {
                return "Khoảng giá trị bình thường (normalMin/normalMax) không được nhỏ hơn ngưỡng hợp lệ tối thiểu (validMin).";
            }
        }

        if (validMax.HasValue)
        {
            if ((normalMinMale.HasValue && normalMinMale.Value > validMax.Value) ||
                (normalMaxMale.HasValue && normalMaxMale.Value > validMax.Value) ||
                (normalMinFemale.HasValue && normalMinFemale.Value > validMax.Value) ||
                (normalMaxFemale.HasValue && normalMaxFemale.Value > validMax.Value))
            {
                return "Khoảng giá trị bình thường (normalMin/normalMax) không được vượt quá ngưỡng hợp lệ tối đa (validMax).";
            }
        }

        return null;
    }
}
