using RPSSL.Core.Helpers;

namespace RPSSL.Core.Tests.Helpers;

[TestClass]
public class EnumHelpersTests
{
    [TestMethod]
    [DataRow(TestEnumWithDescription.HasDescription, true, "A description")]
    [DataRow(TestEnumWithDescription.NoDescription, false, "")]
    public void TryGetDescription_ShouldReturnExpected(TestEnumWithDescription value, bool expectedResult, string expectedDescription)
    {
        var result = value.TryGetDescription(out var description);

        Assert.AreEqual(expectedResult, result);
        Assert.AreEqual(expectedDescription, description);
    }

    [TestMethod]
    public void TryGetDescription_AllMoves_ShouldHaveDescriptions()
    {
        foreach (var move in Enum.GetValues<Enums.Move>())
        {
            var result = move.TryGetDescription(out var description);
            Assert.IsTrue(result, $"Move.{move} should have a description");
            Assert.IsFalse(string.IsNullOrEmpty(description));
        }
    }
}

public enum TestEnumWithDescription
{
    [System.ComponentModel.Description("A description")]
    HasDescription,
    NoDescription
}

