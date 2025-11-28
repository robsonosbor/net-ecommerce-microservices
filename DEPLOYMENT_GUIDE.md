# 🚀 Deployment Guide - ECommerce Microservices

## 📌 Quick Start

### Prerequisites
- Docker & Docker Compose installed
- .NET 9 SDK (for local development)
- SQL Server (local or Azure SQL Database)
- RabbitMQ (local or managed instance)

## 🐳 Docker Compose Deployment (Recommended for Local/Staging)

### Step 1: Prepare Environment File

```bash
# Copy environment template
cp .env.production.example .env.production

# Edit with your values
nano .env.production
```

### Step 2: Configure Environment Variables

```bash
# Database
SQLSERVER_PASSWORD=YourPassword123!
SALESDB_USER=admin_sales
STOCKDB_USER=admin_stock

# JWT
JWT_SECRET_KEY=your-production-secret-key-minimum-32-characters-very-secure
JWT_ISSUER=https://yourdomain.com
JWT_AUDIENCE=ecommerce-api

# RabbitMQ
RABBITMQ_USER=prod_rabbitmq_user
RABBITMQ_PASSWORD=your-strong-rabbitmq-password

# Services
ASPNETCORE_ENVIRONMENT=Production
```

### Step 3: Start Services

```bash
# Build all images
docker-compose build

# Start all services
docker-compose up -d

# Check status
docker-compose ps

# View logs
docker-compose logs -f salesservice.api
docker-compose logs -f stockservice.api
docker-compose logs -f apigateway
```

### Step 4: Verify Deployment

```bash
# Wait 30 seconds for services to initialize
sleep 30

# Test SalesService health
curl -k https://localhost:5264/health

# Test StockService health
curl -k https://localhost:5058/health

# Test Gateway health
curl -k https://localhost:5026/health
```

## ☁️ Azure Deployment

### Option 1: Azure Container Instances (ACI)

```powershell
# Set variables
$resourceGroup = "ecommerce-rg"
$location = "eastus"
$acrName = "ecommerceacr"

# Create resource group
az group create --name $resourceGroup --location $location

# Create Azure Container Registry
az acr create --resource-group $resourceGroup --name $acrName --sku Basic

# Login to ACR
az acr login --name $acrName

# Build and push images
az acr build --registry $acrName --image salesservice:latest ./SalesService/SalesService.Api
az acr build --registry $acrName --image stockservice:latest ./StockService/StockService.Api
az acr build --registry $acrName --image apigateway:latest ./ApiGateway

# Deploy using docker-compose
az container create \
  --resource-group $resourceGroup \
  --name ecommerce-app \
  --image $acrName.azurecr.io/apigateway:latest \
  --environment-variables \
    ASPNETCORE_ENVIRONMENT=Production \
    JWT_SECRET_KEY="<YOUR_KEY>" \
  --registry-login-server $acrName.azurecr.io \
  --registry-username "<USERNAME>" \
  --registry-password "<PASSWORD>" \
  --ports 443 \
  --protocol TCP
```

### Option 2: Azure Kubernetes Service (AKS)

```powershell
# Create AKS cluster
az aks create \
  --resource-group $resourceGroup \
  --name ecommerce-aks \
  --node-count 3 \
  --generate-ssh-keys \
  --attach-acr $acrName

# Get credentials
az aks get-credentials --resource-group $resourceGroup --name ecommerce-aks

# Deploy via Helm or kubectl
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/configmap.yaml
kubectl apply -f k8s/secrets.yaml
kubectl apply -f k8s/deployments.yaml
kubectl apply -f k8s/services.yaml
```

### Option 3: Azure App Service

```powershell
# Create App Service Plan
az appservice plan create \
  --name ecommerce-plan \
  --resource-group $resourceGroup \
  --sku B2 \
  --is-linux

# Create App Services
az webapp create \
  --resource-group $resourceGroup \
  --plan ecommerce-plan \
  --name salesservice-api \
  --runtime "DOTNETCORE|9.0"

# Configure app settings
az webapp config appsettings set \
  --resource-group $resourceGroup \
  --name salesservice-api \
  --settings \
    ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__DefaultConnection="<CONNECTION_STRING>" \
    JwtSettings__SecretKey="<JWT_KEY>"

# Deploy from GitHub/Azure DevOps
az webapp deployment source config-zip \
  --resource-group $resourceGroup \
  --name salesservice-api \
  --src ./publish/salesservice.zip
```

## 🔐 Production Configuration

### 1. Database Setup

```sql
-- Create databases
CREATE DATABASE SalesDb_Prod;
CREATE DATABASE StockDb_Prod;

-- Create logins and users
CREATE LOGIN admin_sales WITH PASSWORD = '<STRONG_PASSWORD>';
CREATE USER admin_sales FOR LOGIN admin_sales;
ALTER ROLE db_datareader ADD MEMBER admin_sales;
ALTER ROLE db_datawriter ADD MEMBER admin_sales;
```

