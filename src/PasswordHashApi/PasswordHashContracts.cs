namespace PasswordHashApi;

public sealed record PasswordHashRequest(string? Senha);

public sealed record PasswordHashResponse(string Hash);

internal static class Erros
{
    public const string SenhaInvalidaCodigo = "SENHA_INVALIDA";
    public const string SenhaInvalidaMensagem = "Informe uma senha válida com até 1024 caracteres.";
    public const string ErroInternoCodigo = "ERRO_INTERNO";
    public const string ErroInternoMensagem = "Erro interno ao processar a solicitação.";
}
