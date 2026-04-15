using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PaymentGateway.Models;

/// <summary>
/// Informações do cartão de crédito para processamento do pagamento.
/// </summary>
public sealed class CardInfo
{
    /// <summary>
    /// Número do cartão (16 dígitos, sem espaços ou traços).
    /// </summary>
    /// <example>4532015112830366</example>
    [Required(ErrorMessage = "O número do cartão é obrigatório.")]
    [StringLength(19, MinimumLength = 13, ErrorMessage = "O número do cartão deve ter entre 13 e 19 dígitos.")]
    [RegularExpression(@"^\d{13,19}$", ErrorMessage = "O número do cartão deve conter apenas dígitos.")]
    public string CardNumber { get; init; } = string.Empty;

    /// <summary>
    /// Nome do titular do cartão como impresso no cartão.
    /// </summary>
    /// <example>JOAO DA SILVA</example>
    [Required(ErrorMessage = "O nome do titular é obrigatório.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome do titular deve ter entre 3 e 100 caracteres.")]
    public string HolderName { get; init; } = string.Empty;

    /// <summary>
    /// Mês de validade do cartão (1-12).
    /// </summary>
    /// <example>12</example>
    [Required(ErrorMessage = "O mês de validade é obrigatório.")]
    [Range(1, 12, ErrorMessage = "O mês de validade deve ser entre 1 e 12.")]
    public int ExpiryMonth { get; init; }

    /// <summary>
    /// Ano de validade do cartão (4 dígitos, ex: 2027).
    /// </summary>
    /// <example>2027</example>
    [Required(ErrorMessage = "O ano de validade é obrigatório.")]
    [Range(2024, 2040, ErrorMessage = "O ano de validade deve ser entre 2024 e 2040.")]
    public int ExpiryYear { get; init; }

    /// <summary>
    /// Código de segurança CVV (3 ou 4 dígitos).
    /// </summary>
    /// <example>123</example>
    [Required(ErrorMessage = "O CVV é obrigatório.")]
    [RegularExpression(@"^\d{3,4}$", ErrorMessage = "O CVV deve ter 3 ou 4 dígitos numéricos.")]
    public string Cvv { get; init; } = string.Empty;

    /// <summary>
    /// Retorna os últimos 4 dígitos do cartão para exibição segura.
    /// </summary>
    [JsonIgnore]
    public string LastFourDigits => CardNumber.Length >= 4
        ? CardNumber[^4..]
        : CardNumber;

    /// <summary>
    /// Retorna o número do cartão mascarado para logs (ex: ****-****-****-1234).
    /// </summary>
    [JsonIgnore]
    public string MaskedNumber => CardNumber.Length >= 4
        ? $"****-****-****-{LastFourDigits}"
        : "****";
}
