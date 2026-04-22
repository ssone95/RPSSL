using RPSSL.Core.Common;

namespace RPSSL.Core.Tests.Common;

[TestClass]
public class ResultTests
{
    #region Result (non-generic)

    [TestMethod]
    public void Success_ShouldSetIsSuccessTrue()
    {
        var result = Result.Success();

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNull(result.ErrorMessage);
    }

    [TestMethod]
    public void Failure_ShouldSetIsSuccessFalseAndErrorMessage()
    {
        var result = Result.Failure("something went wrong");

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("something went wrong", result.ErrorMessage);
    }

    #endregion

    #region Result<T>

    [TestMethod]
    public void GenericSuccess_ShouldSetValueAndIsSuccess()
    {
        var result = Result<int>.Success(42);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(42, result.Value);
        Assert.IsNull(result.ErrorMessage);
    }

    [TestMethod]
    public void GenericFailure_ShouldSetErrorMessageAndNullValue()
    {
        var result = Result<string>.Failure("error");

        Assert.IsFalse(result.IsSuccess);
        Assert.IsNull(result.Value);
        Assert.AreEqual("error", result.ErrorMessage);
    }

    [TestMethod]
    public void GenericSuccess_WithReferenceType_ShouldPreserveValue()
    {
        var list = new List<int> { 1, 2, 3 };
        var result = Result<List<int>>.Success(list);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreSame(list, result.Value);
    }

    #endregion
}

