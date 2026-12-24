using GraduationProject.Controllers;
using GraduationProject.Data;
using GraduationProject.Models;
using GraduationProject.Models.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static GraduationProject.Tests.TestSupport;

namespace GraduationProject.Tests;

public abstract class DbTest : IDisposable
{
    protected readonly AppDbContext Db = NewContext();

    protected DbTest()
    {
        Db.Add(NewProduct("p1"));
        Db.Add(NewProduct("p2"));
        Db.SaveChanges();
    }

    public void Dispose() => Db.Dispose();
}

public class CartControllerTests : DbTest
{
    private CartController Sut() => new CartController(Db, NullLogger<UserController>.Instance).AsUser();

    [Fact]
    public async Task Add_stores_item_and_blocks_duplicates()
    {
        var dto = new CartItemDto { ProductId = "p1", Quantity = 2 };
        Assert.IsType<OkObjectResult>(await Sut().AddItemAsync(dto));
        Assert.IsType<ConflictObjectResult>(await Sut().AddItemAsync(dto));
        Assert.Single(Db.CartItems);
    }

    [Fact]
    public async Task Add_rejects_unknown_product() => Assert.IsType<BadRequestObjectResult>(
        await Sut().AddItemAsync(new CartItemDto { ProductId = "x", Quantity = 1 }));

    [Fact]
    public async Task Update_missing_item_is_not_found() => Assert.IsType<NotFoundResult>(
        await Sut().UpdateQuantityAsync(new CartItemDto { ProductId = "p1", Quantity = 1 }));

    [Fact]
    public async Task Update_changes_quantity()
    {
        await Sut().AddItemAsync(new CartItemDto { ProductId = "p1", Quantity = 1 });
        Assert.IsType<OkObjectResult>(
            await Sut().UpdateQuantityAsync(new CartItemDto { ProductId = "p1", Quantity = 9 }));
        Assert.Equal(9, Db.CartItems.Single().Quantity);
    }

    [Fact]
    [Trait("Category", "KnownBug")] // FindAsync receives the DTO instead of dto.ProductId
    public async Task Delete_removes_item()
    {
        await Sut().AddItemAsync(new CartItemDto { ProductId = "p1", Quantity = 1 });
        var result = await Sut().DeleteItemAsync(new CartItemIdentifyDto { ProductId = "p1" });
        Assert.IsType<OkObjectResult>(result);
        Assert.Empty(Db.CartItems);
    }

    [Fact]
    public async Task Delete_all_only_touches_own_cart()
    {
        Db.CartItems.Add(new CartItem { CustomerId = UserId, ProductId = "p1", Quantity = 1 });
        Db.CartItems.Add(new CartItem { CustomerId = "other", ProductId = "p1", Quantity = 1 });
        Db.SaveChanges();
        await Sut().DeleteAllItemsAsync();
        Assert.Equal("other", Db.CartItems.Single().CustomerId);
    }
}

public class WishlistControllerTests : DbTest
{
    private WishlistController Sut() => new WishlistController(Db, NullLogger<UserController>.Instance).AsUser();
    private static WishlistItemDto Item(string product) => new() { Name = "gifts", ProductId = product, Quantity = 1 };

    [Fact]
    public async Task First_item_creates_the_list()
    {
        Assert.IsType<OkObjectResult>(await Sut().AddItemAsync(Item("p1")));
        Assert.IsType<ConflictObjectResult>(await Sut().AddItemAsync(Item("p1")));
    }

    [Fact]
    [Trait("Category", "KnownBug")] // inverted check: an existing list rejects new products
    public async Task Second_product_can_be_added_to_the_list()
    {
        await Sut().AddItemAsync(Item("p1"));
        Assert.IsType<OkObjectResult>(await Sut().AddItemAsync(Item("p2")));
    }

    [Fact]
    public async Task Delete_missing_list_is_not_found() => Assert.IsType<NotFoundResult>(
        await Sut().DeleteWishlistAsync(new WishlistIdentifyDto { Name = "none" }));
}

public class OrderControllerTests : DbTest
{
    private OrderController Sut() => new OrderController(Db, NullLogger<UserController>.Instance).AsUser();

    private static OrderDto OrderFor(params string[] ids) => new()
    {
        ShippingAddress = "Cairo",
        OrderItems = ids.Select(i => new OrderItemDto { ProductId = i, Quantity = 1 }).ToList()
    };

    private Order Seed(string owner, OrderStatus status = OrderStatus.Confirmed)
    {
        var order = new Order { CustomerId = owner, ShippingAddress = "old", Status = status };
        Db.Orders.Add(order);
        Db.SaveChanges();
        return order;
    }

    [Fact]
    public async Task Create_saves_order()
    {
        Assert.IsType<OkObjectResult>(await Sut().CreateOrderAsync(OrderFor("p1", "p2")));
        Assert.Equal(UserId, Db.Orders.Single().CustomerId);
    }

    [Theory]
    [InlineData("p1", "p1")]
    [InlineData("p1", "missing")]
    public async Task Create_rejects_bad_items(string a, string b)
    {
        Assert.IsType<BadRequestObjectResult>(await Sut().CreateOrderAsync(OrderFor(a, b)));
        Assert.Empty(Db.Orders);
    }

    [Fact]
    public async Task Cannot_change_another_users_address()
    {
        var order = Seed("other");
        var result = await Sut().UpdateShippingAddressAsync(
            new OrderShippingDto { OrderId = order.Id, ShippingAddress = "new" });
        Assert.IsType<UnauthorizedResult>(result);
        Assert.Equal("old", order.ShippingAddress);
    }

    [Fact]
    public async Task Cannot_change_address_after_shipping()
    {
        var order = Seed(UserId, OrderStatus.Shipped);
        Assert.IsType<BadRequestObjectResult>(await Sut().UpdateShippingAddressAsync(
            new OrderShippingDto { OrderId = order.Id, ShippingAddress = "new" }));
    }

    [Fact]
    public async Task Change_status_handles_missing_and_valid_orders()
    {
        Assert.IsType<NotFoundObjectResult>(await Sut().ChangeStatusAsync(999, OrderStatus.Shipped));
        var order = Seed(UserId);
        Assert.IsType<OkObjectResult>(await Sut().ChangeStatusAsync(order.Id, OrderStatus.Shipped));
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }
}
