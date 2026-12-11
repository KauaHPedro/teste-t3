# Password Hash API

API HTTP local em .NET que recebe uma senha e devolve um hash irreversível **Argon2id** no formato PHC.

O hash é gerado com sal criptograficamente aleatório de 16 bytes, memória `65536` KiB, `3` iterações e paralelismo `1`, produzindo um hash de 32 bytes. Cada chamada gera um sal diferente, então a mesma senha produz hashes distintos. Argon2id é irreversível: a senha original não pode ser recuperada a partir do hash.

> Projeto de exercício local. Não é um serviço de autenticação nem está pronto para produção.

## Pré-requisito

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Executar os testes

```bash
dotnet restore
dotnet test PasswordHashApi.slnx
```

## Executar a API

```bash
dotnet run --project src/PasswordHashApi
```

A API fica disponível em `http://localhost:5179` (somente loopback).

## Endpoint

### `POST /password/hash`

Requisição (`Content-Type: application/json`):

```json
{ "senha": "exemplo-de-senha" }
```

Resposta de sucesso (`200 OK`):

```json
{ "hash": "$argon2id$v=19$m=65536,t=3,p=1$..." }
```

Resposta de erro (`400 Bad Request`) para senha ausente, vazia, composta apenas por espaços, com mais de 1.024 caracteres ou JSON inválido:

```json
{ "codigo": "SENHA_INVALIDA", "mensagem": "Informe uma senha válida com até 1024 caracteres." }
```

### Exemplo de chamada

```powershell
$body = @{ senha = 'senha-ficticia-exemplo' } | ConvertTo-Json
$response = Invoke-WebRequest -Uri 'http://localhost:5179/password/hash' -Method Post -ContentType 'application/json' -Body $body -UseBasicParsing
$response.Content
```

## Estrutura

- `src/PasswordHashApi/` — aplicação (Minimal API, endpoint e validação).
- `src/PasswordHashApi/Passwords/PasswordHasher.cs` — geração e codificação PHC do hash Argon2id.
- `tests/PasswordHashApi.Tests/` — testes xUnit do serviço e do contrato HTTP.
