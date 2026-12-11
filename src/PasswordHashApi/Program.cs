using PasswordHashApi;
using PasswordHashApi.Passwords;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<RouteHandlerOptions>(options =>
{
    options.ThrowOnBadRequest = true;
});

var app = builder.Build();

app.UseMiddleware<ApiExceptionMiddleware>();

app.MapPost("/password/hash", (PasswordHashRequest? request) =>
{
    var senha = request?.Senha;

    if (string.IsNullOrWhiteSpace(senha) || senha.Length > 1024)
    {
        return Results.BadRequest(new
        {
            codigo = Erros.SenhaInvalidaCodigo,
            mensagem = Erros.SenhaInvalidaMensagem,
        });
    }

    var hash = PasswordHasher.Hash(senha);
    return Results.Ok(new PasswordHashResponse(hash));
});

app.Run();

public partial class Program { }
