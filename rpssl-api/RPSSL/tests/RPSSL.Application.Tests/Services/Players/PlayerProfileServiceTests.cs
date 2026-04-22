using Moq;
using RPSSL.Application.Services.Players;
using RPSSL.Core.Entities.Players;
using RPSSL.Core.Exceptions;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Abstractions.Players;

namespace RPSSL.Application.Tests.Services.Players;

[TestClass]
public class PlayerProfileServiceTests
{
    [TestMethod]
    public async Task EnsureProfileAsync_ProfileExists_ReturnsExistingWithoutCreate()
    {
        var existing = new PlayerEntity { Id = 1, UserId = 42 };
        var setup = new MockSetup()
            .WithExistingPlayer(42, existing);

        var result = await setup.GetInstance().EnsureProfileAsync(42, "alice", CancellationToken.None);

        Assert.AreEqual(1, result.Id);
        setup.PlayerRepository.Verify(r => r.CreateForUserAsync(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task EnsureProfileAsync_NoProfile_CreatesWithUsernameAsDisplayName()
    {
        var created = new PlayerEntity { Id = 7, UserId = 42, DisplayName = "alice" };
        var setup = new MockSetup()
            .WithNoExistingPlayer(42)
            .WithCreatedPlayer(42, "alice", created);

        var result = await setup.GetInstance().EnsureProfileAsync(42, "alice", CancellationToken.None);

        Assert.AreEqual(7, result.Id);
        Assert.AreEqual("alice", result.DisplayName);
        setup.PlayerRepository.Verify(r => r.CreateForUserAsync(42, "alice", It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task EnsureProfileAsync_NoProfile_NullDisplayName_CreatesWithNull()
    {
        var created = new PlayerEntity { Id = 8, UserId = 42, DisplayName = null };
        var setup = new MockSetup()
            .WithNoExistingPlayer(42)
            .WithCreatedPlayer(42, null, created);

        var result = await setup.GetInstance().EnsureProfileAsync(42, null, CancellationToken.None);

        Assert.IsNull(result.DisplayName);
        setup.PlayerRepository.Verify(r => r.CreateForUserAsync(42, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task GuardPlayableAsync_ActivePlayer_DoesNotThrow()
    {
        var player = new PlayerEntity { Id = 1, UserId = 5, IsSuspended = false, Inactive = false };
        var setup = new MockSetup().WithPlayerById(1, player);

        await setup.GetInstance().GuardPlayableAsync(1, CancellationToken.None);
    }

    [TestMethod]
    public async Task GuardPlayableAsync_PlayerNotFound_ThrowsNotFoundException()
    {
        var setup = new MockSetup().WithNoPlayerById(99);

        await Assert.ThrowsAsync<NotFoundException>(
            () => setup.GetInstance().GuardPlayableAsync(99, CancellationToken.None));
    }

    [TestMethod]
    public async Task GuardPlayableAsync_InactivePlayer_ThrowsForbiddenException()
    {
        var player = new PlayerEntity { Id = 1, UserId = 5, Inactive = true };
        var setup = new MockSetup().WithPlayerById(1, player);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(
            () => setup.GetInstance().GuardPlayableAsync(1, CancellationToken.None));

        Assert.AreEqual("player_inactive", ex.Message);
    }

    [TestMethod]
    public async Task GuardPlayableAsync_SuspendedWithFutureExpiry_ThrowsForbiddenException()
    {
        var futureExpiry = DateTime.UtcNow.AddHours(1);
        var player = new PlayerEntity { Id = 1, UserId = 5, IsSuspended = true, SuspendedUntil = futureExpiry };
        var setup = new MockSetup()
            .WithPlayerById(1, player)
            .WithClockAt(DateTime.UtcNow);

        var ex = await Assert.ThrowsAsync<PlayerSuspendedException>(
            () => setup.GetInstance().GuardPlayableAsync(1, CancellationToken.None));

        Assert.AreEqual("player_suspended", ex.Message);
        Assert.AreEqual(futureExpiry, ex.SuspendedUntil);
    }

    [TestMethod]
    public async Task GuardPlayableAsync_SuspendedWithPastExpiry_ClearsSuspensionAndDoesNotThrow()
    {
        var pastExpiry = DateTime.UtcNow.AddHours(-1);
        var player = new PlayerEntity { Id = 3, UserId = 5, IsSuspended = true, SuspendedUntil = pastExpiry };
        var cleared = new PlayerEntity { Id = 3, UserId = 5, IsSuspended = false };
        var setup = new MockSetup()
            .WithPlayerById(3, player)
            .WithClockAt(DateTime.UtcNow)
            .WithSuspensionClear(3, cleared);

        await setup.GetInstance().GuardPlayableAsync(3, CancellationToken.None);

        setup.PlayerRepository.Verify(r => r.SetSuspensionAsync(3, false, null, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task GuardPlayableAsync_SuspendedWithNoExpiry_ThrowsForbiddenException()
    {
        var player = new PlayerEntity { Id = 1, UserId = 5, IsSuspended = true, SuspendedUntil = null };
        var setup = new MockSetup()
            .WithPlayerById(1, player)
            .WithClockAt(DateTime.UtcNow);

        var ex = await Assert.ThrowsAsync<PlayerSuspendedException>(
            () => setup.GetInstance().GuardPlayableAsync(1, CancellationToken.None));

        Assert.IsNull(ex.SuspendedUntil);
    }

    private class MockSetup
    {
        public Mock<IPlayerRepository> PlayerRepository { get; } = new();
        private readonly Mock<IGameClock> _clock = new();

        public MockSetup WithExistingPlayer(int userId, PlayerEntity player)
        {
            PlayerRepository.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(player);
            return this;
        }

        public MockSetup WithPlayerById(int playerId, PlayerEntity player)
        {
            PlayerRepository.Setup(r => r.GetByIdAsync(playerId, It.IsAny<CancellationToken>())).ReturnsAsync(player);
            return this;
        }

        public MockSetup WithNoExistingPlayer(int userId)
        {
            PlayerRepository.Setup(r => r.GetByUserIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync((PlayerEntity?)null);
            return this;
        }

        public MockSetup WithNoPlayerById(int playerId)
        {
            PlayerRepository.Setup(r => r.GetByIdAsync(playerId, It.IsAny<CancellationToken>())).ReturnsAsync((PlayerEntity?)null);
            return this;
        }

        public MockSetup WithCreatedPlayer(int userId, string? displayName, PlayerEntity player)
        {
            PlayerRepository.Setup(r => r.CreateForUserAsync(userId, displayName, It.IsAny<CancellationToken>())).ReturnsAsync(player);
            return this;
        }

        public MockSetup WithClockAt(DateTime utcNow)
        {
            _clock.Setup(c => c.UtcNow).Returns(utcNow);
            return this;
        }

        public MockSetup WithSuspensionClear(int playerId, PlayerEntity result)
        {
            PlayerRepository.Setup(r => r.SetSuspensionAsync(playerId, false, null, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(result);
            return this;
        }

        public PlayerProfileService GetInstance() =>
            new(PlayerRepository.Object, _clock.Object);
    }
}

