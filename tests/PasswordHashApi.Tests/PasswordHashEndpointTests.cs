using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace PasswordHashApi.Tests;

public class PasswordHashEndpointTests : IClassFixture<PasswordHashApiFactory>
{
    private const string PrefixoHash = "$argon2id$v=19$m=65536,t=3,p=1$";
    private const string MensagemSenhaInvalida = "Informe uma senha válida com até 1024 caracteres.";

    private readonly HttpClient _client;

    public PasswordHashEndpointTests(PasswordHashApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_ComSenhaValida_Retorna200ComHashPhc()
    {
        using var response = await _client.PostAsJsonAsync("/password/hash", new { senha = "exemplo-de-senha" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var json = await response.Content.ReadFromJsonAsync<HashResponse>();
        Assert.NotNull(json);
        Assert.StartsWith(PrefixoHash, json!.Hash);
    }

    [Fact]
    public async Task Post_DuasChamadasMesmaSenha_ProduzemHashesDiferentes()
    {
        using var primeiro = await _client.PostAsJsonAsync("/password/hash", new { senha = "exemplo-de-senha" });
        using var segundo = await _client.PostAsJsonAsync("/password/hash", new { senha = "exemplo-de-senha" });

        var hash1 = (await primeiro.Content.ReadFromJsonAsync<HashResponse>())!.Hash;
        var hash2 = (await segundo.Content.ReadFromJsonAsync<HashResponse>())!.Hash;

        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public async Task Post_Com1024Caracteres_Retorna200()
    {
        var senha = new string('a', 1024);
        using var response = await _client.PostAsJsonAsync("/password/hash", new { senha });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Post_ComSenhaInvalida_Retorna400(string? senha)
    {
        using var response = await _client.PostAsJsonAsync("/password/hash", new { senha });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var erro = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(erro);
        Assert.Equal("SENHA_INVALIDA", erro!.Codigo);
        Assert.Equal(MensagemSenhaInvalida, erro.Mensagem);
    }

    [Fact]
    public async Task Post_ComSenhaAusente_Retorna400()
    {
        using var response = await _client.PostAsJsonAsync("/password/hash", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var erro = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("SENHA_INVALIDA", erro!.Codigo);
        Assert.Equal(MensagemSenhaInvalida, erro.Mensagem);
    }

    [Fact]
    public async Task Post_Com1025Caracteres_Retorna400()
    {
        var senha = new string('a', 1025);
        using var response = await _client.PostAsJsonAsync("/password/hash", new { senha });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var erro = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("SENHA_INVALIDA", erro!.Codigo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"senha\": ")]
    [InlineData("null")]
    [InlineData("[1,2,3]")]
    [InlineData("\"exemplo-de-senha\"")]
    [InlineData("{ \"senha\": 123 }")]
    [InlineData("{ \"senha\": {} }")]
    public async Task Post_ComCorpoInvalido_Retorna400SemVazarConteudo(string corpo)
    {
        using var response = await PostRawAsync("/password/hash", corpo);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var erro = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(erro);
        Assert.Equal("SENHA_INVALIDA", erro!.Codigo);
        Assert.Equal(MensagemSenhaInvalida, erro.Mensagem);
    }

    [Fact]
    public async Task Resposta_DeSucesso_NaoEcoaSenha()
    {
        const string marcador = "MARCADOR-NAO-DEVE-VAZAR-123";
        using var response = await _client.PostAsJsonAsync("/password/hash", new { senha = marcador });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(marcador, body);
    }

    [Fact]
    public async Task Resposta_DeErro_NaoEcoaSenha()
    {
        const string marcador = "MARCADOR-NAO-DEVE-VAZAR-123";
        var senhaLonga = new string('a', 1000) + marcador + new string('b', 1000);
        using var response = await _client.PostAsJsonAsync("/password/hash", new { senha = senhaLonga });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(marcador, body);
    }

    [Fact]
    public async Task Middleware_ExcecaoGenerica_Retorna500Generico()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ApiExceptionMiddleware(
            _ => throw new InvalidOperationException("detalhe interno secreto"));

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        var erro = await JsonSerializer.DeserializeAsync<ErrorResponse>(
            context.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.NotNull(erro);
        Assert.Equal("ERRO_INTERNO", erro!.Codigo);
        Assert.DoesNotContain("detalhe interno secreto", erro.Mensagem);
    }

    private async Task<HttpResponseMessage> PostRawAsync(string url, string corpo)
    {
        using var content = new StringContent(corpo, Encoding.UTF8, "application/json");
        return await _client.PostAsync(url, content);
    }

    private sealed record HashResponse(string Hash);
    private sealed record ErrorResponse(string Codigo, string Mensagem);
}

public sealed class PasswordHashApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Production);
    }
}
