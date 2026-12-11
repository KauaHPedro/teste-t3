# Spec — API local para hash irreversível de senhas

Data: 2026-12-11
Status: aprovado para implementação

## 1. Objetivo

Criar uma API HTTP local em .NET que receba uma senha em JSON e devolva um hash irreversível Argon2id. O exercício também servirá para revisar uma implementação delegada ao DeepSeek, com atenção especial a segurança, clareza e testes.

## 2. Escopo

### Incluído

- ASP.NET Core Minimal API sobre o SDK .NET 10 disponível na máquina.
- Endpoint `POST /password/hash`.
- Geração de hash Argon2id com salt criptograficamente aleatório.
- Validação da entrada e respostas JSON previsíveis.
- Testes automatizados do comportamento público e das propriedades do hash.
- Instruções curtas para executar a API e os testes localmente.

### Fora de escopo

- Recuperação ou descriptografia da senha original.
- Persistência de senhas ou hashes.
- Cadastro, login, sessões, tokens ou qualquer fluxo de autenticação.
- Publicação, contêineres, exposição fora da máquina local ou infraestrutura de produção.
- Interface gráfica.

## 3. Abordagens consideradas

### Escolhida: Minimal API + Argon2id

Argon2id é apropriado para hashing de senhas por ser resistente a ataques com GPU e permitir configuração explícita de memória, iterações e paralelismo. Como o .NET não oferece uma API Argon2id nativa adequada, a implementação usará o pacote NuGet `Konscious.Security.Cryptography.Argon2`, em versão estável compatível. O formato final deverá seguir a codificação PHC para preservar algoritmo, versão, parâmetros, salt e hash no mesmo valor.

### Alternativa: Minimal API + PBKDF2

PBKDF2 está disponível nativamente no .NET e evita uma dependência criptográfica externa, mas oferece menor resistência a ataques com GPU. Foi descartado em favor de Argon2id.

## 4. Contrato HTTP

### Requisição

```http
POST /password/hash
Content-Type: application/json
```

```json
{
  "senha": "exemplo-de-senha"
}
```

Regras:

- O corpo deve ser um objeto JSON válido.
- `senha` é obrigatória, deve ser uma string não vazia e não pode conter apenas espaços.
- Limite máximo: 1.024 caracteres Unicode, para evitar processamento excessivo de entradas acidentais ou abusivas.
- A senha não deve ser registrada em logs, incluída em exceções ou refletida em respostas de erro.

### Resposta de sucesso

Status `200 OK` e `Content-Type: application/json`:

```json
{
  "hash": "$argon2id$v=19$m=65536,t=3,p=1$..."
}
```

O valor de `hash` deve estar na codificação PHC Argon2id e conter:

- Algoritmo `argon2id` e versão `19` (`0x13`).
- Memória de 65.536 KiB (64 MiB).
- 3 iterações.
- Paralelismo 1.
- Salt aleatório de 16 bytes.
- Hash derivado de 32 bytes.
- Salt e hash em Base64 sem padding, conforme a convenção PHC.

Duas chamadas com a mesma senha devem produzir valores diferentes porque cada chamada gera um novo salt. O hash deverá ser verificável com os parâmetros e o salt incorporados ao valor retornado.

### Erros de entrada

Para JSON inválido, campo ausente, tipo incorreto, senha vazia, senha somente com espaços ou senha acima do limite:

- Status `400 Bad Request`.
- Resposta JSON com código e mensagem estáveis, por exemplo:

```json
{
  "codigo": "SENHA_INVALIDA",
  "mensagem": "Informe uma senha válida com até 1024 caracteres."
}
```

Mensagens de erro não devem incluir o valor recebido.

## 5. Estrutura esperada

Manter a solução pequena e separar o pipeline HTTP da operação criptográfica:

- Projeto Web SDK para compor a aplicação e mapear o endpoint.
- Serviço/componente próprio para gerar e codificar o hash Argon2id.
- Projeto de testes xUnit, com testes do serviço e testes HTTP do endpoint.
- `README.md` atualizado com pré-requisito .NET 10, comandos de execução/teste e exemplo de chamada usando uma senha fictícia.

Nomes e organização interna podem ser ajustados pelo implementador, desde que a separação e o contrato acima sejam preservados. Não adicionar camadas, banco de dados, interfaces ou abstrações sem necessidade para este exercício.

## 6. Testes e critérios de aceite

A entrega só será aceita se `dotnet test` passar e cobrir, no mínimo:

1. Requisição válida retorna `200` e um hash PHC de Argon2id.
2. O hash contém os parâmetros especificados e pode ser verificado contra a senha original.
3. Uma senha diferente não é validada pelo hash gerado.
4. Duas chamadas com a mesma senha retornam hashes diferentes.
5. JSON inválido e senha ausente, vazia, em branco ou longa demais retornam `400` sem ecoar a entrada.
6. `dotnet build` conclui sem erros.
7. O README permite iniciar e testar a API sem suposições não documentadas.

## 7. Decisões do implementador

O implementador pode escolher detalhes internos simples, como nomes de tipos, DTOs e a maneira mais enxuta de testar o endpoint. Não pode trocar Argon2id por criptografia reversível, encoding comum, hash de uso geral ou PBKDF2; também não deve reduzir os parâmetros definidos nesta spec sem registrar e justificar a mudança antes da entrega.
