using System.Net;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RPSSL.Api.Controllers.v1;
using RPSSL.Infrastructure.Abstractions.Game;
using RPSSL.Infrastructure.Models.Game.Choices.DTOs;
using RPSSL.Infrastructure.Models.Game.Choices.Responses;
using RPSSL.Infrastructure.Models.Game.Gameplay.DTOs;
using RPSSL.Infrastructure.Models.Game.Gameplay.Requests;
using RPSSL.Infrastructure.Models.Game.Gameplay.Responses;

namespace RPSSL.Api.Tests.Controllers;

[TestClass]
public class GameControllerTests
{
    #region GetChoices

    [TestMethod]
    public async Task GetChoices_WhenSuccess_ReturnsOkWithData()
    {
        // Arrange
        var choices = new List<ChoiceDto> { new() { Id = 1, Name = "rock" } };
        var controller = new MockSetup()
            .WithGetChoicesSuccess(choices)
            .GetInstance();

        // Act
        var result = await controller.GetChoices();

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreSame(choices, okResult.Value);
    }

    [TestMethod]
    public async Task GetChoices_WhenFailure_ReturnsStatusCodeWithData()
    {
        // Arrange
        var controller = new MockSetup()
            .WithGetChoicesFailure(HttpStatusCode.BadRequest)
            .GetInstance();

        // Act
        var result = await controller.GetChoices();

        // Assert
        var statusResult = result as ObjectResult;
        Assert.IsNotNull(statusResult);
        Assert.AreEqual(400, statusResult.StatusCode);
    }

    #endregion

    #region GetRandomChoice

    [TestMethod]
    public async Task GetRandomChoice_WhenSuccess_ReturnsOkWithData()
    {
        // Arrange
        var choice = new ChoiceDto { Id = 3, Name = "scissors" };
        var controller = new MockSetup()
            .WithGetChoiceSuccess(choice)
            .GetInstance();

        // Act
        var result = await controller.GetRandomChoice();

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreSame(choice, okResult.Value);
    }

    [TestMethod]
    public async Task GetRandomChoice_WhenFailure_ReturnsStatusCodeWithData()
    {
        // Arrange
        var controller = new MockSetup()
            .WithGetChoiceFailure(HttpStatusCode.BadRequest)
            .GetInstance();

        // Act
        var result = await controller.GetRandomChoice();

        // Assert
        var statusResult = result as ObjectResult;
        Assert.IsNotNull(statusResult);
        Assert.AreEqual(400, statusResult.StatusCode);
    }

    #endregion

    #region PlayRound

    [TestMethod]
    public async Task PlayRound_WhenSuccess_ReturnsOkWithResult()
    {
        // Arrange
        var roundResult = new PlaySimplePveRoundResultDto
        {
            PlayerChoice = 1,
            ComputerChoice = 3,
            Result = "win"
        };
        var controller = new MockSetup()
            .WithPlayRoundSimpleSuccess(roundResult)
            .GetInstance();

        // Act
        var request = new PlayRoundRequestSimple { PlayerChoice = 1 };
        var result = await controller.PlayRound(request);

        // Assert
        var okResult = result as OkObjectResult;
        Assert.IsNotNull(okResult);
        Assert.AreEqual(200, okResult.StatusCode);
        Assert.AreSame(roundResult, okResult.Value);
    }

    [TestMethod]
    public async Task PlayRound_WhenFailure_ReturnsStatusCodeWithResult()
    {
        // Arrange
        var controller = new MockSetup()
            .WithPlayRoundSimpleFailure(HttpStatusCode.BadRequest, "Invalid player choice.")
            .GetInstance();

        // Act
        var request = new PlayRoundRequestSimple { PlayerChoice = 99 };
        var result = await controller.PlayRound(request);

        // Assert
        var statusResult = result as ObjectResult;
        Assert.IsNotNull(statusResult);
        Assert.AreEqual(400, statusResult.StatusCode);
    }

    #endregion

    #region Test data and mocks

    private class MockSetup
    {
        private readonly Mock<IGameProvider> _gameProvider = new();

        public MockSetup WithGetChoicesSuccess(List<ChoiceDto> choices)
        {
            _gameProvider
                .Setup(g => g.GetChoicesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(GetChoicesResponse.Create(true, choices: choices));
            return this;
        }

        public MockSetup WithGetChoicesFailure(HttpStatusCode statusCode)
        {
            _gameProvider
                .Setup(g => g.GetChoicesAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(GetChoicesResponse.Create(false, message: "error", choices: null, statusCode: statusCode));
            return this;
        }

        public MockSetup WithGetChoiceSuccess(ChoiceDto choice)
        {
            _gameProvider
                .Setup(g => g.GetChoiceAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(GetRandomChoiceResponse.Create(true, choice: choice));
            return this;
        }

        public MockSetup WithGetChoiceFailure(HttpStatusCode statusCode)
        {
            _gameProvider
                .Setup(g => g.GetChoiceAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(GetRandomChoiceResponse.Create(false, message: "error", choice: null, statusCode: statusCode));
            return this;
        }

        public MockSetup WithPlayRoundSimpleSuccess(PlaySimplePveRoundResultDto dto)
        {
            _gameProvider
                .Setup(g => g.PlayRoundSimpleAsync(It.IsAny<PlayRoundRequestSimple>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(PlayRoundResponseSimple.Success(dto));
            return this;
        }

        public MockSetup WithPlayRoundSimpleFailure(HttpStatusCode statusCode, string errorMessage)
        {
            _gameProvider
                .Setup(g => g.PlayRoundSimpleAsync(It.IsAny<PlayRoundRequestSimple>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(PlayRoundResponseSimple.Failure(statusCode, errorMessage));
            return this;
        }

        public GameController GetInstance()
        {
            return new GameController(_gameProvider.Object);
        }
    }

    #endregion
}

