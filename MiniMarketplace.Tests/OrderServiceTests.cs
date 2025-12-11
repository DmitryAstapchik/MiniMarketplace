using FluentAssertions;
using MassTransit;
using MiniMarketplace.Api.Constants;
using MiniMarketplace.Api.DTOs.Orders;
using MiniMarketplace.Api.Exceptions;
using MiniMarketplace.Api.Services;
using MiniMarketplace.Domain.Entities;
using MiniMarketplace.Domain.Enums;
using MiniMarketplace.Domain.Interfaces;
using MockQueryable.NSubstitute;
using NSubstitute;
using PaymentService.DTOs.Events;

namespace MiniMarketplace.Tests;

public class OrderServiceTests
{
    private readonly IOrderRepository _orderRepository = Substitute.For<IOrderRepository>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IProductRepository _productRepository = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPublishEndpoint _publishEndpoint = Substitute.For<IPublishEndpoint>();
    private readonly CancellationToken _cancellationToken = CancellationToken.None;
    private readonly OrderService _orderService;

    public OrderServiceTests()
    {
        _orderService = new OrderService(_orderRepository, _userRepository, _productRepository, _unitOfWork, _publishEndpoint);
    }

    [Fact]
    public async Task GetOrdersByUserIdAsync_ShouldReturnOrdersOnlyForGivenUser()
    {
        // Arrange
        var testOrders = TestDataFactory.GetTestOrders();
        var mockOrders = testOrders.BuildMock();
        _orderRepository.GetQueryable().Returns(mockOrders);

        // Act
        var resultOrders = await _orderService.GetOrdersByUserIdAsync(1, _cancellationToken);

        // Assert
        resultOrders.Should().NotBeNull();
        resultOrders.Should().HaveCount(2);

        resultOrders.Should().OnlyContain(o => o.UserId == 1);

        var firstOrder = resultOrders.Single(o => o.OrderId == 1);
        firstOrder.UserId.Should().Be(1);
        firstOrder.Items.Should().ContainSingle();
        firstOrder.Items.Single().ProductId.Should().Be(1);

        var secondOrder = resultOrders.Single(o => o.OrderId == 2);
        secondOrder.UserId.Should().Be(1);
        secondOrder.Items.Should().ContainSingle();
        secondOrder.Items.Single().ProductId.Should().Be(2);
    }

