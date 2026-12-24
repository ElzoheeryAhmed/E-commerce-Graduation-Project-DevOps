using System.Net;
using GraduationProject.Models.ModelEnums;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json.Linq;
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

public class ProductControllerTests : CatalogTest
{
    private ProductController Sut(string body = "", HttpStatusCode status = HttpStatusCode.OK) => new(
        new UnitOfWork(Db), NullLogger<ProductController>.Instance, NewMapper(), StubHandler.Factory(body, status));

    private static ProductFieldsFilter Both => new() { OnlySelectFields = "Id", FieldsToExclude = "Title" };

    private static ProductCreateDto NewDto(int brand = 1, params int[] categories) => new()
    {
        Title = "Hat", Description = "d", Features = "f", HighResImageURLs = "u",
        Price = 5m, BrandId = brand, Quantity = 1, ProductCategoriesIds = categories.ToList()
    };

    private static IFormFile Image() => new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "file", "a.png")
    {
        Headers = new HeaderDictionary(), ContentType = "image/png"
    };

    private static int Count(IActionResult result) =>
        JArray.Parse((string)Assert.IsType<OkObjectResult>(result).Value).Count;

    [Fact]
    public async Task List_returns_current_products() => Assert.Equal(2, Count(await Sut().GetProducts(
        new PagingFilter(), new ProductFieldsFilter(), new ProdcutRecordFilters(), "title")));

    [Fact]
    public async Task List_applies_title_filter() => Assert.Equal(1, Count(await Sut().GetProducts(
        new PagingFilter(), new ProductFieldsFilter(), new ProdcutRecordFilters { ProductTitle = "p2" })));

    [Fact]
    public async Task Conflicting_field_filters_are_rejected()
    {
        Assert.IsType<BadRequestObjectResult>(await Sut().GetProducts(new PagingFilter(), Both, new ProdcutRecordFilters()));
        Assert.IsType<BadRequestObjectResult>(await Sut().GetProduct("p1", Both));
        Assert.IsType<BadRequestObjectResult>(await Sut().RecommendByPid("p1", new PagingFilter(), Both));
        Assert.IsType<BadRequestObjectResult>(await Sut().RecommendByUid("u", new PagingFilter(), Both));
        Assert.IsType<BadRequestObjectResult>(await Sut().GetSimilarProducts(Image(), new PagingFilter(), Both));
    }

    [Fact]
    public async Task Get_returns_product_or_404()
    {
        Assert.IsType<OkObjectResult>(await Sut().GetProduct("p1", new ProductFieldsFilter()));
        Assert.IsType<NotFoundObjectResult>(await Sut().GetProduct("x", new ProductFieldsFilter()));
    }

    [Fact]
    public async Task Create_saves_with_added_status()
    {
        Assert.IsType<OkObjectResult>(await Sut().CreateProduct(NewDto(1, 1)));
        Assert.Equal(ProductStatus.Added, Db.Products.Single(p => p.Title == "Hat").Status);
    }

    [Theory]
    [InlineData(1, new int[0])]
    [InlineData(1, new[] { 0 })]
    [InlineData(1, new[] { 1, 1 })]
    [InlineData(0, new[] { 1 })]
    public async Task Create_rejects_invalid_ids(int brand, int[] categories) =>
        Assert.IsType<BadRequestObjectResult>(await Sut().CreateProduct(NewDto(brand, categories)));

    [Fact]
    public async Task Update_creates_a_new_version()
    {
        Assert.IsType<OkObjectResult>(await Sut().UpdateProduct("p1", new ProductUpdateDto { Title = "New" }));
        var link = Db.ProductUpdates.Single();
        Assert.Equal("p1", link.CurrentProductId);
        Assert.NotEqual("p1", link.UpdatedProductId);
    }

    [Fact]
    public async Task Update_rejects_bad_requests()
    {
        Assert.IsType<BadRequestObjectResult>(await Sut().UpdateProduct("p1", new ProductUpdateDto()));
        Assert.IsType<BadRequestObjectResult>(await Sut().UpdateProduct("p1",
            new ProductUpdateDto { ProductCategories = new List<int> { 0 } }));
        Assert.IsType<BadRequestObjectResult>(await Sut().UpdateProduct("p1",
            new ProductUpdateDto { ProductCategories = new List<int> { 1, 1 } }));
        Assert.IsType<NotFoundObjectResult>(await Sut().UpdateProduct("x", new ProductUpdateDto { Title = "New" }));
    }

    [Fact]
    public async Task Delete_is_a_soft_delete()
    {
        Assert.IsType<OkObjectResult>(await Sut().DeleteProduct("p1"));
        Assert.Equal(ProductStatus.Deleted, Db.Products.Find("p1").Status);
        Assert.IsType<NotFoundObjectResult>(await Sut().DeleteProduct("x"));
    }

    [Fact]
    public async Task Recommendations_return_only_suggested_products()
    {
        const string ids = "[\"p2\"]";
        Assert.Equal(1, Count(await Sut(ids).RecommendByPid("p1", new PagingFilter(), new ProductFieldsFilter())));
        Assert.Equal(1, Count(await Sut(ids).RecommendByUid("u", new PagingFilter(), new ProductFieldsFilter())));
        Assert.Equal(1, Count(await Sut(ids).GetSimilarProducts(Image(), new PagingFilter(), new ProductFieldsFilter())));
    }

    [Fact]
    public async Task Ai_service_errors_are_passed_through()
    {
        var sut = Sut(status: HttpStatusCode.BadGateway);
        ResultAssert.Status(502, await sut.RecommendByPid("p1", new PagingFilter(), new ProductFieldsFilter()));
        ResultAssert.Status(502, await sut.RecommendByUid("u", new PagingFilter(), new ProductFieldsFilter()));
        ResultAssert.Status(502, await sut.GetSimilarProducts(Image(), new PagingFilter(), new ProductFieldsFilter()));
    }

    [Fact]
    public async Task Image_search_requires_a_file() => Assert.IsType<BadRequestObjectResult>(
        await Sut().GetSimilarProducts(null, new PagingFilter(), new ProductFieldsFilter()));
}
