using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using OrderService.Application.Orders.DTOs;
using OrderService.Application.Orders.Exceptions;
using OrderService.Application.Orders.Integrations;
using OrderService.Application.Orders.Repositories;
using OrderService.Domain.Entities;

namespace OrderService.Application.Orders.Services;

public sealed class OrderService(
    IOrderRepository orderRepository,
    ICustomerEligibilityClient customerClient,
    IProductCatalogClient productClient,
    IInventoryClient inventoryClient,
    IPaymentClient paymentClient,
    INotificationClient notificationClient,
    ILogger<OrderService> logger) : IOrderService
{
    private static readonly string[] SupportedPaymentMethods =
        ["Card", "UPI", "NetBanking", "Cash"];

    public async Task<CreateOrderOutcome> CreateAsync(
        CreateOrderRequest request,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(request);

        var normalizedKey = idempotencyKey?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedKey) || normalizedKey.Length > 200)
        {
            throw new OrderBusinessException(OrderFailureCode.InvalidRequest);
        }

        var paymentMethod = SupportedPaymentMethods.FirstOrDefault(method =>
            string.Equals(
                method,
                request.PaymentMethod.Trim(),
                StringComparison.OrdinalIgnoreCase));
        if (paymentMethod is null)
        {
            throw new OrderBusinessException(OrderFailureCode.InvalidRequest);
        }

        var fingerprint = CreateFingerprint(request, paymentMethod);
        var existingOrder = await orderRepository.GetByIdempotencyKeyAsync(
            normalizedKey,
            cancellationToken);
        if (existingOrder is not null)
        {
            return ReplayOrReject(existingOrder, fingerprint);
        }

        await ValidateCustomerAsync(request.CustomerId, cancellationToken);
        var items = await BuildOrderItemsAsync(request.Items, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"OR-{Guid.NewGuid():N}".ToUpperInvariant(),
            CustomerId = request.CustomerId,
            PaymentMethod = paymentMethod,
            Status = OrderStatus.Pending,
            PaymentStatus = PaymentStatus.NotStarted,
            TotalAmount = items.Sum(item => item.LineTotal),
            IdempotencyKey = normalizedKey,
            RequestFingerprint = fingerprint,
            CreatedAt = now,
            UpdatedAt = now,
            NotificationStatus = "NotRequested",
            Items = items
        };

        foreach (var item in items)
        {
            item.OrderId = order.Id;
        }

        try
        {
            await orderRepository.AddAsync(order, cancellationToken);
        }
        catch (DuplicateOrderIdempotencyKeyException)
        {
            existingOrder = await orderRepository.GetByIdempotencyKeyAsync(
                normalizedKey,
                cancellationToken);
            if (existingOrder is null)
            {
                throw new OrderBusinessException(OrderFailureCode.IdempotencyKeyReused);
            }

            return ReplayOrReject(existingOrder, fingerprint);
        }

        await ReserveAllAsync(order, cancellationToken);
        await orderRepository.UpdateAsync(order, cancellationToken);
        return new CreateOrderOutcome(
            await CompletePaymentAndCommitAsync(order, cancellationToken),
            Created: true);
    }

    public async Task<OrderResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(id, cancellationToken);
        return order is null ? null : ToResponse(order);
    }

    public async Task<CustomerOrdersResponse> GetByCustomerAsync(
        Guid customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty || page < 1 || pageSize is < 1 or > 100)
        {
            throw new OrderBusinessException(OrderFailureCode.InvalidRequest);
        }

        var (orders, totalCount) = await orderRepository.GetByCustomerAsync(
            customerId,
            page,
            pageSize,
            cancellationToken);

        return new CustomerOrdersResponse(
            customerId,
            page,
            pageSize,
            totalCount,
            orders.Select(order => new CustomerOrderSummaryResponse(
                order.Id,
                order.OrderNumber,
                order.Status.ToString(),
                order.PaymentStatus.ToString(),
                order.TotalAmount,
                order.CreatedAt,
                order.UpdatedAt)).ToArray());
    }

    public async Task<OrderResponse> CancelAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderForUpdateAsync(orderId, cancellationToken);
        if (order.Status == OrderStatus.Cancelled)
        {
            return ToResponse(order);
        }

        if (order.Status != OrderStatus.InventoryReserved ||
            order.PaymentStatus != PaymentStatus.NotStarted)
        {
            throw new OrderBusinessException(OrderFailureCode.OrderConflict);
        }

        var released = await ReleaseReservationsAsync(
            order,
            order.Items,
            cancellationToken,
            requireAllReservations: true);
        if (!released)
        {
            order.Status = OrderStatus.CompensationRequired;
            order.FailureCode = "reservation_release_failed";
            await SaveOrderAsync(order, cancellationToken);
            throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
        }

        order.Status = OrderStatus.Cancelled;
        order.FailureCode = null;
        await SaveOrderAsync(order, cancellationToken);
        return ToResponse(order);
    }

    public async Task<OrderResponse> RecoverAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await GetOrderForUpdateAsync(orderId, cancellationToken);
        if (order.Status == OrderStatus.Cancelled)
        {
            return ToResponse(order);
        }

        if (order.Status == OrderStatus.Confirmed)
        {
            await TrySendConfirmationAsync(order, cancellationToken);
            return ToResponse(order);
        }

        var payment = await paymentClient.GetByOrderAsync(order.Id, cancellationToken);
        if (payment is null)
        {
            if (order.PaymentStatus is PaymentStatus.Pending or PaymentStatus.Successful or PaymentStatus.Failed)
            {
                payment = await paymentClient.ProcessAsync(
                    CreatePaymentCommand(order),
                    cancellationToken);
            }
            else
            {
                var released = await ReleaseReservationsAsync(
                    order,
                    order.Items,
                    cancellationToken,
                    requireAllReservations: false);
                order.Status = released
                    ? OrderStatus.Failed
                    : OrderStatus.CompensationRequired;
                order.FailureCode = released ? "payment_not_started" : "reservation_release_failed";
                await SaveOrderAsync(order, cancellationToken);

                if (!released)
                {
                    throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
                }

                return ToResponse(order);
            }
        }

        ValidatePaymentMatchesOrder(payment, order);
        if (IsSuccessfulPayment(payment))
        {
            order.PaymentStatus = PaymentStatus.Successful;
            order.Status = OrderStatus.PaymentPending;
            await SaveOrderAsync(order, cancellationToken);

            if (!await CommitReservationsAsync(order, cancellationToken))
            {
                order.Status = OrderStatus.CompensationRequired;
                order.FailureCode = "reservation_commit_failed_after_payment";
                await SaveOrderAsync(order, cancellationToken);
                throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
            }

            order.Status = OrderStatus.Confirmed;
            order.FailureCode = null;
            order.NotificationStatus = "Pending";
            await SaveOrderAsync(order, cancellationToken);
            await TrySendConfirmationAsync(order, cancellationToken);
            return ToResponse(order);
        }

        if (IsFailedPayment(payment))
        {
            order.PaymentStatus = PaymentStatus.Failed;
            var released = await ReleaseReservationsAsync(
                order,
                order.Items,
                cancellationToken,
                requireAllReservations: true);
            order.Status = released
                ? OrderStatus.Failed
                : OrderStatus.CompensationRequired;
            order.FailureCode = released ? "payment_failed" : "reservation_release_failed";
            await SaveOrderAsync(order, cancellationToken);

            if (!released)
            {
                throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
            }

            return ToResponse(order);
        }

        order.Status = OrderStatus.CompensationRequired;
        order.FailureCode = "unknown_payment_status";
        await SaveOrderAsync(order, cancellationToken);
        throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
    }

    private async Task ValidateCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken)
    {
        var customer = await customerClient.GetEligibilityAsync(customerId, cancellationToken);
        if (customer is null)
        {
            throw new OrderBusinessException(OrderFailureCode.CustomerNotFound);
        }

        if (customer.CustomerId != customerId)
        {
            throw new OrderDependencyUnavailableException("Customer Service");
        }

        if (!customer.IsActive)
        {
            throw new OrderBusinessException(OrderFailureCode.CustomerInactive);
        }
    }

    private async Task<List<OrderItem>> BuildOrderItemsAsync(
        IReadOnlyList<CreateOrderItemRequest> requestedItems,
        CancellationToken cancellationToken)
    {
        var results = await Task.WhenAll(requestedItems.Select(async item =>
        {
            var product = await productClient.GetProductAsync(
                item.ProductId,
                cancellationToken);
            return (Item: item, Product: product);
        }));

        var orderItems = new List<OrderItem>(results.Length);
        foreach (var (requestedItem, product) in results)
        {
            if (product is null)
            {
                throw new OrderBusinessException(OrderFailureCode.ProductNotFound);
            }

            if (product.Id != requestedItem.ProductId ||
                string.IsNullOrWhiteSpace(product.Name) ||
                product.Price <= 0m)
            {
                throw new OrderDependencyUnavailableException("Product Service");
            }

            if (!product.IsActive)
            {
                throw new OrderBusinessException(OrderFailureCode.ProductInactive);
            }

            var lineTotal = decimal.Round(
                product.Price * requestedItem.Quantity,
                2,
                MidpointRounding.AwayFromZero);
            orderItems.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = requestedItem.Quantity,
                LineTotal = lineTotal,
                ReservationId = Guid.NewGuid()
            });
        }

        return orderItems;
    }

    private async Task ReserveAllAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var reservedItems = new List<OrderItem>(order.Items.Count);
        foreach (var item in order.Items)
        {
            try
            {
                var reservation = await inventoryClient.ReserveAsync(
                    new ReserveInventoryCommand(
                        order.Id,
                        item.ProductId,
                        item.Quantity,
                        item.ReservationId),
                    cancellationToken);
                EnsureReservationMatches(reservation, order, item);
                if (!string.Equals(reservation.Status, "Reserved", StringComparison.Ordinal))
                {
                    throw new OrderBusinessException(OrderFailureCode.OrderConflict);
                }

                reservedItems.Add(item);
            }
            catch (Exception exception) when (
                exception is OrderBusinessException or OrderDependencyUnavailableException)
            {
                var releasedPreviouslyReserved = await ReleaseReservationsAsync(
                    order,
                    reservedItems,
                    cancellationToken,
                    requireAllReservations: true);
                var releasedCurrentAttempt = await ReleaseReservationsAsync(
                    order,
                    [item],
                    cancellationToken,
                    requireAllReservations: false);
                var released = releasedPreviouslyReserved && releasedCurrentAttempt;
                order.Status = released
                    ? OrderStatus.Failed
                    : OrderStatus.CompensationRequired;
                order.FailureCode = released
                    ? GetFailureCode(exception)
                    : "reservation_release_failed";
                await SaveOrderAsync(order, cancellationToken);

                if (!released)
                {
                    throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
                }

                throw;
            }
        }

        order.Status = OrderStatus.InventoryReserved;
        order.FailureCode = null;
    }

    private async Task<OrderResponse> CompletePaymentAndCommitAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        order.Status = OrderStatus.PaymentPending;
        order.PaymentStatus = PaymentStatus.Pending;
        order.FailureCode = null;
        await SaveOrderAsync(order, cancellationToken);

        PaymentAttempt payment;
        try
        {
            payment = await paymentClient.ProcessAsync(
                CreatePaymentCommand(order),
                cancellationToken);
        }
        catch (OrderDependencyUnavailableException)
        {
            order.FailureCode = "payment_outcome_unknown";
            await SaveOrderAsync(order, cancellationToken);
            throw;
        }

        ValidatePaymentMatchesOrder(payment, order);
        if (IsFailedPayment(payment))
        {
            order.PaymentStatus = PaymentStatus.Failed;
            var released = await ReleaseReservationsAsync(
                order,
                order.Items,
                cancellationToken,
                requireAllReservations: true);
            order.Status = released
                ? OrderStatus.Failed
                : OrderStatus.CompensationRequired;
            order.FailureCode = released ? "payment_failed" : "reservation_release_failed";
            await SaveOrderAsync(order, cancellationToken);

            if (!released)
            {
                throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
            }

            throw new OrderBusinessException(OrderFailureCode.PaymentFailed);
        }

        if (!IsSuccessfulPayment(payment))
        {
            order.FailureCode = "unknown_payment_status";
            await SaveOrderAsync(order, cancellationToken);
            throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
        }

        order.PaymentStatus = PaymentStatus.Successful;
        await SaveOrderAsync(order, cancellationToken);
        if (!await CommitReservationsAsync(order, cancellationToken))
        {
            order.Status = OrderStatus.CompensationRequired;
            order.FailureCode = "reservation_commit_failed_after_payment";
            await SaveOrderAsync(order, cancellationToken);
            throw new OrderBusinessException(OrderFailureCode.CompensationRequired);
        }

        order.Status = OrderStatus.Confirmed;
        order.FailureCode = null;
        order.NotificationStatus = "Pending";
        await SaveOrderAsync(order, cancellationToken);
        await TrySendConfirmationAsync(order, cancellationToken);
        return ToResponse(order);
    }

    private async Task<bool> ReleaseReservationsAsync(
        Order order,
        IEnumerable<OrderItem> items,
        CancellationToken cancellationToken,
        bool requireAllReservations)
    {
        var succeeded = true;
        foreach (var item in items)
        {
            try
            {
                var reservation = await inventoryClient.GetReservationAsync(
                    item.ReservationId,
                    cancellationToken);
                if (reservation is null)
                {
                    if (requireAllReservations)
                    {
                        succeeded = false;
                    }

                    continue;
                }

                EnsureReservationMatches(reservation, order, item);
                if (string.Equals(reservation.Status, "Released", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(reservation.Status, "Reserved", StringComparison.Ordinal))
                {
                    succeeded = false;
                    continue;
                }

                var released = await inventoryClient.ReleaseAsync(
                    item.ReservationId,
                    cancellationToken);
                EnsureReservationMatches(released, order, item);
                succeeded &= string.Equals(
                    released.Status,
                    "Released",
                    StringComparison.Ordinal);
            }
            catch (Exception exception) when (
                exception is OrderBusinessException or OrderDependencyUnavailableException)
            {
                logger.LogWarning(
                    exception,
                    "Could not release inventory reservation {ReservationId} for order {OrderId}.",
                    item.ReservationId,
                    order.Id);
                succeeded = false;
            }
        }

        return succeeded;
    }

    private async Task<bool> CommitReservationsAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        foreach (var item in order.Items)
        {
            try
            {
                var reservation = await inventoryClient.GetReservationAsync(
                    item.ReservationId,
                    cancellationToken);
                if (reservation is null)
                {
                    return false;
                }

                EnsureReservationMatches(reservation, order, item);
                if (string.Equals(reservation.Status, "Committed", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(reservation.Status, "Reserved", StringComparison.Ordinal))
                {
                    return false;
                }

                var committed = await inventoryClient.CommitAsync(
                    item.ReservationId,
                    cancellationToken);
                EnsureReservationMatches(committed, order, item);
                if (!string.Equals(committed.Status, "Committed", StringComparison.Ordinal))
                {
                    return false;
                }
            }
            catch (Exception exception) when (
                exception is OrderBusinessException or OrderDependencyUnavailableException)
            {
                logger.LogWarning(
                    exception,
                    "Could not commit inventory reservation {ReservationId} for order {OrderId}.",
                    item.ReservationId,
                    order.Id);
                return false;
            }
        }

        return true;
    }

    private async Task TrySendConfirmationAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        if (order.Status != OrderStatus.Confirmed ||
            order.NotificationStatus == "Simulated")
        {
            return;
        }

        try
        {
            var contact = await customerClient.GetNotificationContactAsync(
                order.CustomerId,
                cancellationToken);
            if (contact is null || contact.CustomerId != order.CustomerId)
            {
                throw new OrderDependencyUnavailableException("Customer Service");
            }

            await notificationClient.CreateOrderConfirmationAsync(
                order.CustomerId,
                contact.Email,
                order.Id,
                order.OrderNumber,
                order.TotalAmount,
                cancellationToken);
            order.NotificationStatus = "Simulated";
            await SaveOrderAsync(order, cancellationToken);
        }
        catch (OrderDependencyUnavailableException exception)
        {
            logger.LogWarning(
                exception,
                "Confirmation notification is pending for order {OrderId}.",
                order.Id);
            order.NotificationStatus = "Unavailable";
            await SaveOrderAsync(order, cancellationToken);
        }
    }

    private async Task<Order> GetOrderForUpdateAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
        {
            throw new OrderBusinessException(OrderFailureCode.InvalidRequest);
        }

        return await orderRepository.GetByIdForUpdateAsync(orderId, cancellationToken)
            ?? throw new OrderBusinessException(OrderFailureCode.OrderNotFound);
    }

    private async Task SaveOrderAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        order.UpdatedAt = DateTimeOffset.UtcNow;
        await orderRepository.UpdateAsync(order, cancellationToken);
    }

    private static ProcessPaymentCommand CreatePaymentCommand(Order order)
    {
        return new ProcessPaymentCommand(
            order.Id,
            order.TotalAmount,
            order.PaymentMethod,
            $"order-payment-{order.Id:N}");
    }

    private static void ValidatePaymentMatchesOrder(
        PaymentAttempt payment,
        Order order)
    {
        if (payment.OrderId != order.Id ||
            payment.Amount != order.TotalAmount ||
            !string.Equals(
                payment.PaymentMethod,
                order.PaymentMethod,
                StringComparison.Ordinal))
        {
            throw new OrderDependencyUnavailableException("Payment Service");
        }
    }

    private static bool IsSuccessfulPayment(PaymentAttempt payment) =>
        string.Equals(payment.Status, "Successful", StringComparison.Ordinal);

    private static bool IsFailedPayment(PaymentAttempt payment) =>
        string.Equals(payment.Status, "Failed", StringComparison.Ordinal);

    private static void EnsureReservationMatches(
        InventoryReservation reservation,
        Order order,
        OrderItem item)
    {
        if (reservation.ReservationId != item.ReservationId ||
            reservation.OrderId != order.Id ||
            reservation.ProductId != item.ProductId ||
            reservation.Quantity != item.Quantity)
        {
            throw new OrderBusinessException(OrderFailureCode.OrderConflict);
        }
    }

    private static string GetFailureCode(Exception exception)
    {
        if (exception is OrderBusinessException businessException)
        {
            return businessException.FailureCode.ToString().ToLowerInvariant();
        }

        return exception is OrderDependencyUnavailableException
            ? "dependency_unavailable"
            : "workflow_failed";
    }

    private static void ValidateRequest(CreateOrderRequest request)
    {
        if (request.CustomerId == Guid.Empty ||
            request.Items is null ||
            request.Items.Count is < 1 or > 25 ||
            request.Items.Any(item =>
                item is null ||
                item.ProductId == Guid.Empty ||
                item.Quantity is < 1 or > 100000) ||
            request.Items.Select(item => item.ProductId).Distinct().Count() != request.Items.Count ||
            string.IsNullOrWhiteSpace(request.PaymentMethod) ||
            request.PaymentMethod.Length > 40)
        {
            throw new OrderBusinessException(OrderFailureCode.InvalidRequest);
        }
    }

    private static string CreateFingerprint(CreateOrderRequest request, string paymentMethod)
    {
        var canonicalItems = request.Items
            .OrderBy(item => item.ProductId)
            .Select(item => $"{item.ProductId:N}:{item.Quantity}");
        var input = $"{request.CustomerId:N}|{paymentMethod}|{string.Join("|", canonicalItems)}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
    }

    private static CreateOrderOutcome ReplayOrReject(Order order, string fingerprint)
    {
        if (!string.Equals(
                order.RequestFingerprint,
                fingerprint,
                StringComparison.Ordinal))
        {
            throw new OrderBusinessException(OrderFailureCode.IdempotencyKeyReused);
        }

        return new CreateOrderOutcome(ToResponse(order), Created: false);
    }

    private static OrderResponse ToResponse(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.OrderNumber,
            order.CustomerId,
            order.Status.ToString(),
            order.PaymentStatus.ToString(),
            order.PaymentMethod,
            order.TotalAmount,
            order.CreatedAt,
            order.UpdatedAt,
            order.FailureCode,
            order.NotificationStatus,
            order.Items
                .OrderBy(item => item.ProductId)
                .Select(item => new OrderItemResponse(
                    item.ProductId,
                    item.ProductName,
                    item.UnitPrice,
                    item.Quantity,
                    item.LineTotal))
                .ToArray());
    }
}
