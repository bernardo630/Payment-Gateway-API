using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.OpenApi.Models;
using PaymentGateway.Middleware;
using PaymentGateway.Services;
using Serilog;

// ─── Bootstrap do Serilog (antes de tudo para capturar erros de startup) ────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    Log.Information("Iniciando Payment Gateway API...");

    var builder = WebApplication.CreateBuilder(args);

    // ─── Serilog ────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((context, services, configuration) =>
        configuration.ReadFrom.Configuration(context.Configuration)
                     .ReadFrom.Services(services)
                     .Enrich.FromLogContext());

    // ─── Controllers ────────────────────────────────────────────────────────
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        });

    // ─── Serviços de Negócio ─────────────────────────────────────────────────
    builder.Services.AddSingleton<ICardValidationService, CardValidationService>();
    builder.Services.AddSingleton<IPaymentService, PaymentService>();

    // ─── Health Check ────────────────────────────────────────────────────────
    builder.Services.AddHealthChecks();

    // ─── Swagger / OpenAPI ───────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Payment Gateway API",
            Version = "v1",
            Description = """
                ## Gateway de Pagamento Simulado

                API REST para processamento de pagamentos com cartão de crédito.

                ### Funcionalidades
                - Processamento de cobranças com validação de cartão (Algoritmo de Luhn)
                - Simulação de latência bancária assíncrona
                - Estorno total e parcial de transações
                - Consulta de status de transações
                - Validação de cartão sem cobrança (tokenização)

                ### Autenticação
                Todas as requisições (exceto `/health` e `/swagger`) requerem o header:
                ```
                X-Api-Key: sk-test-paygateway-dev-key-2026
                ```

                ### Rastreabilidade
                Envie o header `X-Correlation-Id` para facilitar o rastreamento nos logs.

                ### Cartões de Teste
                | Número            | Comportamento            |
                |-------------------|--------------------------|
                | 4532015112830366  | Aprovado                 |
                | 4000000000000002  | Recusado                 |
                | 4000000000009995  | Saldo Insuficiente       |
                | 4000000000009987  | Limite Excedido          |
                | 4000000000000119  | Erro de Processamento    |
                """,
            Contact = new OpenApiContact
            {
                Name = "Time de Desenvolvimento",
                Email = "dev@paygateway.com.br",
            },
            License = new OpenApiLicense
            {
                Name = "MIT",
            },
        });

        // Segurança via API Key
        options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = "X-Api-Key",
            Description = "Chave de API para autenticação. Use `sk-test-paygateway-dev-key-2026` para testes.",
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "ApiKey",
                    },
                },
                Array.Empty<string>()
            },
        });

        // Inclui comentários XML para documentação rica
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            options.IncludeXmlComments(xmlPath);

        options.EnableAnnotations();
        options.UseInlineDefinitionsForEnums();
    });

    // ─── CORS (configuração simples para desenvolvimento) ──────────────────
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("DevelopmentPolicy", policy =>
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
    });

    var app = builder.Build();

    // ─── Pipeline de Middlewares ─────────────────────────────────────────────

    // Log estruturado de cada request HTTP
    app.UseSerilogRequestLogging(opts =>
    {
        opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondeu {StatusCode} em {Elapsed:0.0000} ms";
        opts.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
            if (httpContext.Request.Headers.TryGetValue("X-Correlation-Id", out var correlationId))
                diagnosticContext.Set("CorrelationId", correlationId.ToString());
        };
    });

    // Swagger (disponível em todos os ambientes para facilitar testes)
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Payment Gateway API v1");
        c.RoutePrefix = "swagger";
        c.DocumentTitle = "Payment Gateway API";
        c.DefaultModelsExpandDepth(2);
        c.DisplayRequestDuration();
        c.EnableFilter();
        c.EnableDeepLinking();
    });

    app.UseHttpsRedirection();
    app.UseCors("DevelopmentPolicy");

    // Autenticação via API Key (antes dos controllers)
    app.UseMiddleware<ApiKeyMiddleware>();

    app.MapControllers();
    app.MapHealthChecks("/health");

    // Redireciona raiz para o Swagger
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

    Log.Information("Payment Gateway API iniciada. Swagger disponível em /swagger");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Falha fatal ao iniciar o Payment Gateway API.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
