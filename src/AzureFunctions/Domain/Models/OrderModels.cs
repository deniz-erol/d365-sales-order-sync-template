namespace D365SalesOrderSync.Domain.Models;

public record EcommerceOrder
{
    public string OrderId { get; init; } = string.Empty;
    public string OrderNumber { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public string CustomerEmail { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public string CurrencyCode { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public decimal TaxAmount { get; init; }
    public decimal ShippingAmount { get; init; }
    public string Status { get; init; } = string.Empty;
    public IReadOnlyList<EcommerceLineItem> LineItems { get; init; } = Array.Empty<EcommerceLineItem>();
    public Dictionary<string, string> CustomFields { get; init; } = new();
}

public record EcommerceLineItem
{
    public string ProductId { get; init; } = string.Empty;
    public string Sku { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal { get; init; }
    public decimal TaxAmount { get; init; }
}

public record SalesOrder
{
    public string OrderId { get; init; } = string.Empty;
    public string CustomerAccountNumber { get; init; } = string.Empty;
    public DateTime OrderDate { get; init; }
    public DateTime DeliveryDate { get; init; }
    public string CurrencyCode { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public string SalesPoolId { get; init; } = string.Empty;
    public string PaymentTerms { get; init; } = string.Empty;
    public IReadOnlyList<SalesLine> Lines { get; init; } = Array.Empty<SalesLine>();
    public Dictionary<string, string> Dimensions { get; init; } = new();
}

public record SalesLine
{
    public string ItemId { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public string UnitSymbol { get; init; } = "ea";
    public decimal SalesPrice { get; init; }
    public decimal LineAmount { get; init; }
    public string WarehouseId { get; init; } = string.Empty;
    public string SiteId { get; init; } = string.Empty;
}

public record OrderSyncResult
{
    public bool Success { get; init; }
    public string? D365SalesId { get; init; }
    public string? ErrorMessage { get; init; }
    public SyncStatus Status { get; init; }
}

public enum SyncStatus
{
    Synced,
    CreatedAsDraft,
    Failed,
    Retryable,
    DeadLettered
}
