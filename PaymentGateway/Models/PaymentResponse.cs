using System.Text.Json.Serialization;

namespace PaymentGateway.Models;

/// <summary>
/// Resposta do processamento de um pagamento.
/// </summary>
public sealed class PaymentResponse
{
    /// <summary>
    /// Identificador único da transação gerado pelo gateway.
    /// </summary>
    /// <example>TXN-a3f2b1c4-8e9d-4f7a-b2c3-1d4e5f6a7b8c</example>
    public string TransactionId { get; init; } = string.Empty;

    /// <summary>
    /// ID do pedido original informado pelo comerciante.
    /// </summary>
    /// <example>ORD-20260415-001</example>
    public string OrderId { get; init; } = string.Empty;

    /// <summary>
    /// Status da transação.
    /// </summary>
    /// <example>Approved</example>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TransactionStatus Status { get; init; }

    /// <summary>
    /// Mensagem descritiva sobre o resultado da transação.
    /// </summary>
    /// <example>Pagamento aprovado com sucesso.</example>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Valor processado em centavos.
    /// </summary>
    /// <example>1990</example>
    public long AmountInCents { get; init; }

    /// <summary>
    /// Código da moeda da transação.
    /// </summary>
    /// <example>BRL</example>
    public string Currency { get; init; } = string.Empty;

    /// <summary>
    /// Últimos 4 dígitos do cartão utilizado.
    /// </summary>
    /// <example>0366</example>
    public string CardLastFour { get; init; } = string.Empty;

    /// <summary>
    /// Código de autorização gerado pelo banco (presente apenas em transações aprovadas).
    /// </summary>
    /// <example>AUTH-789456</example>
    public string? AuthorizationCode { get; init; }

    /// <summary>
    /// Data e hora UTC do processamento da transação.
    /// </summary>
    public DateTimeOffset ProcessedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Tempo de resposta simulado do banco em milissegundos.
    /// </summary>
    public int BankResponseTimeMs { get; init; }

    /// <summary>
    /// Indica se a transação foi aprovada.
    /// </summary>
    public bool IsApproved => Status == TransactionStatus.Approved;
}
