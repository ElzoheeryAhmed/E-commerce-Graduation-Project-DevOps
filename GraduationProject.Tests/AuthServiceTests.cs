using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GraduationProject.Controllers.Helpers;
using GraduationProject.Models;
using GraduationProject.Services.SecurityServices;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace GraduationProject.Tests;

public class AuthServiceTests
{
    private readonly Mock<UserManager<User>> _users = TestSupport.NewUserManager();
    private readonly User _user = new() { Id = "u1", Email = "a@b.com", UserName = "alice" };

    private AuthService Service() => new(_users.Object, Options.Create(new JWT
    {
        Key = new string('k', 40), Issuer = "issuer", Audience = "audience", DurationInHours = 1
    }));

    private static UserRegisterDto Registration(Role role = Role.User) => new()
    {
        Email = "a@b.com", UserName = "alice", FirstName = "Alice", LastName = "Smith",
        PhoneNumber = "1", Password = "Passw0rd!", Role = role
    };

    [Fact]
    public async Task Register_rejects_duplicate_email()
    {
        _users.Setup(m => m.FindByEmailAsync("a@b.com")).ReturnsAsync(_user);
        var result = await Service().RegisterAsync(Registration());
        Assert.False(result.IsAuthenticated);
        Assert.Contains("Email", result.Message);
    }

    [Fact]
    public async Task Register_rejects_duplicate_username()
    {
        _users.Setup(m => m.FindByNameAsync("alice")).ReturnsAsync(_user);
        var result = await Service().RegisterAsync(Registration());
        Assert.Contains("Username", result.Message);
    }

    [Fact]
    [Trait("Category", "KnownBug")] // anyone can self-register as Admin
    public async Task Public_registration_must_not_grant_admin()
    {
        _users.Setup(m => m.CreateAsync(It.IsAny<User>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
        _users.Setup(m => m.GetClaimsAsync(It.IsAny<User>())).ReturnsAsync(new List<Claim>());
        _users.Setup(m => m.GetRolesAsync(It.IsAny<User>())).ReturnsAsync(new List<string>());

        await Service().RegisterAsync(Registration(Role.Admin));

        _users.Verify(m => m.AddToRoleAsync(It.IsAny<User>(), "Admin"), Times.Never);
    }

    [Fact]
    public async Task Login_rejects_wrong_password()
    {
        _users.Setup(m => m.FindByEmailAsync("a@b.com")).ReturnsAsync(_user);
        _users.Setup(m => m.CheckPasswordAsync(_user, "bad")).ReturnsAsync(false);
        var result = await Service().GetTokenAsync(new RequestTokenDto { Email = "a@b.com", Password = "bad" });
        Assert.False(result.IsAuthenticated);
        Assert.Null(result.Token);
    }

    [Fact]
    public async Task Login_returns_token_with_expected_claims()
    {
        _users.Setup(m => m.FindByEmailAsync("a@b.com")).ReturnsAsync(_user);
        _users.Setup(m => m.CheckPasswordAsync(_user, "ok")).ReturnsAsync(true);
        _users.Setup(m => m.GetClaimsAsync(_user)).ReturnsAsync(new List<Claim>());
        _users.Setup(m => m.GetRolesAsync(_user)).ReturnsAsync(new List<string> { "User" });

        var result = await Service().GetTokenAsync(new RequestTokenDto { Email = "a@b.com", Password = "ok" });

        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        Assert.Equal("issuer", token.Issuer);
        Assert.Equal("u1", token.Subject);
        Assert.Contains(token.Claims, c => c.Type == "roles" && c.Value == "User");
    }

    [Fact]
    public async Task Update_rejects_taken_username()
    {
        _users.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(_user);
        _users.Setup(m => m.FindByNameAsync("bob")).ReturnsAsync(new User());
        var result = await Service().UpdateAsync(new UpdateUserDto { UserName = "bob" }, "u1");
        Assert.False(result.IsAltered);
        Assert.Contains("Username", result.Message);
    }

    [Fact]
    public async Task Change_password_reports_identity_errors()
    {
        _users.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(_user);
        _users.Setup(m => m.ChangePasswordAsync(_user, "old", "new"))
              .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "weak" }));
        var result = await Service().ChangePasswordAsync("u1", "old", "new");
        Assert.False(result.IsAltered);
        Assert.Contains("weak", result.Message);
    }
}
