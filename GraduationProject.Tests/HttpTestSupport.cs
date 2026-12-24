using System.Net;
using GraduationProject.Models;
using GraduationProject.Models.ModelEnums;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GraduationProject.Tests;

// Replaces the real AI service so no test touches the network.
public sealed class StubHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly string _body;
    public StubHandler(HttpStatusCode status, string body) => (_status, _body) = (status, body);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) =>
        Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });

    public static IHttpClientFactory Factory(string body = "", HttpStatusCode status = HttpStatusCode.OK)
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>()))
               .Returns(() => new HttpClient(new StubHandler(status, body)));
        return factory.Object;
    }
}

public static class ResultAssert
{
    public static void Status(int expected, IActionResult result) =>
        Assert.Equal(expected, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
}

// Two current products with a brand and a category.
public abstract class CatalogTest : DbTest
{
    protected CatalogTest()
    {
        Db.Brands.Add(new Brand { Id = 1, Name = "Acme" });
        Db.ProductCategories.Add(new ProductCategory { Id = 1, Name = "Tops" });
        foreach (var product in Db.Products.ToList())
        {
            product.Status = ProductStatus.Current;
            product.ProductCategories.Add(new ProductCategoryJoin { ProductId = product.Id, ProductCategoryId = 1 });
        }
        Db.SaveChanges();
        Db.ChangeTracker.Clear();
    }
}
