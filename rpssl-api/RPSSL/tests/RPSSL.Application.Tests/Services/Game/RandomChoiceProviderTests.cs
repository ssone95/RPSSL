using Moq;
using Microsoft.Extensions.Logging;
using RPSSL.Application.Services.Game;
using RPSSL.Infrastructure.Abstractions.External;

namespace RPSSL.Application.Tests.Services.Game;

[TestClass]
public class RandomChoiceProviderTests
{
    #region Happy path

    [TestMethod]
    [DataRow(1, 2, "paper")]
    [DataRow(2, 3, "scissors")]
    [DataRow(3, 4, "lizard")]
    [DataRow(4, 5, "spock")]
    [DataRow(5, 1, "rock")]
    public async Task GetRandomChoice_ValidRandomNumber_ShouldReturnCorrectChoice(
        int randomNumber, int expectedId, string expectedName)
    {
        // Arrange
        var mocks = new MockSetup().WithRandomNumber(randomNumber);
        var provider = mocks.GetInstance();

        // Act
        var result = await provider.GetRandomChoice();

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(expectedId, result.Id);
        Assert.AreEqual(expectedName, result.Name);
    }

    #endregion

    #region Modulo mapping tests - numbers 1-100 should map to choices 1-5

    [TestMethod]
    [DataRow(6, 2)]   // (6%5+5)%5=1, +1=2
    [DataRow(10, 1)]  // (10%5+5)%5=0, +1=1
    [DataRow(11, 2)]  // (11%5+5)%5=1, +1=2
    [DataRow(99, 5)]  // (99%5+5)%5=4, +1=5
    [DataRow(100, 1)] // (100%5+5)%5=0, +1=1
    public async Task GetRandomChoice_LargerNumbers_ShouldMapToValid1To5Range(
        int randomNumber, int expectedId)
    {
        // Arrange
        var mocks = new MockSetup().WithRandomNumber(randomNumber);
        var provider = mocks.GetInstance();

        // Act
        var result = await provider.GetRandomChoice();

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(expectedId, result.Id);
    }

    #endregion

    #region Error propagation

    [TestMethod]
    public async Task GetRandomChoice_WhenRandomProviderThrows_ShouldRethrow()
    {
        // Arrange
        var mocks = new MockSetup().WithRandomProviderThrowing(new InvalidOperationException("Remote failure"));
        var provider = mocks.GetInstance();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetRandomChoice());
    }

    #endregion

    #region Test data and mocks

    private class MockSetup
    {
        private readonly Mock<IRandomProvider> _randomProvider = new();

        public MockSetup WithRandomNumber(int number)
        {
            _randomProvider
                .Setup(r => r.Next(1, 100, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(number);
            return this;
        }

        public MockSetup WithRandomProviderThrowing(Exception exception)
        {
            _randomProvider
                .Setup(r => r.Next(1, 100, true, It.IsAny<CancellationToken>()))
                .ThrowsAsync(exception);
            return this;
        }

        public RandomChoiceProvider GetInstance()
        {
            return new RandomChoiceProvider(
                _randomProvider.Object,
                Mock.Of<ILogger<RandomChoiceProvider>>());
        }
    }

    #endregion
}
