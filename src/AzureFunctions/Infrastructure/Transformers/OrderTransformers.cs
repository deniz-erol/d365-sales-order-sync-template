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

        var customerAccount = await _customerLookup.FindCustomerAccountAsync(
            sourceOrder.CustomerEmail,
            sourceOrder.CustomerName,
            cancellationToken);

        if (string.IsNullOrEmpty(customerAccount))
            customerAccount = await _customerLookup.CreateCustomerAsync(sourceOrder, cancellationToken);

        var defaultCurrency = _configuration["Shopify:DefaultCurrency"] ?? throw new ArgumentException("Shopify:DefaultCurrency not configured");
        var defaultWarehouse = _configuration["Shopify:DefaultWarehouse"] ?? throw new ArgumentException("Shopify:DefaultWarehouse not configured");
        var defaultSite = _configuration["Shopify:DefaultSite"] ?? throw new ArgumentException("Shopify:DefaultSite not configured");
        var defaultPaymentTerms = _configuration["Shopify:DefaultPaymentTerms"] ?? throw new ArgumentException("Shopify:DefaultPaymentTerms not configured");
        var defaultUnitSymbol = _configuration["Shopify:DefaultUnitSymbol"] ?? throw new ArgumentException("Shopify:DefaultUnitSymbol not configured");
        var deliveryDays = _configuration.GetValue("Shopify:DeliveryDays", 3);
        var fallbackCustomer = _configuration["Shopify:FallbackCustomerAccount"] ?? throw new ArgumentException("Shopify:FallbackCustomerAccount not configured");

        return new SalesOrder
        {
            OrderId = sourceOrder.OrderId,
            CustomerAccountNumber = customerAccount ?? fallbackCustomer,
            OrderDate = sourceOrder.OrderDate,
            DeliveryDate = sourceOrder.OrderDate.AddDays(deliveryDays),
            CurrencyCode = string.IsNullOrEmpty(sourceOrder.CurrencyCode) ? defaultCurrency : sourceOrder.CurrencyCode,
            TotalAmount = sourceOrder.TotalAmount,
            PaymentTerms = defaultPaymentTerms,
            Lines = sourceOrder.LineItems.Select(li => new SalesLine
            {
                ItemId = li.Sku,
                ProductName = li.Name,
                Quantity = li.Quantity,
                UnitSymbol = defaultUnitSymbol,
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

        var customerAccount = await _customerLookup.FindCustomerAccountAsync(
            sourceOrder.CustomerEmail,
            sourceOrder.CustomerName,
            cancellationToken);

        if (string.IsNullOrEmpty(customerAccount))
            customerAccount = await _customerLookup.CreateCustomerAsync(sourceOrder, cancellationToken);

        var defaultCurrency = _configuration["WooCommerce:DefaultCurrency"] ?? throw new ArgumentException("WooCommerce:DefaultCurrency not configured");
        var defaultWarehouse = _configuration["WooCommerce:DefaultWarehouse"] ?? throw new ArgumentException("WooCommerce:DefaultWarehouse not configured");
        var defaultSite = _configuration["WooCommerce:DefaultSite"] ?? throw new ArgumentException("WooCommerce:DefaultSite not configured");
        var defaultPaymentTerms = _configuration["WooCommerce:DefaultPaymentTerms"] ?? throw new ArgumentException("WooCommerce:DefaultPaymentTerms not configured");
        var defaultUnitSymbol = _configuration["WooCommerce:DefaultUnitSymbol"] ?? throw new ArgumentException("WooCommerce:DefaultUnitSymbol not configured");
        var deliveryDays = _configuration.GetValue("WooCommerce:DeliveryDays", 5);
        var fallbackCustomer = _configuration["WooCommerce:FallbackCustomerAccount"] ?? throw new ArgumentException("WooCommerce:FallbackCustomerAccount not configured");

        return new SalesOrder
        {
            OrderId = sourceOrder.OrderId,
            CustomerAccountNumber = customerAccount ?? fallbackCustomer,
            OrderDate = sourceOrder.OrderDate,
            DeliveryDate = sourceOrder.OrderDate.AddDays(deliveryDays),
            CurrencyCode = string.IsNullOrEmpty(sourceOrder.CurrencyCode) ? defaultCurrency : sourceOrder.CurrencyCode,
            TotalAmount = sourceOrder.TotalAmount + sourceOrder.ShippingAmount,
            PaymentTerms = defaultPaymentTerms,
            Lines = sourceOrder.LineItems.Select(li => new SalesLine
            {
                ItemId = li.Sku,
                ProductName = li.Name,
                Quantity = li.Quantity,
                UnitSymbol = defaultUnitSymbol,
                SalesPrice = li.UnitPrice,
                LineAmount = li.LineTotal,
                WarehouseId = defaultWarehouse,
                SiteId = defaultSite
            }).ToList()
        };
    }
}
