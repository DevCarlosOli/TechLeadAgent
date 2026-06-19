using Npgsql;
using Dapper;
using System.Data;
using TechLeadAgente.Domain.Entities;
using TechLeadAgente.Domain.Repositories;

namespace TechLeadAgente.Infrastructure.Repositories {
    public class ChatRepository : IChatRepository {
        private readonly string _connectionString;

        public ChatRepository(string connectionString) {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        private IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

        public async Task<SessaoChat?> GetByIdAsync(long id) {
            const string query = @"
                    SELECT id, titulo, datacriacao, dataatualizacao
                    FROM sessoeschat
                    WHERE id = @Id;

                    SELECT id, sessaochatid, permissao, conteudo, datacriacao
                    FROM mensagens
                    WHERE sessaochatid = @Id;
            ";

            using var connection = CreateConnection();
            using var multi = await connection.QueryMultipleAsync(query, new { Id = id });

            var sessaoChat = await multi.ReadFirstOrDefaultAsync<SessaoChat>();

            if (sessaoChat == null) {
                return null;
            }

            var mensagens = await multi.ReadAsync<Mensagem>();

            foreach (var mensagem in mensagens) {
                sessaoChat.AdicionarMenssagem(mensagem.Permissao, mensagem.Conteudo);
            }

            return sessaoChat;
        }

        public async Task<long> SaveAsync(SessaoChat sessaoChat) {
            const string insertQuery = @"
                    INSERT INTO sessoeschat (titulo, datacriacao, dataatualizacao)
                    VALUES (@Titulo, @DataCriacao, @DataAtualizacao)
                    RETURNING id;
            ";

            using var connection = CreateConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();

            try {
                var sessaoId = await connection.ExecuteScalarAsync<long>(insertQuery, sessaoChat, transaction);

                const string insertMensagemQuery = @"
                    INSERT INTO mensagens (sessaochatid, permissao, conteudo, datacriacao)
                    VALUES (@SessaoChatId, @Permissao, @Conteudo, @DataCriacao);
                ";

                foreach (var mensagem in sessaoChat.Mensagens) {
                    var parameters = new {
                        SessaoChatId = sessaoId,
                        Permissao = mensagem.Permissao,
                        Conteudo = mensagem.Conteudo,
                        DataCriacao = DateTime.UtcNow
                    };
                    await connection.ExecuteAsync(insertMensagemQuery, parameters, transaction);
                }

                transaction.Commit();
                return sessaoId;
            }
            catch (Exception) {
                transaction.Rollback();
                throw;
            }
        }

        public async Task UpdateAsync(SessaoChat sessaoChat) {
            const string updateQuery = @"
                    UPDATE sessoeschat
                    SET titulo = @Titulo, dataatualizacao = @DataAtualizacao
                    WHERE id = @Id;
            ";

            using var connection = CreateConnection();
            await connection.ExecuteAsync(updateQuery, sessaoChat);
        }

        public async Task<IEnumerable<SessaoChat>> GetAllAsync() {
            const string query = @"
                SELECT id, titulo, datacriacao, dataatualizacao
                FROM sessoeschat
                ORDER BY dataatualizacao DESC;"
            ;

            using var connection = CreateConnection();
            return await connection.QueryAsync<SessaoChat>(query);
        }
    }
}