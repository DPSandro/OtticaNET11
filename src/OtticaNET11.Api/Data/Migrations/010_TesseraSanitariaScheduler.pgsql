-- Migrazione 010: Schedulatore invio massivo automatico Sistema Tessera Sanitaria (730)

ALTER TABLE impostazioni_centro
    ADD COLUMN IF NOT EXISTS sts_frequenza_invio VARCHAR(20) NOT NULL DEFAULT 'MANUALE',
    ADD COLUMN IF NOT EXISTS sts_ora_invio VARCHAR(5) NOT NULL DEFAULT '20:30',
    ADD COLUMN IF NOT EXISTS sts_ultimo_invio_auto DATE;
