using Ksk.Modules.Diagnostics.Contracts;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.AddServicePackageItem;
using Ksk.Modules.HealthCheck.Application.Catalog.Packages.GetServicePackageById;
using Ksk.Modules.HealthCheck.Domain.Catalog;
using Ksk.Modules.HealthCheck.Domain.Catalog.Entities;
using Ksk.Modules.HealthCheck.Domain.Catalog.Repositories;
using Ksk.Modules.Iam.Contracts;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Catalog;

public sealed class ServicePackageItemTests
{
    private static readonly Guid PackageId = Guid.Parse("00000008-0000-4000-8000-000000000001");
    private static readonly Guid TemplateId = Guid.Parse("00000005-0000-4000-8000-000000000001");

    private static readonly Guid NoiParentId = Guid.Parse("00000003-0000-4000-8000-000000000001");
    private static readonly Guid NgoaiLeafId = Guid.Parse("00000003-0000-4000-8000-000000000010");

    private static readonly Guid ClsGluActiveId = Guid.Parse("00000007-0000-4000-8000-000000000002");
    private static readonly Guid ClsInactiveId = Guid.Parse("00000007-0000-4000-8000-000000000099");
    private static readonly Guid ClsUnknownId = Guid.Parse("00000007-0000-4000-8000-000000000999");

    private readonly InMemoryServicePackageRepository _packageRepository = new();
    private readonly FakeSpecialtyLookup _specialtyLookup = new();
    private readonly FakeDiagnosticServiceLookup _diagnosticLookup = new();
    private readonly AddServicePackageItemCommandHandler _handler;

    public ServicePackageItemTests()
    {
        _packageRepository.Add(new ServicePackage
        {
            Id = PackageId,
            PackageCode = "PKG_WORK_BASIC",
            PackageName = "Gói KSK Đi học / Đi làm chuẩn",
            TemplateVersionId = TemplateId,
            PurposeType = ExamPurposeTypes.StudyOrWork,
            ApplicableGender = ApplicableGenders.All,
            BasePrice = 85000m,
            IsActive = true
        });

        _handler = new AddServicePackageItemCommandHandler(
            _packageRepository,
            _specialtyLookup,
            _diagnosticLookup);
    }