### 2. SSL Certificates

```bash
# Generate self-signed certificate (testing only)
openssl req -x509 -newkey rsa:4096 -keyout key.pem -out cert.pem -days 365 -nodes

# Convert to PFX for Windows/Azure
openssl pkcs12 -export -out certificate.pfx -inkey key.pem -in cert.pem

# Place in certs folder
mkdir -p ./certs
cp certificate.pfx ./certs/salesservice.pfx
cp certificate.pfx ./certs/stockservice.pfx
cp certificate.pfx ./certs/gateway.pfx
```

### 3. Azure Key Vault Integration

```powershell
# Create Key Vault
az keyvault create --name ecommerce-kv --resource-group $resourceGroup

# Add secrets
az keyvault secret set --vault-name ecommerce-kv --name JwtSecretKey --value "<YOUR_KEY>"
az keyvault secret set --vault-name ecommerce-kv --name SalesDbPassword --value "<PASSWORD>"
az keyvault secret set --vault-name ecommerce-kv --name StockDbPassword --value "<PASSWORD>"
az keyvault secret set --vault-name ecommerce-kv --name RabbitMqPassword --value "<PASSWORD>"

# Reference in app settings
az webapp config appsettings set \
  --resource-group $resourceGroup \
  --name salesservice-api \
  --settings \
    JwtSettings__SecretKey="@Microsoft.KeyVault(SecretUri=https://ecommerce-kv.vault.azure.net/secrets/JwtSecretKey/)"
```

## 🧪 Testing After Deployment

### 1. Create Test User

```bash
curl -X POST https://api.yourdomain.com/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "TestPassword123!"
  }'
```

### 2. Login

```bash
RESPONSE=$(curl -X POST https://api.yourdomain.com/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "TestPassword123!"
  }')

TOKEN=$(echo $RESPONSE | jq -r '.token')
echo "Token: $TOKEN"
```

### 3. Create Order

```bash
curl -X POST https://api.yourdomain.com/api/order \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "00000000-0000-0000-0000-000000000001",
    "items": [
      {
        "productId": "00000000-0000-0000-0000-000000000001",
        "quantity": 5
      }
    ]
  }'
```

### 4. Get Orders

```bash
curl -X GET https://api.yourdomain.com/api/order \
  -H "Authorization: Bearer $TOKEN"
```

## 📊 Monitoring & Logging

### Application Insights

```powershell
# Create Application Insights resource
az monitor app-insights component create \
  --app ecommerce-insights \
  --location $location \
  --resource-group $resourceGroup \
  --application-type web

# Get instrumentation key
az monitor app-insights component show \
  --app ecommerce-insights \
  --resource-group $resourceGroup \
  --query instrumentationKey
```

### Log Analytics

```powershell
# Create Log Analytics workspace
az monitor log-analytics workspace create \
  --resource-group $resourceGroup \
  --workspace-name ecommerce-logs

# Query logs
az monitor log-analytics query \
  --workspace ecommerce-logs \
  --analytics-query 'traces | where message contains "error" | top 100 by timestamp desc'
```

## 🆘 Troubleshooting

### Service Won't Start

```bash
# Check logs
docker-compose logs salesservice.api

# Common issues:
# - Database connection string invalid
# - Port already in use
# - Environment variables not set
```

### Database Connection Failed

```bash
# Test connection
sqlcmd -S localhost -U sa -P '<PASSWORD>'

# If using Azure SQL:
# - Check firewall rules
# - Verify credentials
# - Check if database exists
```

### RabbitMQ Issues

```bash
# Check RabbitMQ management console
# http://localhost:15672 (guest:guest)

# Test connection
docker exec ecommerce-rabbitmq rabbitmq-diagnostics ping
```

## 📋 Next Steps

1. **Configure CI/CD** - Set up GitHub Actions or Azure DevOps pipeline
2. **Set up Monitoring** - Configure alerts for critical metrics
3. **Enable Backups** - Automate database backups to blob storage
4. **API Documentation** - Generate OpenAPI/Swagger documentation
5. **Performance Testing** - Load test before production release

## 📚 Additional Resources

- [PRODUCTION_ENV_GUIDE.md](./PRODUCTION_ENV_GUIDE.md) - Environment configuration
- [DEPLOYMENT_CHECKLIST.md](./DEPLOYMENT_CHECKLIST.md) - Pre-deployment checklist
- [ARCHITECTURE_MAPPING.md](./ARCHITECTURE_MAPPING.md) - System architecture
- [TECHNICAL_REPORT.md](./TECHNICAL_REPORT.md) - Technical details
