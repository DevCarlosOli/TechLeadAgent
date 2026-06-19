namespace TechLeadAgente.Domain.Repositories {
    public interface IMemoriaAgenteRepository {
        /// <summary>
        /// Guarda um texto importante convertido em vetor na memória do Tech Lead.
        /// </summary>
        Task SaveMemoryAsync(string key, string conteudoTextual, float[] vetor);

        /// <summary>
        /// Busca as memórias mais semelhantes com base no vetor da pergunta atual do usuário.
        /// </summary>
        Task<IEnumerable<string>> SearchSimilarMemoriesAsync(float[] vetorTrajeto, int limite = 3);
    }
}
