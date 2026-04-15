using PaymentGateway.Models;

namespace PaymentGateway.Services;

/// <summary>
/// Serviço principal de processamento de pagamentos.
/// </summary>
public interface IPaymentService
{
    /// <summary>
    /// Processa uma requisição de pagamento de forma assíncrona,
    /// simulando a latência de comunicação com um banco emissor.
    /// </summary>
    /// <param name="request">Dados do pagamento.</param>
    /// <param name="correlationId">ID de correlação para rastreamento.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <returns>Resposta com o resultado da transação.</returns>
    Task<PaymentResponse> ProcessPaymentAsync(
        PaymentRequest request,
        string correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Realiza o estorno (total ou parcial) de uma transação aprovada.
    /// </summary>
    Task<PaymentResponse> ProcessRefundAsync(
        RefundRequest request,
        string correlationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta o status de uma transação pelo ID.
    /// </summary>
    Task<PaymentResponse?> GetTransactionAsync(
        string transactionId,
        CancellationToken cancellationToken = default);
}
