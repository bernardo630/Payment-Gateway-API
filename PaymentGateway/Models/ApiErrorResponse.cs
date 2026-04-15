namespace PaymentGateway.Models;

/// <summary>
/// Resposta padronizada para erros da API.
/// </summary>
public sealed class ApiErrorResponse
{
    /// <summary>
    /// Código HTTP do erro.
    /// </summary>
    /// <example>400</example>
    public int StatusCode { get; init; }

    /// <summary>
    /// Mensagem de erro principal.
    /// </summary>
    /// <example>Dados de pagamento inválidos.</example>
    public string Error { get; init; } = string.Empty;

    /// <summary>
    /// Lista de detalhes de validação (quando aplicável).
    /// </summary>
    public IReadOnlyList<string>? Details { get; init; }

    /// <summary>
    /// ID de correlação para rastreamento nos logs.
    /// </summary>
    /// <example>cor-7f3a2b1c</example>
    public string CorrelationId { get; init; } = string.Empty;

    /// <summary>
    /// Timestamp do erro em UTC.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    public static ApiErrorResponse Create(int statusCode, string error, string correlationId, IReadOnlyList<string>? details = null)
        => new()
        {
            StatusCode = statusCode,
            Error = error,
            CorrelationId = correlationId,
            Details = details,
        };
}
