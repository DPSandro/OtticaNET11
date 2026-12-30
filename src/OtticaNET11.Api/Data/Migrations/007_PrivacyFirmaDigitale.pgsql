-- Migrazione 007: Supporto Firma Digitale su iPad/Tablet con impronta di integrità SHA-256

ALTER TABLE privacy_consensi
    ADD COLUMN IF NOT EXISTS firma_base64 TEXT,
    ADD COLUMN IF NOT EXISTS impronta_sha256 VARCHAR(64);
