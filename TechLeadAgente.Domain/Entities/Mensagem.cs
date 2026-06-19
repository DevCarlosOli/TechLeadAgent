namespace TechLeadAgente.Domain.Entities {
    public class Mensagem {
        public long Id { get; private set; }
        public long SessaoChatId { get; private set; }
        public string Permissao { get; private set; }
        public string Conteudo { get; private set; }
        public DateTime DataCriacao { get; private set; }

        private Mensagem() { }

        public Mensagem(long sessaoChatId, string permissao, string conteudo) {
            if (string.IsNullOrWhiteSpace(conteudo)) {
                throw new ArgumentException("Conteúdo é obrigatório", nameof(conteudo));
            }

            if (permissao != "system" && permissao != "user" && permissao != "assistant") {
                throw new ArgumentException("Permissão inválida para mensagem", nameof(permissao));
            }

            SessaoChatId = sessaoChatId;
            Permissao = permissao;
            Conteudo = conteudo;
            DataCriacao = DateTime.UtcNow;
        }
    }
}
