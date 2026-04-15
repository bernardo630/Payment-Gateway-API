namespace PaymentGateway.Models;

/// <summary>
/// Status possíveis de uma transação de pagamento.
/// </summary>
public enum TransactionStatus
{
    /// <summary>Pagamento aprovado com sucesso.</summary>
    Approved = 1,

    /// <summary>Pagamento recusado pelo banco emissor.</summary>
    Declined = 2,

    /// <summary>Pagamento recusado por fundos insuficientes.</summary>
    InsufficientFunds = 3,

    /// <summary>Cartão inválido ou com dados incorretos.</summary>
    InvalidCard = 4,

    /// <summary>Cartão expirado.</summary>
    ExpiredCard = 5,

    /// <summary>Erro interno no processamento.</summary>
    ProcessingError = 6,

    /// <summary>Transação duplicada detectada.</summary>
    DuplicateTransaction = 7,

    /// <summary>Transação acima do limite do cartão.</summary>
    LimitExceeded = 8,
}
