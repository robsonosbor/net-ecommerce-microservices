# 🛍️ E-Commerce Microsserviços

Uma solução de microsserviços pronta para produção em .NET 9 para plataformas de e-commerce, apresentando API Gateway centralizado, mensagens assíncronas, autenticação JWT e arquitetura limpa.

[![Status de Build](https://img.shields.io/badge/build-passing-brightgreen)](https://github.com/seususario/Ecommerce-microsservicos)
[![Licença](https://img.shields.io/badge/licença-MIT-blue)](#licença)
[![Versão .NET](https://img.shields.io/badge/.NET-9.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/9.0)

## 📋 Índice

- [Arquitetura](#-arquitetura)
- [Funcionalidades](#-funcionalidades)
- [Stack Técnico](#-stack-técnico)
- [Início Rápido](#-início-rápido)
- [Estrutura do Projeto](#-estrutura-do-projeto)
- [Endpoints da API](#-endpoints-da-api)
- [Configuração](#-configuração)
- [Banco de Dados](#-banco-de-dados)
- [Testes](#-testes)
- [Deploy](#-deploy)
- [Contribuindo](#-contribuindo)
- [Licença](#-licença)

---

## 🏗️ Arquitetura

```
┌────────────────────────────────────────────────────────────────┐
│                CLIENTE (Browser/Cliente API)                   │
└──────────────────────────┬─────────────────────────────────────┘
                           │
                ┌──────────▼──────────┐
                │   API Gateway      │
                │   (Proxy YARP)     │
                │  Porta: 5025 (HTTP)│
                │ Porta: 5026 (HTTPS)│
                └──────────┬──────────┘
                           │
         ┌─────────────────┼─────────────────┐
         │                 │                 │
    ┌────▼────┐       ┌───▼────┐      ┌────▼────┐
    │Serviço  │       │Serviço │      │Identidade│
    │de Vendas│       │de Stock│      │(Gateway) │
    │5263/264 │       │5057/58 │      │          │
    └────┬────┘       └───┬────┘      └─────────┘
         │                 │
         └─────────────────┼─────────────┐
                           │             │
                    ┌──────▼──┐  ┌──────▼──┐
                    │BD SQL   │  │RabbitMQ │
                    │(Vendas) │  │(Eventos)│
                    └─────────┘  └─────────┘
                           │
                    ┌──────▼──┐
                    │BD SQL   │
                    │(Stock)  │
                    └─────────┘
```

### Responsabilidades dos Serviços

- **API Gateway**: Roteia requisições, valida tokens JWT, ponto de entrada centralizado
- **Serviço de Vendas**: Gerencia pedidos, valida inventário, publica eventos de pedidos
- **Serviço de Stock**: Gerencia produtos, atualiza inventário, publica eventos de stock
- **RabbitMQ**: Comunicação assíncrona entre serviços baseada em eventos

---

## ✨ Funcionalidades

- ✅ **Arquitetura Limpa** — Camadas Domain, Application, Infrastructure, Api
- ✅ **API Gateway** — Proxy reverso YARP com validação JWT
- ✅ **Autenticação JWT** — Registro de usuários, login, segurança baseada em token
- ✅ **Mensagens Assíncronas** — Arquitetura event-driven com RabbitMQ
- ✅ **SQL Server** — Configuração de banco duplo (Vendas + Stock)
- ✅ **Entity Framework Core** — Acesso a dados type-safe com migrations
- ✅ **Tratamento Global de Exceções** — Respostas de erro consistentes (ProblemDetails)
- ✅ **Logging Abrangente** — Integração Serilog com logs estruturados
- ✅ **Testes Unitários** — xUnit + Moq com repositórios em memória
- ✅ **HTTPS/SSL** — Kestrel com suporte a certificados
- ✅ **Health Checks** — Endpoints de verificação de saúde
- ✅ **Docker Ready** — Suporte Docker Compose + Dockerfile
- ✅ **Config de Produção** — appsettings específicos por ambiente

---

## 🛠️ Stack Técnico

| Componente | Tecnologia | Versão |
|-----------|-----------|---------|
| **Linguagem** | C# | Mais recente (.NET 9) |
| **Framework** | ASP.NET Core | 9.0 |
| **Banco de Dados** | SQL Server | 2022+ |
| **Message Broker** | RabbitMQ | 3.12+ |
| **API Gateway** | YARP | 2.0+ |
| **Autenticação** | JWT/Bearer | Padrão |
| **Testes** | xUnit + Moq | 2.5.3+ |
| **Logging** | Serilog | 7.0+ |
| **ORM** | Entity Framework Core | 9.0 |

---

## 🚀 Início Rápido

### Pré-requisitos

- .NET 9 SDK ([Download](https://dotnet.microsoft.com/download/dotnet/9.0))
- SQL Server 2022+ ou LocalDB
- RabbitMQ 3.12+ (ou Docker)
- Visual Studio 2022 / VS Code

### Passo 1: Clone o Repositório

```bash
git clone https://github.com/seususario/Ecommerce-microsservicos.git
cd Ecommerce-microsservicos
```

### Passo 2: Configure o Ambiente Local

Crie um arquivo `.env.local` no diretório raiz:

```bash
# Banco de Dados
SALESDB_SERVER=localhost
SALESDB_DATABASE=SalesDb
SALESDB_USER=sa
SALESDB_PASSWORD=SuaSenha123

STOCKDB_SERVER=localhost
STOCKDB_DATABASE=StockDb
STOCKDB_USER=sa
STOCKDB_PASSWORD=SuaSenha123

# RabbitMQ
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USER=guest
RABBITMQ_PASSWORD=guest

# JWT
JWT_SECRET_KEY=sua_chave_secreta_minimo_32_caracteres_longa!!!

# Certificados (somente dev local)
CERTIFICATE_PASSWORD=senhadev
```

### Passo 3: Inicie SQL Server e RabbitMQ

**Docker Compose (Recomendado)**
```bash
docker-compose up -d sqlserver rabbitmq
```

**Instalação Manual**
- Instale SQL Server localmente ou use Azure SQL
- Instale RabbitMQ via Chocolatey: `choco install rabbitmq`

### Passo 4: Construa a Solução

```bash
dotnet build ECommerceMicroservices.sln
```

### Passo 5: Execute as Migrations do Banco

```bash
# Serviço de Vendas
cd SalesService/SalesService.Api
dotnet ef database update

# Serviço de Stock
cd ../../StockService/StockService.Api
dotnet ef database update
```

### Passo 6: Inicie os Serviços

**Terminal 1 - API Gateway**
```bash
cd ApiGateway
dotnet run
```

**Terminal 2 - Serviço de Vendas**
```bash
cd SalesService/SalesService.Api
dotnet run
```

**Terminal 3 - Serviço de Stock**
```bash
cd StockService/StockService.Api
dotnet run
```

### Passo 7: Verifique os Serviços

```bash
# Verificar saúde
curl http://localhost:5025/health

# Ver status do gateway
curl http://localhost:5025/gateway/status

# Ver Swagger da API
open http://localhost:5263/swagger/index.html  # Serviço de Vendas
open http://localhost:5057/swagger/index.html  # Serviço de Stock
```

---

## 📁 Estrutura do Projeto

```
Ecommerce-microsservicos/
├── ApiGateway/                          # Proxy Reverso YARP
│   ├── Program.cs                       # Middleware JWT, config YARP
│   ├── appsettings.json
│   ├── appsettings.Production.json
│   └── ApiGateway.csproj
│
├── SalesService/                        # Gerenciamento de Pedidos
│   ├── SalesService.Api/
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   └── OrderController.cs
│   │   └── Program.cs
│   ├── SalesService.Application/        # Lógica de Negócio
│   │   ├── Services/
│   │   │   ├── AuthService.cs
│   │   │   ├── UserAuthService.cs
│   │   │   └── OrderService.cs
│   │   └── DTOs/
│   ├── SalesService.Domain/             # Entidades e Interfaces
│   │   ├── Entities/
│   │   │   ├── Order.cs
│   │   │   ├── OrderItem.cs
│   │   │   └── User.cs
│   │   ├── Exceptions/
│   │   └── Interfaces/
│   │       ├── IOrderRepository.cs
│   │       └── IUserRepository.cs
│   └── SalesService.Infrastructure/     # EF Core, RabbitMQ
│       ├── Context/SalesDbContext.cs
│       ├── Repositories/
│       ├── Services/RabbitMQPublisher.cs
│       └── BackgroundServices/
│
├── StockService/                        # Gerenciamento de Inventário
│   ├── StockService.Api/
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   └── ProductsController.cs
│   │   └── Program.cs
│   ├── StockService.Application/        # Lógica de Negócio
│   │   ├── Services/
│   │   │   ├── AuthService.cs
│   │   │   ├── UserAuthService.cs
│   │   │   └── ProductService.cs
│   │   └── DTOs/
│   ├── StockService.Domain/             # Entidades e Interfaces
│   │   ├── Entities/
│   │   │   ├── Product.cs
│   │   │   └── User.cs
│   │   ├── Exceptions/
│   │   └── Interfaces/
│   │       ├── IProductRepository.cs
│   │       └── IUserRepository.cs
│   └── StockService.Infrastructure/     # EF Core, Consumers
│       ├── Data/StockDbContext.cs
│       ├── Repositories/
│       └── BackgroundServices/
│
├── SharedEvents/                        # Contratos de Eventos
│   ├── SharedEvents.cs
│   └── SharedEvents.csproj
│
├── Tests/
│   ├── SalesService.Tests/
│   │   ├── OrderServiceTests.cs
│   │   └── SalesService.Tests.csproj
│   └── StockService.Tests/
│       ├── ProductServiceTests.cs
│       └── StockService.Tests.csproj
│
├── docker-compose.yml                   # Ambiente de desenvolvimento local
├── Dockerfile.SalesService              # Containerização do serviço
├── .gitignore
├── README.md                            # Este arquivo
└── ECommerceMicroservices.sln
```

---

## 🔌 Endpoints da API

### Autenticação (Sem Autorização Necessária)

| Método | Endpoint | Body | Resposta |
|--------|----------|------|----------|
| POST | `/api/auth/register` | `{username, password, email}` | `{userId, token}` |
| POST | `/api/auth/login` | `{username, password}` | `{userId, token, expiresIn}` |

### Pedidos (Autorização: Bearer Token Necessário)

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/api/order` | Listar todos os pedidos |
| GET | `/api/order/{id}` | Obter pedido por ID |
| POST | `/api/order` | Criar novo pedido |
| PUT | `/api/order/{id}` | Atualizar pedido |
| DELETE | `/api/order/{id}` | Deletar pedido |

### Produtos (Autorização: Bearer Token Necessário)

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/api/products` | Listar todos os produtos |
| GET | `/api/products/{id}` | Obter produto por ID |
| POST | `/api/products` | Criar novo produto |
| PUT | `/api/products/{id}` | Atualizar produto |
| DELETE | `/api/products/{id}` | Deletar produto |

### Saúde do Gateway

| Método | Endpoint | Descrição |
|--------|----------|-----------|
| GET | `/health` | Verificação de saúde do serviço |
| GET | `/gateway/status` | Status de todos os serviços |

---

## ⚙️ Configuração

### Variáveis de Ambiente

Todos os serviços leem de variáveis de ambiente e `appsettings.{AMBIENTE}.json`:

```
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=https://0.0.0.0:5264

# JWT
JWT_SECRET_KEY=sua_chave_secreta_aqui
JWT_ISSUER=SalesService
JWT_AUDIENCE=SalesServiceUsers

# Banco de Dados
SALESDB_CONNECTION_STRING=Server=...;Database=...;
STOCKDB_CONNECTION_STRING=Server=...;Database=...;

# RabbitMQ
RABBITMQ_HOST=rabbitmq.example.com
RABBITMQ_PORT=5671
RABBITMQ_USER=guest
RABBITMQ_PASSWORD=guest

# Certificado SSL (Produção)
CERTIFICATE_PATH=/etc/ssl/certs/service.pfx
CERTIFICATE_PASSWORD=sua_senha_certificado
```

### appsettings.Production.json

Exemplo de configuração de produção:
```json
{
  "ConnectionStrings": {
    "SalesDb": "Server=sql.example.com;Database=SalesDb;User Id=admin;Password=***;Encrypt=True;TrustServerCertificate=False;"
  },
  "JwtSettings": {
    "SecretKey": "${JWT_SECRET_KEY}",
    "Issuer": "SalesService",
    "Audience": "SalesServiceUsers",
    "ExpirationMinutes": 120
  },
  "Kestrel": {
    "Endpoints": {
      "Https": {
        "Url": "https://0.0.0.0:5264",
        "Certificate": {
          "Path": "${CERTIFICATE_PATH}",
          "Password": "${CERTIFICATE_PASSWORD}"
        }
      }
    }
  }
}
```

---

## 🗄️ Banco de Dados

### Migrations

```bash
# Adicionar migration
dotnet ef migrations add NomeMigracao --project SalesService.Infrastructure

# Atualizar banco de dados
dotnet ef database update

# Remover última migration
dotnet ef migrations remove
```

### Schema

**Tabela de Pedidos**
- `Id` (Guid, PK)
- `CustomerId` (Guid, FK)
- `CreatedAt` (DateTime)
- `Items` (Coleção de OrderItems)

**Tabela de Produtos**
- `Id` (Guid, PK)
- `Name` (string)
- `Quantity` (int)

**Tabela de Usuários**
- `Id` (Guid, PK)
- `Username` (string, unique)
- `Email` (string)
- `PasswordHash` (string)

---

## ✅ Testes

### Executar Testes Unitários

```bash
# Todos os testes
dotnet test

# Projeto específico
dotnet test Tests/SalesService.Tests/SalesService.Tests.csproj

# Com cobertura
dotnet test /p:CollectCoverage=true /p:CoverageFormat=opencover
```

### Projetos de Teste

- **StockService.Tests** — Testes unitários de ProductService com repositório em memória
- **SalesService.Tests** — Testes unitários de OrderService com validação de stock mockada

### Execução de Teste Exemplo

```bash
cd Tests/SalesService.Tests
dotnet test -v n
```

Saída esperada:
```
✓ CreateAsync_ThrowsValidation_ForNullRequest
✓ CreateAsync_CreatesOrder_WhenValid_NoStockCheck
✓ CreateAsync_SucceedsWithStockValidation_WhenQuantityAvailable
...
Test Run Successful
```

---

## 🐳 Docker e Containerização

### Executar com Docker Compose (Desenvolvimento)

```bash
docker-compose up -d
```

Os serviços estarão acessíveis em:
- API Gateway: `http://localhost:5025`
- Serviço de Vendas: `http://localhost:5263`
- Serviço de Stock: `http://localhost:5057`
- Admin RabbitMQ: `http://localhost:15672` (guest/guest)
- SQL Server: `localhost,1433`

### Construir Imagem de Serviço Individual

```bash
docker build -f Dockerfile.SalesService -t ecommerce-salesservice:1.0 .
docker run -p 5263:5263 ecommerce-salesservice:1.0
```

---

## 📤 Deploy

### Pré-requisitos para Produção

- [ ] Certificados SSL/TLS obtidos e armazenados no Azure Key Vault
- [ ] Instâncias SQL Server provisionadas
- [ ] Cluster RabbitMQ configurado com SSL
- [ ] Variáveis de ambiente e secrets configurados
- [ ] Migrations aplicadas ao banco de produção
- [ ] Todos os testes passando

### Deploy no Azure

Veja [DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md) para instruções detalhadas de deploy no Azure.

### Builds Específicos por Ambiente

```bash
# Desenvolvimento
dotnet publish -c Debug --no-build

# Staging
dotnet publish -c Release --no-build

# Produção
dotnet publish -c Release --self-contained -r win-x64
```

---

## 🤝 Contribuindo

Contribuições são bem-vindas! Por favor, siga estes passos:

1. **Faça um Fork** do repositório
2. **Crie** uma branch de feature: `git checkout -b feature/sua-feature`
3. **Commit** suas mudanças: `git commit -m "Adicione sua feature"`
4. **Push** para a branch: `git push origin feature/sua-feature`
5. **Abra** um Pull Request

### Diretrizes de Desenvolvimento

- Siga [C# Coding Conventions](https://docs.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- Adicione testes unitários para novas features
- Garanta que todos os testes passem: `dotnet test`
- Atualize a documentação se necessário

---

## 📝 Licença

Este projeto está licenciado sob a Licença MIT — veja o arquivo [LICENSE](LICENSE) para detalhes.

---

## 📞 Suporte

Para problemas, dúvidas ou solicitações de features:

- **Issues**: [GitHub Issues](https://github.com/seususario/Ecommerce-microsservicos/issues)
- **Discussões**: [GitHub Discussions](https://github.com/seususario/Ecommerce-microsservicos/discussions)
- **Documentação**: Veja pasta [docs/](./docs/)

---

## 🔗 Recursos Úteis

- [Documentação .NET 9](https://learn.microsoft.com/en-us/dotnet/core/)
- [ASP.NET Core Microsserviços](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)
- [Tutoriais RabbitMQ](https://www.rabbitmq.com/getstarted.html)
- [Documentação YARP](https://microsoft.github.io/reverse-proxy/)

---

**Última Atualização:** 28 de Novembro de 2025  
**Status:** ✅ Pronto para Produção  
**Versão:** 1.0.0
