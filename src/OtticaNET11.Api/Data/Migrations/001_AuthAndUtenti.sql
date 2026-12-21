CREATE TABLE IF NOT EXISTS utenti (
    id UUID PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    nome_completo VARCHAR(120) NOT NULL,
    ruolo VARCHAR(30) NOT NULL,
    attivo BOOLEAN NOT NULL DEFAULT TRUE,
    creato_il TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS refresh_tokens (
    id UUID PRIMARY KEY,
    utente_id UUID NOT NULL REFERENCES utenti(id) ON DELETE CASCADE,
    token_hash VARCHAR(128) NOT NULL UNIQUE,
    scade_il TIMESTAMPTZ NOT NULL,
    revocato_il TIMESTAMPTZ NULL,
    creato_il TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_refresh_tokens_utente ON refresh_tokens(utente_id);
