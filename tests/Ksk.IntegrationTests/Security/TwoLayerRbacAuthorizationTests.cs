using System.Net;
using System.Net.Http.Json;
using Ksk.IntegrationTests.Infrastructure;
using Ksk.Modules.HealthCheck.Application.Ksk.ClinicalStations.Dtos;
using Ksk.Modules.Iam.Application.Practitioners.Dtos;
using Ksk.Modules.Iam.Application.Users.Dtos;

namespace Ksk.IntegrationTests.Security;

[Collection(IntegrationTestCollection.Name)]
public sealed class TwoLayerRbacAuthorizationTests(PostgreSqlWebAppFixture fixture)
{
    [Fact]
    public async Task Receptionist_ShouldReceive403_OnBillingAndConclusionEndpoints()
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");

        var billingResponse = await receptionistClient.PostAsJsonAsync(
            "/api/v1/billing/payments",
            new
            {
                examCaseId = IntegrationTestIds.SeededCase4Ready,
                paymentMethod = "CASH"
            });
        Assert.Equal(HttpStatusCode.Forbidden, billingResponse.StatusCode);

        var concludeResponse = await receptionistClient.PostAsJsonAsync(
            $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase4Ready}/conclude",
            new
            {
                finalClassification = 2,
                rowVersion = 1
            });
        Assert.Equal(HttpStatusCode.Forbidden, concludeResponse.StatusCode);
    }

    [Fact]
    public async Task InternalMedicineDoctor_CanExamineChildOfNoi_AndIsBlocked403OnMatAndRhm()
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");
        using var cashierClient = await fixture.CreateAuthenticatedClientAsync("thungan01");
        using var bsNoiClient = await fixture.CreateAuthenticatedClientAsync("bs.noi01");

        var patient = await IntegrationTestHelpers.CreatePatientAsync(
            receptionistClient,
            "Trần Kiểm Thử Phân Quyền",
            "MALE");
        var examCase = await IntegrationTestHelpers.RegisterIndividualCaseAsync(
            receptionistClient,
            patient.Id,
            IntegrationTestIds.PackagePeriodicMale);
        await IntegrationTestHelpers.ConfirmUpfrontPaymentAsync(cashierClient, examCase.Id);

        var noiStation = examCase.Stations.Single(s => s.SpecialtyId == IntegrationTestIds.SpecialtyNoiTuanHoan);
        var matStation = examCase.Stations.Single(s => s.SpecialtyId == IntegrationTestIds.SpecialtyMat);
        var rhmStation = examCase.Stations.Single(s => s.SpecialtyId == IntegrationTestIds.SpecialtyRhm);

        // Authorized via parent specialty NOI -> child NOI_TUAN_HOAN
        var noiDetailResp = await bsNoiClient.GetAsync($"/api/v1/exam-cases/{examCase.Id}/stations/{noiStation.Id}");
        Assert.Equal(HttpStatusCode.OK, noiDetailResp.StatusCode);
        var noiDetail = await noiDetailResp.Content.ReadFromJsonAsync<ClinicalStationDetailDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(noiDetail);

        var examineNoiResp = await bsNoiClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{noiStation.Id}/examine",
            new
            {
                targetStatus = "COMPLETED",
                specialtyConclusion = "Tuần hoàn bình thường",
                specialtyClassification = 1,
                observations = IntegrationTestHelpers.BuildNormalObservations(noiDetail),
                rowVersion = noiDetail.RowVersion
            });
        Assert.Equal(HttpStatusCode.OK, examineNoiResp.StatusCode);

        // Unauthorized for MAT and RHM (Layer 2 Specialty Authorization)
        var matDetail = await bsNoiClient.GetFromJsonAsync<ClinicalStationDetailDto>(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{matStation.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(matDetail);

        var examineMatResp = await bsNoiClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{matStation.Id}/examine",
            new
            {
                targetStatus = "IN_PROGRESS",
                specialtyConclusion = "Thử ghi trái chuyên khoa",
                specialtyClassification = 1,
                observations = IntegrationTestHelpers.BuildNormalObservations(matDetail),
                rowVersion = matDetail.RowVersion
            });
        Assert.Equal(HttpStatusCode.Forbidden, examineMatResp.StatusCode);
        Assert.Equal("Iam.SpecialtyNotAuthorized", await IntegrationTestHelpers.ReadProblemCodeAsync(examineMatResp));

        var rhmDetail = await bsNoiClient.GetFromJsonAsync<ClinicalStationDetailDto>(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{rhmStation.Id}",
            PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(rhmDetail);

        var examineRhmResp = await bsNoiClient.PutAsJsonAsync(
            $"/api/v1/exam-cases/{examCase.Id}/stations/{rhmStation.Id}/examine",
            new
            {
                targetStatus = "IN_PROGRESS",
                specialtyConclusion = "Thử ghi trái chuyên khoa RHM",
                specialtyClassification = 1,
                observations = IntegrationTestHelpers.BuildNormalObservations(rhmDetail),
                rowVersion = rhmDetail.RowVersion
            });
        Assert.Equal(HttpStatusCode.Forbidden, examineRhmResp.StatusCode);
        Assert.Equal("Iam.SpecialtyNotAuthorized", await IntegrationTestHelpers.ReadProblemCodeAsync(examineRhmResp));
    }

    [Fact]
    public async Task ConcludeCase_ShouldReturn403_WhenCannotConcludeKskOrLicenseExpired()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin");
        var suffix = PostgreSqlWebAppFixture.NextUniqueSuffix();
        var tempUsername = $"doc.it.{suffix.ToLowerInvariant()}";
        const string tempPassword = "KskTest@2026!";

        var createUserResp = await adminClient.PostAsJsonAsync(
            "/api/v1/users",
            new
            {
                username = tempUsername,
                password = tempPassword,
                fullName = $"BS. Thử nghiệm {suffix}",
                email = $"{tempUsername}@ksk-test.local",
                roles = new[] { "CONCLUDING_DOCTOR" },
                isActive = true
            });
        Assert.Equal(HttpStatusCode.Created, createUserResp.StatusCode);
        var createdUser = await createUserResp.Content.ReadFromJsonAsync<UserAccountDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(createdUser);

        // 1. Valid license but canConcludeKsk = false
        var createPracResp = await adminClient.PostAsJsonAsync(
            "/api/v1/practitioners",
            new
            {
                userAccountId = createdUser.Id,
                practitionerCode = $"IT-{suffix}",
                fullName = createdUser.FullName,
                professionalTitle = "Bác sĩ đa khoa",
                licenseNumber = $"GPHN-IT-{suffix}",
                licenseIssuedDate = new DateOnly(2022, 1, 1),
                licenseExpiryDate = new DateOnly(2032, 1, 1),
                canConcludeKsk = false,
                signatureImageUrl = (string?)null,
                isActive = true
            });
        Assert.Equal(HttpStatusCode.Created, createPracResp.StatusCode);
        var createdPrac = await createPracResp.Content.ReadFromJsonAsync<PractitionerDto>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(createdPrac);

        using var tempDocClient = await fixture.CreateAuthenticatedClientAsync(tempUsername, tempPassword);

        try
        {
            var deniedNoPrivilege = await tempDocClient.PostAsJsonAsync(
                $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase4Ready}/conclude",
                new { finalClassification = 2, rowVersion = 1 });
            Assert.Equal(HttpStatusCode.Forbidden, deniedNoPrivilege.StatusCode);
            Assert.Equal("Iam.CannotConcludeKsk", await IntegrationTestHelpers.ReadProblemCodeAsync(deniedNoPrivilege));

            // 2. Grant canConcludeKsk = true but set expired license
            var expireResp = await adminClient.PutAsJsonAsync(
                $"/api/v1/practitioners/{createdPrac.Id}",
                new
                {
                    userAccountId = createdUser.Id,
                    practitionerCode = createdPrac.PractitionerCode,
                    fullName = createdPrac.FullName,
                    professionalTitle = createdPrac.ProfessionalTitle,
                    licenseNumber = createdPrac.LicenseNumber,
                    licenseIssuedDate = new DateOnly(2020, 1, 1),
                    licenseExpiryDate = new DateOnly(2024, 1, 1),
                    canConcludeKsk = true,
                    signatureImageUrl = (string?)null,
                    isActive = true
                });
            Assert.Equal(HttpStatusCode.OK, expireResp.StatusCode);

            var deniedExpired = await tempDocClient.PostAsJsonAsync(
                $"/api/v1/exam-cases/{IntegrationTestIds.SeededCase4Ready}/conclude",
                new { finalClassification = 2, rowVersion = 1 });
            Assert.Equal(HttpStatusCode.Forbidden, deniedExpired.StatusCode);
            Assert.Equal("Iam.LicenseExpired", await IntegrationTestHelpers.ReadProblemCodeAsync(deniedExpired));
        }
        finally
        {
            await adminClient.PatchAsJsonAsync(
                $"/api/v1/users/{createdUser.Id}/status",
                new { isActive = false });
        }
    }
}
