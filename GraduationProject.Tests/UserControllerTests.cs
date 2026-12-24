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

public class UserControllerTests
{
    private readonly Mock<IAuthService> _auth = new();
    private UserController Sut() => new UserController(
        null, null, null, null, NullLogger<UserController>.Instance, _auth.Object).AsUser();

    private static AuthModel Success => new() { IsAuthenticated = true, Username = "alice", Token = "t" };
    private static AuthModel Failure => new() { Message = "nope" };
    private static RequestTokenDto Login => new() { Email = "a@b.com", Password = "x" };
    private static UserRegisterDto Register => new() { UserName = "alice" };

    [Fact]
    public async Task Login_maps_each_outcome()
    {
        _auth.SetupSequence(a => a.GetTokenAsync(It.IsAny<RequestTokenDto>()))
             .ReturnsAsync(Success).ReturnsAsync(Failure).ThrowsAsync(new Exception("boom"));
        Assert.IsType<OkObjectResult>(await Sut().LoginAsync(Login));
        Assert.IsType<BadRequestObjectResult>(await Sut().LoginAsync(Login));
        ResultAssert.Status(500, await Sut().LoginAsync(Login));
    }

    [Fact]
    public async Task Register_maps_each_outcome()
    {
        _auth.SetupSequence(a => a.RegisterAsync(It.IsAny<UserRegisterDto>()))
             .ReturnsAsync(Success).ReturnsAsync(Failure).ThrowsAsync(new Exception("boom"));
        Assert.IsType<OkObjectResult>(await Sut().RegisterAsync(Register));
        Assert.IsType<BadRequestObjectResult>(await Sut().RegisterAsync(Register));
        ResultAssert.Status(500, await Sut().RegisterAsync(Register));
    }

    [Fact]
    public async Task Invalid_model_never_reaches_the_service()
    {
        var sut = Sut();
        sut.ModelState.AddModelError("Email", "required");
        Assert.IsType<BadRequestObjectResult>(await sut.LoginAsync(Login));
        Assert.IsType<BadRequestObjectResult>(await sut.RegisterAsync(Register));
        _auth.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Get_info_returns_ok_or_500()
    {
        _auth.SetupSequence(a => a.GetInfoAsync(UserId))
             .ReturnsAsync(new UserInfo()).ThrowsAsync(new Exception("boom"));
        Assert.IsType<OkObjectResult>(await Sut().GetInfoAsync());
        ResultAssert.Status(500, await Sut().GetInfoAsync());
    }

    [Fact]
    public async Task Update_maps_each_outcome()
    {
        _auth.SetupSequence(a => a.UpdateAsync(It.IsAny<UpdateUserDto>(), UserId))
             .ReturnsAsync(new AlterModel { IsAltered = true, Gender = Gender.Male })
             .ReturnsAsync(new AlterModel { Message = "taken" })
             .ThrowsAsync(new Exception("boom"));
        Assert.IsType<OkObjectResult>(await Sut().UpdateAsync(new UpdateUserDto()));
        Assert.IsType<BadRequestObjectResult>(await Sut().UpdateAsync(new UpdateUserDto()));
        ResultAssert.Status(500, await Sut().UpdateAsync(new UpdateUserDto()));
    }

    [Fact]
    public async Task Change_password_maps_each_outcome()
    {
        _auth.SetupSequence(a => a.ChangePasswordAsync(UserId, "a", "b"))
             .ReturnsAsync(new AlterModel { IsAltered = true })
             .ReturnsAsync(new AlterModel { Message = "weak" })
             .ThrowsAsync(new Exception("boom"));
        Assert.IsType<OkObjectResult>(await Sut().ChangePasswordAsync("a", "b"));
        Assert.IsType<BadRequestObjectResult>(await Sut().ChangePasswordAsync("a", "b"));
        ResultAssert.Status(500, await Sut().ChangePasswordAsync("a", "b"));
    }
}
