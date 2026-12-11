# Password Hash API Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Entregar uma API local ASP.NET Core que receba uma senha e retorne um hash irreversível Argon2id verificável.

**Architecture:** Uma Minimal API cuidará exclusivamente de JSON, validação e status HTTP. Um serviço criptográfico isolado gerará salt, derivará o hash Argon2id e produzirá a codificação PHC; os testes exercitarão esse serviço diretamente e o contrato HTTP por meio de `WebApplicationFactory`.

**Tech Stack:** .NET 10, ASP.NET Core Minimal API, `Konscious.Security.Cryptography.Argon2`, xUnit, `Microsoft.AspNetCore.Mvc.Testing`.

**Spec:** `docs/superpowers/specs/2026-12-11-password-hash-api-design.md`

## Global Constraints

- Usar o SDK .NET 10 já instalado; projeto Web com `net10.0`.
- Manter o endpoint exatamente em `POST /password/hash`.
- Entrada JSON `{ "senha": "..." }`; sucesso `200` com `{ "hash": "..." }`.
- Usar Argon2id v19, memória `65536` KiB, `3` iterações, paralelismo `1`, salt aleatório de 16 bytes e hash de 32 bytes.
- Retornar codificação PHC `$argon2id$v=19$m=65536,t=3,p=1$<salt>$<hash>`, com Base64 sem padding nos dois últimos campos.
- Senha ausente, vazia, somente espaços ou com mais de 1.024 caracteres retorna `400` com `codigo = "SENHA_INVALIDA"`; JSON inválido ou de tipo incorreto também retorna `400`, sem refletir a entrada.
- Não registrar senhas em logs, não persistir dados e não criar endpoint de recuperação ou descriptografia.
- Não adicionar autenticação, banco, contêiner ou abstrações desnecessárias.
- Não executar comandos de mutação Git; commits descritos pelo fluxo genérico da skill ficam fora desta tarefa.

## Review Focus

- JSON literal `null`, array, string ou corpo vazio: deve retornar o erro JSON `400` acordado, nunca `500` ou resposta de framework divergente; teste HTTP na Task 2.
- Propriedade `senha` numérica/objeto ou JSON malformado: deve ser rejeitada sem vazar o conteúdo; teste HTTP na Task 2.
- Senha com 1.024 caracteres versus 1.025: validar o limite por contagem de caracteres .NET; testes HTTP na Task 2.
- Salt/hash codificados: Base64 PHC sem `=`, tamanhos decodificados de 16 e 32 bytes e comparação em verificação independente; testes na Task 1.
- Exceção criptográfica ou falha inesperada: não pode devolver a senha ou detalhes internos ao cliente; teste de tratamento global na Task 2 e inspeção final.

---

### Task 1: Estrutura da solução e serviço Argon2id

**Files:**
- Create: `PasswordHashApi.slnx`
- Create: `src/PasswordHashApi/PasswordHashApi.csproj`
- Create: `src/PasswordHashApi/Program.cs` (bootstrap mínimo nesta task)
- Create: `src/PasswordHashApi/Passwords/PasswordHasher.cs`
- Create: `tests/PasswordHashApi.Tests/PasswordHashApi.Tests.csproj`
- Create: `tests/PasswordHashApi.Tests/PasswordHasherTests.cs`
- Create: `tests/PasswordHashApi.Tests/PhcHash.cs` (auxiliar de teste para separar e decodificar o valor PHC)

**Interfaces:**
- Consumes: `Konscious.Security.Cryptography.Argon2` e `System.Security.Cryptography.RandomNumberGenerator`.
- Produces: `public static string PasswordHasher.Hash(string senha)`, retornando a string PHC definida na spec. O chamador é responsável pela validação HTTP; o serviço rejeita `null` com `ArgumentNullException`.

- [ ] **Step 1: Criar o esqueleto e os testes de serviço que falham**

Criar solução e projetos, referenciar o projeto Web nos testes e adicionar os pacotes estáveis necessários. Expor `public partial class Program` no projeto Web para os testes HTTP da Task 2. Em `PasswordHasherTests`, escrever testes que chamam `PasswordHasher.Hash("exemplo-de-senha")` e afirmam:

1. Prefixo exato `$argon2id$v=19$m=65536,t=3,p=1$`.
2. Seis segmentos PHC, salt e hash em Base64 sem padding, com 16 e 32 bytes após decodificação.
3. Dois hashes da mesma senha são diferentes.
4. Uma verificação independente em `PhcHash`, que deriva Argon2id novamente com os parâmetros extraídos, confirma a senha original em tempo fixo e rejeita `"senha-diferente"`.
5. `Hash(null!)` lança `ArgumentNullException`.

- [ ] **Step 2: Rodar os testes e confirmar a falha esperada**

Run: `dotnet test tests/PasswordHashApi.Tests/PasswordHashApi.Tests.csproj --filter PasswordHasherTests`
Expected: FAIL porque `PasswordHasher` ainda não está implementado.

- [ ] **Step 3: Implementar `PasswordHasher.Hash`**

Em `src/PasswordHashApi/Passwords/PasswordHasher.cs`, gerar 16 bytes com `RandomNumberGenerator.GetBytes(16)`, configurar `Argon2id` com `DegreeOfParallelism = 1`, `Iterations = 3`, `MemorySize = 65536` e o salt, derivar 32 bytes a partir de `Encoding.UTF8.GetBytes(senha)` e montar o PHC com Base64 sem padding. Manter parâmetros em constantes privadas para evitar divergência.

