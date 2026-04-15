using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Models;

/// <summary>
/// Requisição de estorno de uma transação previamente aprovada.
/// </summary>
public sealed class RefundRequest
{
    /// <summary>
    /// ID da transação original a ser estornada.
    /// </summary>
    /// <example>TXN-a3f2b1c4-8e9d-4f7a-b2c3-1d4e5f6a7b8c</example>
    [Required(ErrorMessage = "O ID da transação é obrigatório.")]
    public string TransactionId { get; init; } = string.Empty;

    /// <summary>
    /// Valor do estorno em centavos (deve ser menor ou igual ao valor original).
    /// Omitir para estorno total.
    /// </summary>
    /// <example>500</example>
    [Range(1, 99_999_999, ErrorMessage = "O valor de estorno deve ser positivo.")]
    public long? AmountInCents { get; init; }

    /// <summary>
    /// Motivo do estorno.
    /// </summary>
    /// <example>Produto não entregue</example>
    [StringLength(255, ErrorMessage = "O motivo não pode ultrapassar 255 caracteres.")]
    public string? Reason { get; init; }
}