    [Fact]
    public async Task GetOrdersByUserIdAsync_ShouldReturnEmpty_WhenUserHasNoOrders()
    {
        // Arrange
        var testOrders = TestDataFactory.GetTestOrders();
        var mockOrders = testOrders.BuildMock();
        _orderRepository.GetQueryable().Returns(mockOrders);

        // Act
        var result = await _orderService.GetOrdersByUserIdAsync(999, _cancellationToken);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetOrderByIdAsync_ShouldReturnOrder_WhenOrderExists()
    {
        // Arrange
        var testOrders = TestDataFactory.GetTestOrders();
        var mockOrders = testOrders.BuildMock();
        _orderRepository.GetQueryable().Returns(mockOrders);

        // Act
        var resultOrder = await _orderService.GetOrderByIdAsync(3, _cancellationToken);

        // Assert
        resultOrder.Should().NotBeNull();
        resultOrder.OrderId.Should().Be(3);
        resultOrder.UserId.Should().Be(2);
        resultOrder.Items.Should().ContainSingle();
        resultOrder.Items.Single().ProductId.Should().Be(3);
    }

    [Fact]
    public async Task GetOrderByIdAsync_ShouldReturnNull_WhenOrderDoesNotExist()
    {
        // Arrange
        var testOrders = TestDataFactory.GetTestOrders();
        var mockOrders = testOrders.BuildMock();
        _orderRepository.GetQueryable().Returns(mockOrders);

        // Act
        var result = await _orderService.GetOrderByIdAsync(999, _cancellationToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_ShouldUpdateStatus_WhenOrderExists()
    {
        // Arrange
        var order = new Order { Id = 1, Status = OrderStatus.Pending };
        _orderRepository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(order);

        // Act
        await _orderService.UpdateOrderStatusAsync(1, OrderStatus.Delivered, _cancellationToken);

        // Assert
        order.Status.Should().Be(OrderStatus.Delivered);
        await _orderRepository.Received(1).UpdateAsync(order, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_ShouldThrowNotFoundException_WhenOrderDoesNotExist()
    {
        // Arrange
        _orderRepository.GetByIdAsync(999, Arg.Any<CancellationToken>()).Returns((Order?)null);

        // Act
        var act = async () => await _orderService.UpdateOrderStatusAsync(999, OrderStatus.Delivered, _cancellationToken);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldReturnForbidden_WhenUserNotFound()
    {
        // Arrange
        _userRepository.GetByIdAsync(Arg.Any<int>(), _cancellationToken).Returns((User?)null);

        // Act
        var result = await _orderService.CancelOrderAsync(1, 99, _cancellationToken);

        // Assert
        result.Should().Be(OrderService.OrderCancelResult.Forbidden);
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldReturnNotFound_WhenOrderNotFound()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);

        var emptyOrders = new List<Order>().AsQueryable().BuildMock();
        _orderRepository.GetQueryable().Returns(emptyOrders);

        // Act
        var result = await _orderService.CancelOrderAsync(999, user.Id, _cancellationToken);

        // Assert
        result.Should().Be(OrderService.OrderCancelResult.NotFound);
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldReturnForbidden_WhenUserIsNotOwnerOrAdmin()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        var order = TestDataFactory.GetTestOrder(default);

        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);
        _orderRepository.GetQueryable().Returns(new List<Order> { order }.AsQueryable().BuildMock());

        // Act
        var result = await _orderService.CancelOrderAsync(order.Id, user.Id + 1, _cancellationToken);

        // Assert
        result.Should().Be(OrderService.OrderCancelResult.Forbidden);
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldReturnAlreadyCancelled_WhenOrderAlreadyCancelled()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        var order = TestDataFactory.GetTestOrder(OrderStatus.Cancelled);

        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);
        _orderRepository.GetQueryable().Returns(new List<Order> { order }.AsQueryable().BuildMock());

        // Act
        var result = await _orderService.CancelOrderAsync(order.Id, user.Id, _cancellationToken);

        // Assert
        result.Should().Be(OrderService.OrderCancelResult.AlreadyCancelled);
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldReturnAlreadyDelivered_WhenOrderAlreadyDelivered()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        var order = TestDataFactory.GetTestOrder(OrderStatus.Delivered);

        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);
        _orderRepository.GetQueryable().Returns(new List<Order> { order }.AsQueryable().BuildMock());

        // Act
        var result = await _orderService.CancelOrderAsync(order.Id, user.Id, _cancellationToken);

        // Assert
        result.Should().Be(OrderService.OrderCancelResult.AlreadyDelivered);
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldReturnSuccess_WhenOrderCancelledSuccessfully()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        var product = new Product { Id = 100, Stock = 10, Name = default!, Description = default! };
        var order = new Order
        {
            Id = 10,
            UserId = 1,
            Items = [new() { ProductId = 100, Product = product, Quantity = 2 }]
        };

        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);
        _orderRepository.GetQueryable().Returns(new List<Order> { order }.AsQueryable().BuildMock());

        // Act
        var result = await _orderService.CancelOrderAsync(order.Id, user.Id, _cancellationToken);

        // Assert
        result.Should().Be(OrderService.OrderCancelResult.Success);

        await _productRepository.Received(1).UpdateAsync(Arg.Is<Product>(p => p.Stock == 12), _cancellationToken);
        await _orderRepository.Received(1).UpdateAsync(Arg.Is<Order>(o => o.Status == OrderStatus.Cancelled), _cancellationToken);
        await _unitOfWork.Received(1).CommitTransactionAsync(_cancellationToken);
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldReturnError_WhenExceptionOccurs()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        var product = new Product { Id = 10, Stock = 5, Description = default!, Name = default! };
        var order = new Order
        {
            Id = 5,
            UserId = 1,
            Items = [new() { Product = product, Quantity = 1 }]
        };

        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);
        _orderRepository.GetQueryable().Returns(new List<Order> { order }.AsQueryable().BuildMock());

        _productRepository
            .When(x => x.UpdateAsync(Arg.Any<Product>(), _cancellationToken))
            .Do(_ => throw new Exception("DB error"));

        // Act
        var result = await _orderService.CancelOrderAsync(order.Id, user.Id, _cancellationToken);

        // Assert
        result.Should().Be(OrderService.OrderCancelResult.Error);
        await _unitOfWork.Received(1).RollbackTransactionAsync(_cancellationToken);
    }

    [Fact]
    public async Task CreateOrderAsync_ShouldThrow_NotFoundException_WhenUserNotFound()
    {
        // Arrange
        _userRepository.GetByIdAsync(Arg.Any<int>(), _cancellationToken).Returns((User?)null);

        var request = new OrderRequest
        {
            Items = [new() { ProductId = 1, Quantity = 2 }]
        };

        // Act
        var act = async () => await _orderService.CreateOrderAsync(request, 999, _cancellationToken);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage(string.Format(OrderMessages.UserNotFound, 999));
    }

