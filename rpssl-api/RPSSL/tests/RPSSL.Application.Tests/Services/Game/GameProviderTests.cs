using System.Net;
using Microsoft.Extensions.Logging;
using Moq;
using RPSSL.Application.Services.Game;
using RPSSL.Core.Enums;
using RPSSL.Core.Game.Rules;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;
using RPSSL.Infrastructure.Models.Game.Gameplay.Requests;

namespace RPSSL.Application.Tests.Services.Game;

[TestClass]
public class GameProviderTests
{
    #region GetChoicesAsync

    [TestMethod]
    public async Task GetChoicesAsync_ShouldReturn5Choices()
    {
        var provider = new MockSetup().GetInstance();

        var result = await provider.GetChoicesAsync();

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNotNull(result.Data);
        Assert.HasCount(5, result.Data);
    }

    #endregion

    #region GetChoiceAsync

    [TestMethod]
    public async Task GetChoiceAsync_ShouldReturnRandomChoice()
    {
        var provider = new MockSetup()
            .WithRandomChoice(1, "rock")
            .GetInstance();

        var result = await provider.GetChoiceAsync();

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNotNull(result.Data);
        Assert.AreEqual(1, result.Data.Id);
    }

    [TestMethod]
    public async Task GetChoiceAsync_WhenProviderThrows_ShouldReturnFailure()
    {
        var provider = new MockSetup()
            .WithRandomChoiceProviderThrowing(new Exception("fail"))
            .GetInstance();

        var result = await provider.GetChoiceAsync();

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
    }

    #endregion

    #region PlayRoundSimpleAsync

    [TestMethod]
    [DataRow(1, 3, "win")]   // Rock beats Scissors
    [DataRow(1, 2, "lose")]  // Rock loses to Paper
    [DataRow(1, 1, "tie")]   // Rock ties Rock
    public async Task PlayRoundSimpleAsync_ShouldReturnCorrectResult(
        int playerChoice, int computerChoice, string expectedResult)
    {
        var provider = new MockSetup()
            .WithRandomChoice(computerChoice, ((Move)computerChoice).ToString().ToLower())
            .GetInstance();

        var request = new PlayRoundRequestSimple { PlayerChoice = playerChoice };
        var result = await provider.PlayRoundSimpleAsync(request);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNotNull(result.Result);
        Assert.AreEqual(expectedResult, result.Result.Result);
        Assert.AreEqual(playerChoice, result.Result.PlayerChoice);
        Assert.AreEqual(computerChoice, result.Result.ComputerChoice);
    }

    [TestMethod]
    public async Task PlayRoundSimpleAsync_InvalidPlayerChoice_ShouldReturnBadRequest()
    {
        var provider = new MockSetup().GetInstance();

        var request = new PlayRoundRequestSimple { PlayerChoice = 99 };
        var result = await provider.PlayRoundSimpleAsync(request);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
    }

    [TestMethod]
    public async Task PlayRoundSimpleAsync_ProviderThrows_ShouldReturnInternalServerError()
    {
        var provider = new MockSetup()
            .WithRandomChoiceProviderThrowing(new InvalidOperationException("remote failure"))
            .GetInstance();

        var request = new PlayRoundRequestSimple { PlayerChoice = 1 };
        var result = await provider.PlayRoundSimpleAsync(request);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(HttpStatusCode.InternalServerError, result.StatusCode);
    }

    [TestMethod]
    public async Task PlayRoundSimpleAsync_ProviderReturnsMoveOutOfRange_ShouldReturnBadRequest()
    {
        var provider = new MockSetup()
            .WithRandomChoice(99, "invalid")
            .GetInstance();

        var request = new PlayRoundRequestSimple { PlayerChoice = 1 };
        var result = await provider.PlayRoundSimpleAsync(request);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
    }

    #endregion

    #region PlayRound

    [TestMethod]
    public async Task PlayRound_WithSimpleRequest_ShouldReturnSuccess()
    {
        // Arrange
        var provider = new MockSetup()
            .WithRandomChoice(3, "scissors")
            .GetInstance();
        var request = new PlayRoundRequestSimple { PlayerChoice = 1 };

        // Act
        var result = await provider.PlayRound(request);

        // Assert
        Assert.IsTrue(result.IsSuccess);
    }

    [TestMethod]
    public async Task PlayRound_WithUnsupportedRequestType_ShouldReturnBadRequest()
    {
        // Arrange
        var provider = new MockSetup().GetInstance();
        var request = new PlayRoundRequest { PlayerChoice = 1 };

        // Act
        var result = await provider.PlayRound(request);

        // Assert
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(HttpStatusCode.BadRequest, result.StatusCode);
    }

    #endregion

    #region Test data and mocks

    private class MockSetup
    {
        private readonly Mock<IRandomChoiceProvider> _randomChoiceProvider = new();

        public MockSetup WithRandomChoice(int id, string name)
        {
            _randomChoiceProvider
                .Setup(r => r.GetRandomChoice(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RandomGameChoiceDto { Id = id, Name = name });
            return this;
        }

        public MockSetup WithRandomChoiceProviderThrowing(Exception exception)
        {
            _randomChoiceProvider
                .Setup(r => r.GetRandomChoice(It.IsAny<CancellationToken>()))
                .ThrowsAsync(exception);
            return this;
        }

        public GameProvider GetInstance()
        {
            return new GameProvider(
                new MoveProcessingEngine(),
                _randomChoiceProvider.Object,
                Mock.Of<ILogger<GameProvider>>());
        }
    }

    #endregion
}
