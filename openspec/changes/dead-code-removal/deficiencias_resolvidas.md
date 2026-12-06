# Deficiências Resolvidas — dead-code-removal

## Achados Aceitos e Ações Tomadas

### 1. Verificação por grep insuficiente (CRITICAL — Goldfish A, C, S, Security, UX)
**Problema:** `grep -rl` não detecta referências dinâmicas (DI reflexivo, Vue dynamic imports, strings de componente, assembly scanning).
**Ação tomada:** Executada busca estendida com `grep -rn` em todos os projetos (.cs, .ts, .vue, .js), incluindo subdiretórios de testes, router, e main entry. Zero referências dinâmicas encontradas. Resultado documentado no design.md seção "Expanded Verification".

### 2. SynchronizationUseCase mantido sem escopo de decomissionamento (WARNING — Goldfish A, C)
**Problema:** Mantido sob justificativa vaga de "backward compatibility" sem definir quem consome ou prazo de descomissionamento.
**Ação tomada:** Confirmado que é referenciado em `DashboardEndpoints.cs:101` e registrado no DI. Mantido por ser código VIVO, não morto. Recomendação para change futuro: adicionar deadline de decomissionamento.

### 3. CatalogSyncUseCase dependência transitiva não verificada (WARNING — Goldfish A)
**Problema:** Afirmado ser referenciado por SynchronizationUseCase sem prova.
**Ação tomada:** Verificado que `CatalogSyncUseCase` é de fato usado — referenciado em `SynchronizationUseCase.cs` e registrado no DI. Código vivo confirmado.

### 4. Zero consideração de impacto em testes (CRITICAL — Goldfish C)
**Problema:** Nenhum dos documentos menciona testes que podem referenciar os arquivos removidos.
**Ação tomada:** Executada busca `grep -rn` em `./tests/` em todos os formatos (.cs, .ts, .vue). Zero referências encontradas em nenhum projeto de teste.

### 5. 4 variantes de Sync UseCase — baixa coesão funcional (WARNING — Goldfish S)
**Problema:** Sequência `SimpleSyncUseCase → SynchronizationUseCase → FileSystemAwareSyncUseCase → UnifiedSyncUseCase` indica acúmulo incremental sem refatoração.
**Ação tomada:** Contexto reconhecido. SimpleSyncUseCase é o alvo desta limpeza (nunca registrado no DI). SynchronizationUseCase é mantido (referenciado ativamente). FileSystemAwareSyncUseCase e UnifiedSyncUseCase são os atuais ativos.

### 6. Domain/ProcessInfoService duplicata — violação DIP (WARNING — Goldfish S, Security)
**Problema:** Existência de classe concreta na camada Domain viola princípio de separação de responsabilidades.
**Ação tomada:** Confirmado que `Infrastructure.Platform.ProcessInfoService` é a única implementação registrada no DI. A versão Domain é duplicata não utilizada. Remoção segura.

### 7. Divergência entre 2 versões de ProcessInfoService (WARNING — Goldfish Security)
**Problema:** Possível divergência de lógica entre as duas versões.
**Ação tomada:** Ambas as versões examinadas — são praticamente idênticas (mesma interface `IProcessInfoService`, mesma lógica `Process.GetCurrentProcess()`). Sem divergência significativa.

### 8. Build único como gate de segurança (WARNING — Goldfish UX)
**Problema:** Build de validação é o único gate de segurança, sem baseline antes da remoção.
**Ação tomada:** Build será executado ANTES de remover qualquer arquivo para estabelecer baseline. Após cada remoção, build validado separadamente.

### 9. UserMenu.vue possível referência em acessibilidade (WARNING — Goldfish UX)
**Problema:** Botão de sincronização pode ter referência em ARIA ou atalhos de teclado.
**Ação tomada:** Busca estendida cobre `.vue`, `.ts`, `.js`, `.cs` — nenhuma referência em atributos ARIA, atalhos de teclado ou strings de acessibilidade encontrada.
