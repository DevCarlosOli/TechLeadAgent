using Dapper;
using Npgsql;
using System.Data;
using System.Globalization;
using TechLeadAgente.Domain.Repositories;

namespace TechLeadAgente.Infrastructure.Repositories {
    public class MemoriaAgenteRepository : IMemoriaAgenteRepository {
        private readonly string _connectionString;

        public MemoriaAgenteRepository(string connectionString) {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        private IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

        public async Task SaveMemoryAsync(string key, string conteudoTextual, float[] vetor) {
            string vectorString = ConvertVectorToString(vetor);

            const string insertQuery = @"
                INSERT INTO memoriasagente (key, conteudotextual, embedding)
                VALUES (@Key, @ConteudoTextual, @Embedding::vector);
            ";

            using var connection = CreateConnection();

            await connection.ExecuteAsync(insertQuery, new {
                Key = key,
                ConteudoTextual = conteudoTextual,
                Embedding = vectorString
            });
        }

        public async Task<IEnumerable<string>> SearchSimilarMemoriesAsync(float[] vetorTrajeto, int limite = 3) {
            string vectorString = ConvertVectorToString(vetorTrajeto);

            const string searchQuery = @"
                SELECT conteudotextual
                  FROM memoriasagente
                ORDER BY embedding <=> @vetorTrajeto::vector
            ";

            using var connection = CreateConnection();

            return await connection.QueryAsync<string>(searchQuery, new { 
                vetorTrajeto = vectorString,
                Limite = limite
            });
        }

        /// <summary>
        /// Auxiliar para formatar o array de float no padrão do PostgreSQL (usando ponto como separador decimal)
        /// </summary>
        private static string ConvertVectorToString(float[] vetor) {
            var elementoFormatado = vetor.Select(v => v.ToString(CultureInfo.InvariantCulture));
            return $"[{string.Join(",", elementoFormatado)}]";
        }
    }
}
