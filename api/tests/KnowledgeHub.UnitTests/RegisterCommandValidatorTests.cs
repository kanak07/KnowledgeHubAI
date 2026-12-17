using KnowledgeHub.Application.Auth;

namespace KnowledgeHub.UnitTests;

public class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    [Fact]
    public void Accepts_a_valid_command()
    {
        var result = _validator.Validate(new RegisterCommand("Acme", "ada@acme.test", "Password1"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "ada@acme.test", "Password1")]
    [InlineData("Acme", "not-an-email", "Password1")]
    [InlineData("Acme", "ada@acme.test", "short1")]
    [InlineData("Acme", "ada@acme.test", "longpassword")]
    public void Rejects_invalid_commands(string tenantName, string email, string password)
    {
        var result = _validator.Validate(new RegisterCommand(tenantName, email, password));

        Assert.False(result.IsValid);
    }
}
