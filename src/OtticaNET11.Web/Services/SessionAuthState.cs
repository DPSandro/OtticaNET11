using OtticaNET11.Shared.Security;

namespace OtticaNET11.Web.Services;

public sealed class SessionAuthState
{
    public string? AccessToken { get; private set; }
    public string? Username { get; private set; }
    public string? NomeCompleto { get; private set; }
    public string? Ruolo { get; private set; }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);
    public bool IsTitolare => Ruolo == Ruoli.Titolare;
    public bool PuoModificareClinica => Ruolo is Ruoli.Titolare or Ruoli.Ottico;

    public event Action? OnChange;

    public void ImpostaSessione(string token, string username, string nomeCompleto, string ruolo)
    {
        AccessToken = token;
        Username = username;
        NomeCompleto = nomeCompleto;
        Ruolo = ruolo;
        OnChange?.Invoke();
    }

    public void Logout()
    {
        AccessToken = null;
        Username = null;
        NomeCompleto = null;
        Ruolo = null;
        OnChange?.Invoke();
    }
}
