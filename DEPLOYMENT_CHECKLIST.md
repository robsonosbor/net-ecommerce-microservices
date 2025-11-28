# 🚀 Production Deployment Checklist

## 📋 Pre-Deployment Verification

### Database Configuration
- [ ] SQL Server instances criados e acessíveis
- [ ] Databases SalesDb_Prod e StockDb_Prod criados
- [ ] Users e permissões configurados
- [ ] Connection strings validadas e testadas
- [ ] Encryption habilitado (TrustServerCertificate=False)
- [ ] Backup automatizado configurado
- [ ] Disaster recovery plan documentado

### Authentication & Security
- [ ] JWT Secret Key gerado (mínimo 32 caracteres)
- [ ] JWT_SECRET_KEY armazenado em Azure Key Vault
- [ ] SSL/TLS certificados obtidos e válidos
- [ ] Certificate paths configurados corretamente
- [ ] Certificate passwords armazenados em Key Vault
- [ ] HTTPS habilitado em todos os endpoints
- [ ] CORS configurado para domínios autorizados apenas

### RabbitMQ Configuration
- [ ] RabbitMQ server configurado e executando
- [ ] User/password criados e configurados
- [ ] SSL/TLS habilitado (porta 5671)
- [ ] Virtual host criado e permissões atribuídas
- [ ] Exchanges e queues pré-criados (opcional)
- [ ] Connection string validada

### Microservices Configuration
- [ ] appsettings.Production.json em todos os serviços
- [ ] Environment variables mapeadas corretamente
- [ ] Logging level definido como Warning (produção)
- [ ] Health check endpoints configurados
- [ ] Service discovery/registração configured

### Code & Build
- [ ] Todas as secrets REMOVIDAS do source code
- [ ] appsettings.Production.json contém APENAS placeholders
- [ ] .gitignore inclui *.env.production, *.pfx, *.key
- [ ] Build em Release mode executado com sucesso
- [ ] Nenhum erro ou warning crítico
- [ ] Unit tests passando
- [ ] Integration tests validados com ambiente de staging

### Infrastructure (Azure ou Cloud Provider)
- [ ] Resource Group criado
- [ ] App Services/Container Instances provisionados
- [ ] Azure SQL Database configurado
- [ ] Azure Service Bus/RabbitMQ disponível
- [ ] Storage account para logs criado
- [ ] Key Vault criado e configurado
- [ ] Network security groups/Firewall rules definidos
- [ ] Load balancer configurado (se necessário)

### Monitoring & Logging
- [ ] Application Insights configurado
- [ ] Log Analytics workspace criado
- [ ] Alerts para erros críticos configurados
- [ ] Health check endpoints funcionando
- [ ] Dashboards criados no portal
- [ ] Structured logging habilitado

### API Gateway
- [ ] YARP routes para SalesService e StockService configuradas
- [ ] JWT authorization policies definidas
- [ ] Rate limiting configurado
- [ ] CORS headers configurados
- [ ] API versioning strategy definida

### Domain & SSL
- [ ] Domain registrado e apontando para IP correto
- [ ] DNS records (A, CNAME) configurados
- [ ] SSL certificate vinculado ao domínio
- [ ] HTTPS redirect configurado
- [ ] Subdomain para API criado (api.domain.com)

### Backup & Disaster Recovery
- [ ] Database backup schedule configurado
- [ ] Backup replication para outra região habilitada
- [ ] Restore procedure testada
- [ ] Business continuity plan documentado
- [ ] RTO/RPO definidos

## 🔐 Security Checklist

- [ ] Senhas com mínimo 32 caracteres
- [ ] Nenhuma credencial em arquivos commitados
- [ ] Azure Key Vault acessível apenas via Managed Identity
- [ ] SQL Server firewall restrito a IPs conhecidos
- [ ] RabbitMQ firewall restrito a serviços internos
- [ ] API autenticação obrigatória (exceto /health)
- [ ] Rate limiting habilitado
- [ ] OWASP top 10 considerado e implementado
- [ ] Input validation em todos os endpoints
- [ ] SQL injection prevention via EF Core/parameterized queries
- [ ] Cross-site scripting (XSS) prevenido
- [ ] CSRF tokens implementados se necessário

## 🧪 Testing Before Deployment

