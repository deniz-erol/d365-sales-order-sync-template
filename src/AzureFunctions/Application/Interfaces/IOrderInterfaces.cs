using D365SalesOrderSync.Domain.Models;

namespace D365SalesOrderSync.Application.Interfaces;

public interface IOrderValidator
{
    Task<ValidationResult> ValidateAsync(EcommerceOrder order, CancellationToken cancellationToken = default);
}

public interface IOrderTransformer
{
    Task<SalesOrder> TransformAsync(EcommerceOrder sourceOrder, CancellationToken cancellationToken = default);
}

public interface ID365SalesOrderClient
{
    Task<OrderSyncResult> CreateSalesOrderAsync(SalesOrder order, CancellationToken cancellationToken = default);
}

public interface IOrderSyncService
{
    Task<OrderSyncResult> SyncOrderAsync(EcommerceOrder order, CancellationToken cancellationToken = default);
}

public interface ICustomerLookupService
{
    Task<string?> FindCustomerAccountAsync(string email, string name, CancellationToken cancellationToken = default);
    Task<string> CreateCustomerAsync(EcommerceOrder order, CancellationToken cancellationToken = default);
}

public record ValidationResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
