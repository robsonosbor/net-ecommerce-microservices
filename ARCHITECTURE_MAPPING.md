# 🏗️ ARQUITETURA: DIAGRAMA vs. IMPLEMENTAÇÃO

**Data:** 26 de Novembro de 2025

---

## 📐 Arquitetura Proposta (Do Desafio)

```
                           Client
                             ↓
                      API GATEWAY
                   (Autenticação via JWT)
                       ↙         ↘
                     ↙             ↘
        Microserviço de Vendas      Microserviço de Estoque
        - Criação de Pedidos        - Cadastro de Produtos
        - Consulta de Pedidos       - Validação
        - Consulta de Pedidos       - Atualização de Produto
                 ↓                            ↓
        validação                       consulta 
        de estoque                   persistência de dados
                 ↓                            ↓
            RabbitMQ ←────── notificação de vendas ─────→ RabbitMQ
                 ↓
        Banco de dados Relacional
```

---

## ✅ Arquitetura Implementada

### **Componentes Principais**

```
┌─────────────────────────────────────────────────────────────┐
│                         CLIENT                              │
│                    (REST/HTTP)                              │
└────────────────────────┬────────────────────────────────────┘
                         │
                         ↓
        ┌────────────────────────────────┐
        │      API GATEWAY (5025)        │
        │         [YARP]                 │
        ├────────────────────────────────┤
        │ • JWT Validation               │
        │ • Route Decision               │
        │ • Health Checks                │
        │ • CORS Configuration           │
        └────────┬───────────────────────┘
                 │
        ┌────────┴────────────────────────────────────────┐
        │                                                 │
        ↓                                                 ↓
   ┌─────────────────┐                        ┌──────────────────┐
   │ SALES SERVICE   │                        │ STOCK SERVICE    │
   │    (5263)       │                        │    (5057)        │
   ├─────────────────┤                        ├──────────────────┤
   │ Controllers     │                        │ Controllers      │
   │ • Auth (login)  │                        │ • Products (CRUD)│
   │ • Orders (CRUD) │                        ├──────────────────┤
   ├─────────────────┤                        │ Services         │
   │ Services        │                        │ • Product Svc    │
   │ • Auth Service  │                        ├──────────────────┤
   │ • Order Service │                        │ Repositories     │
   ├─────────────────┤                        │ • Product Repo   │
   │ Repositories    │                        ├──────────────────┤
   │ • User Repo     │                        │ Database         │
   │ • Order Repo    │                        │ • StockDbContext │
   ├─────────────────┤                        └──────────────────┘
   │ Database        │
   │ SalesDbContext  │
   └────────┬────────┘
            │
            ↓
   ┌─────────────────────────────────────┐
   │      RabbitMQ (5672)                │
   │   (rabbitmq:management)             │
   ├─────────────────────────────────────┤
   │ Exchanges & Queues:                 │
   │ • orders.confirmed                  │
   │ • stock.updated                     │
   │ • stock.insufficient                │
   └─────────────────────────────────────┘
            ↑
            │
   ┌────────┴────────────────────┐
   │  RabbitMQ Consumers/         │
   │  Publishers                  │
   ├─────────────────────────────┤
   │ Publisher (SalesService)    │
   │ └─ OrderConfirmedEvent      │
   │ └─ StockUpdatedEvent        │
   │ └─ InsufficientStockEvent   │
   │                             │
   │ Consumer (StockService)     │
   │ └─ OrderConfirmedConsumer   │
   └─────────────────────────────┘
```

---

## 🔄 Fluxos de Comunicação Implementados

### **Fluxo 1: Autenticação (Register/Login)**

```
Client
  │
  ├─→ POST /api/auth/register
  │     ↓ (Gateway routes to SalesService)
  │   SalesService:AuthController.Register
  │     ├─ Validate input
  │     ├─ Hash password
  │     ├─ Create User entity
  │     └─ Save to SalesDbContext
  │
  └─→ POST /api/auth/login
      ↓ (Gateway routes to SalesService)
    SalesService:AuthController.Login
      ├─ Find user by email
      ├─ Validate password hash
      ├─ Generate JWT token (60min expiration)
      └─ Return { token, expiresIn }

Client gets JWT token → Uses in Authorization header
```

