using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace RPSSL.Api.Tests;

[TestClass]
[DoNotParallelize]
public class ApiIntegrationTests
{
    #region Swagger

    [TestMethod]
    public async Task Swagger_V1_ShouldBeAvailable()
    {
        // Arrange
        var setup = new MockSetup();

        // Act
        var response = await setup.Client.GetAsync("/swagger/v1/swagger.json", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        setup.Dispose();
    }

    [TestMethod]
    public async Task Swagger_V2_ShouldBeAvailable()
    {
        // Arrange
        var setup = new MockSetup();

        // Act
        var response = await setup.Client.GetAsync("/swagger/v2/swagger.json", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        setup.Dispose();
    }

    #endregion

    #region Choices endpoint

    [TestMethod]
    public async Task GetChoices_ShouldReturn200()
    {
        // Arrange
        var setup = new MockSetup();

        // Act
        var response = await setup.Client.GetAsync("/v1/game/choices", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        setup.Dispose();
    }

    [TestMethod]
    public async Task GetChoice_ShouldNotReturn500()
    {
        // Arrange
        var setup = new MockSetup();

        // Act
        var response = await setup.Client.GetAsync("/v1/game/choice", TestContext.CancellationToken);

        // Assert — depends on external service; just verify middleware doesn't leak 500
        Assert.AreNotEqual(HttpStatusCode.InternalServerError, response.StatusCode);

        setup.Dispose();
    }

    #endregion

    #region GlobalErrorHandler middleware

    [TestMethod]
    public async Task NonExistentEndpoint_ShouldReturn404_NotLeak500()
    {
        // Arrange
        var setup = new MockSetup();

        // Act
        var response = await setup.Client.GetAsync("/v1/game/nonexistent", TestContext.CancellationToken);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);

        setup.Dispose();
    }

    #endregion

    #region Test data and mocks

    private class MockSetup : IDisposable
    {
        private readonly WebApplicationFactory<Program> _factory;

        public HttpClient Client { get; }

        public MockSetup()
        {
            _factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureAppConfiguration((_, config) =>
                    {
                        config.AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["Cors:PolicyName"] = "TestPolicy",
                            ["Cors:AllowedOrigins:0"] = "https://test.example.com",
                            ["DistributedRandom:BaseUrl"] = "https://codechallenge.boohma.com"
                        });
                    });
                });
            Client = _factory.CreateClient();
        }

        public void Dispose()
        {
            Client.Dispose();
            _factory.Dispose();
        }
    }

    public TestContext TestContext { get; set; }

    #endregion
}
