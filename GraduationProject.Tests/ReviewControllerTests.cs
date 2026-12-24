using System.Net;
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

public class ReviewControllerTests : CatalogTest
{
    private ReviewController Sut(string body = "1", HttpStatusCode status = HttpStatusCode.OK) =>
    new ReviewController(new UnitOfWork(Db), NullLogger<ReviewController>.Instance,
        NewMapper(), StubHandler.Factory(body, status)).AsUser();

    private static ReviewCreateDto NewReview => new() { UserId = UserId, ProductId = "p1", ReviewText = "good" };

    private int Seed()
    {
        var review = new Review { UserId = UserId, ProductId = "p1", ReviewText = "old" };
        Db.Reviews.Add(review);
        Db.SaveChanges();
        Db.ChangeTracker.Clear();
        return review.Id;
    }

    [Fact]
    public async Task Reads_reviews()
    {
        var id = Seed();
        Assert.IsType<OkObjectResult>(await Sut().GetReviewsByProduct("p1", new PagingFilter()));
        Assert.IsType<OkObjectResult>(await Sut().GetProductReviewsByUser(UserId, "p1", new PagingFilter()));
        Assert.IsType<OkObjectResult>(await Sut().GetReview(id));
        Assert.IsType<NotFoundObjectResult>(await Sut().GetReview(999));
    }

    [Fact]
    public async Task Create_stores_sentiment_score()
    {
        Assert.IsType<CreatedAtActionResult>(await Sut("5").CreateReview(NewReview));
        Assert.Equal(5, Db.Reviews.Single().SentimentScore);
    }

    [Fact]
    public async Task Update_changes_text_and_score()
    {
        var id = Seed();
        Assert.IsType<NoContentResult>(await Sut("4").UpdateReview(id, new ReviewUpdateDto { ReviewText = "new" }));
        Db.ChangeTracker.Clear();
        var review = Db.Reviews.Single();
        Assert.Equal(("new", 4), (review.ReviewText, review.SentimentScore));
    }

    [Fact]
    public async Task Update_missing_review_is_rejected() => Assert.IsType<BadRequestObjectResult>(
        await Sut().UpdateReview(999, new ReviewUpdateDto { ReviewText = "new" }));

    [Fact]
    public async Task Delete_removes_review()
    {
        var id = Seed();
        Assert.IsType<NoContentResult>(await Sut().DeleteReview(id));
        Assert.Empty(Db.Reviews);
        Assert.IsType<NotFoundObjectResult>(await Sut().DeleteReview(id));
    }

    [Fact]
    public async Task Invalid_model_is_rejected()
    {
        var sut = Sut();
        sut.ModelState.AddModelError("ReviewText", "required");
        Assert.IsType<BadRequestObjectResult>(await sut.CreateReview(NewReview));
        Assert.IsType<BadRequestObjectResult>(await sut.UpdateReview(1, new ReviewUpdateDto()));
    }

    [Fact]
    public async Task Unreadable_score_returns_500()
    {
        ResultAssert.Status(500, await Sut("not-a-number").CreateReview(NewReview));
        Assert.Empty(Db.Reviews);
    }

    [Fact]
    public async Task Ai_endpoints_return_the_reply()
    {
        foreach (var result in new[]
        {
            await Sut("hi").ApplySentimentAnalysis("x"),
            await Sut("hi").ChatWithRegularBot("x"),
            await Sut("hi").ChatWithCustomerServiceBot("x")
        })
            Assert.Equal("hi", Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task Ai_service_errors_are_passed_through()
    {
        var sut = Sut(status: HttpStatusCode.BadGateway);
        ResultAssert.Status(502, await sut.CreateReview(NewReview));
        ResultAssert.Status(502, await sut.UpdateReview(Seed(), new ReviewUpdateDto { ReviewText = "n" }));
        ResultAssert.Status(502, await sut.ApplySentimentAnalysis("x"));
        ResultAssert.Status(502, await sut.ChatWithRegularBot("x"));
        ResultAssert.Status(502, await sut.ChatWithCustomerServiceBot("x"));
    }


    [Fact]
    public async Task Cannot_update_another_users_review()
    {
        var id = Seed();
        Assert.IsType<ForbidResult>(
            await Sut().AsUser("other").UpdateReview(id, new ReviewUpdateDto { ReviewText = "hacked" }));
        Db.ChangeTracker.Clear();
        Assert.Equal("old", Db.Reviews.Single().ReviewText);
    }

    [Fact]
    public async Task Cannot_delete_another_users_review()
    {
        var id = Seed();
        Assert.IsType<ForbidResult>(await Sut().AsUser("other").DeleteReview(id));
        Assert.Single(Db.Reviews);
    }

    [Fact]
    public async Task Create_takes_user_id_from_the_token()
    {
        await Sut().AsUser("other").CreateReview(NewReview);
        Assert.Equal("other", Db.Reviews.Single().UserId);
    }

}