---

### **Fluxo 2: Criar Pedido com Validação de Estoque**

```
Client
  │
  └─→ POST /api/order
      Header: Authorization: Bearer {JWT}
      Body: { customerId, items: [{productId, quantity, unitPrice}] }
           ↓
     API Gateway
      ├─ Validate JWT token
      ├─ Route decision → SalesService
           ↓
     SalesService:OrderController.Create
           ↓
     OrderService.CreateAsync()
      ├─ Fetch product details from order items
      ├─ Validate: quantity_requested <= product.stock
      │
      ├─ IF SUFFICIENT STOCK:
      │   ├─ Create Order entity
      │   ├─ Create OrderItems entities
      │   ├─ Save to SalesDbContext
      │   ├─ Publish OrderConfirmedEvent to RabbitMQ
      │   │   { OrderId, ProductId, Quantity }
      │   └─ Return 201 Created
      │
      └─ IF INSUFFICIENT STOCK:
          ├─ Publish InsufficientStockEvent to RabbitMQ
          │   { OrderId, ProductId, RequestedQty, AvailableQty }
          └─ Return 400 Bad Request
               ↓
          RabbitMQ
           │
           └─→ Stock Service (OrderConfirmedConsumer)
               ├─ Receives event
               ├─ Find Product by ProductId
               ├─ Reduce stock: product.quantity -= quantity
               ├─ Save to StockDbContext
               ├─ Publish StockUpdatedEvent
               │   { ProductId, NewQuantity, QuantityReduced }
               └─ Background service completes
```

---

### **Fluxo 3: Atualizar Estoque**

```
Client
  │
  └─→ PUT /api/products/{id}
      Header: Authorization: Bearer {JWT}
      Body: { name, quantity }
           ↓
     API Gateway
      ├─ Validate JWT
      ├─ Route decision → StockService
           ↓
     StockService:ProductsController.Update
           ↓
     ProductService.UpdateAsync()
      ├─ Find Product by id
      ├─ Update: product.name = request.name
      ├─ Update: product.quantity = request.quantity
      ├─ Save to StockDbContext
      └─ Return 204 No Content
```

---

### **Fluxo 4: Consultar Produtos**

```
Client
  │
  └─→ GET /api/products
      Header: Authorization: Bearer {JWT}
           ↓
     API Gateway
      ├─ Validate JWT
      ├─ Route decision → StockService
           ↓
     StockService:ProductsController.GetAll
           ↓
     ProductService.GetAllAsync()
      ├─ Query StockDbContext.Products
      ├─ Return List<ProductDto>
           ↓
     Return 200 OK with products array
```

---

## 🔗 Rotas YARP Configuradas

```json
{
  "RouteId": "auth-register",
  "Match": { "Path": "/api/auth/register" },
  "ClusterId": "sales"
  ↓
  "SalesService:5263/api/auth/register"
}

{
  "RouteId": "auth-login", 
  "Match": { "Path": "/api/auth/login" },
  "ClusterId": "sales"
  ↓
  "SalesService:5263/api/auth/login"
}

{
  "RouteId": "products",
  "Match": { "Path": "/api/products{**catch-all}" },
  "ClusterId": "stock"
  ↓
  "StockService:5057/api/products{**catch-all}"
}

{
  "RouteId": "orders",
  "Match": { "Path": "/api/order{**catch-all}" },
  "ClusterId": "sales"
  ↓
  "SalesService:5263/api/order{**catch-all}"
}
```

---

## 📋 Endpoints Mapeados

### **Endpoints Implementados**

#### **Microserviço Estoque:**

