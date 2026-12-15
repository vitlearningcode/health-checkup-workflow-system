using Ksk.Modules.Iam.Domain.Entities;
using Ksk.Modules.Iam.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ksk.UnitTests.Iam;

public sealed class IamDbContextMappingTests
{
    [Fact]
    public void OnModelCreating_ShouldMapAllFourIamTables_AndVarchar40ArrayForRoles()
    {
        var options = new DbContextOptionsBuilder<IamDbContext>()
            .UseNpgsql("Host=localhost;Database=health_check_db;Username=postgres;Password=test")
            .Options;

        using var dbContext = new IamDbContext(options);

        var userEntity = dbContext.Model.FindEntityType(typeof(UserAccount));
        var practitionerEntity = dbContext.Model.FindEntityType(typeof(Practitioner));
        var specialtyEntity = dbContext.Model.FindEntityType(typeof(Specialty));
        var practitionerSpecialtyEntity = dbContext.Model.FindEntityType(typeof(PractitionerSpecialty));

        Assert.NotNull(userEntity);
        Assert.NotNull(practitionerEntity);
        Assert.NotNull(specialtyEntity);
        Assert.NotNull(practitionerSpecialtyEntity);

        Assert.Equal("iam", userEntity!.GetSchema());
        Assert.Equal("user_accounts", userEntity.GetTableName());

        Assert.Equal("iam", practitionerEntity!.GetSchema());
        Assert.Equal("practitioners", practitionerEntity.GetTableName());

        Assert.Equal("iam", specialtyEntity!.GetSchema());
        Assert.Equal("specialties", specialtyEntity.GetTableName());

        Assert.Equal("iam", practitionerSpecialtyEntity!.GetSchema());
        Assert.Equal("practitioner_specialties", practitionerSpecialtyEntity.GetTableName());

        var rolesProperty = userEntity.FindProperty(nameof(UserAccount.Roles));
        Assert.NotNull(rolesProperty);
        Assert.Equal("roles", rolesProperty!.GetColumnName());
        Assert.Equal("varchar(40)[]", rolesProperty.GetColumnType());
    }
}
