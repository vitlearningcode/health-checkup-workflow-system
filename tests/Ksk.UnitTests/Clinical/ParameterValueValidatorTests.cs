using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Ksk;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Clinical;

public sealed class ParameterValueValidatorTests
{
    private static readonly Guid TemplateId = Guid.NewGuid();
    private static readonly Guid SpecialtyId = Guid.NewGuid();

    private readonly CompositeParameterValueValidator _validator = new(
    [
        new NumericParameterDataTypeValidator(),
        new TextParameterDataTypeValidator(),
        new BooleanParameterDataTypeValidator(),
        new EnumParameterDataTypeValidator()
    ]);

    [Theory]
    [InlineData("MALE", 70, "NORMAL", false)]
    [InlineData("MALE", 105, "HIGH", true)]
    [InlineData("FEMALE", 95, "HIGH", true)]
    [InlineData("FEMALE", 50, "LOW", true)]
    public void Validate_Numeric_ShouldFlagAbnormal_BasedOnGenderSpecificNormalBounds(
        string gender,
        decimal value,
        string expectedFlag,
        bool expectedAbnormal)
    {
        var def = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = TemplateId,
            SpecialtyId = SpecialtyId,
            ParamCode = "NUM_TEST",
            ParamName = "Chỉ số số học",
            DataType = ClinicalParameterDataTypes.Numeric,
            ValidMin = 30m,
            ValidMax = 200m,
            NormalMinMale = 60m,
            NormalMaxMale = 100m,
            NormalMinFemale = 55m,
            NormalMaxFemale = 90m,
            ApplicableGender = ApplicableGenders.All
        };

        var result = _validator.Validate(
            def, TemplateId, SpecialtyId, gender,
            new ParameterObservationInput(def.Id, value, null, null, null));

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedFlag, result.Value.AbnormalFlag);
        Assert.Equal(expectedAbnormal, result.Value.IsAbnormal);
    }

    [Fact]
    public void Validate_Numeric_ShouldRejectOutOfValidRange()
    {
        var def = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = TemplateId,
            SpecialtyId = SpecialtyId,
            ParamCode = "TH_HEART_RATE",
            ParamName = "Nhịp tim",
            DataType = ClinicalParameterDataTypes.Numeric,
            ValidMin = 30m,
            ValidMax = 240m,
            ApplicableGender = ApplicableGenders.All
        };

        var result = _validator.Validate(
            def, TemplateId, SpecialtyId, PatientGenders.Male,
            new ParameterObservationInput(def.Id, 260m, null, null, null));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, result.Error.Type);
        Assert.Equal("ClinicalObservation.OutOfValidRange", result.Error.Code);
    }

    [Fact]
    public void Validate_TextAndBoolean_ShouldSucceed_AndRejectWrongColumn()
    {
        var textDef = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = TemplateId,
            SpecialtyId = SpecialtyId,
            ParamCode = "TXT_FINDING",
            ParamName = "Nhận xét",
            DataType = ClinicalParameterDataTypes.Text,
            ApplicableGender = ApplicableGenders.All
        };

        var boolDef = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = TemplateId,
            SpecialtyId = SpecialtyId,
            ParamCode = "SPK_PREGNANT",
            ParamName = "Đang mang thai",
            DataType = ClinicalParameterDataTypes.Boolean,
            ApplicableGender = ApplicableGenders.Female
        };

        var okText = _validator.Validate(textDef, TemplateId, SpecialtyId, PatientGenders.Male,
            new ParameterObservationInput(textDef.Id, null, "Bình thường", null, null));
        var okBool = _validator.Validate(boolDef, TemplateId, SpecialtyId, PatientGenders.Female,
            new ParameterObservationInput(boolDef.Id, null, null, false, null));
        var genderMismatch = _validator.Validate(boolDef, TemplateId, SpecialtyId, PatientGenders.Male,
            new ParameterObservationInput(boolDef.Id, null, null, false, null));

        Assert.True(okText.IsSuccess);
        Assert.True(okBool.IsSuccess);
        Assert.True(genderMismatch.IsFailure);
        Assert.Equal("ClinicalObservation.GenderMismatch", genderMismatch.Error.Code);
    }

    [Fact]
    public void Validate_Enum_ShouldAcceptValidOption_AndRejectInvalidOption()
    {
        var enumDef = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = TemplateId,
            SpecialtyId = SpecialtyId,
            ParamCode = "TH_STATUS",
            ParamName = "Đánh giá tuần hoàn",
            DataType = ClinicalParameterDataTypes.Enum,
            EnumOptionsJson = """[{"code":"NORMAL","label":"Bình thường"},{"code":"HYPERTENSION","label":"Tăng huyết áp"}]""",
            ApplicableGender = ApplicableGenders.All
        };

        var okNormal = _validator.Validate(enumDef, TemplateId, SpecialtyId, PatientGenders.Male,
            new ParameterObservationInput(enumDef.Id, null, null, null, "NORMAL"));
        var okAbnormal = _validator.Validate(enumDef, TemplateId, SpecialtyId, PatientGenders.Male,
            new ParameterObservationInput(enumDef.Id, null, null, null, "HYPERTENSION"));
        var invalid = _validator.Validate(enumDef, TemplateId, SpecialtyId, PatientGenders.Male,
            new ParameterObservationInput(enumDef.Id, null, null, null, "UNKNOWN_CODE"));

        Assert.True(okNormal.IsSuccess);
        Assert.Equal(ClinicalAbnormalFlags.Normal, okNormal.Value.AbnormalFlag);
        Assert.True(okAbnormal.IsSuccess);
        Assert.Equal(ClinicalAbnormalFlags.Abnormal, okAbnormal.Value.AbnormalFlag);
        Assert.True(invalid.IsFailure);
        Assert.Equal("ClinicalObservation.InvalidEnumOption", invalid.Error.Code);
    }

    [Fact]
    public void Validate_ShouldRejectTemplateOrSpecialtyMismatch()
    {
        var def = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = TemplateId,
            SpecialtyId = SpecialtyId,
            ParamCode = "P1",
            ParamName = "P1",
            DataType = ClinicalParameterDataTypes.Text,
            ApplicableGender = ApplicableGenders.All
        };

        var wrongTemplate = _validator.Validate(def, Guid.NewGuid(), SpecialtyId, PatientGenders.Male,
            new ParameterObservationInput(def.Id, null, "OK", null, null));
        var wrongSpec = _validator.Validate(def, TemplateId, Guid.NewGuid(), PatientGenders.Male,
            new ParameterObservationInput(def.Id, null, "OK", null, null));

        Assert.Equal("ClinicalObservation.TemplateMismatch", wrongTemplate.Error.Code);
        Assert.Equal("ClinicalObservation.SpecialtyMismatch", wrongSpec.Error.Code);
    }
}
