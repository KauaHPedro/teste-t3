using System.Text.Json;

namespace PasswordHashApi;

public sealed class ApiExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public ApiExceptionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BadHttpRequestException)
        {
            await WriteErrorAsync(
                context,
                StatusCodes.Status400BadRequest,
                Erros.SenhaInvalidaCodigo,
                Erros.SenhaInvalidaMensagem);
        }
        catch (JsonException)
        {
            await WriteErrorAsync(
                context,
                StatusCodes.Status400BadRequest,
                Erros.SenhaInvalidaCodigo,
                Erros.SenhaInvalidaMensagem);
        }
        catch
        {
            await WriteErrorAsync(
                context,
                StatusCodes.Status500InternalServerError,
                Erros.ErroInternoCodigo,
                Erros.ErroInternoMensagem);
        }
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        int statusCode,
        string codigo,
        string mensagem)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { codigo, mensagem });
    }
}
