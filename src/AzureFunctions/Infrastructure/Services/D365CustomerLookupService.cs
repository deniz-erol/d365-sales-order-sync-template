using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Domain.Models;
using Microsoft.Extensions.Logging;

namespace D365SalesOrderSync.Infrastructure.Services;

public class D365CustomerLookupService : ICustomerLookupService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<D365CustomerLookupService> _logger;

    public D365CustomerLookupService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<D365CustomerLookupService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string?> FindCustomerAccountAsync(string email, string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(email);

        _logger.LogDebug("Looking up customer by email: {Email}", email);

        // TODO: Implement actual D365 customer lookup via Dataverse API
        // This would query the CustTable in D365
        
        // Example implementation:
        // var response = await _httpClient.GetAsync(
        //     $"$filter=Email%20eq%20'{email}'",
        //     cancellationToken);
        
        _logger.LogWarning("Customer lookup not implemented - returning null (will create new customer)");
        return null;
    }

    public async Task<string> CreateCustomerAsync(EcommerceOrder order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        _logger.LogInformation("Creating new customer from order {OrderNumber}", order.OrderNumber);

        // TODO: Implement actual D365 customer creation via Dataverse API
        // This would create a new CustTable record
        
        // For now, return a default cash customer account
        var defaultCustomer = _configuration.GetValue<string>("DefaultCustomerAccount", "CASH");
        
        _logger.LogWarning("Customer creation not implemented - using default: {DefaultCustomer}", defaultCustomer);
        
        return await Task.FromResult(defaultCustomer);
    }
}
