using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.SharedKernel.Results;

namespace Ksk.Modules.HealthCheck.Domain.Ksk.Services;

public sealed record ParameterObservationInput(
    Guid ParameterDefId,
    decimal? ValueNumeric,
    string? ValueText,
    bool? ValueBool,
    string? ValueCode,
    string? AbnormalFlag = null,
    string? Note = null)
{
    public bool IsEmpty =>
        !ValueNumeric.HasValue &&
        string.IsNullOrWhiteSpace(ValueText) &&
        !ValueBool.HasValue &&
        string.IsNullOrWhiteSpace(ValueCode);
}

public sealed record ValidatedObservationResult(
    Guid ParameterDefId,
    decimal? ValueNumeric,
    string? ValueText,
    bool? ValueBool,
    string? ValueCode,
    string AbnormalFlag,
    bool IsAbnormal,
    string? Note);

/// <summary>
/// Strategy contract (OCP) validating a single <c>catalog.clinical_parameter_defs.data_type</c>.
/// </summary>
public interface IParameterDataTypeValidator
{
    string DataType { get; }

    Result<ValidatedObservationResult> ValidateValue(
        ClinicalParameterDef parameterDef,
        string patientGender,
        ParameterObservationInput input);
}

/// <summary>
/// Validates clinical observations against parameter metadata (template, specialty, gender,
/// data type, valid bounds, enum options) and derives abnormal flags.
/// </summary>
public interface IParameterValueValidator
{
    Result<ValidatedObservationResult> Validate(
        ClinicalParameterDef parameterDef,
        Guid expectedTemplateVersionId,
        Guid expectedSpecialtyId,
        string patientGender,
        ParameterObservationInput input);
}
