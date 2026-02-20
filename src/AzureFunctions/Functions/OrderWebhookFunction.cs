using Azure.Messaging.ServiceBus;
using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Domain.Models;
using Microsoft.Azure.Functions.Worker;
using System.Text.Json;

namespace D365SalesOrderSync.Functions;

public class OrderWebhookFunction
{
    private readonly IOrderSyncService _syncService;
    private readonly ILogger<OrderWebhookFunction> _logger;
    private readonly int _maxDeliveryCount;

    public OrderWebhookFunction(
        IOrderSyncService syncService,
        ILogger<OrderWebhookFunction> logger,
        IConfiguration configuration)
    {
        _syncService = syncService ?? throw new ArgumentNullException(nameof(syncService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _maxDeliveryCount = configuration.GetValue("ServiceBus:MaxDeliveryCount", 3);
    }

    [Function(nameof(OrderWebhookFunction))]
    public async Task Run(
        [ServiceBusTrigger("order-created", "order-processor", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions)
    {
        var orderId = message.ApplicationProperties.GetValueOrDefault("OrderId", "unknown")?.ToString() ?? "unknown";
        
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["OrderId"] = orderId,
            ["Source"] = message.ApplicationProperties.GetValueOrDefault("Source", "unknown")
        });

        _logger.LogInformation("Processing order webhook: {OrderId}", orderId);

        try
        {
            var order = DeserializeOrder(message);
            if (order == null)
            {
                _logger.LogError("Failed to deserialize order from webhook");
                await messageActions.DeadLetterMessageAsync(message, "DeserializationFailed");
                return;
            }

            var result = await _syncService.SyncOrderAsync(order);

            await (result.Status switch
            {
                SyncStatus.Synced or SyncStatus.CreatedAsDraft => HandleSuccessAsync(result, message, messageActions, orderId),
                SyncStatus.Retryable => HandleRetryableAsync(message, messageActions, orderId),
                SyncStatus.Failed => HandleFailedAsync(result, message, messageActions, orderId),
                _ => HandleUnknownAsync(message, messageActions, orderId)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception processing order {OrderId}", orderId);
            await HandleExceptionAsync(ex, message, messageActions, orderId);
        }
    }

    private static EcommerceOrder? DeserializeOrder(ServiceBusReceivedMessage message)
    {
        try
        {
            var source = message.ApplicationProperties.GetValueOrDefault("Source", "shopify")?.ToString()?.ToLower();
            
            var order = JsonSerializer.Deserialize<EcommerceOrder>(message.Body);
            
            if (order != null && source == "woocommerce")
            {
                // WooCommerce specific adjustments
                order = order with
                {
                    // WooCommerce might have different field names
                };
            }
            
            return order;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task HandleSuccessAsync(OrderSyncResult result, ServiceBusReceivedMessage message, ServiceBusMessageActions messageActions, string orderId)
    {
        _logger.LogInformation("Order {OrderId} synced successfully to D365: {SalesId}", orderId, result.D365SalesId);
        await messageActions.CompleteMessageAsync(message);
    }

    private async Task HandleRetryableAsync(ServiceBusReceivedMessage message, ServiceBusMessageActions messageActions, string orderId)
    {
        _logger.LogWarning("Order {OrderId} failed with retryable error, abandoning for retry", orderId);
        await messageActions.AbandonMessageAsync(message);
    }

    private async Task HandleFailedAsync(OrderSyncResult result, ServiceBusReceivedMessage message, ServiceBusMessageActions messageActions, string orderId)
    {
        _logger.LogError("Order {OrderId} failed permanently: {Error}", orderId, result.ErrorMessage);
        await messageActions.DeadLetterMessageAsync(message, "PermanentFailure", result.ErrorMessage);
    }

    private async Task HandleUnknownAsync(ServiceBusReceivedMessage message, ServiceBusMessageActions messageActions, string orderId)
    {
        _logger.LogError("Unknown sync status for order {OrderId}", orderId);
        await messageActions.DeadLetterMessageAsync(message, "UnknownStatus");
    }

    private async Task HandleExceptionAsync(Exception ex, ServiceBusReceivedMessage message, ServiceBusMessageActions messageActions, string orderId)
    {
        if (message.DeliveryCount < _maxDeliveryCount)
        {
            _logger.LogWarning(ex, "Exception processing order {OrderId}, abandoning for retry (attempt {Attempt})",
                orderId, message.DeliveryCount + 1);
            await messageActions.AbandonMessageAsync(message);
        }
        else
        {
            _logger.LogError(ex, "Max retry attempts exceeded for order {OrderId}, dead lettering", orderId);
            await messageActions.DeadLetterMessageAsync(message, "MaxRetriesExceeded", ex.Message);
        }
    }
}
