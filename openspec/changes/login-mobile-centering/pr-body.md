## Resumo
Melhorar centralização da tela de login no mobile. Removida a centralização vertical total que empurrava o formulário pro meio da tela, com muito espaço vazio no topo.

## Alterações
- `src/PlexAutoplay.Web/src/views/LoginView.vue` — ajustes de layout responsivo

## Mudanças
- Container principal: `items-center` → `items-start` no mobile, `md:items-center` em telas maiores
- Padding top: `pt-8` no mobile, `md:pt-0` no desktop
- Logo spacing: `mb-3` no mobile, `md:mb-4` no desktop
- Card padding: `px-4 py-5` no mobile, `md:p-6` no desktop
- Header spacing: `mb-4` no mobile, `md:mb-6` no desktop

## Build
- `pnpm run build` ✓ passou
