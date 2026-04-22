# RPSSL Test Plan & Further Considerations

## Unit Testing Rules

These rules are **absolute** and must be followed in every test across all test projects.

### 1. Per-Test Mock Setup via `MockSetup` Class
- Every test class has a dedicated **`MockSetup`** inner class (or companion class) that constructs all mocks and the system-under-test (SUT).
- Each test method creates a **new `MockSetup` instance** in its Arrange section. This guarantees full isolation and enables real parallel test execution.
- **Do NOT use** `[ClassInitialize]`, `[TestInitialize]`, or any shared/static setup. No shared mutable state between tests.
- **All Moq `.Setup(...)` calls live inside builder methods on `MockSetup`**, never in the test body. Each mock dependency gets its own `Setup{Functionality}(...)` builder method that configures the mock and returns `this` (fluent chaining). The test body only calls these builders — it never touches `.Setup()` directly.

Example pattern:
```csharp
[TestClass]
public class GameProviderTests
{
    private class MockSetup
    {
        public Mock<IRandomChoiceProvider> RandomChoiceProvider { get; } = new();
        public Mock<ILogger<GameProvider>> Logger { get; } = new();
        public MoveProcessingEngine MoveEngine { get; } = new();
        public RoundScoringEngine ScoringEngine { get; } = new();

        public GameProvider Sut() => new(
            MoveEngine,
            ScoringEngine,
            RandomChoiceProvider.Object,
            Logger.Object);

        public MockSetup SetupGetRandomChoice(int choiceId)
        {
            RandomChoiceProvider
                .Setup(x => x.GetRandomChoice(It.IsAny<CancellationToken>()))
                .ReturnsAsync(RandomGameChoiceDto.FromRandomChoice(choiceId));
            return this;
        }

        public MockSetup SetupGetRandomChoiceThrows(Exception ex)
        {
            RandomChoiceProvider
                .Setup(x => x.GetRandomChoice(It.IsAny<CancellationToken>()))
                .ThrowsAsync(ex);
            return this;
        }
    }

    [TestMethod]
    public async Task PlayRoundSimpleAsync_WhenPlayerWins_ReturnsWin()
    {
        // Arrange
        var setup = new MockSetup()
            .SetupGetRandomChoice(3); // scissors

        var request = new PlayRoundRequestSimple { PlayerChoice = 1 }; // rock

        // Act
        var result = await setup.Sut().PlayRoundSimpleAsync(request);

        // Assert
        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("win", result.Result!.Result);
    }
}
```

### 2. AAA Test Layout
Every test method body is organized into three clearly commented sections:
```
// Arrange
// Act
// Assert
```
No exceptions. Even trivial tests follow this structure.

### 3. No Shared Test State
- No static fields, no `[ClassInitialize]`, no `[AssemblyInitialize]`.
- No `[TestInitialize]` / `[TestCleanup]` — all setup lives inside the `MockSetup` class instantiated per test.
- Tests must be safe to run fully in parallel with zero coupling.

---

## Test Plan Overview

### 1. RPSSL.Core.Tests (expanded) ✅ DONE
- ✅ **EnumHelpers.TryGetDescription**: valid Move enum returns description; enum without `[Description]` returns false
- ✅ **Result / Result\<T\>**: Success/Failure factory methods set properties correctly
- ✅ **GameResult**: Win/Loss/Draw factories set MatchResult and score properties
- ✅ **RoundStats / RoundStatScores**: Create factories wire through values correctly

### 2. RPSSL.Application.Tests (new) ✅ DONE
- ✅ **RandomChoiceProvider**: mock `IRandomProvider`, verify modulo mapping for boundary values (0, 1, 4, 5, 50, 99); verify exception propagation
- ✅ **GameProvider.GetChoicesAsync**: returns 5 valid choices
- ✅ **GameProvider.GetChoiceAsync**: happy path returns mapped choice; error path returns BadRequest
- ✅ **GameProvider.PlayRoundSimpleAsync**: win/lose/tie for known move pairs; invalid move returns BadRequest
- ✅ **GameProvider.PlayRound**: unsupported request type returns BadRequest; simple request returns success
- ✅ **DistributedRandomProvider**: mock HttpMessageHandler — happy path, null response, out-of-range, non-inclusive boundary

