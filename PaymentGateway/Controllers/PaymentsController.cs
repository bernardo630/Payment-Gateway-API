using Microsoft.AspNetCore.Mvc;
using PaymentGateway.Models;
using PaymentGateway.Services;

namespace PaymentGateway.Controllers;

/// <summary>
/// Endpoints para processamento de pagamentos via Gateway Simulado.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ICardValidationService _cardValidation;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IPaymentService paymentService,
        ICardValidationService cardValidation,
        ILogger<PaymentsController> logger)
    {
        _paymentService = paymentService;
        _cardValidation = cardValidation;
        _logger = logger;
    }

    /// <summary>
    /// Processa uma requisição de pagamento com cartão de crédito.
    /// </summary>
    /// <remarks>
    /// Valida os dados do cartão (Algoritmo de Luhn + expiração), simula a comunicação
    /// assíncrona com o banco emissor e retorna o resultado da transação.
    ///
    /// **Cartões de Teste disponíveis:**
    ///
    /// | Número do Cartão   | Comportamento              |
    /// |--------------------|----------------------------|
    /// | 4532015112830366   | Aprovado (padrão)          |
    /// | 4000000000000002   | Recusado                   |
    /// | 4000000000009995   | Saldo Insuficiente         |
    /// | 4000000000009987   | Limite Excedido            |
    /// | 4000000000000119   | Erro de Processamento      |
    ///
    /// **Nota:** Todos os números acima passam na validação de Luhn.
    /// </remarks>
    /// <param name="request">Dados do pagamento.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <response code="200">Requisição processada. Verifique o campo `status` para saber se foi aprovada ou recusada.</response>
    /// <response code="400">Dados de entrada inválidos (falha de validação dos campos).</response>
    /// <response code="401">Chave de API ausente ou inválida.</response>
    /// <response code="500">Erro interno inesperado no servidor.</response>
    [HttpPost("charge")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Charge(
        [FromBody] PaymentRequest request,
        CancellationToken cancellationToken)
    {
        var correlationId = GetCorrelationId();

        _logger.LogInformation(
            "Recebida requisição de pagamento. OrderId: {OrderId}, CorrelationId: {CorrelationId}",
            request.OrderId, correlationId);

        try
        {
            var response = await _paymentService.ProcessPaymentAsync(request, correlationId, cancellationToken);
            return Ok(response);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Requisição cancelada pelo cliente. CorrelationId: {CorrelationId}", correlationId);
            return StatusCode(499, ApiErrorResponse.Create(499, "Requisição cancelada pelo cliente.", correlationId));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro inesperado ao processar pagamento. OrderId: {OrderId}, CorrelationId: {CorrelationId}",
                request.OrderId, correlationId);

            return StatusCode(500, ApiErrorResponse.Create(500,
                "Ocorreu um erro interno. Tente novamente ou contate o suporte.", correlationId));
        }
    }

    /// <summary>
    /// Realiza o estorno (total ou parcial) de uma transação aprovada.
    /// </summary>
    /// <param name="request">Dados do estorno.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <response code="200">Estorno processado com sucesso.</response>
    /// <response code="400">Dados inválidos ou regra de negócio violada (ex: estorno maior que o original).</response>
    /// <response code="401">Chave de API ausente ou inválida.</response>
    /// <response code="404">Transação original não encontrada.</response>
    /// <response code="500">Erro interno inesperado no servidor.</response>
    [HttpPost("refund")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Refund(
        [FromBody] RefundRequest request,
        CancellationToken cancellationToken)
    {
        var correlationId = GetCorrelationId();

        _logger.LogInformation(
            "Recebida requisição de estorno. TransactionId: {TransactionId}, CorrelationId: {CorrelationId}",
            request.TransactionId, correlationId);

        try
        {
            var response = await _paymentService.ProcessRefundAsync(request, correlationId, cancellationToken);
            return Ok(response);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(
                "Transação não encontrada para estorno. TransactionId: {TransactionId}, CorrelationId: {CorrelationId}",
                request.TransactionId, correlationId);

            return NotFound(ApiErrorResponse.Create(404, ex.Message, correlationId));
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(
                "Regra de negócio violada no estorno. Reason: {Reason}, CorrelationId: {CorrelationId}",
                ex.Message, correlationId);

            return BadRequest(ApiErrorResponse.Create(400, ex.Message, correlationId));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro inesperado ao processar estorno. TransactionId: {TransactionId}, CorrelationId: {CorrelationId}",
                request.TransactionId, correlationId);

            return StatusCode(500, ApiErrorResponse.Create(500,
                "Ocorreu um erro interno. Tente novamente ou contate o suporte.", correlationId));
        }
    }

    /// <summary>
    /// Consulta o status e detalhes de uma transação pelo ID.
    /// </summary>
    /// <param name="transactionId">ID da transação (ex: TXN-xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx).</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    /// <response code="200">Transação encontrada.</response>
    /// <response code="401">Chave de API ausente ou inválida.</response>
    /// <response code="404">Transação não encontrada.</response>
    [HttpGet("{transactionId}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransaction(
        [FromRoute] string transactionId,
        CancellationToken cancellationToken)
    {
        var correlationId = GetCorrelationId();

        var transaction = await _paymentService.GetTransactionAsync(transactionId, cancellationToken);

        if (transaction is null)
        {
            _logger.LogWarning(
                "Transação não encontrada. TransactionId: {TransactionId}, CorrelationId: {CorrelationId}",
                transactionId, correlationId);

            return NotFound(ApiErrorResponse.Create(404,
                $"Transação '{transactionId}' não encontrada.", correlationId));
        }

        return Ok(transaction);
    }

    /// <summary>
    /// Valida os dados de um cartão de crédito sem realizar cobrança (útil para tokenização).
    /// </summary>
    /// <param name="card">Dados do cartão a ser validado.</param>
    /// <response code="200">Resultado da validação do cartão.</response>
    /// <response code="400">Dados do cartão inválidos.</response>
    /// <response code="401">Chave de API ausente ou inválida.</response>
    [HttpPost("validate-card")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public IActionResult ValidateCard([FromBody] CardInfo card)
    {
        var correlationId = GetCorrelationId();
        var errors = _cardValidation.Validate(card);
        var brand = _cardValidation.DetectCardBrand(card.CardNumber);
        var luhnValid = _cardValidation.IsValidLuhn(card.CardNumber);

        if (errors.Count > 0)
        {
            return BadRequest(new
            {
                valid = false,
                brand,
                luhnValid,
                errors,
                maskedNumber = card.MaskedNumber,
            });
        }

        return Ok(new
        {
            valid = true,
            brand,
            luhnValid,
            maskedNumber = card.MaskedNumber,
            lastFour = card.LastFourDigits,
        });
    }

    // ─── Helper ──────────────────────────────────────────────────────────────

    private string GetCorrelationId()
    {
        if (HttpContext.Request.Headers.TryGetValue("X-Correlation-Id", out var correlationId)
            && !string.IsNullOrWhiteSpace(correlationId))
            return correlationId.ToString();

        return $"cor-{Guid.NewGuid():N}"[..12];
    }
}
