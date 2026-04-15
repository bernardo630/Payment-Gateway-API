# Payment Gateway API

API REST de Gateway de Pagamento Simulado construída com **ASP.NET Core 8**, focada em boas práticas de arquitetura, integridade de dados e observabilidade.

## Sobre o Projeto

Simula o fluxo real de um gateway de pagamento: recebe requisições de compra, valida cartões de crédito usando o **Algoritmo de Luhn**, comunica-se de forma assíncrona com um "banco emissor" simulado e retorna o resultado da transação com logs estruturados rastreáveis.

Construído como projeto de estudo e portfólio para demonstrar:

- Validação de dados com algoritmos reais (Luhn)
- Programação assíncrona com `async/await`
- Logs estruturados de produção com Serilog
- Documentação de API profissional com Swagger/OpenAPI
- Arquitetura em camadas com injeção de dependência

---

## Tecnologias

| Tecnologia | Versão | Uso |
|---|---|---|
| ASP.NET Core | 8.0 | Framework principal |
| Serilog | 10.x | Logs estruturados (console + arquivo) |
| Swashbuckle (Swagger) | 6.9 | Documentação OpenAPI |
| .NET | 8.0 | Runtime |

---

## Funcionalidades

- **Processar cobrança** — valida o cartão e simula resposta bancária assíncrona
- **Estorno total ou parcial** — reverte uma transação aprovada
- **Consultar transação** — busca status pelo ID da transação
- **Validar cartão** — verifica número sem realizar cobrança (útil para tokenização)
- **Autenticação por API Key** — middleware que protege todos os endpoints
- **Logs estruturados** — rastreamento por `TransactionId`, `CorrelationId` e cartão mascarado
- **Documentação interativa** — Swagger UI disponível em `/swagger`

---

## Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

---

## Como Executar

```bash
# Clone o repositório
git clone https://github.com/seu-usuario/payment-gateway.git
cd payment-gateway/PaymentGateway

# Restaure as dependências
dotnet restore

# Execute
dotnet run
```

A API estará disponível em `http://localhost:5000`.  
Acesse a documentação interativa em `http://localhost:5000/swagger`.

---

## Autenticação

Todas as requisições (exceto `/swagger` e `/health`) exigem o header:

```
X-Api-Key: sk-test-paygateway-dev-key-2026
```

As chaves válidas são configuradas em `appsettings.json`:

```json
"ApiKey": {
  "ValidKeys": [
    "sk-test-paygateway-dev-key-2026",
    "sk-live-paygateway-prod-key-2026"
  ]
}
```

---

## Endpoints

| Método | Rota | Descrição |
|---|---|---|
| `POST` | `/api/v1/payments/charge` | Processa uma cobrança |
| `POST` | `/api/v1/payments/refund` | Realiza estorno |
| `GET` | `/api/v1/payments/{transactionId}` | Consulta transação |
| `POST` | `/api/v1/payments/validate-card` | Valida cartão sem cobrar |
| `GET` | `/health` | Health check |

### Exemplo — Processar cobrança

**Request:**
```http
POST /api/v1/payments/charge
X-Api-Key: sk-test-paygateway-dev-key-2026
Content-Type: application/json

{
  "orderId": "ORD-20260415-001",
  "amountInCents": 9990,
  "currency": "BRL",
  "description": "Compra de produto #123",
  "card": {
    "cardNumber": "4532015112830366",
    "holderName": "JOAO DA SILVA",
    "expiryMonth": 12,
    "expiryYear": 2027,
    "cvv": "123"
  }
}
```

**Response `200 OK`:**
```json
{
  "transactionId": "TXN-a3f2b1c4-8e9d-4f7a-b2c3-1d4e5f6a7b8c",
  "orderId": "ORD-20260415-001",
  "status": "Approved",
  "message": "Pagamento aprovado com sucesso.",
  "amountInCents": 9990,
  "currency": "BRL",
  "cardLastFour": "0366",
  "authorizationCode": "AUTH-482910",
  "processedAt": "2026-04-15T14:32:00Z",
  "bankResponseTimeMs": 842,
  "isApproved": true
}
```

---

## Cartões de Teste

Todos os números abaixo são válidos no Algoritmo de Luhn. Use-os para simular cenários específicos:

| Número do Cartão | Comportamento |
|---|---|
| `4532015112830366` | Aprovado |
| `4000000000000002` | Recusado pelo banco |
| `4000000000009995` | Saldo insuficiente |
| `4000000000009987` | Limite excedido |
| `4000000000000119` | Erro de processamento |

Para qualquer outro número de cartão válido no Luhn: **95% de chance de aprovação**, 5% de recusa aleatória (simula comportamento real).

---

## Algoritmo de Luhn

O [Algoritmo de Luhn](https://en.wikipedia.org/wiki/Luhn_algorithm) (mod 10) é o padrão da indústria para validar números de cartão de crédito. A implementação está em [`Services/CardValidationService.cs`](Services/CardValidationService.cs):

```
Dado o número: 4532015112830366

1. Percorra da direita para a esquerda
2. A cada segundo dígito, dobre o valor
3. Se o dobro > 9, subtraia 9
4. Some todos os dígitos
5. Se total % 10 == 0 → cartão válido
```

O serviço também detecta a **bandeira do cartão** (Visa, Mastercard, Amex, Elo, Hipercard, Discover) com base nos prefixos do número.

---

## Logs Estruturados

O Serilog gera logs em dois destinos:

- **Console** — formato legível para desenvolvimento
- **Arquivo** — `logs/paymentgateway-YYYYMMDD.log`, rotacionado diariamente, retido por 7 dias

Campos rastreados em cada transação:

```
[14:32:01 INF] Pagamento APROVADO.
  TransactionId=TXN-a3f2b1c4 OrderId=ORD-001
  Amount=9990 Currency=BRL AuthCode=AUTH-482910
  Card=****-****-****-0366 ElapsedMs=842
  CorrelationId=cor-7f3a2b1c
```

Para rastrear uma requisição nos logs, envie o header:
```
X-Correlation-Id: meu-id-customizado
```

---

## Códigos de Status HTTP

| Código | Significado |
|---|---|
| `200 OK` | Requisição processada (verifique o campo `status` para saber se aprovada ou recusada) |
| `400 Bad Request` | Dados inválidos ou regra de negócio violada |
| `401 Unauthorized` | API Key ausente ou inválida |
| `404 Not Found` | Transação não encontrada |
| `500 Internal Server Error` | Erro inesperado no servidor |

---

## Estrutura do Projeto

```
PaymentGateway/
├── Controllers/
│   └── PaymentsController.cs     — Endpoints e mapeamento HTTP
├── Middleware/
│   └── ApiKeyMiddleware.cs       — Autenticação por API Key
├── Models/
│   ├── CardInfo.cs               — Dados do cartão + mascaramento seguro
│   ├── PaymentRequest.cs         — Requisição de cobrança
│   ├── PaymentResponse.cs        — Resposta da transação
│   ├── RefundRequest.cs          — Requisição de estorno
│   ├── TransactionStatus.cs      — Enum de status (8 estados)
│   └── ApiErrorResponse.cs       — Envelope de erro padronizado
├── Services/
│   ├── ICardValidationService.cs
│   ├── CardValidationService.cs  — Luhn + detecção de bandeira
│   ├── IPaymentService.cs
│   └── PaymentService.cs         — Processamento async + latência simulada
├── appsettings.json              — Serilog + API Keys
├── appsettings.Development.json
└── Program.cs                    — Configuração da aplicação
```

---

## Licença

MIT License — sinta-se livre para usar, modificar e distribuir.
