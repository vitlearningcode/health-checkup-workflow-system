using Ksk.Modules.Iam.Application.Authorization;
using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Domain.Repositories;
using Ksk.SharedKernel.Abstractions;
using Ksk.SharedKernel.Results;

namespace Ksk.UnitTests.Iam;

public sealed class PractitionerAuthorizerTests
{
    private static readonly Guid AdminUserId = Guid.Parse("00000001-0000-4000-8000-000000000001");
    private static readonly Guid BsNoiUserId = Guid.Parse("00000001-0000-4000-8000-000000000005");
    private static readonly Guid BsNgoaiUserId = Guid.Parse("00000001-0000-4000-8000-000000000006");
    private static readonly Guid BsExpiredUserId = Guid.Parse("00000001-0000-4000-8000-000000000099");

    private static readonly Guid NoiParentId = Guid.Parse("00000003-0000-4000-8000-000000000001");
    private static readonly Guid NoiTuanHoanId = Guid.Parse("00000003-0000-4000-8000-000000000002");
    private static readonly Guid NoiTamThanId = Guid.Parse("00000003-0000-4000-8000-000000000009");
    private static readonly Guid NgoaiId = Guid.Parse("00000003-0000-4000-8000-000000000010");
    private static readonly Guid MatId = Guid.Parse("00000003-0000-4000-8000-000000000012");

    private readonly FakeClock _clock = new(new DateOnly(2026, 12, 15));
    private readonly InMemoryIamAuthRepository _repository = new();
    private readonly PractitionerAuthorizer _authorizer;

    public PractitionerAuthorizerTests()
    {
        _authorizer = new PractitionerAuthorizer(_repository, _clock);
    }

    [Fact]
    public async Task AuthorizeSpecialtyStationAsync_ShouldAllowNoiParentPractitioner_ToSignChildNoiTuanHoan()
    {
        var result = await _authorizer.AuthorizeSpecialtyStationAsync(BsNoiUserId, NoiTuanHoanId);

        Assert.True(result.IsSuccess);
        Assert.Equal("BS-001", result.Value.PractitionerCode);
        Assert.True(result.Value.CanConcludeKsk);
    }

