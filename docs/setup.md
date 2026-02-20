# Setup Guide

## Prerequisites

- Azure subscription
- Azure CLI installed
- .NET 8 SDK
- Azure Functions Core Tools
- D365 F&O environment with admin access
- Shopify or WooCommerce store (for source orders)

## Step 1: Deploy Infrastructure

```bash
az login
az group create --name d365-sales-order-rg --location westeurope
az deployment group create \
  --resource-group d365-sales-order-rg \
  --template-file infra/main.bicep
```

## Step 2: Configure Secrets in Key Vault

```bash
KEYVAULT_NAME=$(az deployment group show -g d365-sales-order-rg -n main --query properties.outputs.keyVaultName.value -o tsv)

# D365 credentials
az keyvault secret set --vault-name $KEYVAULT_NAME --name D365ClientId --value "your-client-id"
az keyvault secret set --vault-name $KEYVAULT_NAME --name D365ClientSecret --value "your-client-secret"
az keyvault secret set --vault-name $KEYVAULT_NAME --name D365TenantId --value "your-tenant-id"
```

## Step 3: Configure Webhook

### Shopify
1. Go to Settings → Notifications → Webhooks
2. Create webhook: `https://your-function-app.azurewebsites.net/api/OrderWebhook`
3. Events: Order created

### WooCommerce
1. Install WP Webhooks plugin
2. Create webhook: `https://your-function-app.azurewebsites.net/api/OrderWebhook`
3. Trigger: Order created

## Step 4: Deploy Functions

```bash
cd src/AzureFunctions
dotnet build
func azure functionapp publish <your-function-app-name>
```

## Configuration

Set these app settings:

| Setting | Description | Example |
|---------|-------------|---------|
| KeyVaultUri | Key Vault URL | https://d365-sales-kv.vault.azure.net/ |
| D365EnvironmentUrl | D365 F&O URL | https://yourenv.operations.dynamics.com |
| EcommercePlatform | shopify or woo | shopify |
| DefaultCurrency | Default currency | USD |
| DefaultWarehouse | Default warehouse | GW |
| DefaultSite | Default site | Site1 |
