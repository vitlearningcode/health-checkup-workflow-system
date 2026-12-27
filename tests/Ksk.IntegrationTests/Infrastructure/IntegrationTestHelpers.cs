using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using Ksk.Modules.HealthCheck.Application.Corporate.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.HealthCheck.Application.Ksk.Dtos;
using Ksk.Modules.HealthCheck.Domain.Ksk.Services;

namespace Ksk.IntegrationTests.Infrastructure;

internal static class IntegrationTestIds
{
    public static readonly Guid SpecialtyNoiParent = Guid.Parse("00000003-0000-4000-8000-000000000001");
    public static readonly Guid SpecialtyNoiTuanHoan = Guid.Parse("00000003-0000-4000-8000-000000000002");
    public static readonly Guid SpecialtyNoiNoiTiet = Guid.Parse("00000003-0000-4000-8000-000000000006");
    public static readonly Guid SpecialtyNgoai = Guid.Parse("00000003-0000-4000-8000-000000000010");
    public static readonly Guid SpecialtySanPk = Guid.Parse("00000003-0000-4000-8000-000000000011");
    public static readonly Guid SpecialtyMat = Guid.Parse("00000003-0000-4000-8000-000000000012");
    public static readonly Guid SpecialtyTmh = Guid.Parse("00000003-0000-4000-8000-000000000013");
    public static readonly Guid SpecialtyRhm = Guid.Parse("00000003-0000-4000-8000-000000000014");
    public static readonly Guid SpecialtyDaLieu = Guid.Parse("00000003-0000-4000-8000-000000000015");

    public static readonly Guid PackageWorkBasic = Guid.Parse("00000008-0000-4000-8000-000000000001");
    public static readonly Guid PackagePeriodicMale = Guid.Parse("00000008-0000-4000-8000-000000000002");
    public static readonly Guid PackagePeriodicFemale = Guid.Parse("00000008-0000-4000-8000-000000000003");

    public static readonly Guid DiagnosticGlu = Guid.Parse("00000007-0000-4000-8000-000000000002");
    public static readonly Guid DiagnosticEcg = Guid.Parse("00000007-0000-4000-8000-000000000010");

    public static readonly Guid SeededCase4Ready = Guid.Parse("00000014-0000-4000-8000-000000000004");
    public static readonly Guid SeededCase5Locked = Guid.Parse("00000014-0000-4000-8000-000000000005");
    public static readonly Guid SeededCase5NoiTuanHoanStation = Guid.Parse("00000016-0000-4000-8000-000000000055");
    public static readonly Guid SeededCase5GluOrder = Guid.Parse("00000020-0000-4000-8000-000000000035");
}

