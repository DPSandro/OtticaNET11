-- Migrazione 009: Credenziali complete STS, Ambiente Collaudo/Produzione e Ricevute MEF

ALTER TABLE impostazioni_centro
    ADD COLUMN IF NOT EXISTS sts_ambiente VARCHAR(20) NOT NULL DEFAULT 'COLLAUDO',
    ADD COLUMN IF NOT EXISTS sts_username VARCHAR(60),
    ADD COLUMN IF NOT EXISTS sts_password VARCHAR(120);

ALTER TABLE documenti_fiscali
    ADD COLUMN IF NOT EXISTS esito_descrizione_ts TEXT,
    ADD COLUMN IF NOT EXISTS ricevuta_ts_pdf_base64 TEXT,
    ADD COLUMN IF NOT EXISTS csv_errori_ts TEXT;
