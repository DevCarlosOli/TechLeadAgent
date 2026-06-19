namespace TechLeadAgente.Domain.Entities {
    public class SessaoChat {
        private readonly List<Mensagem> _mensagens = new();

        public long Id { get; private set; }
        public string Titulo { get; private set; }
        public DateTime DataCriacao { get; private set; }
        public DateTime DataAtualizacao { get; private set; }

        public IReadOnlyCollection<Mensagem> Mensagens => _mensagens.AsReadOnly();

        private SessaoChat() { }

        public SessaoChat(string titulo) {
            if (string.IsNullOrWhiteSpace(titulo)) {
                throw new ArgumentException("Título da sessão de chat é obrigatório", nameof(titulo));
            }

            Titulo = titulo;
            DataCriacao = DateTime.UtcNow;
            DataAtualizacao = DateTime.UtcNow;
        }

        public void AdicionarMenssagem(string permissao, string conteudo) {
            var menssagem = new Mensagem(Id, permissao, conteudo);
            _mensagens.Add(menssagem);
            DataAtualizacao = DateTime.UtcNow;
        }
    }
}
