using Dapper;
using Npgsql;
using OtticaNET11.Shared.Features.Clienti;
using OtticaNET11.Shared.Features.Contabilita;

namespace OtticaNET11.Api.Features.Contabilita;

public static class ContabilitaService
{
    public static async Task<ImpostazioniCentroDto> GetImpostazioniAsync(NpgsqlDataSource ds, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        return await conn.QuerySingleOrDefaultAsync<ImpostazioniCentroDto>("SELECT * FROM impostazioni_centro WHERE id = 1;")
            ?? new ImpostazioniCentroDto();
    }

    public static async Task<ImpostazioniCentroDto> SalvaImpostazioniAsync(NpgsqlDataSource ds, ImpostazioniCentroDto req, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        return await conn.QuerySingleAsync<ImpostazioniCentroDto>(
            """
            UPDATE impostazioni_centro
            SET ragione_sociale = @RagioneSociale,
                partita_iva = @PartitaIva,
                codice_fiscale = @CodiceFiscale,
                regime_fiscale = @RegimeFiscale,
                indirizzo = @Indirizzo,
                cap = @Cap,
                comune = @Comune,
                provincia = @Provincia,
                iban = @Iban,
                telefono = @Telefono,
                email_pec = @EmailPec,
                sts_codice_regione = @StsCodiceRegione,
                sts_codice_asl = @StsCodiceAsl,
                sts_codice_ssa = @StsCodiceSsa,
                sts_pincode = @StsPincode,
                aggiornato_il = NOW()
            WHERE id = 1
            RETURNING *;
            """,
            req);
    }

    public static async Task<List<DocumentoFiscaleDto>> GetDocumentiClienteAsync(NpgsqlDataSource ds, int codcli, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var docs = (await conn.QueryAsync<DocumentoFiscaleDto>(
            "SELECT * FROM documenti_fiscali WHERE codcli = @Codcli ORDER BY anno DESC, numero DESC, id DESC;",
            new { Codcli = codcli })).ToList();

        foreach (var d in docs)
        {
            var righe = (await conn.QueryAsync<RigaDocumentoDto>(
                "SELECT * FROM documenti_fiscali_righe WHERE documento_id = @DocId ORDER BY numero_linea;",
                new { DocId = d.Id })).ToList();
            d.Righe.AddRange(righe);
        }

        return docs;
    }

    public static async Task<DocumentoFiscaleDto?> EmettiDocumentoAsync(NpgsqlDataSource ds, string operatore, EmettiDocumentoRequest req, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var cliente = await conn.QuerySingleOrDefaultAsync<ClienteDto>("SELECT * FROM clienti WHERE codcli = @Codcli;", new { req.Codcli });
        if (cliente is null) return null;

        var centro = await GetImpostazioniAsync(ds, ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        if (!string.IsNullOrWhiteSpace(req.PartitaIvaCliente) || !string.IsNullOrWhiteSpace(req.CodiceSdiCliente) || !string.IsNullOrWhiteSpace(req.PecCliente))
        {
            await conn.ExecuteAsync(
                "UPDATE clienti SET partita_iva = COALESCE(@Piva, partita_iva), codice_sdi = COALESCE(@Sdi, codice_sdi), pec = COALESCE(@Pec, pec) WHERE codcli = @Codcli;",
                new { Piva = req.PartitaIvaCliente?.Trim(), Sdi = req.CodiceSdiCliente?.Trim().ToUpperInvariant(), Pec = req.PecCliente?.Trim(), req.Codcli },
                transaction: tx);
        }

        var anno = req.DataEmissione.Year;
        var numero = await conn.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(numero), 0) + 1 FROM documenti_fiscali WHERE tipo_documento = @Tipo AND anno = @Anno;",
            new { Tipo = req.TipoDocumento, Anno = anno },
            transaction: tx);

        decimal impTot = 0m, ivaTot = 0m;
        var righeCalcolate = req.Righe.Select((r, idx) =>
        {
            var totRiga = Math.Round(r.Quantita * r.PrezzoUnitario, 2, MidpointRounding.AwayFromZero);
            var ivaRiga = Math.Round(totRiga * r.AliquotaIva / 100m, 2, MidpointRounding.AwayFromZero);
            impTot += totRiga;
            ivaTot += ivaRiga;
            return new RigaDocumentoDto
            {
                NumeroLinea = idx + 1,
                Descrizione = r.Descrizione.Trim(),
                Quantita = r.Quantita,
                PrezzoUnitario = r.PrezzoUnitario,
                AliquotaIva = r.AliquotaIva,
                NaturaIva = string.IsNullOrWhiteSpace(r.NaturaIva) ? null : r.NaturaIva.Trim(),
                CodiceSpesaTs = string.IsNullOrWhiteSpace(r.CodiceSpesaTs) ? "AD" : r.CodiceSpesaTs,
                DispositivoMedicoCe = r.DispositivoMedicoCe,
                TotaleRiga = totRiga
            };
        }).ToList();

