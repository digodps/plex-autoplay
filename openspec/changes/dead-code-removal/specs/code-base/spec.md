# Spec Delta

## Purpose

Garantir que a remoção de código morto preserva todas as funcionalidades existentes sem breaking changes.

## ADDED Requirements

### Requirement: Nenhuma funcionalidade existente deve ser quebrada
O sistema SHALL manter todos os endpoints, use cases e componentes ativos funcionando após a remoção de código morto.

#### Scenario: Build passa após remoção
- **WHEN** todos os arquivos de código morto identificados são removidos
- **THEN** `dotnet build PlexAutoplay.slnx -c Release` termina com sucesso (exit code 0)

#### Scenario: Frontend build passa após remoção
- **WHEN** todos os componentes Vue mortos são removidos
- **THEN** `npm run build` no frontend termina com sucesso (exit code 0)

#### Scenario: Endpoints continuam acessíveis
- **WHEN** a API é iniciada após a remoção
- **THEN** todos os endpoints registrados no `Program.cs` respondem corretamente

### Requirement: Apenas código morto não referenciado deve ser removido
O sistema SHALL remover apenas arquivos que não são referenciados por nenhum outro arquivo do projeto.

#### Scenario: Código referenciado é mantido
- **WHEN** um arquivo é listado para remoção
- **THEN** verificação confirma zero referências em todo o código fonte (exceto seu próprio arquivo)

#### Scenario: Interface com implementações é mantida
- **WHEN** uma interface tem implementações registradas no DI
- **THEN** a interface e todas as implementações são mantidas
