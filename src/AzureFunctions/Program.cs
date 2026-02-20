using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using D365SalesOrderSync.Application.Interfaces;
using D365SalesOrderSync.Application.Services;
using D365SalesOrderSync.Infrastructure.D365;
using D365SalesOrderSync.Infrastructure.Services;
using D365SalesOrderSync.Infrastructure.Transformers;
using D365SalesOrderSync.Infrastructure.Validators;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var configuration = builder.Configuration;

// Key Vault
builder.Services.AddSingleton<SecretClient>(sp =>
{
    var keyVaultUri = configuration.GetValue<string>("KeyVaultUri");
    return new SecretClient(new Uri(keyVaultUri!), new DefaultAzureCredential());
});

// Validators
builder.Services.AddSingleton<IOrderValidator, EcommerceOrderValidator>();

// Transformers - configured by platform
var platform = configuration.GetValue<string>("EcommercePlatform", "shopify").ToLower();
switch (platform)
{
    case "woocommerce":
        builder.Services.AddSingleton<IOrderTransformer, WooCommerceToD365Transformer>();
        break;
    default:
        builder.Services.AddSingleton<IOrderTransformer, ShopifyToD365Transformer>();
        break;
}

// Customer Lookup
builder.Services.AddSingleton<ICustomerLookupService, D365CustomerLookupService>();

// D365 Client
builder.Services.AddHttpClient<D365SalesOrderClient>();
builder.Services.AddSingleton<D365SalesOrderClient>();

// Order Sync Service
builder.Services.AddScoped<IOrderSyncService>(sp =>
{
    var validator = sp.GetRequiredService<IOrderValidator>();
    var transformer = sp.GetRequiredService<IOrderTransformer>();
    var client = sp.GetRequiredService<D365SalesOrderClient>();
    var logger = sp.GetRequiredService<ILogger<OrderSyncService>>();
    return new OrderSyncService(validator, transformer, client, logger);
});

builder.Build().Run();