        var totDoc = impTot + ivaTot;
        var statoSdi = req.TipoDocumento == "FATTURA_ELETTRONICA_SDI" ? "XML_GENERATO" : "NON_RICHIESTO";
        var statoTs = req.TipoDocumento == "FATTURA_SAN_TS" ? (req.OpposizioneTs ? "OPPOSIZIONE" : "DA_INVIARE") : "NON_APPLICABILE";

        var inserito = await conn.QuerySingleAsync<DocumentoFiscaleDto>(
            """
            INSERT INTO documenti_fiscali (codcli, tipo_documento, numero, anno, data_emissione, imponibile_totale, iva_totale, totale_documento, metodo_pagamento, pagato_tracciabile, opposizione_ts, stato_sdi, stato_ts, note, operatore_username)
            VALUES (@Codcli, @TipoDocumento, @Numero, @Anno, @DataEmissione, @ImponibileTotale, @IvaTotale, @TotaleDocumento, @MetodoPagamento, @PagatoTracciabile, @OpposizioneTs, @StatoSdi, @StatoTs, @Note, @Operatore)
            RETURNING *;
            """,
            new { req.Codcli, req.TipoDocumento, Numero = numero, Anno = anno, req.DataEmissione, ImponibileTotale = impTot, IvaTotale = ivaTot, TotaleDocumento = totDoc, req.MetodoPagamento, req.PagatoTracciabile, req.OpposizioneTs, StatoSdi = statoSdi, StatoTs = statoTs, req.Note, Operatore = operatore },
            transaction: tx);

        inserito.Righe.AddRange(righeCalcolate);

        foreach (var r in righeCalcolate)
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO documenti_fiscali_righe (documento_id, numero_linea, descrizione, quantita, prezzo_unitario, aliquota_iva, natura_iva, codice_spesa_ts, dispositivo_medico_ce, totale_riga)
                VALUES (@DocId, @NumeroLinea, @Descrizione, @Quantita, @PrezzoUnitario, @AliquotaIva, @NaturaIva, @CodiceSpesaTs, @DispositivoMedicoCe, @TotaleRiga);
                """,
                new { DocId = inserito.Id, r.NumeroLinea, r.Descrizione, r.Quantita, r.PrezzoUnitario, r.AliquotaIva, r.NaturaIva, r.CodiceSpesaTs, r.DispositivoMedicoCe, r.TotaleRiga },
                transaction: tx);
        }

        if (req.TipoDocumento == "FATTURA_ELETTRONICA_SDI")
        {
            var xmlPa = FatturaXmlGenerator.GeneraXmlFatturaPa(centro, cliente, inserito, req.PartitaIvaCliente, req.CodiceSdiCliente, req.PecCliente);
            await conn.ExecuteAsync("UPDATE documenti_fiscali SET xml_fattura_pa = @Xml WHERE id = @Id;", new { Xml = xmlPa, inserito.Id }, transaction: tx);
        }

        await tx.CommitAsync(ct);
        return inserito;
    }

    public static async Task<string?> GetXmlSdiAsync(NpgsqlDataSource ds, int id, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        return await conn.QuerySingleOrDefaultAsync<string?>("SELECT xml_fattura_pa FROM documenti_fiscali WHERE id = @Id;", new { Id = id });
    }

    public static async Task<EsitoInvioTsDto?> PreparaEInviaTsAsync(NpgsqlDataSource ds, int id, CancellationToken ct)
    {
        await using var conn = await ds.OpenConnectionAsync(ct);
        var doc = await conn.QuerySingleOrDefaultAsync<DocumentoFiscaleDto>("SELECT * FROM documenti_fiscali WHERE id = @Id;", new { Id = id });
        if (doc is null) return null;

        var righe = (await conn.QueryAsync<RigaDocumentoDto>("SELECT * FROM documenti_fiscali_righe WHERE documento_id = @Id ORDER BY numero_linea;", new { Id = id })).ToList();
        doc.Righe.AddRange(righe);

        var cliente = await conn.QuerySingleAsync<ClienteDto>("SELECT * FROM clienti WHERE codcli = @Codcli;", new { doc.Codcli });
        var centro = await GetImpostazioniAsync(ds, ct);
        var xml730 = TesseraSanitariaService.GeneraXml730(centro, cliente, doc);

        var protocollo = $"STS-{DateTime.UtcNow:yyyyMMddHHmmss}-{doc.Id}";
        await conn.ExecuteAsync("UPDATE documenti_fiscali SET stato_ts = 'INVIATO_730', protocollo_ts = @Prot WHERE id = @Id;", new { Prot = protocollo, Id = id });

        return new EsitoInvioTsDto(true, $"Tracciato 730 generato e registrato (Protocollo {protocollo}).", protocollo, xml730);
    }
}
