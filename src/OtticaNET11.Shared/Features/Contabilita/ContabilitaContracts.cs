namespace OtticaNET11.Shared.Features.Contabilita;

public sealed record ImpostazioniCentroDto
{
    public string RagioneSociale { get; init; } = "Centro Ottico";
    public string PartitaIva { get; init; } = "";
    public string CodiceFiscale { get; init; } = "";
    public string RegimeFiscale { get; init; } = "RF01";
    public string Indirizzo { get; init; } = "";
    public string Cap { get; init; } = "19031";
    public string Comune { get; init; } = "Ameglia";
    public string Provincia { get; init; } = "SP";
    public string? Iban { get; init; }
    public string? Telefono { get; init; }
    public string? EmailPec { get; init; }
    public string StsAmbiente { get; init; } = "COLLAUDO";
    public string? StsUsername { get; init; }
    public string? StsPassword { get; init; }
    public string? StsCodiceRegione { get; init; }
    public string? StsCodiceAsl { get; init; }
    public string? StsCodiceSsa { get; init; }
    public string? StsPincode { get; init; }
    public string StsFrequenzaInvio { get; init; } = "MANUALE";
    public string StsOraInvio { get; init; } = "20:30";

}

public sealed record RigaDocumentoDto
{
    public int Id { get; init; }
    public int NumeroLinea { get; init; }
    public string Descrizione { get; init; } = "";
    public decimal Quantita { get; init; } = 1m;
    public decimal PrezzoUnitario { get; init; }
    public decimal AliquotaIva { get; init; } = 4.00m;
    public string? NaturaIva { get; init; }
    public string CodiceSpesaTs { get; init; } = "AD";
    public bool DispositivoMedicoCe { get; init; } = true;
    public decimal TotaleRiga { get; init; }
}

public sealed record DocumentoFiscaleDto
{
    public int Id { get; init; }
    public int Codcli { get; init; }
    public string TipoDocumento { get; init; } = "FATTURA_SAN_TS";
    public int Numero { get; init; }
    public int Anno { get; init; }
    public DateOnly DataEmissione { get; init; }
    public decimal ImponibileTotale { get; init; }
    public decimal IvaTotale { get; init; }
    public decimal TotaleDocumento { get; init; }
    public string MetodoPagamento { get; init; } = "MP08";
    public bool PagatoTracciabile { get; init; } = true;
    public bool OpposizioneTs { get; init; }
    public string StatoSdi { get; init; } = "NON_RICHIESTO";
    public string StatoTs { get; init; } = "DA_INVIARE";
    public string? ProtocolloTs { get; init; }
    public string? EsitoDescrizioneTs { get; init; }
    public bool HaRicevutaPdf { get; init; }
    public string? Note { get; init; }
    public string OperatoreUsername { get; init; } = "";
    public List<RigaDocumentoDto> Righe { get; init; } = [];
}

public sealed record RigaDocumentoInput(
    string Descrizione,
    decimal Quantita,
    decimal PrezzoUnitario,
    decimal AliquotaIva,
    string? NaturaIva,
    string CodiceSpesaTs,
    bool DispositivoMedicoCe);

public sealed record EmettiDocumentoRequest(
    int Codcli,
    string TipoDocumento,
    DateOnly DataEmissione,
    string MetodoPagamento,
    bool PagatoTracciabile,
    bool OpposizioneTs,
    string? PartitaIvaCliente,
    string? CodiceSdiCliente,
    string? PecCliente,
    string? Note,
    List<RigaDocumentoInput> Righe);

public sealed record EsitoInvioTsDto(
    bool Successo,
    string Messaggio,
    string? Protocollo,
    string TracciatoXmlGenerato);

public sealed record VoceCodaTsDto
{
    public int Id { get; init; }
    public int Codcli { get; init; }
    public string ClienteNomeCompleto { get; init; } = "";
    public string? ClienteCodfis { get; init; }
    public int Numero { get; init; }
    public int Anno { get; init; }
    public DateOnly DataEmissione { get; init; }
    public decimal TotaleDocumento { get; init; }
    public bool PagatoTracciabile { get; init; }
    public string StatoTs { get; init; } = "DA_INVIARE";
    public string? ProtocolloTs { get; init; }
    public string? EsitoDescrizioneTs { get; init; }
    public bool HaRicevutaPdf { get; init; }
}

public sealed record InvioLottoTsRequest(List<int> DocumentoIds);