    [Fact]
    public async Task CreateOrderAsync_ShouldThrow_BadRequestException_WhenNoItems()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);

        var request = new OrderRequest { Items = [] };

        // Act
        var act = async () => await _orderService.CreateOrderAsync(request, user.Id, _cancellationToken);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage(OrderMessages.OrderMustHaveItems);
    }

    [Fact]
    public async Task CreateOrderAsync_ShouldThrow_NotFoundException_WhenProductNotFound()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);

        var request = new OrderRequest
        {
            Items = [new() { ProductId = 99, Quantity = 1 }]
        };

        _productRepository.GetByIdAsync(99, _cancellationToken).Returns((Product?)null);

        // Act
        var act = async () => await _orderService.CreateOrderAsync(request, user.Id, _cancellationToken);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage(string.Format(OrderMessages.ProductNotFound, 99));
    }

    [Fact]
    public async Task CreateOrderAsync_ShouldThrow_BadRequestException_WhenNotEnoughStock()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);

        var product = new Product
        {
            Id = 10,
            Name = "Phone",
            Description = "Smartphone",
            Stock = 1,
            Price = 100m
        };

        var request = new OrderRequest
        {
            Items = [new() { ProductId = 10, Quantity = 3 }]
        };

        _productRepository.GetByIdAsync(10, _cancellationToken).Returns(product);

        // Act
        var act = async () => await _orderService.CreateOrderAsync(request, user.Id, _cancellationToken);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage(string.Format(OrderMessages.NotEnoughStock, product.Id, product.Name, request.Items.Single().Quantity));
    }

    [Fact]
    public async Task CreateOrderAsync_ShouldCreateOrderSuccessfully()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        var seller = new User { Id = 2, Name = "Seller", Email = default!, PasswordHash = default! };

        var product = new Product
        {
            Id = 10,
            Name = "Keyboard",
            Description = "Mechanical Keyboard",
            Price = 50m,
            Stock = 10,
            SellerId = seller.Id,
            Seller = seller
        };

        var request = new OrderRequest
        {
            Items = [new() { ProductId = 10, Quantity = 2 }]
        };

        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);
        _productRepository.GetByIdAsync(product.Id, _cancellationToken).Returns(product);

        _orderRepository
            .When(x => x.AddAsync(Arg.Any<Order>(), _cancellationToken))
            .Do(callInfo =>
            {
                var orderArg = callInfo.Arg<Order>();
                orderArg.Id = 100;
            });
        _orderRepository.GetQueryable()
            .Returns(new List<Order>
            {
                new() {
                    Id = 100,
                    User = user,
                    UserId = user.Id,
                    Status = OrderStatus.Pending,
                    TotalAmount = 100m,
                    Items =
                    [
                        new OrderItem
                        {
                            ProductId = product.Id,
                            Product = new Product
                            {
                                Id = product.Id,
                                Name = product.Name,
                                Description = product.Description,
                                Price = product.Price,
                                SellerId = seller.Id,
                                Seller = seller
                            },
                            Quantity = 2,
                            UnitPrice = product.Price
                        }
                    ]
                }
            }.AsQueryable().BuildMock());

        // Act
        var result = await _orderService.CreateOrderAsync(request, user.Id, _cancellationToken);

        // Assert
        await _unitOfWork.Received(1).BeginTransactionAsync(_cancellationToken);
        await _productRepository.Received(1)
            .UpdateAsync(Arg.Is<Product>(p => p.Stock == 8 && p.Seller == null), _cancellationToken);
        await _orderRepository.Received(1).AddAsync(Arg.Is<Order>(o =>
            o.UserId == user.Id &&
            o.Status == OrderStatus.Pending &&
            o.TotalAmount == 100m &&
            o.Items.Count == 1 &&
            o.Items.Single().ProductId == 10 &&
            o.Items.Single().Quantity == 2 &&
            o.Items.Single().UnitPrice == 50m), _cancellationToken);
        await _unitOfWork.Received(1).SaveChangesAsync(_cancellationToken);
        await _unitOfWork.Received(1).CommitTransactionAsync(_cancellationToken);

        await _publishEndpoint.Received(1)
            .Publish(Arg.Is<OrderCreatedEvent>(e => e.OrderId == 100 && e.UserId == user.Id && e.Amount == 100m), _cancellationToken);

        result.Should().NotBeNull();
        result.Status.Should().Be(OrderStatus.Pending);
        result.TotalAmount.Should().Be(100m);
        result.UserId.Should().Be(user.Id);
        result.UserEmail.Should().Be(user.Email);
        result.UserName.Should().Be(user.Name);

        result.Items.Should().ContainSingle(i => i.ProductId == 10 && i.Quantity == 2);
        result.Items.Single().UnitPrice.Should().Be(50m);
        result.Items.Single().Quantity.Should().Be(2);
        result.Items.Single().ProductId.Should().Be(10);
        result.Items.Single().ProductName.Should().Be("Keyboard");
        result.Items.Single().SellerName.Should().Be("Seller");
    }

    [Fact]
    public async Task CreateOrderAsync_ShouldRollback_WhenExceptionOccurs()
    {
        // Arrange
        var user = TestDataFactory.GetTestUser();
        _userRepository.GetByIdAsync(user.Id, _cancellationToken).Returns(user);

        var product = new Product { Id = 5, Name = "Mouse", Description = default!, Stock = 5, Price = 20m };
        _productRepository.GetByIdAsync(product.Id, _cancellationToken).Returns(product);

        var request = new OrderRequest
        {
            Items = [new() { ProductId = 5, Quantity = 1 }]
        };

        _orderRepository.AddAsync(Arg.Any<Order>(), _cancellationToken)
            .Returns(Task.FromException(new Exception("DB error")));

        // Act
        var act = async () => await _orderService.CreateOrderAsync(request, user.Id, _cancellationToken);

        // Assert
        await act.Should().ThrowAsync<Exception>()
            .WithMessage("DB error");

        await _unitOfWork.Received(1).RollbackTransactionAsync(_cancellationToken);
    }
}
