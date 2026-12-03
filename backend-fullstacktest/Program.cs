using System.Text.Json;
using System.Text.Json.Serialization;
using backend_fullstacktest.Data;
using backend_fullstacktest.Endpoints;
using backend_fullstacktest.Exceptions;
using backend_fullstacktest.Services;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<GainCalculator>();
builder.Services.AddSingleton<TaxCalculator>();
builder.Services.AddScoped<InvestmentService>();

builder.Services.Configure<JsonOptions>(options =>
{
    // Campos obrigatórios ausentes no JSON viram 400, em vez de assumir valores padrão (ex.: data 0001-01-01).
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.RespectNullableAnnotations = true;
    // Status como texto: "active" / "withdrawn".
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

// Erros de binding (JSON malformado, query inválida) sempre lançam BadHttpRequestException,
// para o ExceptionHandler responder com ProblemDetails também fora do ambiente de desenvolvimento.
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

// O frontend roda em outra origem: libera apenas as origens configuradas em Cors:AllowedOrigins.
// Location é exposto para o frontend conseguir ler o endereço do investimento criado.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Location")));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemDetailsExceptionHandler>();

var app = builder.Build();

// Cria o banco SQLite (se ainda não existir) ao subir a aplicação.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.UseExceptionHandler();

app.UseCors();

// Documentação publicada em todos os ambientes: /openapi/v1.json (documento) e /scalar/v1 (interface).
app.MapOpenApi();
app.MapScalarApiReference(options => options.WithTitle("Investments API"));

app.UseHttpsRedirection();

app.MapInvestmentEndpoints();

app.Run();
