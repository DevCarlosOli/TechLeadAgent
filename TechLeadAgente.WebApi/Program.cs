using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Embeddings;
using Scalar.AspNetCore;
using TechLeadAgente.Application.UseCases;
using TechLeadAgente.Domain.Entities;
using TechLeadAgente.Domain.Repositories;
using TechLeadAgente.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

// 1. CONFIGURAÇÃO DA INFRAESTRUTURA (BANCO DE DADOS)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string não configurada.");

builder.Services.AddScoped<IChatRepository>(sp => new ChatRepository(connectionString));
builder.Services.AddScoped<IMemoriaAgenteRepository>(sp => new MemoriaAgenteRepository(connectionString));

// 2. CONFIGURAÇÃO DO SEMANTIC KERNEL (ORQUESTRADOR DE IA)
var sessaoOllama = builder.Configuration.GetSection("Ollama");
var endpoint = sessaoOllama["Endpoint"] ?? "http://localhost:11434/v1";
var modelId = sessaoOllama["ModelId"] ?? "qwen2.5-coder:7b";

builder.Services.AddTransient<Kernel>(sp => {
    var kernelBuilder = Kernel.CreateBuilder();

    // Configuramos o HttpClient do Chat apontando para a URL do Ollama
    var chatHttpClient = new HttpClient { BaseAddress = new Uri("http://localhost:11434/v1"), Timeout = TimeSpan.FromMinutes(5) };

    // Configuramos o HttpClient do Embedding apontando para a URL do Ollama
    var embeddingHttpClient = new HttpClient { BaseAddress = new Uri("http://localhost:11434/v1"), Timeout = TimeSpan.FromMinutes(5) };

    // 1. Serviço de Chat (Qwen)
    kernelBuilder.AddOpenAIChatCompletion(
        modelId: "qwen2.5-coder:1.5b",
        apiKey: "ollama-local-no-key-needed",
        httpClient: chatHttpClient
    );

    // 2. NOVO: Serviço de Geração de Vetores (Nomic Embeddings)
    kernelBuilder.AddOpenAITextEmbeddingGeneration(
        modelId: "nomic-embed-text",
        apiKey: "ollama-local-no-key-needed",
        httpClient: embeddingHttpClient
    );

    return kernelBuilder.Build();
});

// 3. CONFIGURAÇÃO DA CAMADA DE APLICAÇÃO (CASOS DE USO)
builder.Services.AddScoped<CodeReviewUseCase>();

// Configura o Swagger/OpenAPI para testarmos os endpoints
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

// CONFIGURAÇÃO DO PIPELINE DE EXECUÇÃO
if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();

    app.MapScalarApiReference(options => {
        options.WithTitle("Tech Lead Agent API")
               .WithTheme(ScalarTheme.DeepSpace) // Um tema dark animal!
               .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

// 4. ENDPOINTS DA API (MINIMAL APIs)

// Endpoint para criar uma nova sessão de chat/revisão
app.MapPost("/api/chat", async (CreateChatRequest request, IChatRepository chatRepository) => {
    var novaSessao = new SessaoChat(request.Titulo);
    var id = await chatRepository.SaveAsync(novaSessao);
    return Results.Created($"api/chat/{id}", new { Id = id, Titulo = novaSessao.Titulo });
})
    .WithName("CriaSessaoChat")
    .WithOpenApi();

// Endpoint para enviar o código para o Tech Lead revisar
app.MapPost("/api/chat/{id:long}/review", async (long id, CodeReviewRequest request, CodeReviewUseCase useCase) => {
    try {
        var result = await useCase.ExecuteAsync(id, request.CodigoSnippet);
        return Results.Ok(new { Response = result });
    }
    catch (Exception ex) {
        return Results.BadRequest(new { Error = ex.Message });
    }
})
    .WithName("CodeReview")
    .WithOpenApi();

app.MapPost("/api/agent/teach", async (TeachAgentRequest request, IMemoriaAgenteRepository memoriaRepository, Kernel kernel) => {
    var embeddingService = kernel.GetRequiredService<Microsoft.SemanticKernel.Embeddings.ITextEmbeddingGenerationService>();

    // Gera o vetor da regra informada usando o Ollama
    var vetor = await embeddingService.GenerateEmbeddingAsync(request.ConteudoTextual);

    // Salva no pgvector
    await memoriaRepository.SaveMemoryAsync(request.Key, request.ConteudoTextual, vetor.ToArray());

    return Results.Ok(new { Message = "Diretriz gravada com sucesso na memória de longo prazo!" });
})
.WithName("TeachAgent")
.WithOpenApi();

app.UseAuthorization();

app.MapControllers();

app.Run();

public record CreateChatRequest(string Titulo);
public record CodeReviewRequest(string CodigoSnippet);
public record TeachAgentRequest(string Key, string ConteudoTextual);