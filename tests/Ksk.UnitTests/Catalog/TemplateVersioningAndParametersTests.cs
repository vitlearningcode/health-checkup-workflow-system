using Ksk.Modules.HealthCheck.Application.Catalog.Templates.ActivateTemplate;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.AddClinicalParameter;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.CloneTemplate;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.DeleteClinicalParameter;
using Ksk.Modules.HealthCheck.Application.Catalog.Templates.UpdateClinicalParameter;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Catalog;

public sealed class TemplateVersioningAndParametersTests
{
    private static readonly Guid NoiParentId = Guid.Parse("00000003-0000-4000-8000-000000000001");
    private static readonly Guid NoiTuanHoanId = Guid.Parse("00000003-0000-4000-8000-000000000002");

    private readonly InMemoryExamTemplateRepository _templateRepository = new();
    private readonly FakeSpecialtyLookup _specialtyLookup = new();
    private readonly RecordingAuditLogWriter _auditLogWriter = new();

    [Fact]
    public async Task ActivateTemplate_ShouldRetirePreviousActiveSameFormCode_ActivateTarget_AndWriteAuditLog()
    {
        var v1 = new ExamTemplateVersion
        {
            Id = Guid.NewGuid(),
            FormCode = "TT25_PL24_MAU03_ADULT",
            VersionNo = 1,
            Title = "Mẫu 03 v1",
            LegalBasis = "TT 25/2026/TT-BYT",
            MinAgeYears = 18,
            ConclusionMode = ConclusionModes.Classification1To5,
            EffectiveFrom = new DateOnly(2026, 7, 1),
            Status = TemplateStatuses.Active
        };

        var v2Draft = new ExamTemplateVersion
        {
            Id = Guid.NewGuid(),
            FormCode = "TT25_PL24_MAU03_ADULT",
            VersionNo = 2,
            Title = "Mẫu 03 v2",
            LegalBasis = "TT 25/2026/TT-BYT",
            MinAgeYears = 18,
            ConclusionMode = ConclusionModes.Classification1To5,
            EffectiveFrom = new DateOnly(2026, 12, 1),
            Status = TemplateStatuses.Draft
        };

        _templateRepository.Add(v1);
        _templateRepository.Add(v2Draft);

        var handler = new ActivateTemplateCommandHandler(
            _templateRepository,
            _specialtyLookup,
            _auditLogWriter);

        var result = await handler.Handle(new ActivateTemplateCommand(v2Draft.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(TemplateStatuses.Active, result.Value.Status);
        Assert.Equal(TemplateStatuses.Retired, v1.Status);
        Assert.Equal(TemplateStatuses.Active, v2Draft.Status);

        var audit = Assert.Single(_auditLogWriter.Entries);
        Assert.Equal("TEMPLATE_ACTIVATED", audit.Action);
        Assert.Equal("catalog", audit.EntitySchema);
        Assert.Equal("exam_template_versions", audit.EntityName);
        Assert.Equal(v2Draft.Id, audit.EntityId);
        Assert.Contains("\"status\":\"DRAFT\"", audit.BeforeSnapshot);
        Assert.Contains("\"status\":\"ACTIVE\"", audit.AfterSnapshot);
    }

    [Fact]
    public async Task AddUpdateDeleteClinicalParameter_ShouldBeBlocked_WhenTemplateIsActive()
    {
        var paramId = Guid.NewGuid();
        var activeTemplate = new ExamTemplateVersion
        {
            Id = Guid.NewGuid(),
            FormCode = "TT25_PL24_MAU03_ADULT",
            VersionNo = 1,
            Title = "Mẫu 03 v1",
            LegalBasis = "TT 25/2026/TT-BYT",
            MinAgeYears = 18,
            ConclusionMode = ConclusionModes.Classification1To5,
            EffectiveFrom = new DateOnly(2026, 7, 1),
            Status = TemplateStatuses.Active
        };

        var existingParam = new ClinicalParameterDef
        {
            Id = paramId,
            TemplateVersionId = activeTemplate.Id,
            SpecialtyId = NoiTuanHoanId,
            ParamCode = "TH_HEART_RATE",
            ParamName = "Nhịp tim khi khám",
            DataType = ClinicalParameterDataTypes.Numeric,
            Unit = "lần/phút",
            ValidMin = 30m,
            ValidMax = 240m,
            NormalMinMale = 60m,
            NormalMaxMale = 100m,
            NormalMinFemale = 60m,
            NormalMaxFemale = 100m,
            IsRequired = true,
            ApplicableGender = ApplicableGenders.All,
            DisplayOrder = 1
        };

        activeTemplate.Parameters.Add(existingParam);
        _templateRepository.Add(activeTemplate);
        _templateRepository.AddParameter(existingParam);

        var addHandler = new AddClinicalParameterCommandHandler(_templateRepository, _specialtyLookup);
        var updateHandler = new UpdateClinicalParameterCommandHandler(_templateRepository, _specialtyLookup);
        var deleteHandler = new DeleteClinicalParameterCommandHandler(_templateRepository);

        var addResult = await addHandler.Handle(
            new AddClinicalParameterCommand(
                activeTemplate.Id,
                NoiTuanHoanId,
                "TH_NEW",
                "Chỉ số mới",
                "Tuần hoàn",
                ClinicalParameterDataTypes.Text,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);

        var updateResult = await updateHandler.Handle(
            new UpdateClinicalParameterCommand(
                activeTemplate.Id,
                paramId,
                NoiTuanHoanId,
                "TH_HEART_RATE",
                "Nhịp tim chỉnh sửa",
                "Tuần hoàn",
                ClinicalParameterDataTypes.Numeric,
                "lần/phút",
                null,
                30m,
                240m,
                60m,
                100m,
                60m,
                100m,
                true,
                ApplicableGenders.All,
                1),
            CancellationToken.None);

        var deleteResult = await deleteHandler.Handle(
            new DeleteClinicalParameterCommand(activeTemplate.Id, paramId),
            CancellationToken.None);

        Assert.True(addResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, addResult.Error.Type);
        Assert.Equal("Catalog.TemplateNotDraft", addResult.Error.Code);

        Assert.True(updateResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, updateResult.Error.Type);
        Assert.Equal("Catalog.TemplateNotDraft", updateResult.Error.Code);

        Assert.True(deleteResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, deleteResult.Error.Type);
        Assert.Equal("Catalog.TemplateNotDraft", deleteResult.Error.Code);
    }

    [Fact]
    public async Task CloneTemplate_ShouldCreateVersionPlusOneInDraft_WithCopiedParameters()
    {
        var activeTemplate = new ExamTemplateVersion
        {
            Id = Guid.NewGuid(),
            FormCode = "TT25_PL24_MAU03_ADULT",
            VersionNo = 1,
            Title = "Mẫu 03 v1",
            LegalBasis = "TT 25/2026/TT-BYT",
            MinAgeYears = 18,
            ConclusionMode = ConclusionModes.Classification1To5,
            EffectiveFrom = new DateOnly(2026, 7, 1),
            Status = TemplateStatuses.Active
        };

        var param = new ClinicalParameterDef
        {
            Id = Guid.NewGuid(),
            TemplateVersionId = activeTemplate.Id,
            SpecialtyId = NoiTuanHoanId,
            ParamCode = "TH_STATUS",
            ParamName = "Đánh giá tuần hoàn",
            DataType = ClinicalParameterDataTypes.Enum,
            EnumOptionsJson = """[{"code":"NORMAL","label":"Bình thường"}]""",
            IsRequired = true,
            ApplicableGender = ApplicableGenders.All,
            DisplayOrder = 1
        };

        activeTemplate.Parameters.Add(param);
        _templateRepository.Add(activeTemplate);
        _templateRepository.AddParameter(param);

        var cloneHandler = new CloneTemplateCommandHandler(_templateRepository, _specialtyLookup);
        var cloneResult = await cloneHandler.Handle(new CloneTemplateCommand(activeTemplate.Id), CancellationToken.None);

        Assert.True(cloneResult.IsSuccess);
        Assert.NotEqual(activeTemplate.Id, cloneResult.Value.Id);
        Assert.Equal((short)2, cloneResult.Value.VersionNo);
        Assert.Equal(TemplateStatuses.Draft, cloneResult.Value.Status);

        var clonedParam = Assert.Single(cloneResult.Value.Parameters);
        Assert.NotEqual(param.Id, clonedParam.Id);
        Assert.Equal("TH_STATUS", clonedParam.ParamCode);
        Assert.Equal(NoiTuanHoanId, clonedParam.SpecialtyId);
    }

    [Fact]
    public async Task AddClinicalParameter_OnDraftTemplate_ShouldValidateLeafSpecialty_EnumOptions_AndNumericBounds()
    {
        var draftTemplate = new ExamTemplateVersion
        {
            Id = Guid.NewGuid(),
            FormCode = "TT25_PL24_MAU03_ADULT",
            VersionNo = 1,
            Title = "Mẫu 03 nháp",
            LegalBasis = "TT 25/2026/TT-BYT",
            MinAgeYears = 18,
            ConclusionMode = ConclusionModes.Classification1To5,
            EffectiveFrom = new DateOnly(2026, 7, 1),
            Status = TemplateStatuses.Draft
        };
        _templateRepository.Add(draftTemplate);

        var handler = new AddClinicalParameterCommandHandler(_templateRepository, _specialtyLookup);

        // 1. Reject non-leaf parent specialty NOI
        var nonLeafResult = await handler.Handle(
            new AddClinicalParameterCommand(
                draftTemplate.Id,
                NoiParentId,
                "NOI_INVALID",
                "Tham số sai khoa cha",
                null,
                ClinicalParameterDataTypes.Text,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);

        Assert.True(nonLeafResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, nonLeafResult.Error.Type);
        Assert.Equal("Catalog.SpecialtyNotLeaf", nonLeafResult.Error.Code);

        // 2. Reject ENUM without valid enum_options_json array
        var missingEnumResult = await handler.Handle(
            new AddClinicalParameterCommand(
                draftTemplate.Id,
                NoiTuanHoanId,
                "TH_STATUS",
                "Đánh giá tuần hoàn",
                null,
                ClinicalParameterDataTypes.Enum,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null),
            CancellationToken.None);

        Assert.True(missingEnumResult.IsFailure);
        Assert.Equal(ErrorType.Validation, missingEnumResult.Error.Type);

        // 3. Reject NUMERIC with valid_min > valid_max
        var invalidRangeResult = await handler.Handle(
            new AddClinicalParameterCommand(
                draftTemplate.Id,
                NoiTuanHoanId,
                "TH_RATE",
                "Nhịp tim",
                null,
                ClinicalParameterDataTypes.Numeric,
                "lần/phút",
                null,
                250m,
                30m,
                null,
                null,
                null,
                null),
            CancellationToken.None);

        Assert.True(invalidRangeResult.IsFailure);
        Assert.Equal(ErrorType.Validation, invalidRangeResult.Error.Type);
    }

    private sealed class RecordingAuditLogWriter : IAuditLogWriter
    {
        public List<AuditLogEntry> Entries { get; } = [];

        public Task WriteAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
        {
            Entries.Add(entry);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSpecialtyLookup : ISpecialtyLookup
    {
        private readonly Dictionary<Guid, SpecialtyLookupDto> _items = new()
        {
            [NoiParentId] = new SpecialtyLookupDto(NoiParentId, null, "NOI", "Nội khoa (Nhóm cha)", false, 0m, true),
            [NoiTuanHoanId] = new SpecialtyLookupDto(NoiTuanHoanId, NoiParentId, "NOI_TUAN_HOAN", "a. Tuần hoàn", true, 50000m, true)
        };

        public Task<SpecialtyLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyDictionary<Guid, SpecialtyLookupDto>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<Guid, SpecialtyLookupDto> dict = ids
                .Distinct()
                .Where(_items.ContainsKey)
                .ToDictionary(id => id, id => _items[id]);

            return Task.FromResult(dict);
        }

        public Task<bool> IsLeafActiveAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.TryGetValue(id, out var s) && s.IsLeaf && s.IsActive);

        public Task<IReadOnlyList<SpecialtyLookupDto>> ListAllSpecialtiesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SpecialtyLookupDto>>(_items.Values.ToList());
    }

    private sealed class InMemoryExamTemplateRepository : IExamTemplateRepository
    {
        private readonly List<ExamTemplateVersion> _templates = [];
        private readonly List<ClinicalParameterDef> _parameters = [];

        public Task<IReadOnlyList<(ExamTemplateVersion Template, int ParameterCount)>> ListWithParameterCountsAsync(
            string? formCode,
            string? status,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<(ExamTemplateVersion, int)> result = _templates
                .Select(t => (t, _parameters.Count(p => p.TemplateVersionId == t.Id)))
                .ToList();
            return Task.FromResult(result);
        }

        public Task<ExamTemplateVersion?> GetByIdWithParametersAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_templates.FirstOrDefault(t => t.Id == id));

        public Task<ExamTemplateVersion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_templates.FirstOrDefault(t => t.Id == id));

        public Task<bool> ExistsByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_templates.Any(t => t.Id == id));

        public Task<bool> ExistsByFormCodeAndVersionAsync(string formCode, short versionNo, CancellationToken cancellationToken = default) =>
            Task.FromResult(_templates.Any(t => t.FormCode == formCode && t.VersionNo == versionNo));

        public Task<short> GetMaxVersionNoAsync(string formCode, CancellationToken cancellationToken = default)
        {
            var versions = _templates.Where(t => t.FormCode == formCode).Select(t => t.VersionNo).ToList();
            return Task.FromResult(versions.Count == 0 ? (short)0 : versions.Max());
        }

        public Task<ExamTemplateVersion?> GetActiveByFormCodeAsync(string formCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(_templates.FirstOrDefault(t => t.FormCode == formCode && t.Status == TemplateStatuses.Active));

        public Task<ClinicalParameterDef?> GetParameterByIdAsync(Guid templateVersionId, Guid parameterId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_parameters.FirstOrDefault(p => p.TemplateVersionId == templateVersionId && p.Id == parameterId));

        public Task<bool> ParamCodeExistsAsync(Guid templateVersionId, string paramCode, Guid? excludeParameterId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_parameters.Any(p =>
                p.TemplateVersionId == templateVersionId &&
                p.ParamCode == paramCode &&
                (!excludeParameterId.HasValue || p.Id != excludeParameterId.Value)));

        public void Add(ExamTemplateVersion template)
        {
            _templates.Add(template);
            foreach (var p in template.Parameters)
            {
                if (_parameters.All(existing => existing.Id != p.Id))
                {
                    _parameters.Add(p);
                }
            }
        }

        public void AddParameter(ClinicalParameterDef parameter) => _parameters.Add(parameter);

        public void RemoveParameter(ClinicalParameterDef parameter) => _parameters.Remove(parameter);

        public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
        {
            await operation(cancellationToken);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
