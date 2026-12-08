import { test, expect } from '../fixtures/test-fixtures';
import { loginAsAdmin } from '../utils/auth';
import { SettingsPage } from '../page-objects/SettingsPage';
import { Navbar } from '../page-objects/Navbar';
import { TEST_PASSWORD } from '../utils/testPassword';

// As tabs da UI atual são plex | theme | security (o antigo layout com
// "General" e "Advanced" foi removido no redesign de configurações).
test.describe('Settings', () => {
  test('SET-01: Plex — media roots persistem após salvar + reload', async ({ page }) => {
    await loginAsAdmin(page);

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('plex');

    // O PUT /api/settings valida a URL do Plex (ambiente novo está vazio) e
    // exige que cada media root seja um diretório absoluto EXISTENTE no
    // servidor — /media é o bind mount do ambiente de teste (test-media).
    await settings.setPlexUrl('http://plex-mock:32400');
    await settings.setPlexToken('mock-token-123');

    await settings.addMediaRoot('/media');
    await settings.saveSettings();

    await page.reload();
    await page.waitForURL((url) => url.pathname === '/settings');
    await settings.mediaRootItem
      .filter({ hasText: '/media' })
      .waitFor({ state: 'visible' });
  });

  test('SET-02: Plex — URL + token salvos, validação identity sucesso/erro', async ({ page }) => {
    await loginAsAdmin(page);

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('plex');

    // Sucesso: o serviço plex-mock (docker-compose.test.yml) responde
    // /identity com o XML que o backend espera. O navegador aciona a API
    // real (/api/plex/identity) — a chamada app->Plex acontece no servidor,
    // então não há mock em nível de browser neste fluxo.
    await settings.setPlexUrl('http://plex-mock:32400');
    await settings.setPlexToken('mock-token-123');
    await settings.validatePlexConnection();

    // Erro: mesmo host, porta fechada -> success:false e bloco de erro na UI
    await settings.setPlexUrl('http://plex-mock:9999');
    await settings.expectPlexConnectionError();
  });

  test('SET-03: Theme — radio auto/light/dark aplica + persiste reload', async ({ page }) => {
    await loginAsAdmin(page);

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('theme');

    await settings.selectTheme('dark');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');

    // O tema persiste em localStorage + /api/theme e é reaplicado no boot.
    // (predicate: após o clickTab a URL carrega ?tab=theme e o glob
    // '**/settings' não casa com a query string)
    await page.reload();
    await page.waitForURL((url) => url.pathname === '/settings');
    await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
  });

  test('SET-04: Security — troca de senha: muda, loga com a nova, restaura', async ({ page }) => {
    const original = TEST_PASSWORD;
    // Senha temporária única por run: o backend rejeita reaproveitamento das
    // últimas 5 senhas, e um valor fixo entraria na história entre runs.
    const temp = `@Admin${Math.floor(10000 + Math.random() * 90000)}`;

    await loginAsAdmin(page, original);

    const settings = new SettingsPage(page);
    await settings.goto();
    await settings.clickTab('security');

    // Troca para a senha temporária e valida com o login real dela.
    await settings.changePassword(original, temp);

    const navbar = new Navbar(page);
    await navbar.logout();

    await loginAsAdmin(page, temp);
    await page.waitForURL((url) => !url.pathname.startsWith('/login'), { timeout: 15000 });

    // Restaura a senha original (os demais specs dependem dela).
    await settings.goto();
    await settings.clickTab('security');
    await settings.changePassword(temp, original);

    // Última verificação: a senha original voltou a valer.
    await navbar.logout();
    await loginAsAdmin(page, original);
    await page.waitForURL((url) => !url.pathname.startsWith('/login'), { timeout: 15000 });
  });
});
