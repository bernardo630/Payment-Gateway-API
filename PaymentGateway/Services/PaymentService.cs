using PaymentGateway.Models;

namespace PaymentGateway.Services;

/// <summary>
/// Processa pagamentos simulando latência bancária com async/await
/// e retorna resultados baseados em regras de negócio realistas.
/// </summary>
public sealed class PaymentService : IPaymentService
{
    // Armazenamento em memória para transações processadas nesta sessão
    private readonly Dictionary<string, PaymentResponse> _transactionStore = new();
    private readonly ICardValidationService _cardValidation;
    private readonly ILogger<PaymentService> _logger;
    private readonly Random _random = new();

    // Cartões de teste com comportamentos simulados específicos
    private static readonly Dictionary<string, TransactionStatus> _testCardBehaviors = new()
    {
        ["4000000000000002"] = TransactionStatus.Declined,
        ["4000000000009995"] = TransactionStatus.InsufficientFunds,
        ["4000000000009987"] = TransactionStatus.LimitExceeded,
        ["4000000000000069"] = TransactionStatus.ExpiredCard,
        ["4000000000000119"] = TransactionStatus.ProcessingError,
    };

    public PaymentService(ICardValidationService cardValidation, ILogger<PaymentService> logger)
    {
        _cardValidation = cardValidation;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PaymentResponse> ProcessPaymentAsync(
        PaymentRequest request,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var transactionId = $"TXN-{Guid.NewGuid()}";
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        _logger.LogInformation(
            "Iniciando processamento de pagamento. TransactionId: {TransactionId}, OrderId: {OrderId}, " +
            "Amount: {Amount} {Currency}, Card: {MaskedCard}, CorrelationId: {CorrelationId}",
            transactionId, request.OrderId, request.AmountInCents, request.Currency,
            request.Card.MaskedNumber, correlationId);

        // Etapa 1: Validação do cartão
        var validationErrors = _cardValidation.Validate(request.Card);
        if (validationErrors.Count > 0)
        {
            _logger.LogWarning(
                "Validação do cartão falhou. TransactionId: {TransactionId}, Errors: {Errors}, CorrelationId: {CorrelationId}",
                transactionId, string.Join("; ", validationErrors), correlationId);

            var failedResponse = BuildResponse(transactionId, request, TransactionStatus.InvalidCard,
                "Dados do cartão inválidos.", stopwatch.ElapsedMilliseconds);
            StoreTransaction(failedResponse);
            return failedResponse;
        }

        var cardBrand = _cardValidation.DetectCardBrand(request.Card.CardNumber);
        _logger.LogInformation(
            "Cartão validado. Brand: {CardBrand}, TransactionId: {TransactionId}, CorrelationId: {CorrelationId}",
            cardBrand, transactionId, correlationId);

        // Etapa 2: Simular latência do banco emissor (entre 300ms e 1500ms)
        var bankLatencyMs = _random.Next(300, 1500);
        _logger.LogDebug(
            "Aguardando resposta do banco emissor. LatencyMs: {LatencyMs}, TransactionId: {TransactionId}",
            bankLatencyMs, transactionId);

        await Task.Delay(bankLatencyMs, cancellationToken);

        // Etapa 3: Determinar resultado (cartões de teste ou aleatoriedade simulada)
        var status = DetermineTransactionStatus(request.Card.CardNumber, request.AmountInCents);

        stopwatch.Stop();

        var response = BuildResponse(transactionId, request, status,
            GetStatusMessage(status), stopwatch.ElapsedMilliseconds,
            status == TransactionStatus.Approved ? $"AUTH-{_random.Next(100000, 999999)}" : null);

        StoreTransaction(response);

        if (status == TransactionStatus.Approved)
        {
            _logger.LogInformation(
                "Pagamento APROVADO. TransactionId: {TransactionId}, OrderId: {OrderId}, " +
                "Amount: {Amount} {Currency}, AuthCode: {AuthCode}, ElapsedMs: {ElapsedMs}, CorrelationId: {CorrelationId}",
                transactionId, request.OrderId, request.AmountInCents, request.Currency,
                response.AuthorizationCode, stopwatch.ElapsedMilliseconds, correlationId);
        }
        else
        {
            _logger.LogWarning(
                "Pagamento RECUSADO. TransactionId: {TransactionId}, OrderId: {OrderId}, " +
                "Status: {Status}, Message: {Message}, ElapsedMs: {ElapsedMs}, CorrelationId: {CorrelationId}",
                transactionId, request.OrderId, status, response.Message,
                stopwatch.ElapsedMilliseconds, correlationId);
        }

        return response;
    }

    /// <inheritdoc />
    public async Task<PaymentResponse> ProcessRefundAsync(
        RefundRequest request,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Iniciando estorno. TransactionId: {TransactionId}, Amount: {Amount}, CorrelationId: {CorrelationId}",
            request.TransactionId, request.AmountInCents, correlationId);

        if (!_transactionStore.TryGetValue(request.TransactionId, out var original))
        {
            _logger.LogWarning(
                "Transação não encontrada para estorno. TransactionId: {TransactionId}, CorrelationId: {CorrelationId}",
                request.TransactionId, correlationId);

            throw new KeyNotFoundException($"Transação '{request.TransactionId}' não encontrada.");
        }

        if (!original.IsApproved)
        {
            _logger.LogWarning(
                "Tentativa de estorno em transação não aprovada. TransactionId: {TransactionId}, Status: {Status}",
                request.TransactionId, original.Status);

            throw new InvalidOperationException("Somente transações aprovadas podem ser estornadas.");
        }

        var refundAmount = request.AmountInCents ?? original.AmountInCents;
        if (refundAmount > original.AmountInCents)
            throw new InvalidOperationException("O valor do estorno não pode superar o valor original da transação.");

        // Simular latência do estorno
        await Task.Delay(_random.Next(200, 800), cancellationToken);

        var refundId = $"REF-{Guid.NewGuid()}";
        var refundResponse = new PaymentResponse
        {
            TransactionId = refundId,
            OrderId = original.OrderId,
            Status = TransactionStatus.Approved,
            Message = $"Estorno de {original.Currency} {refundAmount / 100.0m:F2} processado com sucesso.",
            AmountInCents = refundAmount,
            Currency = original.Currency,
            CardLastFour = original.CardLastFour,
            AuthorizationCode = $"REF-AUTH-{_random.Next(100000, 999999)}",
            ProcessedAt = DateTimeOffset.UtcNow,
            BankResponseTimeMs = _random.Next(200, 800),
        };

        StoreTransaction(refundResponse);

        _logger.LogInformation(
            "Estorno processado com sucesso. RefundId: {RefundId}, OriginalTxn: {OriginalTxn}, " +
            "Amount: {Amount}, CorrelationId: {CorrelationId}",
            refundId, request.TransactionId, refundAmount, correlationId);

        return refundResponse;
    }

