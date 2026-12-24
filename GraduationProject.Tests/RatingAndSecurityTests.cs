using System.Reflection;
using GraduationProject.Controllers;
using GraduationProject.Models;
using GraduationProject.Models.Dto;
using GraduationProject.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static GraduationProject.Tests.TestSupport;

namespace GraduationProject.Tests;

public class RatingControllerTests : DbTest
{
    private RatingController Sut() => new RatingController(
        new UnitOfWork(Db), NewUserManager().Object, NullLogger<RatingController>.Instance, NewMapper()).AsUser();

    private static RatingCreateDto Rating(double value) => new() { UserId = UserId, ProductId = "p1", RatingValue = value };

    [Fact]
    public async Task Create_updates_product_average()
    {
        Assert.IsType<CreatedAtActionResult>(await Sut().CreateRating(Rating(4)));
        var product = Db.Set<Product>().Find("p1");
        Assert.Equal((1, 4.0), (product.VoteCount, product.VoteAverage));
    }

    [Fact]
    public async Task Cannot_rate_twice()
    {
        await Sut().CreateRating(Rating(4));
        Assert.IsType<BadRequestObjectResult>(await Sut().CreateRating(Rating(5)));
    }

    [Fact]
    public async Task Update_rejects_mismatched_ids() => Assert.IsType<BadRequestObjectResult>(
        await Sut().UpdateRating("someone", "p1", new RatingUpdateDto { UserId = UserId, ProductId = "p1" }));

    [Fact]
    public async Task Delete_missing_rating_is_not_found() =>
        Assert.IsType<NotFoundObjectResult>(await Sut().DeleteRating(UserId, "p1"));

    [Fact]
    [Trait("Category", "KnownBug")] // 0 / 0 leaves VoteAverage as NaN
    public async Task Deleting_the_last_rating_resets_average()
    {
        await Sut().CreateRating(Rating(4));
        Db.ChangeTracker.Clear();
        Assert.IsType<NoContentResult>(await Sut().DeleteRating(UserId, "p1"));
        Assert.Equal(0, Db.Set<Product>().Find("p1").VoteAverage);
    }
    [Fact]
    public async Task Cannot_delete_another_users_rating()
    {
        await Sut().CreateRating(Rating(4));
        Assert.IsType<ForbidResult>(await Sut().AsUser("other").DeleteRating(UserId, "p1"));
        Assert.Single(Db.Ratings);
    }

    [Fact]
    public async Task Rating_uses_the_user_id_from_the_token()
    {
        await Sut().AsUser("other").CreateRating(Rating(4));
        Assert.Equal("other", Db.Ratings.Single().UserId);
    }
    [Fact]
    public async Task Delete_decreases_vote_count()
    {
        await Sut().CreateRating(Rating(4));
        Db.ChangeTracker.Clear();  
        Assert.IsType<NoContentResult>(await Sut().DeleteRating(UserId, "p1"));
        var product = Db.Set<Product>().Find("p1");
        Assert.Equal((0, 0.0), (product.VoteCount, product.VoteAverage));
    }
}

public class AuthorizationTests
{
    [Theory]
    [Trait("Category", "KnownBug")] // these write endpoints are open to anonymous callers
    [InlineData(typeof(ProductController), "CreateProduct")]
    [InlineData(typeof(ProductController), "UpdateProduct")]
    [InlineData(typeof(ProductController), "DeleteProduct")]
    [InlineData(typeof(RatingController), "CreateRating")]
    [InlineData(typeof(RatingController), "DeleteRating")]
    [InlineData(typeof(ReviewController), "CreateReview")]
    [InlineData(typeof(ReviewController), "DeleteReview")]
    public void Write_endpoints_require_authorization(Type controller, string action)
    {
        var protectedByAttribute =
            controller.GetCustomAttribute<AuthorizeAttribute>() != null ||
            controller.GetMethod(action).GetCustomAttribute<AuthorizeAttribute>() != null;
        Assert.True(protectedByAttribute, $"{controller.Name}.{action} has no [Authorize]");
    }
}
