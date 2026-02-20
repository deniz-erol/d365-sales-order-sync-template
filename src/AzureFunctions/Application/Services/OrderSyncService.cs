using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Domain.Models;
using Microsoft.Extensions.Logging;

namespace D365SalesOrderSync.Application.Services;

public class OrderSyncService : IOrderSyncService
{
    private readonly IOrderValidator _validator;
    private readonly IOrderTransformer _transformer;
    private readonly ID365SalesOrderClient _d365Client;
    private readonly ILogger<OrderSyncService> _logger;

    public OrderSyncService(
        IOrderValidator validator,
        IOrderTransformer transformer,
        ID365SalesOrderClient d365Client,
        ILogger<OrderSyncService> logger)
    {
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _transformer = transformer ?? throw new ArgumentNullException(nameof(transformer));
        _d365Client = d365Client ?? throw new ArgumentNullException(nameof(d365Client));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<OrderSyncResult> SyncOrderAsync(EcommerceOrder order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        _logger.LogInformation("Starting order sync for {OrderNumber}", order.OrderNumber);

        try
        {
            var validation = await _validator.ValidateAsync(order, cancellationToken);
            
            if (!validation.IsValid)
            {
                _logger.LogWarning("Order {OrderNumber} failed validation: {Errors}", 
                    order.OrderNumber, string.Join(", ", validation.Errors));
                
                return new OrderSyncResult
                {
                    Success = false,
                    ErrorMessage = $"Validation failed: {string.Join("; ", validation.Errors)}",
                    Status = SyncStatus.Failed
                };
            }

            if (validation.Warnings.Any())
            {
                _logger.LogWarning("Order {OrderNumber} has warnings: {Warnings}", 
                    order.OrderNumber, string.Join(", ", validation.Warnings));
            }

            var salesOrder = await _transformer.TransformAsync(order, cancellationToken);
            var result = await _d365Client.CreateSalesOrderAsync(salesOrder, cancellationToken);

            if (result.Success)
            {
                _logger.LogInformation("Order {OrderNumber} synced successfully to D365 as {SalesId}", 
                    order.OrderNumber, result.D365SalesId);
            }
            else
            {
                _logger.LogWarning("Order {OrderNumber} sync failed: {Error}", 
                    order.OrderNumber, result.ErrorMessage);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error syncing order {OrderNumber}", order.OrderNumber);
            return new OrderSyncResult
            {
                Success = false,
                ErrorMessage = $"Unexpected error: {ex.Message}",
                Status = SyncStatus.Failed
            };
        }
    }
}