- [ ] **Step 4: Rodar os testes do serviço**

Run: `dotnet test tests/PasswordHashApi.Tests/PasswordHashApi.Tests.csproj --filter PasswordHasherTests`
Expected: PASS.

### Task 2: Contrato HTTP, validação e tratamento de erros

**Files:**
- Modify: `src/PasswordHashApi/Program.cs`
- Create: `src/PasswordHashApi/PasswordHashContracts.cs`
- Create: `src/PasswordHashApi/ApiExceptionMiddleware.cs`
- Create: `tests/PasswordHashApi.Tests/PasswordHashEndpointTests.cs`
- Modify: `tests/PasswordHashApi.Tests/PasswordHashApi.Tests.csproj` somente se o projeto Web exigir ajuste para `WebApplicationFactory`.

**Interfaces:**
- Consumes: `PasswordHasher.Hash(string senha)` da Task 1.
- Produces: `POST /password/hash`; DTOs `PasswordHashRequest(string? Senha)` e `PasswordHashResponse(string Hash)`; erro JSON com propriedades camelCase `codigo` e `mensagem`.

- [ ] **Step 1: Escrever testes HTTP que falham**

Usar `WebApplicationFactory<Program>` e `HttpClient`. Cobrir os casos abaixo sem imprimir corpos com senhas nos resultados:

1. `POST` com `{ "senha": "exemplo-de-senha" }` retorna `200`, `application/json` e uma propriedade `hash` com prefixo PHC esperado.
2. Duas requisições iguais produzem hashes diferentes.
3. Senhas `null`, ausente, `""`, `"   "` e uma string de 1.025 caracteres retornam `400`, `codigo = "SENHA_INVALIDA"` e a mensagem `"Informe uma senha válida com até 1024 caracteres."`; uma de 1.024 caracteres retorna `200`.
4. Corpo vazio, JSON malformado, `null`, array, string JSON, `senha` numérica e `senha` como objeto retornam o mesmo contrato de `400`.
5. Nenhuma resposta de erro contém a senha enviada.
6. Um teste isolado do middleware com `DefaultHttpContext` e um `RequestDelegate` que lança exceção produz `500` com `codigo = "ERRO_INTERNO"`, mensagem genérica e sem detalhes internos, sem alterar a superfície pública da API.

- [ ] **Step 2: Rodar os testes HTTP e confirmar a falha esperada**

Run: `dotnet test tests/PasswordHashApi.Tests/PasswordHashApi.Tests.csproj --filter PasswordHashEndpointTests`
Expected: FAIL porque o endpoint e os contratos ainda não existem.

- [ ] **Step 3: Implementar o endpoint e normalizar os erros**

Em `PasswordHashContracts.cs`, definir os DTOs posicionais indicados. Em `Program.cs`, mapear `POST /password/hash`, validar `request?.Senha` com `string.IsNullOrWhiteSpace` e `Length <= 1024`, chamar `PasswordHasher.Hash` e retornar `PasswordHashResponse`.

Em `ApiExceptionMiddleware.cs`, capturar erros de desserialização/`BadHttpRequestException` decorrentes do body e convertê-los no mesmo `400 SENHA_INVALIDA`; capturar exceções inesperadas e retornar `500` JSON genérico. Não incluir mensagem da exceção, stack trace, corpo ou dados da requisição na resposta. Desabilitar o request logging de bodies e não adicionar logging da senha. Garantir que a resposta ainda não tenha iniciado antes de substituí-la.

Testar o middleware isoladamente com `DefaultHttpContext`, sem criar endpoint de falha nem mecanismo de injeção na aplicação.

- [ ] **Step 4: Rodar todos os testes e build**

Run: `dotnet test PasswordHashApi.slnx`
Expected: todos os testes PASS.

Run: `dotnet build PasswordHashApi.slnx --no-restore`
Expected: Build succeeded, 0 Error(s).

### Task 3: Execução local e documentação

**Files:**
- Modify: `README.md`
- Modify: `src/PasswordHashApi/Properties/launchSettings.json` (criar se necessário)
- Modify: arquivos das Tasks 1–2 somente para corrigir problemas encontrados pela verificação final.

**Interfaces:**
- Consumes: a API e os testes concluídos nas Tasks 1–2.
- Produces: comandos reproduzíveis de build, teste, execução e chamada HTTP local.

- [ ] **Step 1: Documentar o uso mínimo**

Atualizar `README.md` em português com pré-requisito .NET 10, `dotnet restore`, `dotnet test PasswordHashApi.slnx`, `dotnet run --project src/PasswordHashApi`, URL local efetiva e exemplo `curl` com senha fictícia. Explicar em uma frase que Argon2id é irreversível e que cada chamada gera um salt diferente. Não documentar a API como criptografia reversível nem como serviço pronto para produção.

- [ ] **Step 2: Verificar execução local e contrato real**

Configurar o perfil de execução somente em loopback (`localhost`), iniciar a aplicação, consultar `POST /password/hash` com entrada válida e uma inválida, e encerrar o processo ao final.
Expected: resposta válida `200` com hash PHC; inválida `400` com erro JSON e sem eco da senha.

- [ ] **Step 3: Verificação final limpa**

Run: `dotnet test PasswordHashApi.slnx` e `dotnet build PasswordHashApi.slnx --no-restore`.
Expected: testes PASS e build com 0 erros; nenhum processo da API deixado em execução.
