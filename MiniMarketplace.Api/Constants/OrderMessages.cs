namespace MiniMarketplace.Api.Constants;

public static class OrderMessages
{
    public const string ProductNotFound = "Product with ID {0} not found.";
    public const string UnauthorizedUser = "Unable to determine current user.";
    public const string ForbiddenAccess = "You can only view your own orders.";
    public const string CannotCancelOrder = "You cannot cancel this order.";
    public const string OrderAlreadyCancelled = "Order is already cancelled.";
    public const string OrderAlreadyDelivered = "Delivered orders cannot be cancelled.";
    public const string OrderMustHaveItems = "Order must contain at least one item.";
    public const string OrderNotFound = "Order with ID {0} not found.";
    public const string UnableToCreateOrder = "Unable to create order.";
    public const string InvalidRequest = "Invalid request.";
    public const string NotEnoughStock = "Not enough stock for product with id {0} '{1}'. Requested: {2}.";
    public const string ErrorCancellingOrder = "Error cancelling order.";
    public const string ResourceNotFound = "The requested resource could not be found.";
}
