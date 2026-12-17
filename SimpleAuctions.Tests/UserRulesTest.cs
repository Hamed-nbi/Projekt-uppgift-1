using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests.Unit;

public class UserRulesTests
{
    private const string ValidEmail = "seller@example.test";
    private const string ValidPassword = "DemoPassword123!";

    [Fact]
    public void Validate_ValidEmailAndPassword_ReturnsNoError()
    {
        Assert.Null(UserRules.Validate(ValidEmail, ValidPassword));
    }

    [Theory]
    [InlineData("")]
    [InlineData("inte-en-epost")]
    [InlineData("saknar@")]
    public void Validate_InvalidEmail_ReturnsError(string email)
    {
        Assert.NotNull(UserRules.Validate(email, ValidPassword));
    }

    [Fact]
    public void Validate_EmailLongerThan254Characters_ReturnsError()
    {
        string email = new string('a', 243) + "@example.test"; // 256 tecken
        Assert.NotNull(UserRules.Validate(email, ValidPassword));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_MissingPassword_ReturnsError(string? password)
    {
        Assert.NotNull(UserRules.Validate(ValidEmail, password));
    }

    [Fact]
    public void Validate_Password128Characters_ReturnsNoError()
    {
        Assert.Null(UserRules.Validate(ValidEmail, new string('a', 128)));
    }

    [Fact]
    public void Validate_Password129Characters_ReturnsError()
    {
        Assert.NotNull(UserRules.Validate(ValidEmail, new string('a', 129)));
    }

    [Fact]
    public void NormalizeEmail_TrimsAndLowercases()
    {
        Assert.Equal("seller@example.test", UserRules.NormalizeEmail("  Seller@Example.TEST "));
    }
    
    [Fact]
    public void Validate_Password7Characters_ReturnsError()
    {
        Assert.NotNull(UserRules.Validate(ValidEmail, new string('a', 7)));
    }

    [Fact]
    public void Validate_Password8Characters_ReturnsNoError()
    {
        Assert.Null(UserRules.Validate(ValidEmail, new string('a', 8)));
    }
}