using GraduationProject.Controllers.FilterParameters;
using GraduationProject.Controllers.Helpers;
using GraduationProject.Models;
using GraduationProject.Models.Dto;
using GraduationProject.Repository.Extensions;
using GraduationProject.Services.SecurityServices;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace GraduationProject.Tests;

public class OrderHelperTests
{
    [Theory]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Receipted)]
    [InlineData(OrderStatus.Receipted, OrderStatus.Returned)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
    public void Allowed_transitions(OrderStatus from, OrderStatus to)
    {
        var result = OrderHelper.changeStatus(from, to);
        Assert.True(result.IsSucceeded);
        Assert.Equal(to, result.newStatus);
    }

    [Theory]
    [InlineData(OrderStatus.Shipped, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Receipted)]
    [InlineData(OrderStatus.Receipted, OrderStatus.Receipted)]
    [InlineData(OrderStatus.Receipted, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Returned, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Returned)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Confirmed)]
    public void Rejected_transitions(OrderStatus from, OrderStatus to)
    {
        var result = OrderHelper.changeStatus(from, to);
        Assert.False(result.IsSucceeded);
        Assert.NotEmpty(result.Message);
    }
}

public class ValidationAndProductHelperTests
{
    [Fact]
    public void Null_or_empty_object_has_no_data()
    {
        Assert.False(DataValidationHelper.HasNonNullOrDefaultProperties(null));
        Assert.False(DataValidationHelper.HasNonNullOrDefaultProperties(new { A = "  ", B = 0, C = 0m }));
    }

    [Fact]
    public void Any_real_value_counts()
    {
        foreach (var value in new object[] { "x", 1, 1.5, 2m, new List<int> { 1 } })
            Assert.True(DataValidationHelper.HasNonNullOrDefaultProperties(new { V = value }));
    }

    [Fact]
    public void Zero_values_keep_the_original()
    {
        var dto = new Product();
        var original = TestSupport.NewProduct(votes: 3, average: 4);
        original.Discount = 2;

        ProductHelperWithVotes<Product>.KeepOriginalIfNewIsZero(dto, original);

        Assert.Equal((10m, 2m, 1, 5, 3, 4.0),
            (dto.Price, dto.Discount, dto.BrandId, dto.Quantity, dto.VoteCount, dto.VoteAverage));
    }

    [Fact]
    public void Include_list_can_be_narrowed_and_excluded()
    {
        var result = ProductHelper<Product>.GetNameOfEntitiesToInclude(
            new ProductFieldsFilter { OnlySelectFields = "Brand, Reviews", FieldsToExclude = "Reviews" });
        Assert.Equal(new[] { "Brand" }, result);
    }

    [Fact]
    public void Price_filters_are_applied()
    {
        var cheap = TestSupport.NewProduct("a");
        var pricey = TestSupport.NewProduct("b");
        pricey.Price = 100;
        IQueryable<Product> query = new[] { cheap, pricey }.AsQueryable();

        foreach (var filter in ProductHelper.GetProductFilters(
                     new ProdcutRecordFilters { ProductMinPrice = 5, ProductMaxPrice = 50 }))
            query = query.Where(filter);

        Assert.Equal("a", Assert.Single(query).Id);
    }

    [Fact]
    public void No_filters_when_input_is_null() => Assert.Empty(ProductHelper.GetProductFilters(null));
}

public class QueryExtensionTests
{
    private static IQueryable<Brand> Brands() => new[]
    {
        new Brand { Id = 2, Name = "B" }, new Brand { Id = 1, Name = "B" }, new Brand { Id = 3, Name = "A" }
    }.AsQueryable();

    [Fact]
    public void Sorts_by_several_fields_ignoring_case() =>
        Assert.Equal(new[] { 3, 2, 1 }, Brands().OrderBy("name,-ID").Select(b => b.Id));

    [Fact]
    public void Unknown_sort_field_is_ignored() =>
        Assert.Equal(new[] { 2, 1, 3 }, Brands().OrderBy("nope").Select(b => b.Id));

    [Fact]
    public void Field_selector_copies_only_requested_fields()
    {
        var selector = QueryableExtensions<Brand>.EntityFieldsSelector(
            new EntityFieldsFilter { OnlySelectFields = "Name" }).Compile();
        var result = selector(new Brand { Id = 7, Name = "Acme" });
        Assert.Equal("Acme", result.Name);
        Assert.Equal(0, result.Id);
    }

    [Fact]
    public void Page_sizes_are_capped()
    {
        Assert.Equal(50, new PagingFilter { PageSize = 1000 }.PageSize);
        Assert.Equal(5000, new Categories_BrandsPagingFilter { PageSize = 9000 }.PageSize);
    }

    [Fact]
    public void Identity_errors_are_joined() => Assert.Equal("a,b,", SecurityHelper.parseError(new[]
    {
        new IdentityError { Description = "a" }, new IdentityError { Description = "b" }
    }));
}