```powershell
# 1. Test connection strings
$connString = "Server=<SERVER>;Database=<DB>;User Id=<USER>;Password=<PASS>;Encrypt=True;"
$connection = New-Object System.Data.SqlClient.SqlConnection($connString)
$connection.Open()  # Should succeed
$connection.Close()

# 2. Test RabbitMQ connection
Test-NetConnection -ComputerName <RABBITMQ_HOST> -Port 5671

# 3. Test JWT token generation
# POST /api/auth/register with valid credentials
# POST /api/auth/login should return valid JWT

# 4. Test inter-service communication
# Create order in SalesService (should trigger stock check via RabbitMQ)
# Verify StockService receives event

# 5. Test health endpoints
Invoke-WebRequest -Uri "https://api.yourdomain.com/health"
```

## 🚀 Deployment Steps

### Phase 1: Pre-Deployment
```powershell
# 1. Create .env.production from template
Copy-Item .env.production.example .env.production

# 2. Fill in all required values
# - Database credentials
# - JWT secret key
# - Certificate passwords
# - RabbitMQ settings

# 3. Run validation script
.\setup-production-env.ps1 -Mode Local

# 4. Commit infrastructure code (without secrets)
git add -A
git commit -m "Production deployment configuration"
```

### Phase 2: Infrastructure Provisioning
```powershell
# 1. Deploy Bicep/Terraform templates
az deployment group create `
  --resource-group <RG_NAME> `
  --template-file bicep/main.bicep `
  --parameters environment=production

# 2. Configure Key Vault secrets
.\setup-production-env.ps1 -Mode KeyVault `
  -KeyVaultName <KV_NAME>

# 3. Provision App Services and databases
# (via Bicep or manual portal)
```

### Phase 3: Application Deployment
```powershell
# 1. Build Release
dotnet publish -c Release -o ./publish

# 2. Deploy to App Service
az webapp up `
  --resource-group <RG> `
  --name <APP_NAME> `
  --plan <APP_SERVICE_PLAN> `
  --runtime "dotnet|9.0"

# 3. Configure App Service settings
.\setup-production-env.ps1 -Mode AzureAppService `
  -SubscriptionId <SUB_ID> `
  -ResourceGroup <RG>

# 4. Run database migrations
dotnet ef database update --configuration Release
```

### Phase 4: Verification
```powershell
# 1. Health checks
Invoke-WebRequest -Uri "https://api.yourdomain.com/health" -SkipCertificateCheck

# 2. Create test user
POST /api/auth/register
{
  "email": "test@domain.com",
  "password": "TestPassword123!"
}

# 3. Login
POST /api/auth/login
{
  "email": "test@domain.com",
  "password": "TestPassword123!"
}

# 4. Create order (requires JWT from login)
POST /api/order
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "customerId": "00000000-0000-0000-0000-000000000001",
  "items": [
    { "productId": "00000000-0000-0000-0000-000000000001", "quantity": 5 }
  ]
}

# 5. Verify RabbitMQ event processing
# Check StockService logs for event received
# Verify stock was decremented

# 6. Monitor logs
az monitor diagnostic-settings list --resource /subscriptions/<SUB>/resourceGroups/<RG>/providers/Microsoft.Web/sites/<APP_NAME>
```

## 📊 Post-Deployment Monitoring

### Daily Checks
- [ ] All services running and healthy
- [ ] No critical errors in logs
- [ ] Database performance acceptable
- [ ] RabbitMQ message queue depth reasonable
- [ ] API response times within SLA

### Weekly Checks
- [ ] Database backups completed successfully
- [ ] Certificate expiration dates checked
- [ ] Security patches applied
- [ ] Performance metrics analyzed
- [ ] Cost analysis reviewed

### Monthly Checks
- [ ] Disaster recovery drill performed
- [ ] Security audit completed
- [ ] Dependency updates reviewed
- [ ] Capacity planning assessment
- [ ] Load testing performed

## 🆘 Rollback Procedure

If critical issues occur:

```powershell
# 1. Stop current deployment
az webapp stop --resource-group <RG> --name <APP_NAME>

# 2. Restore from previous working version
# Either via App Service slots or manual redeployment

# 3. Restore database if data was corrupted
# From most recent backup

# 4. Communicate with stakeholders
# Document what went wrong for post-incident review

# 5. Investigation
# Review logs, identify root cause
# Fix issue and test thoroughly before redeployment
```

## 📞 Emergency Contacts

| Role | Name | Phone | Email |
|------|------|-------|-------|
| DevOps Lead | | | |
| Database Admin | | | |
| Security Team | | | |
| Application Owner | | | |

## 📝 Post-Deployment Sign-Off

- [ ] DevOps Lead: _______________ Date: ___
- [ ] QA Lead: _______________ Date: ___
- [ ] Product Manager: _______________ Date: ___
- [ ] Security Team: _______________ Date: ___