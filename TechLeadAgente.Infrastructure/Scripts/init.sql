-- 1. Ativar a extensão de vetores (IA) caso não tenha sido ativada
CREATE EXTENSION IF NOT EXISTS vector;

-- 2. Tabela de Sessões de Chat (Relacional)
CREATE TABLE IF NOT EXISTS sessoeschat (
	id BIGSERIAL PRIMARY KEY,
	titulo VARCHAR(255) NOT NULL,
	datacriacao TIMESTAMP WITH TIME ZONE NOT NULL,
	dataatualizacao TIMESTAMP WITH TIME ZONE NOT NULL
);

-- 3. Tabela de Mensagens (Relacional com Chave Estrangeira
CREATE TABLE IF NOT EXISTS mensagens (
	id BIGSERIAL PRIMARY KEY,
	sessaochatid BIGINT NOT NULL,
	conteudo TEXT NOT NULL,
	permissao VARCHAR(20) NOT NULL,
	datacriacao TIMESTAMP WITH TIME ZONE NOT NULL,
	CONSTRAINT fk_sessao_chat FOREIGN KEY (sessaochatid) REFERENCES sessoeschat(id) ON DELETE CASCADE
);

-- 4. Tabela de Memória de Longo Prazo (Vetorial)
-- O Qwen2.5-Coder/Ollama gera embeddings de 4096 dimensões por padrão se usarmos o modelo completo,
-- mas para buscas gerais ou dependendo do modelo de embedding (como mxbai-embed-large ou nomic-embed-text),
-- a dimensão pode variar. Vamos configurar com 768 ou 4096. 
-- Nota: O pgvector aceita o tamanho dinâmico, vamos usar 768 como exemplo padrão de mercado.
CREATE TABLE IF NOT EXISTS memoriasagente (
	id BIGSERIAL PRIMARY KEY,
	key VARCHAR(255) NOT NULL,
	conteudotextual TEXT NOT NULL,
	embedding VECTOR(768) NOT NULL,
);

-- Criar um índice IVFFlat ou HNSW para acelerar a busca vetorial quando a tabela crescer
CREATE INDEX IF NOT EXISTS idx_memorias_agente_embedding ON memoriasagente USING hnsw (embedding vector_cosine_ops);