### 3. RPSSL.Api.Tests (new) ✅ DONE
- ✅ **GameController unit tests**: mock `IGameProvider`, verify Ok/StatusCode routing for all 3 endpoints
- ✅ **Integration tests** (`WebApplicationFactory`): full pipeline — routing, CORS headers, Swagger availability, GlobalErrorHandler middleware

### 4. RPSSL.Api.AppConfiguration.Tests (new) ✅ DONE
- ✅ Build a `ServiceCollection`, call `ConfigureApiServices`, verify key services (`IGameProvider`, `IRandomChoiceProvider`, `MoveProcessingEngine`, `RoundScoringEngine`) are resolvable

---

## Further Considerations

### Testing
1. ✅ **Test framework consistency**: The project uses MSTest. All new test projects follow MSTest + Moq for mocking to stay consistent.
2. ✅ **Integration test configuration**: `WebApplicationFactory` tests need an `appsettings.Testing.json` or in-memory configuration to avoid depending on real external URLs (`codechallenge.boohma.com`). *(Solved via in-memory configuration in `ApiIntegrationTests`.)*
3. ✅ **Coverage reporting**: The existing `run_coverage.sh` script targets only `RPSSL.Core.Tests`. It should be updated to include all new test projects. *(Already works — scripts use solution-level `dotnet test` and glob `**/coverage.cobertura.xml`; all new test projects include `coverlet.msbuild`.)*

### Architecture & Resilience
4. ⬜ **No retry/resilience policy on DistributedRandomProvider**: The `HttpClient` call to the external random API has no Polly retry, circuit-breaker, or timeout policy. A transient failure will propagate directly to the user. Recommend adding `Microsoft.Extensions.Http.Resilience` with a retry + circuit-breaker policy.
5. ⬜ **Fallback strategy**: If the distributed random provider is down, the local `RandomProvider` could serve as a fallback. Currently there's no fallback wiring.
6. ✅ **GlobalErrorHandler is incomplete**: The catch block logs but doesn't write a response body or status code. The client receives a blank 200 on unhandled exceptions. Should return a 500 with a generic error body. *(Fixed: middleware now returns 500 with JSON `{error, traceId}` and is registered in `Program.cs`. Also fixed `BaseResponse` constructor bug where `StatusCode` was never assigned.)*

### Code Quality
7. **`RandomProvider` creates `new Random()` per call**: This is fine in .NET 6+ (thread-safe default), but `Random.Shared` would be more idiomatic.
8. **`RandomChoiceProvider` is registered as Singleton but depends on a Scoped `IRandomProvider`**: The `DistributedRandomProvider` is registered via `AddHttpClient` (transient), but `RandomChoiceProvider` is Singleton. This is a captive dependency — the `IRandomProvider` instance will be captured once and reused forever. Should be Scoped or Transient.
9. **`GameProvider.GetChoicesAsync` is synchronous but returns `Task`**: Consider making it synchronous or using `ValueTask` to avoid unnecessary allocations.
10. **No input validation middleware**: The `PlayRoundRequestSimple` has no `[Range]` attribute or FluentValidation on `PlayerChoice`. Validation happens inside `GameProvider`, mixing business logic with input validation.

### API Design
11. **v2 controller folder is empty**: Either implement v2 or remove the folder and the version 2 Swagger doc to avoid confusion.
12. **DistributedRandom:BaseUrl missing from `appsettings.json`**: Only present in `appsettings.Development.json`. Production deployments without environment variables will fail at startup with an opaque exception.

