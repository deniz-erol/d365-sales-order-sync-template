using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Domain.Models;

namespace D365SalesOrderSync.Infrastructure.Transformers;

public class ShopifyToD365Transformer : IOrderTransformer
{
    private readonly ICustomerLookupService _customerLookup;
    private readonly IConfiguration _configuration;

    public ShopifyToD365Transformer(
        ICustomerLookupService customerLookup,
        IConfiguration configuration)
    {
        _customerLookup = customerLookup ?? throw new ArgumentNullException(nameof(customerLookup));
        _configuration = configuration;
    }

    public async Task<SalesOrder> TransformAsync(EcommerceOrder sourceOrder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sourceOrder);

        // Lookup or create customer in D365
        var customerAccount = await _customerLookup.FindCustomerAccountAsync(
            sourceOrder.CustomerEmail, 
            sourceOrder.CustomerName, 
            cancellationToken);

        if (string.IsNullOrEmpty(customerAccount))
        {
            customerAccount = await _customerLookup.CreateCustomerAsync(sourceOrder, cancellationToken);
        }

        var defaultCurrency = _configuration.GetValue<string>("DefaultCurrency", "USD");
        var defaultWarehouse = _configuration.GetValue<string>("DefaultWarehouse", "GW");
        var defaultSite = _configuration.GetValue<string>("DefaultSite", "Site1");

        return new SalesOrder
        {
            OrderId = sourceOrder.OrderId,
            CustomerAccountNumber = customerAccount ?? "CASH",
            OrderDate = sourceOrder.OrderDate,
            DeliveryDate = sourceOrder.OrderDate.AddDays(3),
            CurrencyCode = string.IsNullOrEmpty(sourceOrder.CurrencyCode) ? defaultCurrency : sourceOrder.CurrencyCode,
            TotalAmount = sourceOrder.TotalAmount,
            PaymentTerms = "Net30",
            Lines = sourceOrder.LineItems.Select(li => new SalesLine
            {
                ItemId = li.Sku,
                ProductName = li.Name,
                Quantity = li.Quantity,
                UnitSymbol = "ea",
                SalesPrice = li.UnitPrice,
                LineAmount = li.LineTotal,
                WarehouseId = defaultWarehouse,
                SiteId = defaultSite
            }).ToList()
        };
    }
}

public class WooCommerceToD365Transformer : IOrderTransformer
{
    private readonly ICustomerLookupService _customerLookup;
    private readonly IConfiguration _configuration;

    public WooCommerceToD365Transformer(
        ICustomerLookupService customerLookup,
        IConfiguration configuration)
    {
        _customerLookup = customerLookup ?? throw new ArgumentNullException(nameof(customerLookup));
        _configuration = configuration;
    }

    public async Task<SalesOrder> TransformAsync(EcommerceOrder sourceOrder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sourceOrder);

        // WooCommerce uses different field names - map them
        var customerAccount = await _customerLookup.FindCustomerAccountAsync(
            sourceOrder.CustomerEmail,
            sourceOrder.CustomerName,
            cancellationToken);

        if (string.IsNullOrEmpty(customerAccount))
        {
            customerAccount = await _customerLookup.CreateCustomerAsync(sourceOrder, cancellationToken);
        }

        var defaultCurrency = _configuration.GetValue<string>("DefaultCurrency", "USD");
        var defaultWarehouse = _configuration.GetValue<string>("DefaultWarehouse", "GW");
        var defaultSite = _configuration.GetValue<string>("DefaultSite", "Site1");

        return new SalesOrder
        {
            OrderId = sourceOrder.OrderId,
            CustomerAccountNumber = customerAccount ?? "CASH",
            OrderDate = sourceOrder.OrderDate,
            DeliveryDate = sourceOrder.OrderDate.AddDays(5),
            CurrencyCode = string.IsNullOrEmpty(sourceOrder.CurrencyCode) ? defaultCurrency : sourceOrder.CurrencyCode,
            TotalAmount = sourceOrder.TotalAmount + sourceOrder.ShippingAmount,
            PaymentTerms = "Net30",
            Lines = sourceOrder.LineItems.Select(li => new SalesLine
            {
                ItemId = li.Sku,
                ProductName = li.Name,
                Quantity = li.Quantity,
                UnitSymbol = "ea",
                SalesPrice = li.UnitPrice,
                LineAmount = li.LineTotal,
                WarehouseId = defaultWarehouse,
                SiteId = defaultSite
            }).ToList()
        };
    }
}
