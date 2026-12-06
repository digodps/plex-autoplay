## Design

Arquivo: `src/PlexAutoplay.Web/src/views/LoginView.vue`

### Layout

**Atual:**
```html
<div class="min-h-screen flex items-center justify-center bg-bg-primary px-4">
  <div class="w-full max-w-md">
```

**Novo:**
```html
<div class="min-h-screen bg-bg-primary px-4 flex items-start justify-center pt-8 md:items-center md:pt-0">
  <div class="w-full max-w-md">
```

Mudanças:
- `md:items-center` — em telas md+, mantém centralização vertical
- `flex items-start` — no mobile, alinha ao topo
- `pt-8 md:pt-0` — padding top de 32px no mobile, zero no desktop

### Espaçamentos (mobile-first)

Reduzir espaçamentos verticais no mobile:

- Logo container: `mb-4` → `mb-3`
- Header card: `mb-6` → `mb-4`
- Card padding: `p-6` → `px-4 py-5`

No desktop (`md:`):
- Logo: `mb-4` (voltar ao normal)
- Header: `mb-6`
- Card: `p-6`

### Regras
- Somente ajustes de layout/CSS no LoginView.vue
- Não alterar lógica do form, stores, ou i18n
- Manter os mesmos data-testid (para E2E)