| Requisito | Endpoint | Método | Auth | Status |
|---|---|---|---|---|
| Cadastro de Produtos | `/api/products` | POST | ✅ JWT | ✅ |
| Consulta de Produtos | `/api/products` | GET | ✅ JWT | ✅ |
| Consulta Produto Específico | `/api/products/{id}` | GET | ✅ JWT | ✅ |
| Atualização de Estoque | `/api/products/{id}` | PUT | ✅ JWT | ✅ |
| **EXTRA:** Deleção | `/api/products/{id}` | DELETE | ✅ JWT | ✅ |

#### **Microserviço Vendas:**

| Requisito | Endpoint | Método | Auth | Status |
|---|---|---|---|---|
| Autenticação (Register) | `/api/auth/register` | POST | ❌ Público | ✅ |
| Autenticação (Login) | `/api/auth/login` | POST | ❌ Público | ✅ |
| Criação de Pedidos | `/api/order` | POST | ✅ JWT | ✅ |
| Consulta de Pedidos | `/api/order` | GET | ✅ JWT | ✅ |
| Consulta Pedido Específico | `/api/order/{id}` | GET | ✅ JWT | ✅ |
| **EXTRA:** Atualizar Pedido | `/api/order/{id}` | PUT | ✅ JWT | ✅ |
| **EXTRA:** Deletar Pedido | `/api/order/{id}` | DELETE | ✅ JWT | ✅ |

#### **API Gateway:**

| Requisito | Endpoint | Status |
|---|---|---|
| Roteamento centralizado | Implementado via YARP | ✅ |
| Health Check Gateway | `/health` | ✅ EXTRA |
| Status dos Serviços | `/gateway/status` | ✅ EXTRA |

---

## 🎯 Validação de Requisitos

### Funcionalidades Requeridas

#### **Microserviço 1 (Gestão de Estoque)** ✅

1. ✅ **Cadastro de Produtos**
   - Endpoint: `POST /api/products`
   - Implementação: `ProductsController.Create()`
   - Persistência: `ProductRepository.CreateAsync()`
   - Status: Funcional

2. ✅ **Consulta de Produtos**
   - Endpoints: `GET /api/products`, `GET /api/products/{id}`
   - Implementação: `ProductsController.GetAll()`, `ProductsController.GetById()`
   - Persistência: `ProductRepository.GetAllAsync()`, `ProductRepository.GetByIdAsync()`
   - Status: Funcional

3. ✅ **Atualização de Estoque**
   - Endpoint: `PUT /api/products/{id}`
   - Implementação: `ProductsController.Update()`
   - Persistência: `ProductRepository.UpdateAsync()`
   - Integração RabbitMQ: Consome `OrderConfirmedEvent`
   - Status: Funcional

#### **Microserviço 2 (Gestão de Vendas)** ✅

1. ✅ **Criação de Pedidos**
   - Endpoint: `POST /api/order`
   - Implementação: `OrderController.Create()`
   - Validação: `OrderService.CreateAsync()` valida estoque
   - Persistência: `OrderRepository.CreateAsync()`
   - Status: Funcional

2. ✅ **Consulta de Pedidos**
   - Endpoints: `GET /api/order`, `GET /api/order/{id}`
   - Implementação: `OrderController.GetAll()`, `OrderController.GetById()`
   - Persistência: `OrderRepository.GetAllAsync()`, `OrderRepository.GetByIdAsync()`
   - Status: Funcional

3. ✅ **Notificação de Venda**
   - Evento: `OrderConfirmedEvent`
   - Publicação: `RabbitMQPublisher.PublishAsync()`
   - Consumo: `OrderConfirmedConsumer` no StockService
   - Status: Funcional

#### **Comum aos Dois Microserviços** ✅

1. ✅ **Autenticação via JWT**
   - Endpoints: `POST /api/auth/register`, `POST /api/auth/login`
   - Implementação: `AuthController`, `UserAuthService`, `AuthService`
   - Proteção: `[Authorize]` em todos endpoints sensíveis
   - Status: Funcional

2. ✅ **API Gateway**
   - Implementação: YARP Reverse Proxy
   - Configuração: `ApiGateway/appsettings.json`
   - Middleware JWT: `Program.cs`
   - Status: Funcional
