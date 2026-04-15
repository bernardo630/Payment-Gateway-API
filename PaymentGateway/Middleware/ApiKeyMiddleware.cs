using PaymentGateway.Models;
using System.Text.Json;

namespace PaymentGateway.Middleware;

/// <summary>
/// Middleware de autenticação via API Key.
/// Intercepta todas as requisições à API e valida a chave no header 'X-Api-Key'.
/// </summary>
public sealed class ApiKeyMiddleware
{
    private const string ApiKeyHeaderName = "X-Api-Key";
    private const string ApiKeySettingsKey = "ApiKey:ValidKeys";

    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ApiKeyMiddleware> _logger;

    public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration, ILogger<ApiKeyMiddleware> logger)
    {
        _next = next;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Permite acesso livre ao Swagger e Health Check
        var path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        // Verifica se o header X-Api-Key está presente
        if (!context.Request.Headers.TryGetValue(ApiKeyHeaderName, out var providedKey)
            || string.IsNullOrWhiteSpace(providedKey))
        {
            _logger.LogWarning(
                "Requisição sem API Key. Path: {Path}, IP: {IP}",
                path, context.Connection.RemoteIpAddress);

            await WriteUnauthorizedResponse(context, "Header 'X-Api-Key' ausente ou vazio.");
            return;
        }

        // Valida a chave contra as chaves configuradas
        var validKeys = _configuration.GetSection(ApiKeySettingsKey).Get<string[]>() ?? [];
        if (!validKeys.Contains(providedKey.ToString(), StringComparer.Ordinal))
        {
            _logger.LogWarning(
                "API Key inválida. Path: {Path}, IP: {IP}, ProvidedKey: {Key}",
                path, context.Connection.RemoteIpAddress, MaskApiKey(providedKey!));

            await WriteUnauthorizedResponse(context, "API Key inválida ou expirada.");
            return;
        }

        _logger.LogDebug("API Key validada com sucesso. Path: {Path}", path);
        await _next(context);
    }

    private static async Task WriteUnauthorizedResponse(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";

        var correlationId = context.Request.Headers.TryGetValue("X-Correlation-Id", out var cid)
            ? cid.ToString()
            : $"cor-{Guid.NewGuid():N}";

        var error = ApiErrorResponse.Create(401, message, correlationId);
        await context.Response.WriteAsync(JsonSerializer.Serialize(error, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        }));
    }

    private static string MaskApiKey(string key) =>
        key.Length > 8 ? $"{key[..4]}****{key[^4..]}" : "****";
}
