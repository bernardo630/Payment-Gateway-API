using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Models;

/// <summary>
/// Requisição de processamento de pagamento.
/// </summary>
public sealed class PaymentRequest
{
    /// <summary>
    /// Identificador único do pedido no sistema do comerciante.
    /// </summary>
    /// <example>ORD-20260415-001</example>
    [Required(ErrorMessage = "O ID do pedido é obrigatório.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "O ID do pedido deve ter entre 1 e 100 caracteres.")]
    public string OrderId { get; init; } = string.Empty;

    /// <summary>
    /// Valor total da transação em centavos (ex: 1990 = R$ 19,90).
    /// </summary>
    /// <example>1990</example>
    [Required(ErrorMessage = "O valor da transação é obrigatório.")]
    [Range(1, 99_999_999, ErrorMessage = "O valor deve ser entre R$ 0,01 e R$ 999.999,99.")]
    public long AmountInCents { get; init; }

    /// <summary>
    /// Código da moeda no formato ISO 4217.
    /// </summary>
    /// <example>BRL</example>
    [Required(ErrorMessage = "A moeda é obrigatória.")]
    [RegularExpression(@"^[A-Z]{3}$", ErrorMessage = "A moeda deve estar no formato ISO 4217 (ex: BRL, USD).")]
    public string Currency { get; init; } = "BRL";

    /// <summary>
    /// Descrição ou motivo do pagamento.
    /// </summary>
    /// <example>Compra de produto #12345</example>
    [StringLength(255, ErrorMessage = "A descrição não pode ultrapassar 255 caracteres.")]
    public string? Description { get; init; }

    /// <summary>
    /// Informações do cartão de crédito.
    /// </summary>
    [Required(ErrorMessage = "As informações do cartão são obrigatórias.")]
    public CardInfo Card { get; init; } = new();

    /// <summary>
    /// Valor formatado para exibição (ex: R$ 19,90).
    /// </summary>
    public string FormattedAmount => $"{Currency} {AmountInCents / 100.0m:F2}";
}
