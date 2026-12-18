/**
 * Senha do admin usada pelos testes E2E.
 *
 * Defina TEST_ADMIN_PASSWORD no ambiente para sobrescrever. O fallback é
 * uma decisão residual documentada: o app é stateful (SQLite) e entre runs,
 * quando PASSWORD_RESET não reabre o setup, a senha precisa ser conhecida
 * para o login. O banco de teste é descartável (container E2E).
 */
export const TEST_PASSWORD: string = process.env.TEST_ADMIN_PASSWORD?.trim() || '@Admin123';
