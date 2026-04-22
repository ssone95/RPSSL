using RPSSL.Application.Data.Database.Repositories;
using RPSSL.Core.Entities.Users;

namespace RPSSL.Application.Tests.Repositories;

[TestClass]
[DoNotParallelize]
public class UserRepositoryTests : RepositoryIntegrationTestBase
{
    private UserRepository _repo = null!;

    [TestInitialize]
    public async Task Setup()
    {
        _repo = new UserRepository(DbConnection);
        await CleanTablesAsync("users");
    }

    [TestMethod]
    public async Task UpsertAsync_InsertPath_CreatesNewUser()
    {
        var externalId = Guid.NewGuid();
        var entity = new UserEntity
        {
            ExternalId = externalId,
            Username = "testuser",
            Email = "test@example.com"
        };

        var result = await _repo.UpsertAsync(entity, CancellationToken.None);

        Assert.IsGreaterThan(0, result.Id);
        Assert.AreEqual("testuser", result.Username);
        Assert.AreEqual("test@example.com", result.Email);
        Assert.AreNotEqual(Guid.Empty, result.Guid);
    }

    [TestMethod]
    public async Task UpsertAsync_UpdatePath_UpdatesUsernameAndEmail()
    {
        var externalId = Guid.NewGuid();
        var original = new UserEntity
        {
            ExternalId = externalId,
            Username = "original",
            Email = "original@example.com"
        };

        await _repo.UpsertAsync(original, CancellationToken.None);

        var updated = new UserEntity
        {
            ExternalId = externalId,
            Username = "updated",
            Email = "updated@example.com"
        };

        var result = await _repo.UpsertAsync(updated, CancellationToken.None);

        Assert.AreEqual("updated", result.Username);
        Assert.AreEqual("updated@example.com", result.Email);
    }

    [TestMethod]
    public async Task UpsertAsync_UpdatePath_RetainsSameId()
    {
        var externalId = Guid.NewGuid();
        var original = new UserEntity { ExternalId = externalId, Username = "u1" };
        var first = await _repo.UpsertAsync(original, CancellationToken.None);

        var duplicate = new UserEntity { ExternalId = externalId, Username = "u2" };
        var second = await _repo.UpsertAsync(duplicate, CancellationToken.None);

        Assert.AreEqual(first.Id, second.Id);
    }

    [TestMethod]
    public async Task GetByExternalIdAsync_ReturnsUser_WhenExists()
    {
        var externalId = Guid.NewGuid();
        await _repo.UpsertAsync(new UserEntity { ExternalId = externalId, Username = "findme" }, CancellationToken.None);

        var result = await _repo.GetByExternalIdAsync(externalId, CancellationToken.None);

        Assert.IsNotNull(result);
        Assert.AreEqual("findme", result.Username);
    }

    [TestMethod]
    public async Task GetByExternalIdAsync_ReturnsNull_WhenNotExists()
    {
        var result = await _repo.GetByExternalIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.IsNull(result);
    }
}
