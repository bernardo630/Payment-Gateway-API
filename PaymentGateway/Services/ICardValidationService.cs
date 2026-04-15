using PaymentGateway.Models;

namespace PaymentGateway.Services;

/// <summary>
/// Serviço de validação de cartões de crédito.
/// </summary>
public interface ICardValidationService
{
    /// <summary>
    /// Valida o número do cartão usando o Algoritmo de Luhn.
    /// </summary>
    bool IsValidLuhn(string cardNumber);

    /// <summary>
    /// Verifica se o cartão não está expirado.
    /// </summary>
    bool IsNotExpired(int expiryMonth, int expiryYear);

    /// <summary>
    /// Detecta a bandeira do cartão com base no prefixo do número.
    /// </summary>
    string DetectCardBrand(string cardNumber);

    /// <summary>
    /// Executa todas as validações no cartão e retorna os erros encontrados.
    /// </summary>
    IReadOnlyList<string> Validate(CardInfo card);
}
