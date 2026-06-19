using Microsoft.SemanticKernel;
using TechLeadAgente.Application.UseCases;
using TechLeadAgente.Domain.Repositories;
using TechLeadAgente.Infrastructure.Repositories;
using TechLeadAgente.UI.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// 1. CONFIGURAÇÃO DA INFRAESTRUTURA (Postgres / Dapper)
// Pegando do appsettings.json do projeto Blazor
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string não configurada.");

builder.Services.AddScoped<IChatRepository>(sp => new ChatRepository(connectionString));
builder.Services.AddScoped<IMemoriaAgenteRepository>(sp => new MemoriaAgenteRepository(connectionString));

// 2. CONFIGURAÇÃO DO SEMANTIC KERNEL
builder.Services.AddTransient<Kernel>(sp => {
    var kernelBuilder = Kernel.CreateBuilder();

    var chatHttpClient = new HttpClient { BaseAddress = new Uri("http://localhost:11434/v1"), Timeout = TimeSpan.FromMinutes(5) };
    var embeddingHttpClient = new HttpClient { BaseAddress = new Uri("http://localhost:11434/v1"), Timeout = TimeSpan.FromMinutes(5) };

    kernelBuilder.AddOpenAIChatCompletion(
        modelId: "qwen2.5-coder:1.5b",
        apiKey: "ollama-local-no-key-needed",
        httpClient: chatHttpClient
    );

    kernelBuilder.AddOpenAITextEmbeddingGeneration(
        modelId: "nomic-embed-text",
        apiKey: "ollama-local-no-key-needed",
        httpClient: embeddingHttpClient
    );

    return kernelBuilder.Build();
});

// 3. CASOS DE USO
builder.Services.AddScoped<CodeReviewUseCase>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
