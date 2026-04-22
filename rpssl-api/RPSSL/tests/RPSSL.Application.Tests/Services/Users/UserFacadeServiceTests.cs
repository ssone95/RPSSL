using Moq;
using RPSSL.Application.Services.Users;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;
using RPSSL.Infrastructure.Abstractions.Users;

namespace RPSSL.Application.Tests.Services.Users;

[TestClass]
public class UserFacadeServiceTests
{
    [TestMethod]
    public async Task EnsureProfileAsync_PassesUsernameAsDisplayName()
    {
        var player = new PlayerEntity { Id = 1, Guid = Guid.NewGuid(), DisplayName = "alice" };
        var setup = new MockSetup()
            .WithCurrentUser(userId: 10, username: "alice")
            .WithEnsuredProfile(10, "alice", player);

        var result = await setup.GetInstance().EnsureProfileAsync(CancellationToken.None);

        Assert.AreEqual("alice", result.DisplayName);
        setup.PlayerProfileService.Verify(
            s => s.EnsureProfileAsync(10, "alice", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task EnsureProfileAsync_ProfileAlreadyExists_ReturnsExistingDisplayName()
    {
        var player = new PlayerEntity { Id = 2, Guid = Guid.NewGuid(), DisplayName = "existing_name" };
        var setup = new MockSetup()
            .WithCurrentUser(userId: 20, username: "alice")
            .WithEnsuredProfile(20, "alice", player);

        var result = await setup.GetInstance().EnsureProfileAsync(CancellationToken.None);

        Assert.AreEqual("existing_name", result.DisplayName);
    }

    [TestMethod]
    public async Task UpdateDisplayNameAsync_PlayerNotFound_ThrowsNotFoundException()
    {
        var setup = new MockSetup()
            .WithCurrentUser(userId: 5, username: "alice")
            .WithNoPlayerForUser(5);

        await Assert.ThrowsAsync<NotFoundException>(
            () => setup.GetInstance().UpdateDisplayNameAsync("NewName", CancellationToken.None));
    }

    [TestMethod]
    public async Task UpdateDisplayNameAsync_PlayerFound_UpdatesAndReturnsDto()
    {
        var guid = Guid.NewGuid();
        var existing = new PlayerEntity { Id = 3, UserId = 5, Guid = guid, DisplayName = "old" };
        var updated = new PlayerEntity { Id = 3, UserId = 5, Guid = guid, DisplayName = "NewName" };
        var setup = new MockSetup()
            .WithCurrentUser(userId: 5, username: "alice")
            .WithPlayerForUser(5, existing)
            .WithUpdatedDisplayName(3, "NewName", updated);

        var result = await setup.GetInstance().UpdateDisplayNameAsync("NewName", CancellationToken.None);

        Assert.AreEqual("NewName", result.DisplayName);
        Assert.AreEqual(guid, result.PlayerGuid);
        setup.PlayerRepository.Verify(r => r.UpdateDisplayNameAsync(3, "NewName", It.IsAny<CancellationToken>()), Times.Once);
    }

    private class MockSetup
    {
        public Mock<ICurrentUserContext> CurrentUser { get; } = new();
        public Mock<IUserRepository> UserRepository { get; } = new();
        public Mock<IPlayerRepository> PlayerRepository { get; } = new();
        public Mock<IPlayerProfileService> PlayerProfileService { get; } = new();
        public Mock<IGameParticipantRepository> ParticipantRepository { get; } = new();

        public MockSetup WithCurrentUser(int userId, string username)
        {
            CurrentUser.Setup(c => c.UserId).Returns(userId);
            CurrentUser.Setup(c => c.Username).Returns(username);
            CurrentUser.Setup(c => c.UserGuid).Returns(Guid.NewGuid());
            return this;
        }

        public MockSetup WithEnsuredProfile(int userId, string displayName, PlayerEntity player)
        {
            PlayerProfileService
                .Setup(s => s.EnsureProfileAsync(userId, displayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(player);
            return this;
        }

        public MockSetup WithPlayerForUser(int userId, PlayerEntity player)
        {
            PlayerRepository.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(player);
            return this;
        }

        public MockSetup WithNoPlayerForUser(int userId)
        {
            PlayerRepository.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((PlayerEntity?)null);
            return this;
        }

        public MockSetup WithUpdatedDisplayName(int playerId, string displayName, PlayerEntity result)
        {
            PlayerRepository
                .Setup(r => r.UpdateDisplayNameAsync(playerId, displayName, It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);
            return this;
        }

        public UserFacadeService GetInstance() =>
            new(CurrentUser.Object, UserRepository.Object, PlayerRepository.Object,
                PlayerProfileService.Object, ParticipantRepository.Object);
    }
}

