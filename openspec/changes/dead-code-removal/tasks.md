# Tasks

## 0. Baseline Build

- [x] 0.1 Executar dotnet build PlexAutoplay.slnx -c Release como baseline (antes de remover qualquer arquivo) — BUILD SUCESSO (20 warnings, 0 errors)
- [x] 0.2 Executar npm run build no frontend como baseline (antes de remover qualquer arquivo) — BUILD SUCESSO (1835 modules)

## 1. Remover código morto do backend (.NET)

- [x] 1.1 Remover SimpleSyncUseCase.cs e validar que dotnet build passa — BUILD PASS (20 warnings, 0 errors)
- [x] 1.2 Remover Domain/ProcessInfoService.cs e validar que dotnet build passa — BUILD PASS (20 warnings, 0 errors)

## 2. Remover código morto do frontend (Vue)

- [x] 2.1 Remover SyncButton.vue e validar que npm run build passa — BUILD PASS (1835 modules)
- [x] 2.2 Remover UserMenu.vue e validar que npm run build passa — BUILD PASS (1835 modules)
- [x] 2.3 Remover counter.ts e validar que npm run build passa — BUILD PASS (1835 modules)

## 3. Validacao final

- [x] 3.1 Rodar dotnet build PlexAutoplay.slnx -c Release e validar exit code 0 — EXIT CODE 0
- [x] 3.2 Rodar npm run build no frontend e validar exit code 0 — EXIT CODE 0
- [x] 3.3 Rodar openspec validate dead-code-removal --strict e validar PASS — VALIDATION PASS
