using Moq;
using RPSSL.Application.Services.Users;
using RPSSL.Core.Entities.Users;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Common;
using RPSSL.Infrastructure.Abstractions.External;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Tests.Services.Users;

[TestClass]
public class UserSyncServiceTests
{
    [TestMethod]
    public async Task SyncCurrentUserAsync_HitNoDrift_ReturnsCachedRowWithoutUpsert()
    {
        var sub = Guid.NewGuid();
        var setup = new MockSetup()
            .WithCurrentUser(sub, "alice", "alice@x.com")
            .WithExistingUser(sub, "alice", "alice@x.com", banned: false, inactive: false);

        var user = await setup.GetInstance().SyncCurrentUserAsync(CancellationToken.None);

        Assert.AreEqual("alice", user.Username);
        setup.UserRepository.Verify(r => r.UpsertAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task SyncCurrentUserAsync_HitWithDrift_UpsertsAndReturns()
    {
        var sub = Guid.NewGuid();
        var setup = new MockSetup()
            .WithCurrentUser(sub, "alice_new", "new@x.com")
            .WithExistingUser(sub, "alice_old", "old@x.com", banned: false, inactive: false)
            .WithUpsertReturning(sub, "alice_new", "new@x.com");

        var user = await setup.GetInstance().SyncCurrentUserAsync(CancellationToken.None);

        Assert.AreEqual("alice_new", user.Username);
        setup.UserRepository.Verify(r => r.UpsertAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task SyncCurrentUserAsync_MissCallsKeycloakThenUpserts()
    {
        var sub = Guid.NewGuid();
        var setup = new MockSetup()
            .WithCurrentUser(sub, "alice", "alice@x.com")
            .WithNoExistingUser(sub)
            .WithKeycloakUser(sub, "alice_kc", "kc@x.com")
            .WithUpsertReturning(sub, "alice_kc", "kc@x.com");

        var user = await setup.GetInstance().SyncCurrentUserAsync(CancellationToken.None);

        Assert.AreEqual("alice_kc", user.Username);
        setup.KeycloakAdminClient.Verify(k => k.GetUserAsync(sub, It.IsAny<CancellationToken>()), Times.Once);
        setup.UserRepository.Verify(r => r.UpsertAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task SyncCurrentUserAsync_MissKeycloakReturnsNull_FallsBackToJwtClaims()
    {
        var sub = Guid.NewGuid();
        var setup = new MockSetup()
            .WithCurrentUser(sub, "alice", "alice@x.com")
            .WithNoExistingUser(sub)
            .WithKeycloakUserNull(sub)
            .WithUpsertReturning(sub, "alice", "alice@x.com");

        var user = await setup.GetInstance().SyncCurrentUserAsync(CancellationToken.None);

        Assert.AreEqual("alice", user.Username);
    }

    [TestMethod]
    public async Task SyncCurrentUserAsync_BannedUser_ThrowsForbiddenException()
    {
        var sub = Guid.NewGuid();
        var setup = new MockSetup()
            .WithCurrentUser(sub, "bad", null)
            .WithExistingUser(sub, "bad", null, banned: true, inactive: false);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => setup.GetInstance().SyncCurrentUserAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task SyncCurrentUserAsync_InactiveUser_ThrowsForbiddenException()
    {
        var sub = Guid.NewGuid();
        var setup = new MockSetup()
            .WithCurrentUser(sub, "gone", null)
            .WithExistingUser(sub, "gone", null, banned: false, inactive: true);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => setup.GetInstance().SyncCurrentUserAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task SyncCurrentUserAsync_CalledTwice_ReturnsCachedOnSecondCall()
    {
        var sub = Guid.NewGuid();
        var setup = new MockSetup()
            .WithCurrentUser(sub, "alice", null)
            .WithExistingUser(sub, "alice", null, banned: false, inactive: false);

        var sut = setup.GetInstance();
        await sut.SyncCurrentUserAsync(CancellationToken.None);
        await sut.SyncCurrentUserAsync(CancellationToken.None);

        setup.UserRepository.Verify(r => r.GetByExternalIdAsync(sub, It.IsAny<CancellationToken>()), Times.Once);
    }

    private class MockSetup
    {
        public Mock<ICurrentUser> CurrentUser { get; } = new();
        public Mock<IUserRepository> UserRepository { get; } = new();
        public Mock<IKeycloakAdminClient> KeycloakAdminClient { get; } = new();

        public MockSetup WithCurrentUser(Guid sub, string username, string? email)
        {
            CurrentUser.Setup(c => c.Sub).Returns(sub);
            CurrentUser.Setup(c => c.Username).Returns(username);
            CurrentUser.Setup(c => c.Email).Returns(email);
            return this;
        }

        public MockSetup WithExistingUser(Guid sub, string username, string? email, bool banned, bool inactive)
        {
            var entity = new UserEntity { ExternalId = sub, Username = username, Email = email, IsBanned = banned, Inactive = inactive };
            UserRepository.Setup(r => r.GetByExternalIdAsync(sub, It.IsAny<CancellationToken>())).ReturnsAsync(entity);
            return this;
        }

        public MockSetup WithNoExistingUser(Guid sub)
        {
            UserRepository.Setup(r => r.GetByExternalIdAsync(sub, It.IsAny<CancellationToken>())).ReturnsAsync((UserEntity?)null);
            return this;
        }

        public MockSetup WithUpsertReturning(Guid sub, string username, string? email)
        {
            var entity = new UserEntity { ExternalId = sub, Username = username, Email = email };
            UserRepository.Setup(r => r.UpsertAsync(It.IsAny<UserEntity>(), It.IsAny<CancellationToken>())).ReturnsAsync(entity);
            return this;
        }

        public MockSetup WithKeycloakUser(Guid sub, string username, string? email)
        {
            KeycloakAdminClient.Setup(k => k.GetUserAsync(sub, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new KeycloakUserDto(sub, username, email, null, null));
            return this;
        }

        public MockSetup WithKeycloakUserNull(Guid sub)
        {
            KeycloakAdminClient.Setup(k => k.GetUserAsync(sub, It.IsAny<CancellationToken>()))
                .ReturnsAsync((KeycloakUserDto?)null);
            return this;
        }

        public UserSyncService GetInstance() =>
            new(CurrentUser.Object, UserRepository.Object, KeycloakAdminClient.Object);
    }
}

