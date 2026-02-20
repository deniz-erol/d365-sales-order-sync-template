# D365 F&O Sales Order Sync Template

Production-ready Azure integration template for syncing sales orders from e-commerce platforms (Shopify, WooCommerce) to Dynamics 365 Finance & Operations.

[![.NET 8](https://img.shields.io/badge/.NET-8.0-blue)](https://dotnet.microsoft.com/)
[![Azure Functions](https://img.shields.io/badge/Azure-Functions-blue)](https://azure.microsoft.com/services/functions/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

## What This Template Does

Syncs sales orders from external e-commerce systems into D365 F&O with:
- **Event-driven architecture** using Azure Service Bus
- **Resilient processing** with retry logic and DLQ
- **Secure authentication** via Managed Identity & OAuth2
- **Full observability** with Application Insights
- **Infrastructure as Code** with Bicep

## Architecture

```
┌──────────────┐     ┌──────────────┐     ┌──────────────┐
│  Shopify/    │────▶│   Azure     │────▶│   Azure     │
│  WooCommerce │     │  Functions   │────▶│  Dataverse  │
│   (Webhook)  │     │  (Validate)  │     │   (Order)   │
└──────────────┘     └──────────────┘     └──────────────┘
                           │
                           ▼
                    ┌──────────────┐
                    │ Service Bus  │
                    │ (Queue)     │
                    └──────────────┘
                           │
                           ▼
                    ┌──────────────┐
                    │  D365 F&O   │
                    │  (Sales)    │
                    └──────────────┘
```

## Quick Start

```bash
# Deploy infrastructure
az deployment sub create --location westeurope --template-file infra/main.bicep

# Deploy functions
func azure functionapp publish <your-function-app>
```

## Templates

| Tier | Includes | Price |
|------|----------|-------|
| **Free** | Source code + basic docs | Free |
| **Pro** | + Video + 1hr support | $299 |
| **Enterprise** | + Customization | $999 |

## Support

📧 denizerol95@gmail.com | 💼 [LinkedIn](https://linkedin.com/in/denizerol95)

---

**Built by [Deniz Erol](https://linkedin.com/in/denizerol95)** — Azure Integration Specialist with 3.5+ years building enterprise D365 integrations.
