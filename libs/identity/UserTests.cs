using Xunit;

namespace Oasis.Identity;

public class UserTests
{
    [Fact]
    public void ItHasTheNameItWasGiven()
    {
        var id = Guid.NewGuid();

        var user = new User(id, "Bob");

        Assert.Equal(id, user.Id);
        Assert.Equal("Bob", user.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void ItRefusesABlankName(string name)
    {
        var rejection = Assert.Throws<ArgumentException>(() => new User(Guid.NewGuid(), name));

        Assert.Equal("name", rejection.ParamName);
    }
}
