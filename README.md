# Teste T3 — API local de hash de senhas

Este repositório é um **projeto de estudo** criado para testar, na prática, o uso do [T3 Code](https://t3.codes). É o primeiro projeto teste deste fluxo: um exercício básico para entender como o T3 Code organiza a conversa, a troca de agentes, as ferramentas, a delegação de tarefas e a revisão do código produzido.

Em vez de começar com uma aplicação complexa, escolhemos uma necessidade pequena e bem delimitada: receber uma senha localmente e devolver um hash. Assim foi possível acompanhar o fluxo completo sem a distração de banco de dados, login, interface gráfica ou infraestrutura.

> Este não é um produto nem um serviço de autenticação. É apenas um experimento local e educacional.

## Como o experimento funcionou

O trabalho foi dividido em quatro etapas:

1. Transformar a ideia inicial em uma [especificação](docs/superpowers/specs/2026-12-11-password-hash-api-design.md), incluindo contrato HTTP, parâmetros de segurança e critérios de aceite.
2. Escrever um [plano de implementação](docs/superpowers/plans/2026-12-11-password-hash-api.md) com tarefas pequenas e verificáveis.
3. Delegar a implementação a outro agente, usando TDD e o checkout compartilhado.
4. Revisar o resultado, reproduzir um problema de comportamento em produção, corrigir a configuração, ajustar a documentação e executar a verificação final.

Um detalhe importante do exercício: a ideia inicial falava em “criptografar a senha”, mas o requisito foi corrigido para **hash irreversível**. Senhas não devem ser criptografadas de forma reversível quando o objetivo é apenas armazenar uma credencial de forma segura.

## O que a aplicação faz

A aplicação é uma API HTTP local em .NET que recebe uma senha em JSON e devolve um hash irreversível **Argon2id** no formato PHC.

O hash é gerado com sal criptograficamente aleatório de 16 bytes, memória `65536` KiB, `3` iterações e paralelismo `1`, produzindo um hash de 32 bytes. Cada chamada gera um sal diferente, então a mesma senha produz hashes distintos. Argon2id é irreversível: a senha original não pode ser recuperada a partir do hash.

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

## Escopo e limitações

- Execução apenas local, com o perfil HTTP limitado a loopback.
- Sem persistência de senhas ou hashes.
- Sem cadastro, login, sessão, token ou qualquer fluxo de autenticação.
- Sem controle de concorrência, rate limiting ou proteção para exposição pública.
- Sem publicação, contêiner ou configuração de produção.

## Estrutura

- `src/PasswordHashApi/` — aplicação (Minimal API, endpoint e validação).
- `src/PasswordHashApi/Passwords/PasswordHasher.cs` — geração e codificação PHC do hash Argon2id.
- `tests/PasswordHashApi.Tests/` — testes xUnit do serviço e do contrato HTTP.
- `docs/superpowers/specs/` — especificação aprovada do experimento.
- `docs/superpowers/plans/` — plano de implementação usado na delegação.