internal static class IntegrationTestHelpers
{
    public static async Task<PatientDto> CreatePatientAsync(
        HttpClient receptionistClient,
        string fullName,
        string gender,
        DateOnly? dateOfBirth = null,
        string? citizenId = null)
    {
        var response = await receptionistClient.PostAsJsonAsync(
            "/api/v1/patients",
            new
            {
                citizenIdType = "CCCD",
                nationalityCode = "VN",
                citizenId = citizenId ?? PostgreSqlWebAppFixture.NextUniqueCccd(),
                citizenIdIssuedDate = new DateOnly(2022, 5, 10),
                citizenIdIssuedPlace = "Cục Cảnh sát QLHC về TTXH",
                fullName,
                dateOfBirth = dateOfBirth ?? new DateOnly(1995, 6, 15),
                gender,
                ethnicity = "Kinh",
                bloodType = "O+",
                phoneNumber = "0912345678",
                currentProvince = "Tỉnh An Giang",
                currentWard = "Phường Mỹ Bình",
                currentStreetAddress = "18 Đường Tôn Đức Thắng",
                occupation = "Kỹ sư phần mềm",
                workplaceName = "Công ty Kiểm thử KSK",
                latestPortraitUrl = (string?)null
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<PatientDto>(PostgreSqlWebAppFixture.JsonOptions);
        return dto ?? throw new InvalidOperationException("CreatePatient returned null DTO.");
    }

    public static async Task<ExamCaseDetailDto> RegisterIndividualCaseAsync(
        HttpClient receptionistClient,
        Guid patientId,
        Guid servicePackageId,
        string purposeType = "PERIODIC")
    {
        var response = await receptionistClient.PostAsJsonAsync(
            "/api/v1/exam-cases/individual",
            new
            {
                patientId,
                purposeType,
                servicePackageId,
                extraSpecialtyIds = Array.Empty<Guid>(),
                extraDiagnosticServiceIds = Array.Empty<Guid>(),
                requiresVitals = true,
                subjectCategory = "Cá nhân kiểm thử tích hợp",
                paymentSource = "Tự chi trả",
                examReason = "Kiểm thử tự động quy trình KSK Mẫu 03",
                guardianSnapshot = (object?)null,
                portraitImageUrl = (string?)null,
                medicalHistory = MedicalHistoryPayloadDto.CreateDefault(),
                consentAccepted = true
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<ExamCaseDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        return dto ?? throw new InvalidOperationException("RegisterIndividualExamCase returned null DTO.");
    }

    public static async Task ConfirmUpfrontPaymentAsync(
        HttpClient cashierClient,
        Guid examCaseId,
        string paymentMethod = "CASH")
    {
        var response = await cashierClient.PostAsJsonAsync(
            "/api/v1/billing/payments",
            new
            {
                examCaseId,
                paymentMethod
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    public static async Task<CorporateContractDto> CreateCorporateContractAsync(
        HttpClient receptionistClient,
        string? contractCode = null)
    {
        var code = contractCode ?? $"HD-IT-{PostgreSqlWebAppFixture.NextUniqueSuffix()}";
        var response = await receptionistClient.PostAsJsonAsync(
            "/api/v1/corporate-contracts",
            new
            {
                contractCode = code,
                companyName = $"Công ty TNHH Kiểm thử {code}",
                taxCode = "1601234567",
                contactPerson = "Nguyễn Thị HR",
                contactPhone = "0909111222",
                defaultPackageMaleId = IntegrationTestIds.PackagePeriodicMale,
                defaultPackageFemaleId = IntegrationTestIds.PackagePeriodicFemale,
                expectedHeadcount = 10,
                startDate = new DateOnly(2026, 1, 1),
                endDate = new DateOnly(2026, 12, 31),
                status = "ACTIVE"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dto = await response.Content.ReadFromJsonAsync<CorporateContractDto>(PostgreSqlWebAppFixture.JsonOptions);
        return dto ?? throw new InvalidOperationException("CreateCorporateContract returned null DTO.");
    }

    public static byte[] BuildCorporateEmployeesExcelBytes(
        params (string CitizenId, string FullName, string Dob, string Gender, string Province, string Ward)[] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("DanhSachNhanSu");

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

        for (var c = 1; c <= headers.Length; c++)
        {
            ws.Cell(1, c).Value = headers[c - 1];
        }

        ws.Column(1).Style.NumberFormat.Format = "@";
        ws.Column(5).Style.NumberFormat.Format = "@";

        for (var i = 0; i < rows.Length; i++)
        {
            var r = i + 2;
            var item = rows[i];
            ws.Cell(r, 1).Value = item.CitizenId;
            ws.Cell(r, 2).Value = item.FullName;
            ws.Cell(r, 3).Value = item.Dob;
            ws.Cell(r, 4).Value = item.Gender;
            ws.Cell(r, 5).Value = "0912345678";
            ws.Cell(r, 6).Value = item.Province;
            ws.Cell(r, 7).Value = item.Ward;
            ws.Cell(r, 8).Value = "Số 10 Đường Kiểm Thử";
            ws.Cell(r, 9).Value = "Nhân viên";
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public static List<ParameterObservationInput> BuildNormalObservations(ClinicalStationDetailDto station)
    {
        var list = new List<ParameterObservationInput>(station.Parameters.Count);
        foreach (var param in station.Parameters)
        {
            switch (param.DataType)
            {
                case "NUMERIC":
                    var val = param.NormalMinMale ?? param.NormalMinFemale ?? param.ValidMin ?? 1m;
                    if (param.NormalMinMale.HasValue && param.NormalMaxMale.HasValue)
                    {
                        val = Math.Round((param.NormalMinMale.Value + param.NormalMaxMale.Value) / 2m, 1);
                    }
                    else if (param.NormalMinFemale.HasValue && param.NormalMaxFemale.HasValue)
                    {
                        val = Math.Round((param.NormalMinFemale.Value + param.NormalMaxFemale.Value) / 2m, 1);
                    }

                    list.Add(new ParameterObservationInput(param.ParameterDefId, val, null, null, null, "NORMAL", null));
                    break;

                case "TEXT":
                    list.Add(new ParameterObservationInput(param.ParameterDefId, null, "Bình thường", null, null, "NORMAL", null));
                    break;

                case "BOOLEAN":
                    list.Add(new ParameterObservationInput(param.ParameterDefId, null, null, false, null, "NORMAL", null));
                    break;

                case "ENUM":
                    var firstCode = ExtractFirstEnumCode(param.EnumOptionsJson);
                    list.Add(new ParameterObservationInput(param.ParameterDefId, null, null, null, firstCode, "NORMAL", null));
                    break;
            }
        }

        return list;
    }

    private static string ExtractFirstEnumCode(string? enumOptionsJson)
    {
        if (string.IsNullOrWhiteSpace(enumOptionsJson))
        {
            return "NORMAL";
        }

        using var doc = JsonDocument.Parse(enumOptionsJson);
        if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0)
        {
            var first = doc.RootElement[0];
            if (first.ValueKind == JsonValueKind.Object && first.TryGetProperty("code", out var codeProp))
            {
                return codeProp.GetString() ?? "NORMAL";
            }

            if (first.ValueKind == JsonValueKind.String)
            {
                return first.GetString() ?? "NORMAL";
            }
        }

        return "NORMAL";
    }

    public static async Task<string?> ReadProblemCodeAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("code", out var codeProp))
        {
            return codeProp.GetString();
        }

        return null;
    }
}
