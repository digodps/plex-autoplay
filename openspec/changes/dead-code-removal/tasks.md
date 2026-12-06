# Tasks

## 0. Baseline Build

- [ ] 0.1 Executar dotnet build PlexAutoplay.slnx -c Release como baseline (antes de remover qualquer arquivo)
- [ ] 0.2 Executar npm run build no frontend como baseline (antes de remover qualquer arquivo)

## 1. Remover código morto do backend (.NET)

- [ ] 1.1 Remover SimpleSyncUseCase.cs e validar que dotnet build passa
- [ ] 1.2 Remover Domain/ProcessInfoService.cs e validar que dotnet build passa

## 2. Remover código morto do frontend (Vue)

- [ ] 2.1 Remover SyncButton.vue e validar que npm run build passa
- [ ] 2.2 Remover UserMenu.vue e validar que npm run build passa
- [ ] 2.3 Remover counter.ts e validar que npm run build passa

## 3. Validacao final

- [ ] 3.1 Rodar dotnet build PlexAutoplay.slnx -c Release e validar exit code 0
- [ ] 3.2 Rodar npm run build no frontend e validar exit code 0
- [ ] 3.3 Rodar openspec validate dead-code-removal --strict e validar PASS
