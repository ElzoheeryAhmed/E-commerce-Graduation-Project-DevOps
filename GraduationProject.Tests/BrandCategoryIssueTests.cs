using GraduationProject.IRepository;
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

public class BrandAndCategoryControllerTests : CatalogTest
{
    private BrandController Brands(IUnitOfWork uow = null) =>
        new(uow ?? new UnitOfWork(Db), NullLogger<BrandController>.Instance, NewMapper());
    private ProductCategoryController Categories(IUnitOfWork uow = null) =>
        new(uow ?? new UnitOfWork(Db), NullLogger<ProductCategoryController>.Instance, NewMapper());

    [Fact]
    public async Task Lists_brands_and_categories()
    {
        var brands = Assert.IsType<OkObjectResult>(await Brands().GetBrands(new Categories_BrandsPagingFilter(), "name"));
        Assert.Contains("Acme", (string)brands.Value);
        var categories = Assert.IsType<OkObjectResult>(
            await Categories().GetProductCategories(new Categories_BrandsPagingFilter()));
        Assert.Contains("Tops", (string)categories.Value);
    }

    [Fact]
    public async Task Gets_one_brand_or_404()
    {
        Assert.IsType<OkObjectResult>(await Brands().GetBrand(1));
        Assert.IsType<NotFoundObjectResult>(await Brands().GetBrand(99));
    }

    [Fact]
    public async Task Repository_failure_returns_500()
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.Brands).Throws(new Exception("db down"));
        uow.Setup(u => u.ProductCategories).Throws(new Exception("db down"));
        ResultAssert.Status(500, await Brands(uow.Object).GetBrand(1));
        ResultAssert.Status(500, await Brands(uow.Object).GetBrands(new Categories_BrandsPagingFilter()));
        ResultAssert.Status(500, await Categories(uow.Object).GetProductCategories(new Categories_BrandsPagingFilter()));
    }
}

public class IssueControllerTests : DbTest
{
    private IssueController Sut() => new IssueController(Db, NullLogger<UserController>.Instance).AsUser("admin");

    private Issue Seed(IssueStatus status = IssueStatus.Submitted)
    {
        var issue = new Issue { Description = "broken", Status = status };
        Db.Issues.Add(issue);
        Db.SaveChanges();
        return issue;
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public async Task Get_filters_by_status(bool all, int expected)
    {
        Seed();
        Seed(IssueStatus.Resolved);
        var ok = Assert.IsType<OkObjectResult>(await Sut().GetIssuesAsync(IssueStatus.Resolved, all));
        Assert.Equal(expected, ((System.Collections.IEnumerable)ok.Value).Cast<object>().Count());
    }

    [Fact]
    public async Task Add_saves_issue()
    {
        Assert.IsType<OkObjectResult>(await Sut().AddIssueAsync("late delivery"));
        Assert.Equal("late delivery", Db.Issues.Single().Description);
    }

    [Fact]
    public async Task Respond_records_admin()
    {
        var issue = Seed();
        Assert.IsType<OkObjectResult>(await Sut().RespondAsync(new responseIssueDto { IssueId = issue.Id, Response = "ok" }));
        Assert.Equal((IssueStatus.Responded, "admin", "ok"), (issue.Status, issue.AdminId, issue.Response));
    }

    [Fact]
    public async Task Resolve_changes_status()
    {
        var issue = Seed();
        Assert.IsType<OkObjectResult>(await Sut().ResolveAsync(issue.Id));
        Assert.Equal(IssueStatus.Resolved, issue.Status);
    }

    [Fact]
    public async Task Missing_issue_is_not_found()
    {
        Assert.IsType<NotFoundResult>(await Sut().RespondAsync(new responseIssueDto { IssueId = 999 }));
        Assert.IsType<NotFoundResult>(await Sut().ResolveAsync(999));
    }

    [Fact]
    public async Task Database_failure_returns_500()
    {
        var sut = Sut();
        Db.Dispose();
        ResultAssert.Status(500, await sut.GetIssuesAsync(IssueStatus.Submitted));
        ResultAssert.Status(500, await sut.AddIssueAsync("x"));
        ResultAssert.Status(500, await sut.RespondAsync(new responseIssueDto { IssueId = 1 }));
        ResultAssert.Status(500, await sut.ResolveAsync(1));
    }
}
