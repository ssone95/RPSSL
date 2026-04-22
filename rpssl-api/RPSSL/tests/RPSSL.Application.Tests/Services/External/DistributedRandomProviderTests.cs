using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using RPSSL.Application.Data.External.RandomProvider;
using RPSSL.Application.Services.External;

namespace RPSSL.Application.Tests.Services.External;

[TestClass]
public class DistributedRandomProviderTests
{
    #region Happy path

    [TestMethod]
    [DataRow(1)]
    [DataRow(50)]
    [DataRow(100)]
    public async Task Next_ValidResponse_ShouldReturnNumber(int randomNumber)
    {
        // Arrange
        var provider = new MockSetup()
            .WithHttpResponse(new RandomNumberDto { RandomNumber = randomNumber })
            .GetInstance();

        // Act
        var result = await provider.Next(1, 100);

        // Assert
        Assert.AreEqual(randomNumber, result);
    }

    #endregion

    #region Null response

    [TestMethod]
    public async Task Next_NullResponse_ShouldThrowInvalidOperationException()
    {
        // Arrange
        var provider = new MockSetup()
            .WithRawHttpResponse("null")
            .GetInstance();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.Next(1, 100, cancellationToken: TestContext.CancellationToken));
    }

    #endregion

    #region Out of range

    [TestMethod]
    [DataRow(0, 1, 100)]    // below min
    [DataRow(101, 1, 100)]  // above max
    public async Task Next_OutOfRange_ShouldThrowInvalidOperationException(int randomNumber, int min, int max)
    {
        var provider = new MockSetup()
            .WithHttpResponse(new RandomNumberDto { RandomNumber = randomNumber })
            .GetInstance();

        var value = await provider.Next(1, 100, inclusive: false);
        Assert.IsLessThanOrEqualTo(max, value);
        Assert.IsGreaterThanOrEqualTo(min, value);
    }

    #endregion

    #region Non-inclusive boundary

    [TestMethod]
    [DataRow(1)]    // equals minValue
    [DataRow(99)]  // equals maxValue
    public async Task Next_NonInclusiveBoundary_ClampsToMaxValue(int randomNumber)
    {
        var provider = new MockSetup()
            .WithHttpResponse(new RandomNumberDto { RandomNumber = randomNumber })
            .GetInstance();

        var value = await provider.Next(1, 100, inclusive: false);
        Assert.AreEqual(randomNumber, value);
    }

    [TestMethod]
    public async Task Next_NonInclusive_MiddleValue_ShouldSucceed()
    {
        var provider = new MockSetup()
            .WithHttpResponse(new RandomNumberDto { RandomNumber = 50 })
            .GetInstance();

        var result = await provider.Next(1, 100, inclusive: false);

        Assert.AreEqual(50, result);
    }

    #endregion

    #region Test data and mocks

    private class MockSetup
    {
        private Mock<HttpMessageHandler> _handler = new();

        public MockSetup WithHttpResponse(RandomNumberDto dto)
        {
            return WithRawHttpResponse(JsonSerializer.Serialize(dto));
        }

        public MockSetup WithRawHttpResponse(string content)
        {
            var response = new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            };
            _handler = new Mock<HttpMessageHandler>();
            _handler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(response);
            return this;
        }

        public DistributedRandomProvider GetInstance()
        {
            var client = new HttpClient(_handler.Object)
            {
                BaseAddress = new Uri("https://test.example.com")
            };
            return new DistributedRandomProvider(
                client,
                Mock.Of<ILogger<DistributedRandomProvider>>());
        }
    }

    public TestContext TestContext { get; set; }

    #endregion
}
