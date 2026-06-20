using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Embeddings;
using System.Text;
using TechLeadAgente.Domain.Repositories;

namespace TechLeadAgente.Application.UseCases {
    public class CodeReviewUseCase {
        private readonly Kernel _kernel;
        private readonly IChatRepository _chatRepository; 
        private readonly IMemoriaAgenteRepository _memoriaRepository;

        public CodeReviewUseCase(Kernel kernel, IChatRepository chatRepository, IMemoriaAgenteRepository memoriaRepository) {
            _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
            _chatRepository = chatRepository ?? throw new ArgumentNullException(nameof(chatRepository));
            _memoriaRepository = memoriaRepository ?? throw new ArgumentNullException(nameof(memoriaRepository));
        }

        public async Task<string> ExecuteAsync(long sessaoChatId, string snippetCodigo) {
            // 1. Recupera a sessão de chat do banco de dados (Infraestrutura)
            var sessao = await _chatRepository.GetByIdAsync(sessaoChatId);

            if (sessao == null) {
                throw new InvalidOperationException($"Sessão de chat com ID {sessaoChatId} não encontrada.");
            }

            // 2. Recupera o serviço de IA do Kernel (Orquestrador de IA)
            var servicoConclusaoChat = _kernel.GetRequiredService<IChatCompletionService>();
            var embeddingService = _kernel.GetRequiredService<ITextEmbeddingGenerationService>();

            // ================= FLUXO DE MEMÓRIA DE LONGO PRAZO (RAG) =================
            // Geramos o vetor matemático baseado no snippet de código que o liderado enviou
            var vetorPergunta = await embeddingService.GenerateEmbeddingAsync(snippetCodigo);

            // Convertemos ReadOnlyMemory<float> do SDK para o array de float[] que nosso repositório Dapper aceita
            float[] vetorArray = vetorPergunta.ToArray();

            // Busca no pgvector até 3 memórias salvas no passado relacionadas a esse padrão de código
            var memoriasRelacionadas = await _memoriaRepository.SearchSimilarMemoriesAsync(vetorArray, limite: 3);

            var contextoExtra = new StringBuilder();
            foreach (var memoria in memoriasRelacionadas) {
                contextoExtra.AppendLine($"- Regra/Histórico Relevante: {memoria}");
            }
            // =========================================================================

            // 3. Monta o histórico de chat que será enviado para a IA (Contexto)
            var historicoChat = new ChatHistory();

            string systemPrompt =
            "Você é um Tech Lead sênior especialista em ecossistemas de alta performance (.NET, Go), Clean Architecture, SOLID e DDD. " +
            "Seu papel é revisar o código enviado de forma construtiva, detalhada, mas rigorosa. " +
            "Aponte acoplamentos desnecessários, regras violadas, problemas de nomenclatura, falta de testes e falhas de segurança. " +
            "Seja direto, porém respeitoso, amigável e descontraído. " +
            "Descreva suas recomendações com detalhe e use MARKDOWN para formatar sua resposta com blocos de código exemplificando as correções. " +
            "CRÍTICO: Você deve responder OBRIGATORIAMENTE em Português do Brasil (pt-BR). Nunca utilize inglês ou outro idioma no seu parecer técnico.";

            // Se houver memórias no banco, nós concatenamos no System Prompt para guiar a decisão da IA
            if (contextoExtra.Length > 0) {
                systemPrompt += $"\n\nLeve em consideração as seguintes diretrizes internas da empresa para esta revisão:\n{contextoExtra}";
            }

            historicoChat.AddSystemMessage(systemPrompt);

            // Alimenta com o histórico relacional do chat
            foreach (var mensagem in sessao.Mensagens) {
                if (mensagem.Permissao == "user") {
                    historicoChat.AddUserMessage(mensagem.Conteudo);
                }
                else if (mensagem.Permissao == "assistant") {
                    historicoChat.AddAssistantMessage(mensagem.Conteudo);
                }
            }

            // Adiciona a pergunta atual do usuário (o código a ser revisado)
            string promptUsuario = $"Por favor, faça o code review deste trecho de código:\n\n```csharp\n{snippetCodigo}\n```";
            historicoChat.AddUserMessage(promptUsuario);
            sessao.AdicionarMenssagem("user", promptUsuario);

            // 4. Invoca o Ollama Local para gerar a resposta
            var respostaIA = await servicoConclusaoChat.GetChatMessageContentAsync(historicoChat, kernel: _kernel);
            string conteudoResposta = respostaIA.Content ?? "Desculpe, não consegui gerar uma resposta.";

            // 5. Salva a resposta da IA no nosso domínio e persiste no banco relacional
            sessao.AdicionarMenssagem("assistant", conteudoResposta);
            await _chatRepository.UpdateAsync(sessao);

            return conteudoResposta;
        }
    }
}
