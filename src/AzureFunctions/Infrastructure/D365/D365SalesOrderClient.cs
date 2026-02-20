using System.Net.Http.Json;
using System.Text.Json;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Domain.Models;
using Microsoft.Dynamics.DataEntities;

namespace D365SalesOrderSync.Infrastructure.D365;

public class D365SalesOrderClient : ID365SalesOrderClient
{
    private readonly HttpClient _httpClient;
    private readonly SecretClient _secretClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<D365SalesOrderClient> _logger;
    private readonly string _d365EnvironmentUrl;

    public D365SalesOrderClient(
        HttpClient httpClient,
        SecretClient secretClient,
        IConfiguration configuration,
        ILogger<D365SalesOrderClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _secretClient = secretClient ?? throw new ArgumentNullException(nameof(secretClient));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        _d365EnvironmentUrl = _configuration.GetValue<string>("D365EnvironmentUrl") 
            ?? throw new ArgumentException("D365EnvironmentUrl not configured");
        
        _httpClient.BaseAddress = new Uri($"{_d365EnvironmentUrl}/api/services/SalesOrderService/SalesOrderCreate/");
    }

    public async Task<OrderSyncResult> CreateSalesOrderAsync(SalesOrder order, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        try
        {
            var (accessToken, _) = await GetAccessTokenAsync(cancellationToken);
            
            _httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            _httpClient.DefaultRequestHeaders.Add("Content-Type", "application/json");

            var d365Order = MapToD365Order(order);
            
            var response = await _httpClient.PostAsJsonAsync("", d365Order, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var d365Response = JsonSerializer.Deserialize<D365SalesOrderResponse>(responseContent);
                
                _logger.LogInformation("Sales order created successfully in D365: {SalesId}", 
                    d365Response?.SalesId);

                return new OrderSyncResult
                {
                    Success = true,
                    D365SalesId = d365Response?.SalesId,
                    Status = SyncStatus.Synced
                };
            }

            _logger.LogError("D365 API error: {StatusCode} - {Response}", 
                response.StatusCode, responseContent);

            var isRetryable = response.StatusCode is 
                System.Net.HttpStatusCode.ServiceUnavailable or 
                System.Net.HttpStatusCode.TooManyRequests;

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
            return new OrderSyncResult
            {
                Success = false,
                ErrorMessage = $"Network error: {ex.Message}",
                Status = SyncStatus.Retryable
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating sales order in D365");
            return new OrderSyncResult
            {
                Success = false,
                ErrorMessage = $"Unexpected error: {ex.Message}",
                Status = SyncStatus.Failed
            };
        }
    }

    private async Task<(string AccessToken, string TokenType)> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        var clientIdSecret = await _secretClient.GetSecretAsync("D365ClientId", cancellationToken: cancellationToken);
        var clientSecretSecret = await _secretClient.GetSecretAsync("D365ClientSecret", cancellationToken: cancellationToken);
        var tenantIdSecret = await _secretClient.GetSecretAsync("D365TenantId", cancellationToken: cancellationToken);

        var tokenUrl = $"https://login.microsoftonline.com/{tenantIdSecret.Value.Value}/oauth2/v2.0/token";
        
        var tokenRequest = new Dictionary<string, string>
        {
            ["client_id"] = clientIdSecret.Value.Value,
            ["client_secret"] = clientSecretSecret.Value.Value,
            ["scope"] = $"{_d365EnvironmentUrl}/.default",
            ["grant_type"] = "client_credentials"
        };

        var tokenResponse = await _httpClient.PostAsJsonAsync(tokenUrl, tokenRequest, cancellationToken);
        var tokenContent = await tokenResponse.Content.ReadAsStringAsync(cancellationToken);
        var tokenResult = JsonSerializer.Deserialize<OAuthTokenResponse>(tokenContent);

        return (tokenResult!.AccessToken, tokenResult.TokenType);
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

public class OAuthTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
}

public class D365SalesOrderResponse
{
    public string? SalesId { get; set; }
    public string? ErrorMessage { get; set; }
}
