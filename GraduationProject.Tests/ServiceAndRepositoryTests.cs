using GraduationProject.Controllers.Helpers;
using System.Security.Claims;
using GraduationProject.Repository.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using GraduationProject.Controllers;
using GraduationProject.Controllers.FilterParameters;
using GraduationProject.Models;
using GraduationProject.Models.Dto;
using GraduationProject.Repository;
using GraduationProject.Services.SecurityServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;
using static GraduationProject.Tests.TestSupport;

namespace GraduationProject.Tests;

public class AuthServiceSuccessTests
{
    private readonly Mock<UserManager<User>> _users = NewUserManager();
    private readonly User _user = new()
    {
        Id = "u1", Email = "a@b.com", UserName = "alice", FirstName = "Alice", Gender = "Female"
    };

    private AuthService Service() => new(_users.Object, Options.Create(new JWT
    {
        Key = new string('k', 40), Issuer = "i", Audience = "a", DurationInHours = 1
    }));

    [Fact]
    public async Task Register_creates_a_user_with_the_user_role()
    {
        _users.Setup(m => m.CreateAsync(It.IsAny<User>(), "Passw0rd!")).ReturnsAsync(IdentityResult.Success);
        _users.Setup(m => m.GetClaimsAsync(It.IsAny<User>())).ReturnsAsync(new List<Claim>());
        _users.Setup(m => m.GetRolesAsync(It.IsAny<User>())).ReturnsAsync(new List<string> { "User" });

        var result = await Service().RegisterAsync(new UserRegisterDto
        {
            Email = "a@b.com", UserName = "alice", Password = "Passw0rd!", Role = Role.User
        });

        Assert.True(result.IsAuthenticated);
        _users.Verify(m => m.AddToRoleAsync(It.IsAny<User>(), "User"), Times.Once);
    }

    [Fact]
    public async Task Register_reports_identity_errors()
    {
        _users.Setup(m => m.CreateAsync(It.IsAny<User>(), It.IsAny<string>()))
              .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "weak" }));
        var result = await Service().RegisterAsync(new UserRegisterDto { Email = "a@b.com", UserName = "alice", Password = "1" });
        Assert.Contains("weak", result.Message);
    }

    [Fact]
    public async Task Get_info_maps_the_user()
    {
        _users.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(_user);
        var info = await Service().GetInfoAsync("u1");
        Assert.Equal(("alice", "a@b.com", "Alice"), (info.UserName, info.Email, info.FirstName));
    }

    [Fact]
    public async Task Update_keeps_unchanged_fields()
    {
        _users.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(_user);
        _users.Setup(m => m.UpdateAsync(_user)).ReturnsAsync(IdentityResult.Success);
        var result = await Service().UpdateAsync(new UpdateUserDto { LastName = "Jones" }, "u1");
        Assert.True(result.IsAltered);
        Assert.Equal(("alice", "Jones"), (result.UserName, result.LastName));
    }

    [Fact]
    public async Task Update_rejects_taken_email()
    {
        _users.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(_user);
        _users.Setup(m => m.FindByEmailAsync("c@d.com")).ReturnsAsync(new User());
        var result = await Service().UpdateAsync(new UpdateUserDto { Email = "c@d.com" }, "u1");
        Assert.False(result.IsAltered);
    }

    [Fact]
    public async Task Change_password_succeeds()
    {
        _users.Setup(m => m.FindByIdAsync("u1")).ReturnsAsync(_user);
        _users.Setup(m => m.ChangePasswordAsync(_user, "a", "b")).ReturnsAsync(IdentityResult.Success);
        Assert.True((await Service().ChangePasswordAsync("u1", "a", "b")).IsAltered);
    }
}

public class RepositoryAndSortTests : DbTest
{
    private GenericRepository<Product> Repo() => new(Db);

    [Fact]
    public async Task Delete_of_missing_entity_returns_false() => Assert.False(await Repo().DeleteAsync(p => p.Id == "x"));

    [Fact]
    public async Task Selects_fields()
    {
        var one = await Repo().GetFieldByAsync(p => p.Id == "p1", p => new Product { Id = p.Id }, true);
        Assert.Equal("p1", one.Id);
        var all = await Repo().GetFieldFromAllAsync(p => new Product { Id = p.Id }, asNoTracking: true, orderBy: "-id");
        Assert.Equal(new[] { "p2", "p1" }, all.Select(p => p.Id));
    }

    [Fact]
    public async Task Inserts_and_deletes_ranges()
    {
        await Repo().InsertRangeAsync(new[] { NewProduct("p3"), NewProduct("p4") });
        Db.SaveChanges();
        Repo().DeleteRangeAsync(Db.Products.ToList());
        Db.SaveChanges();
        Assert.Empty(Db.Products);
    }

    [Fact]
    public void Sort_collection_adds_toggles_and_removes()
    {
        var sort = new SortCollection<Product>("Price");
        Assert.Equal("Price,Title", sort.AddOrUpdate("title"));
        Assert.Equal("-Price", sort.AddOrUpdate("price"));
        Assert.Equal("", sort.Remove("price"));
        Assert.Equal("Price", sort.AddOrUpdate("unknown"));
    }
}