    [Theory]
    [InlineData("00000003-0000-4000-8000-000000000002")]
    [InlineData("00000003-0000-4000-8000-000000000003")]
    [InlineData("00000003-0000-4000-8000-000000000004")]
    [InlineData("00000003-0000-4000-8000-000000000005")]
    [InlineData("00000003-0000-4000-8000-000000000006")]
    [InlineData("00000003-0000-4000-8000-000000000007")]
    [InlineData("00000003-0000-4000-8000-000000000008")]
    [InlineData("00000003-0000-4000-8000-000000000009")]
    public async Task AuthorizeSpecialtyStationAsync_ShouldAllowNoiParentPractitioner_ForAllEightChildSpecialties(string childId)
    {
        var result = await _authorizer.AuthorizeSpecialtyStationAsync(BsNoiUserId, Guid.Parse(childId));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task AuthorizeSpecialtyStationAsync_ShouldBlockNoiPractitioner_OnUnassignedMatSpecialty()
    {
        var result = await _authorizer.AuthorizeSpecialtyStationAsync(BsNoiUserId, MatId);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("Iam.SpecialtyNotAuthorized", result.Error.Code);
    }

    [Fact]
    public async Task AuthorizeSpecialtyStationAsync_ShouldBlockParentGroupSpecialtyDirectly()
    {
        var result = await _authorizer.AuthorizeSpecialtyStationAsync(BsNoiUserId, NoiParentId);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("Iam.SpecialtyNotLeaf", result.Error.Code);
    }

    [Fact]
    public async Task AuthorizeSpecialtyStationAsync_ShouldBlock_WhenLicenseExpired()
    {
        var result = await _authorizer.AuthorizeSpecialtyStationAsync(BsExpiredUserId, NgoaiId);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("Iam.LicenseExpired", result.Error.Code);
    }

    [Fact]
    public async Task AuthorizeSpecialtyStationAsync_ShouldBlock_WhenAssignmentExpired()
    {
        var clockAfterExpiry = new FakeClock(new DateOnly(2027, 01, 01));
        var authorizer = new PractitionerAuthorizer(_repository, clockAfterExpiry);

        var result = await authorizer.AuthorizeSpecialtyStationAsync(BsNgoaiUserId, NgoaiId);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("Iam.SpecialtyNotAuthorized", result.Error.Code);
    }

    [Fact]
    public async Task AuthorizeConclusionAsync_ShouldAllowConcludingDoctor_AndBlockNonConcludingDoctor()
    {
        var allowed = await _authorizer.AuthorizeConclusionAsync(BsNoiUserId);
        var denied = await _authorizer.AuthorizeConclusionAsync(BsNgoaiUserId);

        Assert.True(allowed.IsSuccess);
        Assert.True(denied.IsFailure);
        Assert.Equal(ErrorType.Forbidden, denied.Error.Type);
        Assert.Equal("Iam.CannotConcludeKsk", denied.Error.Code);
    }

    [Fact]
    public async Task AuthorizeActiveLicenseAsync_ShouldBlock_WhenUserHasNoPractitionerRecord()
    {
        var result = await _authorizer.AuthorizeActiveLicenseAsync(AdminUserId);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Equal("Iam.PractitionerNotLinked", result.Error.Code);
    }

    private sealed class FakeClock(DateOnly today) : IClock
    {
        public DateTimeOffset UtcNow => new(Today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        public DateOnly Today { get; } = today;
    }

    private sealed class InMemoryIamAuthRepository : IIamAuthRepository
    {
        private readonly Dictionary<Guid, Specialty> _specialties;
        private readonly Dictionary<Guid, Practitioner> _practitionersByUserId;

        public InMemoryIamAuthRepository()
        {
            var noi = new Specialty
            {
                Id = NoiParentId,
                ParentSpecialtyId = null,
                Code = "NOI",
                Name = "Nội khoa (Nhóm cha)",
                IsLeaf = false,
                DefaultPrice = 0,
                DisplayOrder = 1,
                IsActive = true
            };

            var childDefs = new (string Id, string Code, string Name, short Order)[]
            {
                ("00000003-0000-4000-8000-000000000002", "NOI_TUAN_HOAN", "a. Tuần hoàn", 2),
                ("00000003-0000-4000-8000-000000000003", "NOI_HO_HAP", "b. Hô hấp", 3),
                ("00000003-0000-4000-8000-000000000004", "NOI_TIEU_HOA", "c. Tiêu hóa", 4),
                ("00000003-0000-4000-8000-000000000005", "NOI_THAN_TN", "d. Thận - Tiết niệu", 5),
                ("00000003-0000-4000-8000-000000000006", "NOI_NOI_TIET", "đ. Nội tiết", 6),
                ("00000003-0000-4000-8000-000000000007", "NOI_CO_XK", "e. Cơ - Xương - Khớp", 7),
                ("00000003-0000-4000-8000-000000000008", "NOI_THAN_KINH", "g. Thần kinh", 8),
                (NoiTamThanId.ToString(), "NOI_TAM_THAN", "h. Tâm thần", 9)
            };

            _specialties = new Dictionary<Guid, Specialty> { [noi.Id] = noi };
            foreach (var def in childDefs)
            {
                var spec = new Specialty
                {
                    Id = Guid.Parse(def.Id),
                    ParentSpecialtyId = NoiParentId,
                    ParentSpecialty = noi,
                    Code = def.Code,
                    Name = def.Name,
                    IsLeaf = true,
                    DefaultPrice = 50000m,
                    DisplayOrder = def.Order,
                    IsActive = true
                };
                _specialties[spec.Id] = spec;
            }

            var ngoai = new Specialty
            {
                Id = NgoaiId,
                ParentSpecialtyId = null,
                Code = "NGOAI",
                Name = "Ngoại khoa",
                IsLeaf = true,
                DefaultPrice = 60000m,
                DisplayOrder = 10,
                IsActive = true
            };

            var mat = new Specialty
            {
                Id = MatId,
                ParentSpecialtyId = null,
                Code = "MAT",
                Name = "Mắt",
                IsLeaf = true,
                DefaultPrice = 60000m,
                DisplayOrder = 12,
                IsActive = true
            };

            _specialties[ngoai.Id] = ngoai;
            _specialties[mat.Id] = mat;

            var bsNoi = new Practitioner
            {
                Id = Guid.Parse("00000002-0000-4000-8000-000000000002"),
                UserAccountId = BsNoiUserId,
                PractitionerCode = "BS-001",
                FullName = "Nguyễn Minh Tuấn",
                ProfessionalTitle = "Bác sĩ CKII Nội tổng hợp",
                LicenseNumber = "001829/AG-GPHN",
                LicenseIssuedDate = new DateOnly(2018, 6, 1),
                LicenseExpiryDate = new DateOnly(2033, 6, 1),
                CanConcludeKsk = true,
                IsActive = true,
                PractitionerSpecialties =
                [
                    new PractitionerSpecialty
                    {
                        Id = Guid.Parse("00000004-0000-4000-8000-000000000001"),
                        SpecialtyId = NoiParentId,
                        Specialty = noi,
                        AssignmentDecisionNo = "QĐ-101/2026-KSK",
                        EffectiveFrom = new DateOnly(2026, 1, 1),
                        EffectiveTo = null,
                        IsActive = true
                    }
                ]
            };

            var bsNgoai = new Practitioner
            {
                Id = Guid.Parse("00000002-0000-4000-8000-000000000003"),
                UserAccountId = BsNgoaiUserId,
                PractitionerCode = "BS-002",
                FullName = "Trần Văn Hùng",
                ProfessionalTitle = "Bác sĩ CKI Ngoại - Da liễu",
                LicenseNumber = "002314/AG-GPHN",
                LicenseIssuedDate = new DateOnly(2020, 1, 10),
                LicenseExpiryDate = new DateOnly(2030, 1, 10),
                CanConcludeKsk = false,
                IsActive = true,
                PractitionerSpecialties =
                [
                    new PractitionerSpecialty
                    {
                        Id = Guid.Parse("00000004-0000-4000-8000-000000000002"),
                        SpecialtyId = NgoaiId,
                        Specialty = ngoai,
                        AssignmentDecisionNo = "QĐ-102/2026-KSK",
                        EffectiveFrom = new DateOnly(2026, 1, 1),
                        EffectiveTo = new DateOnly(2026, 12, 31),
                        IsActive = true
                    }
                ]
            };

            var bsExpired = new Practitioner
            {
                Id = Guid.NewGuid(),
                UserAccountId = BsExpiredUserId,
                PractitionerCode = "BS-EXP",
                FullName = "Bác sĩ Hết Hạn",
                ProfessionalTitle = "Bác sĩ",
                LicenseNumber = "009999/AG-GPHN",
                LicenseIssuedDate = new DateOnly(2015, 1, 1),
                LicenseExpiryDate = new DateOnly(2025, 12, 31),
                CanConcludeKsk = false,
                IsActive = true,
                PractitionerSpecialties =
                [
                    new PractitionerSpecialty
                    {
                        Id = Guid.NewGuid(),
                        SpecialtyId = NgoaiId,
                        Specialty = ngoai,
                        AssignmentDecisionNo = "QĐ-099/2025-KSK",
                        EffectiveFrom = new DateOnly(2025, 1, 1),
                        EffectiveTo = null,
                        IsActive = true
                    }
                ]
            };

            _practitionersByUserId = new Dictionary<Guid, Practitioner>
            {
                [BsNoiUserId] = bsNoi,
                [BsNgoaiUserId] = bsNgoai,
                [BsExpiredUserId] = bsExpired
            };
        }

        public Task<UserAccount?> GetUserWithPractitionerByUsernameAsync(
            string username,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<UserAccount?>(null);

        public Task<UserAccount?> GetUserWithPractitionerByIdAsync(
            Guid userId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<UserAccount?>(null);

        public Task<Practitioner?> GetPractitionerWithSpecialtiesByUserIdAsync(
            Guid userAccountId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_practitionersByUserId.GetValueOrDefault(userAccountId));

        public Task<Practitioner?> GetPractitionerByIdAsync(
            Guid practitionerId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_practitionersByUserId.Values.FirstOrDefault(p => p.Id == practitionerId));

        public Task<Specialty?> GetSpecialtyByIdAsync(
            Guid specialtyId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_specialties.GetValueOrDefault(specialtyId));

        public Task<IReadOnlyList<Specialty>> GetActiveLeafSpecialtiesByParentIdsAsync(
            IReadOnlyCollection<Guid> parentSpecialtyIds,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Specialty> result = _specialties.Values
                .Where(s => s.IsActive && s.IsLeaf && s.ParentSpecialtyId.HasValue &&
                            parentSpecialtyIds.Contains(s.ParentSpecialtyId.Value))
                .OrderBy(s => s.DisplayOrder)
                .ToList();

            return Task.FromResult(result);
        }
    }
}
