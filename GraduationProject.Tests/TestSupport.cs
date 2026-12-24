using System.Security.Claims;
using AutoMapper;
using GraduationProject.Configurations;
using GraduationProject.Data;
using GraduationProject.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace GraduationProject.Tests;

public static class TestSupport
{
    public const string UserId = "user-1";

    public static AppDbContext NewContext() => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    public static Product NewProduct(string id = "p1", int votes = 0, double average = 0) => new()
    {
        Id = id, Title = "Shirt " + id, Description = "d", Features = "f",
        HighResImageURLs = "u", Price = 10m, BrandId = 1, Quantity = 5,
        VoteCount = votes, VoteAverage = average
    };

    public static T AsUser<T>(this T controller, string userId = UserId) where T : ControllerBase
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }

    public static IMapper NewMapper() =>
        new MapperConfiguration(c => c.AddProfile<MapperInitializer>()).CreateMapper();

    public static Mock<UserManager<User>> NewUserManager() => new(
        Mock.Of<IUserStore<User>>(), null, null, null, null, null, null, null, null);
}