    [Fact]
    public async Task AddServicePackageItem_ShouldBlockNonLeafParentSpecialtyNoi()
    {
        var result = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.ClinicalSpecialty,
                SpecialtyId: NoiParentId,
                DiagnosticServiceId: null),
            CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, result.Error.Type);
        Assert.Equal("Catalog.SpecialtyNotLeaf", result.Error.Code);
    }

    [Fact]
    public async Task AddServicePackageItem_ShouldBlockXorViolations()
    {
        // Both SpecialtyId and DiagnosticServiceId populated
        var bothSetResult = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.ClinicalSpecialty,
                SpecialtyId: NgoaiLeafId,
                DiagnosticServiceId: ClsGluActiveId),
            CancellationToken.None);

        // DIAGNOSTIC_SERVICE with SpecialtyId instead of DiagnosticServiceId
        var swappedResult = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.DiagnosticService,
                SpecialtyId: NgoaiLeafId,
                DiagnosticServiceId: null),
            CancellationToken.None);

        // CLINICAL_SPECIALTY with both null
        var neitherSetResult = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.ClinicalSpecialty,
                SpecialtyId: null,
                DiagnosticServiceId: null),
            CancellationToken.None);

        Assert.True(bothSetResult.IsFailure);
        Assert.Equal("Catalog.InvalidPackageItemXor", bothSetResult.Error.Code);

        Assert.True(swappedResult.IsFailure);
        Assert.Equal("Catalog.InvalidPackageItemXor", swappedResult.Error.Code);

        Assert.True(neitherSetResult.IsFailure);
        Assert.Equal("Catalog.InvalidPackageItemXor", neitherSetResult.Error.Code);
    }

    [Fact]
    public async Task AddServicePackageItem_ShouldBlockMissingOrInactiveDiagnosticService()
    {
        var missingResult = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.DiagnosticService,
                SpecialtyId: null,
                DiagnosticServiceId: ClsUnknownId),
            CancellationToken.None);

        var inactiveResult = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.DiagnosticService,
                SpecialtyId: null,
                DiagnosticServiceId: ClsInactiveId),
            CancellationToken.None);

        Assert.True(missingResult.IsFailure);
        Assert.Equal(ErrorType.NotFound, missingResult.Error.Type);
        Assert.Equal("Catalog.DiagnosticServiceNotFound", missingResult.Error.Code);

        Assert.True(inactiveResult.IsFailure);
        Assert.Equal(ErrorType.Unprocessable, inactiveResult.Error.Type);
        Assert.Equal("Catalog.DiagnosticServiceInactive", inactiveResult.Error.Code);
    }

    [Fact]
    public async Task AddServicePackageItem_ShouldAutoSnapshotDefaultPrices_AndCalculateTotalRetailPrice()
    {
        var addSpecialtyResult = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.ClinicalSpecialty,
                SpecialtyId: NgoaiLeafId,
                DiagnosticServiceId: null,
                ItemPriceSnapshot: null),
            CancellationToken.None);

        var addClsResult = await _handler.Handle(
            new AddServicePackageItemCommand(
                PackageId,
                ServicePackageItemTypes.DiagnosticService,
                SpecialtyId: null,
                DiagnosticServiceId: ClsGluActiveId,
                ItemPriceSnapshot: null),
            CancellationToken.None);

        Assert.True(addSpecialtyResult.IsSuccess);
        Assert.Equal(60000m, addSpecialtyResult.Value.ItemPriceSnapshot);
        Assert.Equal("NGOAI", addSpecialtyResult.Value.ItemCode);

        Assert.True(addClsResult.IsSuccess);
        Assert.Equal(45000m, addClsResult.Value.ItemPriceSnapshot);
        Assert.Equal("CLS_GLU", addClsResult.Value.ItemCode);

        var getHandler = new GetServicePackageByIdQueryHandler(
            _packageRepository,
            _specialtyLookup,
            _diagnosticLookup);

        var pkgResult = await getHandler.Handle(new GetServicePackageByIdQuery(PackageId), CancellationToken.None);
        Assert.True(pkgResult.IsSuccess);
        Assert.Equal(85000m, pkgResult.Value.BasePrice);
        Assert.Equal(105000m, pkgResult.Value.TotalRetailPrice);
        Assert.Equal(2, pkgResult.Value.Items.Count);
    }

    private sealed class FakeSpecialtyLookup : ISpecialtyLookup
    {
        private readonly Dictionary<Guid, SpecialtyLookupDto> _items = new()
        {
            [NoiParentId] = new SpecialtyLookupDto(NoiParentId, null, "NOI", "Nội khoa (Nhóm cha)", false, 0m, true),
            [NgoaiLeafId] = new SpecialtyLookupDto(NgoaiLeafId, null, "NGOAI", "Ngoại khoa", true, 60000m, true)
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

    private sealed class FakeDiagnosticServiceLookup : IDiagnosticServiceLookup
    {
        private readonly Dictionary<Guid, DiagnosticServiceLookupDto> _items = new()
        {
            [ClsGluActiveId] = new DiagnosticServiceLookupDto(
                ClsGluActiveId, "CLS_GLU", "Định lượng Glucose máu đói", "BIOCHEMISTRY", "NUMERIC", "mmol/L", 45000m, true),
            [ClsInactiveId] = new DiagnosticServiceLookupDto(
                ClsInactiveId, "CLS_OLD", "Dịch vụ ngừng triển khai", "BIOCHEMISTRY", "NUMERIC", "mmol/L", 30000m, false)
        };

        public Task<DiagnosticServiceLookupDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.GetValueOrDefault(id));

        public Task<IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<Guid, DiagnosticServiceLookupDto> dict = ids
                .Distinct()
                .Where(_items.ContainsKey)
                .ToDictionary(id => id, id => _items[id]);

            return Task.FromResult(dict);
        }

        public Task<bool> ExistsActiveAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.TryGetValue(id, out var d) && d.IsActive);
    }

    private sealed class InMemoryServicePackageRepository : IServicePackageRepository
    {
        private readonly List<ServicePackage> _packages = [];

        public Task<IReadOnlyList<ServicePackage>> ListWithDetailsAsync(
            string? purposeType,
            string? gender,
            bool? activeOnly,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ServicePackage>>(_packages);

        public Task<ServicePackage?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_packages.FirstOrDefault(p => p.Id == id));

        public Task<bool> ExistsByCodeAsync(string packageCode, Guid? excludeId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_packages.Any(p => p.PackageCode == packageCode && (!excludeId.HasValue || p.Id != excludeId.Value)));

        public Task<ServicePackageItem?> GetItemByIdAsync(Guid servicePackageId, Guid itemId, CancellationToken cancellationToken = default)
        {
            var pkg = _packages.FirstOrDefault(p => p.Id == servicePackageId);
            return Task.FromResult(pkg?.Items.FirstOrDefault(i => i.Id == itemId));
        }

        public Task<bool> HasSpecialtyItemAsync(Guid servicePackageId, Guid specialtyId, CancellationToken cancellationToken = default)
        {
            var pkg = _packages.FirstOrDefault(p => p.Id == servicePackageId);
            return Task.FromResult(pkg?.Items.Any(i => i.SpecialtyId == specialtyId) == true);
        }

        public Task<bool> HasDiagnosticServiceItemAsync(Guid servicePackageId, Guid diagnosticServiceId, CancellationToken cancellationToken = default)
        {
            var pkg = _packages.FirstOrDefault(p => p.Id == servicePackageId);
            return Task.FromResult(pkg?.Items.Any(i => i.DiagnosticServiceId == diagnosticServiceId) == true);
        }

        public void Add(ServicePackage servicePackage) => _packages.Add(servicePackage);

        public void AddItem(ServicePackageItem item)
        {
            var pkg = _packages.First(p => p.Id == item.ServicePackageId);
            pkg.Items.Add(item);
        }

        public void RemoveItem(ServicePackageItem item)
        {
            var pkg = _packages.First(p => p.Id == item.ServicePackageId);
            pkg.Items.Remove(item);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