    /// <inheritdoc />
    public Task<PaymentResponse?> GetTransactionAsync(string transactionId, CancellationToken cancellationToken = default)
    {
        _transactionStore.TryGetValue(transactionId, out var response);
        return Task.FromResult(response);
    }

    // ─── Métodos privados ─────────────────────────────────────────────────────

    private TransactionStatus DetermineTransactionStatus(string cardNumber, long amountInCents)
    {
        // Verifica cartões de teste com comportamento fixo
        if (_testCardBehaviors.TryGetValue(cardNumber, out var testStatus))
            return testStatus;

        // Transações acima de R$ 5.000 têm 20% de chance de serem recusadas por limite
        if (amountInCents > 500_000 && _random.Next(100) < 20)
            return TransactionStatus.LimitExceeded;

        // 5% de chance de recusa aleatória (simula comportamento real)
        if (_random.Next(100) < 5)
            return TransactionStatus.Declined;

        // 95% de aprovação
        return TransactionStatus.Approved;
    }

    private static string GetStatusMessage(TransactionStatus status) => status switch
    {
        TransactionStatus.Approved          => "Pagamento aprovado com sucesso.",
        TransactionStatus.Declined          => "Transação recusada pelo banco emissor.",
        TransactionStatus.InsufficientFunds => "Saldo insuficiente no cartão.",
        TransactionStatus.InvalidCard       => "Dados do cartão inválidos.",
        TransactionStatus.ExpiredCard       => "Cartão expirado.",
        TransactionStatus.ProcessingError   => "Erro interno no processamento. Tente novamente.",
        TransactionStatus.DuplicateTransaction => "Transação duplicada detectada.",
        TransactionStatus.LimitExceeded     => "Transação acima do limite do cartão.",
        _                                   => "Status desconhecido.",
    };

    private static PaymentResponse BuildResponse(
        string transactionId,
        PaymentRequest request,
        TransactionStatus status,
        string message,
        long elapsedMs,
        string? authCode = null)
        => new()
        {
            TransactionId = transactionId,
            OrderId = request.OrderId,
            Status = status,
            Message = message,
            AmountInCents = request.AmountInCents,
            Currency = request.Currency,
            CardLastFour = request.Card.LastFourDigits,
            AuthorizationCode = authCode,
            ProcessedAt = DateTimeOffset.UtcNow,
            BankResponseTimeMs = (int)elapsedMs,
        };

    private void StoreTransaction(PaymentResponse response)
        => _transactionStore[response.TransactionId] = response;
}
