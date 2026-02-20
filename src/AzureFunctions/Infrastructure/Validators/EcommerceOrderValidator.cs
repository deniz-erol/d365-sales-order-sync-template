using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Domain.Models;

namespace D365SalesOrderSync.Infrastructure.Validators;

public class EcommerceOrderValidator : IOrderValidator
{
    private readonly IConfiguration _configuration;

    public EcommerceOrderValidator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<ValidationResult> ValidateAsync(EcommerceOrder order, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        // Required fields
        if (string.IsNullOrEmpty(order.OrderId))
            errors.Add("OrderId is required");

        if (string.IsNullOrEmpty(order.OrderNumber))
            errors.Add("OrderNumber is required");

        if (order.OrderDate == default)
            errors.Add("OrderDate is required");

        if (string.IsNullOrEmpty(order.CustomerEmail))
            errors.Add("CustomerEmail is required");

        // Validate email format
        if (!string.IsNullOrEmpty(order.CustomerEmail) && !order.CustomerEmail.Contains('@'))
            errors.Add("Invalid email format");

        // Validate line items
        if (order.LineItems == null || !order.LineItems.Any())
            errors.Add("Order must have at least one line item");

        // Validate quantities
        if (order.LineItems.Any(li => li.Quantity <= 0))
            errors.Add("Line item quantity must be greater than zero");

        // Validate amounts
        if (order.TotalAmount < 0)
            errors.Add("Total amount cannot be negative");

        // Business rules - warnings
        if (order.LineItems.Any(li => string.IsNullOrEmpty(li.Sku)))
            warnings.Add("Some line items don't have SKU - may not match D365 inventory");

        if (string.IsNullOrEmpty(order.CurrencyCode))
            warnings.Add("CurrencyCode not specified - will default to USD");

        // Check for high-value orders requiring approval
        var maxOrderValue = _configuration.GetValue<decimal>("MaxOrderValueWithoutApproval", 10000m);
        if (order.TotalAmount > maxOrderValue)
            warnings.Add($"High-value order ({order.TotalAmount:C}) may require approval");

        return Task.FromResult(new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors,
            Warnings = warnings
        });
    }
}
