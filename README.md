# Invoice Microservice

Este é o microsserviço responsável por notas fiscais, orquestração do fluxo e experiência do usuário.

## Funcionalidades

### 1. Cadastrar Notas Fiscais
- Criar notas com numeração única e status inicial "Aberta"
- Validação de produtos no estoque antes de adicionar à nota

### 2. Adicionar Produtos à Nota
- Validação síncrona da existência do produto no Estoque
- Rejeição imediata se o produto não existir
- Armazenamento do produto na nota (sem validação de saldo)

### 3. Iniciar Processo de Impressão
- Alteração do status para "Processando"
- Envio de solicitação ao Estoque via mensageria

### 4. Orquestração da Operação
- Confirmação de baixa: Status "Fechada"
- Negação de baixa: Reversão para "Aberta" com motivo
- Falha de comunicação: Política de retry com circuit breaker

### 5. Feedback ao Usuário
- Informação sobre sucesso ou falha
- Status final da nota e motivo específico em caso de erro

## Tecnologias Utilizadas

- .NET 8.0
- Entity Framework Core
- PostgreSQL
- HTTP Client (chamadas diretas)
- Docker

## Como Executar

### Opção 1: Docker Compose (Recomendado)

```bash
# Subir todos os serviços
docker-compose up -d

# Verificar logs
docker-compose logs -f invoice-api
```

### Opção 2: Desenvolvimento Local

1. **Pré-requisitos:**
   - .NET 8.0 SDK
   - PostgreSQL

2. **Configurar PostgreSQL:**
   ```bash
   # PostgreSQL
   docker run -d --name postgres -p 5432:5432 -e POSTGRES_DB=InvoiceDb -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres123 postgres:15-alpine
   ```

3. **Executar a aplicação:**
   ```bash
   dotnet restore
   dotnet run
   ```

## Endpoints da API

### Invoices

- `POST /api/invoice` - Criar nova nota fiscal
- `GET /api/invoice/{id}` - Obter nota fiscal por ID
- `GET /api/invoice/number/{numero}` - Obter nota fiscal por número
- `GET /api/invoice` - Obter todas as notas fiscais
- `POST /api/invoice/{id}/items` - Adicionar item à nota fiscal
- `POST /api/invoice/{id}/process` - Iniciar processo de impressão

### Saga Pattern (Falha e Recuperação)

- `POST /api/saga/{id}/demonstrate` - Demonstra saga pattern com falha controlada
- `POST /api/saga/{id}/simulate-failure/{stepName}` - Simula falha em step específico
- `POST /api/saga/retry-failed` - Tenta recuperar steps falhados
- `POST /api/saga/{id}/compensate` - Compensa uma saga falhada
- `GET /api/saga/{id}/steps` - Obtém os steps de uma saga

### Exemplo de Uso

#### 1. Criar Nota Fiscal
```json
POST /api/invoice
{
  "items": [
    {
      "productId": 1,
      "quantity": 2,
      "unitPrice": 10.50
    }
  ]
}
```

#### 2. Adicionar Item
```json
POST /api/invoice/1/items
{
  "productId": 2,
  "quantity": 1,
  "unitPrice": 25.00
}
```

#### 3. Processar Nota Fiscal
```json
POST /api/invoice/1/process
```

## Status das Notas Fiscais

- **Aberta**: Nota criada, pode receber itens
- **Processando**: Em processo de validação com o estoque
- **Fechada**: Processada com sucesso
- **Falha**: Erro no processamento

## Configuração

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=InvoiceDb;Username=postgres;Password=postgres123;"
  },
  "InventoryService": {
    "BaseUrl": "http://localhost:8081"
  }
}
```

## Monitoramento

- **Swagger UI**: http://localhost:8080/swagger
- **PostgreSQL**: localhost:5432 (postgres/postgres123)

## Comunicação com Inventory

O serviço implementa:
- **Chamadas HTTP diretas** para o microsserviço de Inventory
- **Timeout**: 30 segundos para requisições HTTP
- **Validação síncrona** de produtos antes de adicionar à nota

## Funcionalidades Implementadas

### ✅ **Funcionalidades Básicas (Escopo Original)**
1. **Cadastro de produtos** - Validação com microsserviço de inventory
2. **Cadastro de notas fiscais** - Numeração única e status
3. **Adição de produtos à nota** - Múltiplos produtos por nota
4. **Impressão de nota** - Validação de saldo e baixa de inventory
5. **Feedback ao usuário** - Status e motivos de falha

### ✅ **Desafios Obrigatórios**
1. **Estrutura de microsserviços** - Separação entre invoice e inventory
2. **Conceitos ACID** - Transações distribuídas com padrão Saga
3. **Exemplo de falha e recuperação** - Sistema de Saga com compensação

## Estrutura do Projeto

```
├── Controllers/          # Controllers da API
│   ├── InvoiceController.cs
│   └── SagaController.cs
├── Data/                # Contexto do Entity Framework
│   └── InvoiceContext.cs
├── Models/              # Modelos de dados e DTOs
│   ├── Invoice.cs
│   ├── InvoiceItem.cs
│   ├── SagaModels.cs
│   └── DTOs/
├── Repositories/        # Repositórios
│   ├── IInvoiceRepository.cs
│   └── InvoiceRepository.cs
├── Services/            # Serviços de negócio
│   ├── IInvoiceService.cs
│   ├── InvoiceService.cs
│   ├── IInventoryService.cs
│   ├── InventoryService.cs
│   ├── ISagaService.cs
│   └── SagaService.cs
├── docker-compose.yml   # Configuração Docker
├── Dockerfile          # Imagem Docker
├── Program.cs          # Configuração da aplicação
├── README.md           # Documentação principal
```

