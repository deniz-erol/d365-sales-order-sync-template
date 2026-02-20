using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Domain.Models;

namespace D365SalesOrderSync.Infrastructure.D365;

public class D365SalesOrderClient : ID365SalesOrderClient
{
    private readonly HttpClient _httpClient;
    private readonly TokenCredential _credential;
    private readonly ILogger<D365SalesOrderClient> _logger;
    private readonly string _d365EnvironmentUrl;
    private readonly string _apiPath;
    private AccessToken _cachedToken;

    public D365SalesOrderClient(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<D365SalesOrderClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _d365EnvironmentUrl = configuration["D365:EnvironmentUrl"]
            ?? throw new ArgumentException("D365:EnvironmentUrl not configured");
        _apiPath = configuration["D365:ApiPath"]
            ?? throw new ArgumentException("D365:ApiPath not configured");

        _credential = new DefaultAzureCredential();
        _httpClient.BaseAddress = new Uri($"{_d365EnvironmentUrl}/{_apiPath}");
    }

    public async Task<OrderSyncResult> CreateSalesOrderAsync(SalesOrder order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        try
        {
            var accessToken = await GetAccessTokenAsync(cancellationToken);

            using var request = new HttpRequestMessage(HttpMethod.Post, "");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = JsonContent.Create(MapToD365Order(order));

            var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var d365Response = JsonSerializer.Deserialize<D365SalesOrderResponse>(responseContent);
                _logger.LogInformation("Sales order created in D365: {SalesId}", d365Response?.SalesId);

                return new OrderSyncResult
                {
                    Success = true,
                    D365SalesId = d365Response?.SalesId,
                    Status = SyncStatus.Synced
                };
            }

            _logger.LogError("D365 API error: {StatusCode} - {Response}", response.StatusCode, responseContent);

            var isRetryable = response.StatusCode is
                System.Net.HttpStatusCode.ServiceUnavailable or
                System.Net.HttpStatusCode.TooManyRequests or
                System.Net.HttpStatusCode.GatewayTimeout;

            return new OrderSyncResult
            {
                Success = false,
                ErrorMessage = $"D365 error: {response.StatusCode}",
                Status = isRetryable ? SyncStatus.Retryable : SyncStatus.Failed
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Network error calling D365");
            return new OrderSyncResult { Success = false, ErrorMessage = $"Network error: {ex.Message}", Status = SyncStatus.Retryable };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating sales order in D365");
            return new OrderSyncResult { Success = false, ErrorMessage = $"Unexpected error: {ex.Message}", Status = SyncStatus.Failed };
        }
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        if (_cachedToken.ExpiresOn > DateTimeOffset.UtcNow.AddMinutes(5))
            return _cachedToken.Token;

        _cachedToken = await _credential.GetTokenAsync(
            new TokenRequestContext([$"{_d365EnvironmentUrl}/.default"]),
            cancellationToken);

        return _cachedToken.Token;
    }

    private static object MapToD365Order(SalesOrder order)
    {
        return new
        {
            CustomerAccountNumber = order.CustomerAccountNumber,
            OrderDate = order.OrderDate.ToString("yyyy-MM-dd"),
            DeliveryDate = order.DeliveryDate.ToString("yyyy-MM-dd"),
            CurrencyCode = order.CurrencyCode,
            PaymentTerms = order.PaymentTerms,
            SalesPoolId = order.SalesPoolId,
            SalesLine = order.Lines.Select(line => new
            {
                ItemNumber = line.ItemId,
                ProductName = line.ProductName,
                SalesQty = line.Quantity,
                SalesUnit = line.UnitSymbol,
                UnitSalesPrice = line.SalesPrice,
                LineAmount = line.LineAmount,
                InventSiteId = line.SiteId,
                InventWarehouseId = line.WarehouseId
            }).ToList()
        };
    }
}

public class D365SalesOrderResponse
{
    public string? SalesId { get; set; }
    public string? ErrorMessage { get; set; }
}
