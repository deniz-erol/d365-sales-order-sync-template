# D365 F&O Sales Order Sync

An Azure Functions integration that syncs incoming sales orders from e-commerce platforms (Shopify, WooCommerce) into Dynamics 365 Finance & Operations.

[![.NET 8](https://img.shields.io/badge/.NET-8.0-blue)](https://dotnet.microsoft.com/)
[![Azure Functions](https://img.shields.io/badge/Azure%20Functions-v4-blue)](https://azure.microsoft.com/services/functions/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

## Architecture

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│  Shopify /   │────▶│ Service Bus  │────▶│   Function   │
│ WooCommerce  │     │    Topic     │     │  (Validate + │
│  (Webhook)   │     │              │     │  Transform)  │
└──────────────┘     └──────────────┘     └──────┬───────┘
                                                  │
                                                  ▼
                                         ┌──────────────┐
                                         │   D365 F&O   │
                                         │  Sales Order │
                                         │     API      │
                                         └──────────────┘
```

The e-commerce platform posts a webhook to an Azure Function HTTP trigger, which validates the payload and publishes it to Service Bus. A second function picks it up, looks up or creates the customer in D365, transforms the order, and calls the D365 Sales Order API.

## Design Decisions

**Why Service Bus between the webhook receiver and the processor?**
Webhook delivery is fire-and-forget — the e-commerce platform expects a fast 200 response. Putting Service Bus in between decouples receipt from processing, so slow D365 responses or transient failures don't cause missed webhooks or duplicate retries from the source.

**Why Managed Identity for D365 authentication?**
Rather than storing client credentials and manually handling OAuth token exchange, the Function's managed identity is granted direct access to D365 via Azure AD app registration. No secrets to rotate, no Key Vault dependency for auth, and the token is cached in memory to avoid redundant AAD round-trips.

**Why a validation layer before transformation?**
Orders from external platforms are untrusted input. Validating before attempting to create anything in D365 avoids partial writes and gives clear, structured error messages that go to the DLQ with context — rather than a cryptic D365 API error.

**Why separate transformers per platform?**
Shopify and WooCommerce have different field conventions (shipping handling, currency defaults, delivery lead times). Keeping them in separate classes makes each one easy to reason about and extend without touching shared logic.

**Retry and DLQ strategy**
Retryable failures (D365 unavailable, rate limited) are abandoned back to the queue. Permanent failures (validation errors, bad data) go straight to the dead-letter queue with a structured reason. Max delivery count is configurable via `ServiceBus:MaxDeliveryCount`.

## Project Structure

```
src/AzureFunctions/
├── Domain/Models/          # EcommerceOrder, SalesOrder, OrderSyncResult
├── Application/
│   ├── Interfaces/         # IOrderValidator, IOrderTransformer, ID365SalesOrderClient
│   └── Services/           # OrderSyncService (validate → transform → send)
├── Infrastructure/
│   ├── D365/               # D365SalesOrderClient (Managed Identity auth)
│   ├── Transformers/       # ShopifyToD365Transformer, WooCommerceToD365Transformer
│   ├── Validators/         # EcommerceOrderValidator
│   └── Services/           # D365CustomerLookupService
└── Functions/              # OrderWebhookFunction (Service Bus trigger)
```

## Configuration

| Key | Description |
|-----|-------------|
| `ServiceBusConnection` | Service Bus connection string |
| `EcommercePlatform` | `shopify` or `woocommerce` |
| `D365:EnvironmentUrl` | D365 F&O environment base URL |
| `D365:ApiPath` | API path for the Sales Order service |
| `Shopify:DefaultCurrency` | Fallback currency if not on order |
| `Shopify:DefaultWarehouse` | D365 warehouse ID |
| `Shopify:DefaultSite` | D365 site ID |
| `Shopify:DefaultPaymentTerms` | D365 payment terms code |
| `Shopify:DefaultUnitSymbol` | Unit of measure (e.g. `ea`) |
| `Shopify:DeliveryDays` | Days to add to order date for delivery |
| `Shopify:FallbackCustomerAccount` | D365 account if customer lookup fails |
| `WooCommerce:*` | Same keys as above for WooCommerce |
| `MaxOrderValueWithoutApproval` | Orders above this value trigger a warning |
| `ServiceBus:MaxDeliveryCount` | Retry attempts before dead-lettering (default: 3) |

## Quick Start

```bash
# 1. Deploy infrastructure
az login
az deployment sub create --location westeurope --template-file infra/main.bicep

# 2. Configure your e-commerce webhook to point at the Function HTTP trigger URL

# 3. Deploy the function
func azure functionapp publish <your-function-app-name>
```

## Contact

📧 [denizerol95@gmail.com](mailto:denizerol95@gmail.com) · 💼 [linkedin.com/in/denizerol95](https://linkedin.com/in/denizerol95)

---

MIT License · Built by [Deniz Erol](https://linkedin.com/in/denizerol95)
