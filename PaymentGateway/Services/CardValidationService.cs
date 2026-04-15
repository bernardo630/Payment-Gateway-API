using PaymentGateway.Models;

namespace PaymentGateway.Services;

/// <summary>
/// Implementa validações de cartão de crédito, incluindo o Algoritmo de Luhn.
/// </summary>
public sealed class CardValidationService : ICardValidationService
{
    /// <inheritdoc />
    /// <remarks>
    /// O Algoritmo de Luhn (ou "mod 10") é um checksum simples usado para validar
    /// números de cartões de crédito. Funciona da seguinte forma:
    /// 1. Começando pelo penúltimo dígito, dobre o valor de cada segundo dígito da direita.
    /// 2. Se o dobro for maior que 9, subtraia 9.
    /// 3. Some todos os dígitos (os dobrados e os não dobrados).
    /// 4. Se o total for múltiplo de 10, o número é válido.
    /// </remarks>
    public bool IsValidLuhn(string cardNumber)
    {
        if (string.IsNullOrWhiteSpace(cardNumber))
            return false;

        var digits = cardNumber.Where(char.IsDigit).ToArray();
        if (digits.Length < 13)
            return false;

        var sum = 0;
        var isDoubled = false;

        // Percorre os dígitos da direita para a esquerda
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var digit = digits[i] - '0';

            if (isDoubled)
            {
                digit *= 2;
                // Se o dobro ultrapassar 9, subtraímos 9 (equivalente a somar os dígitos do resultado)
                if (digit > 9)
                    digit -= 9;
            }

            sum += digit;
            isDoubled = !isDoubled;
        }

        // Válido se a soma for múltiplo de 10
        return sum % 10 == 0;
    }

    /// <inheritdoc />
    public bool IsNotExpired(int expiryMonth, int expiryYear)
    {
        var now = DateTime.UtcNow;
        var expiryDate = new DateTime(expiryYear, expiryMonth, 1).AddMonths(1).AddDays(-1);
        return expiryDate >= now.Date;
    }

    /// <inheritdoc />
    public string DetectCardBrand(string cardNumber)
    {
        if (string.IsNullOrWhiteSpace(cardNumber)) return "Unknown";

        var number = cardNumber.Replace(" ", "").Replace("-", "");

        return number switch
        {
            // Visa: começa com 4
            _ when number.StartsWith("4") => "Visa",

            // Mastercard: começa com 51-55 ou 2221-2720
            _ when (number.Length >= 2 && int.TryParse(number[..2], out var mc2) && mc2 >= 51 && mc2 <= 55) => "Mastercard",
            _ when (number.Length >= 4 && int.TryParse(number[..4], out var mc4) && mc4 >= 2221 && mc4 <= 2720) => "Mastercard",

            // Amex: começa com 34 ou 37
            _ when number.StartsWith("34") || number.StartsWith("37") => "Amex",

            // Discover: começa com 6011, 622126-622925, 644-649, 65
            _ when number.StartsWith("6011") || number.StartsWith("65") => "Discover",

            // Elo (Brasil): prefixos específicos
            _ when number.StartsWith("4011") || number.StartsWith("4312") || number.StartsWith("4389") => "Elo",
            _ when number.StartsWith("6363") => "Elo",

            // Hipercard (Brasil)
            _ when number.StartsWith("606282") => "Hipercard",

            _ => "Unknown"
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Validate(CardInfo card)
    {
        var errors = new List<string>();

        if (!IsValidLuhn(card.CardNumber))
            errors.Add("Número do cartão inválido (falhou na verificação do Algoritmo de Luhn).");

        if (!IsNotExpired(card.ExpiryMonth, card.ExpiryYear))
            errors.Add($"Cartão expirado (validade: {card.ExpiryMonth:D2}/{card.ExpiryYear}).");

        if (string.IsNullOrWhiteSpace(card.HolderName) || card.HolderName.Trim().Length < 3)
            errors.Add("Nome do titular inválido.");

        return errors.AsReadOnly();
    }
}
