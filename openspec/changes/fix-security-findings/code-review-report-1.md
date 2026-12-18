# Code Review Report — fix-security-findings (Run #1)

**STATUS:** FAIL

## Summary

| Metric | Value |
|--------|-------|
| Build | ✅ PASS |
| Lint Errors | 0 |
| Lint Warnings | 0 |
| OWASP Top 10 Hits | 44 |
| NIST SSDF Hits | 4 |
| Clean Code Hits | 1768 |
| SOLID Hits | 84 |
| **Critical Findings** | **44** |
| **Warnings** | **1856** |
| **Info** | **0** |


## 🔴 Critical Findings

1. **[OWASP Top 10]** `scripts/generate-report.py:30` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `names = git(repo, "diff", "--name-status", f"{base}...HEAD")`

2. **[OWASP Top 10]** `scripts/generate-report.py:35` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `stats = git(repo, "diff", "--numstat", f"{base}...HEAD")`

3. **[OWASP Top 10]** `scripts/generate-report.py:113` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `f'<div class="file" style="color:{color}">'`

4. **[OWASP Top 10]** `scripts/generate-report.py:114` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `f'{icon} <b>{html.escape(name)}</b> <span class="stat">+{add} -{dele}</span>'`

5. **[OWASP Top 10]** `scripts/generate-report.py:115` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `f' <span class="tag">{status}</span></div>'`

6. **[OWASP Top 10]** `scripts/generate-report.py:125` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `head = f'{html.escape(name)}/ <span class="stat">+{add} -{dele}</span>'`

7. **[OWASP Top 10]** `scripts/generate-report.py:127` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `lines.append(f'<details class="dir"><summary>{head}</summary>')`

8. **[OWASP Top 10]** `scripts/generate-report.py:132` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `lines.append(f'<div class="emptydir">{head}</div>')`

9. **[OWASP Top 10]** `scripts/generate-report.py:146` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `out.append(f'<pre><code class="lang-{html.escape(m.group(1) or "")}">{html.escap`

10. **[OWASP Top 10]** `scripts/generate-report.py:151` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `out.append(f"<h{level}>{inline(block[level + 1:].strip())}</h{level}>")`

11. **[OWASP Top 10]** `scripts/generate-report.py:155` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `lis = "".join(f"<li>{inline(i)}</li>" for i in items)`

12. **[OWASP Top 10]** `scripts/generate-report.py:156` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `out.append(f"<ul>{lis}</ul>")`

13. **[OWASP Top 10]** `scripts/generate-report.py:158` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `out.append(f"<p>{inline(block)}</p>")`

14. **[OWASP Top 10]** `scripts/generate-report.py:237` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `f"<details><summary>📋 {html.escape(r['file'])} — <span {badge}>{r['status']}</sp`

15. **[OWASP Top 10]** `scripts/generate-report.py:238` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `f"{md_to_html(r['content'])}"`

16. **[OWASP Top 10]** `scripts/generate-report.py:243` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `qa_sections += f'<li><a href="{html.escape(u)}">{html.escape(u)}</a></li>'`

17. **[OWASP Top 10]** `scripts/generate-report.py:252` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `ev_html += f'<li><a href="{html.escape(link)}">{html.escape(rel)}</a></li>'`

18. **[OWASP Top 10]** `src/PlexAutoplay.Api/Middleware/GlobalExceptionMiddleware.cs:41` — A01:2021 — Broken Access Control: wildcard CORS or missing auth check
   - **Recommendation:** Implement explicit authorization checks; restrict CORS to allowed origins.
   - **Code:** `UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized"),`

19. **[OWASP Top 10]** `src/PlexAutoplay.Api/Endpoints/FileSystemEndpoints.cs:71` — A01:2021 — Broken Access Control: wildcard CORS or missing auth check
   - **Recommendation:** Implement explicit authorization checks; restrict CORS to allowed origins.
   - **Code:** `catch (UnauthorizedAccessException)`

20. **[OWASP Top 10]** `src/PlexAutoplay.Api/wwwroot/assets/ChangePasswordView-DFTi9633.js:1` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,c a`

21. **[OWASP Top 10]** `src/PlexAutoplay.Api/wwwroot/assets/SetupView-BxxNq2g6.js:1` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,c a`

22. **[OWASP Top 10]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:1` — A01:2021 — Broken Access Control: wildcard CORS or missing auth check
   - **Recommendation:** Implement explicit authorization checks; restrict CORS to allowed origins.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";function t(e){let t=Object.cr`

23. **[OWASP Top 10]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:4` — A01:2021 — Broken Access Control: wildcard CORS or missing auth check
   - **Recommendation:** Implement explicit authorization checks; restrict CORS to allowed origins.
   - **Code:** ``:t.breakLineCode,o=t.needIndent?t.needIndent:n!==`arrow`,s=e.helpers||[],c=Ld(e`

24. **[OWASP Top 10]** `src/PlexAutoplay.Api/wwwroot/assets/auth-BSZKky7H.js:1` — A01:2021 — Broken Access Control: wildcard CORS or missing auth check
   - **Recommendation:** Implement explicit authorization checks; restrict CORS to allowed origins.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";import{G as t,n,u as r,x as i`

25. **[OWASP Top 10]** `src/PlexAutoplay.Web/src/views/SeriesListView.vue:230` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `from { opacity: 0; transform: translateY(12px); }`

26. **[OWASP Top 10]** `src/PlexAutoplay.Web/src/components/Table.vue:127` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `{{ t('common.page') }} {{ pagination.page }} {{ t('common.of') }} {{ Math.ceil(p`

27. **[OWASP Top 10]** `src/PlexAutoplay.Web/src/components/Modal.vue:101` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `from { opacity: 0; }`

28. **[OWASP Top 10]** `src/PlexAutoplay.Web/src/components/Modal.vue:106` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `from { opacity: 1; }`

29. **[OWASP Top 10]** `src/PlexAutoplay.Infrastructure/Auth/InMemoryFailedLoginTracker.cs:54` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `_logger.LogDebug("Failed login recorded for {Username} from {IpAddress}. Attempt`

30. **[OWASP Top 10]** `src/PlexAutoplay.Infrastructure/Auth/InMemoryFailedLoginTracker.cs:74` — A03:2021 — Injection: potential SQL/command injection
   - **Recommendation:** Use parameterized queries; sanitize all user inputs.
   - **Code:** `_logger.LogDebug("Failed login counter reset for {Username} from {IpAddress}", u`

31. **[OWASP Top 10]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:188` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `var longPassword = "A".PadRight(129, 'a') + "1!";`

32. **[OWASP Top 10]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:197` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `var shortPassword = "Aaaaaa1";`

33. **[OWASP Top 10]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:205` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `var password = "Aaaaaa1"; // 7 chars`

34. **[OWASP Top 10]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:213` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `var password = "Aaaaaa1!"; // 8 chars with all requirements`

35. **[OWASP Top 10]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:222` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `var password = "A".PadRight(125, 'a') + "A1!";`

36. **[OWASP Top 10]** `tests/e2e/utils/auth.ts:51` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('clearAuth - password reset to default via API');`

37. **[OWASP Top 10]** `tests/e2e/utils/auth.ts:55` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('clearAuth - password reset blocked (already configured), skipping')`

38. **[OWASP Top 10]** `tests/e2e/utils/auth.ts:58` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('clearAuth - password reset failed (may not be needed):', e);`

39. **[OWASP Top 10]** `tests/e2e/utils/auth.ts:87` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('clearAuth - content includes password-input:', content.includes('pa`

40. **[OWASP Top 10]** `tests/e2e/utils/auth.ts:89` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('clearAuth - password input visible');`

41. **[OWASP Top 10]** `tests/e2e/utils/testPassword.ts:9` — A07:2021 — Broken Authentication: hardcoded/weak credentials
   - **Recommendation:** Use environment variables or secret management; enforce strong password policies.
   - **Code:** `export const TEST_PASSWORD: string = process.env.TEST_ADMIN_PASSWORD?.trim() || `

42. **[OWASP Top 10]** `tests/e2e/tests/auth.spec.ts:34` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('Page content includes password-input:', content.includes('password-`

43. **[OWASP Top 10]** `tests/e2e/tests/auth.spec.ts:43` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('Page content includes password-input:', content.includes('password-`

44. **[OWASP Top 10]** `tests/e2e/tests/auth.spec.ts:71` — A09:2021 — Insufficient Logging: sensitive data in logs
   - **Recommendation:** Never log passwords, tokens, or secrets; use structured logging.
   - **Code:** `console.log('After gotoChangePassword, URL:', page.url());`


## ⚠️ Warnings

1. **[NIST SSDF]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:1` — NIST SSDF: Missing input validation / empty catch block
   - **Recommendation:** Validate all inputs; never swallow exceptions silently.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";function t(e){let t=Object.cr`

2. **[NIST SSDF]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:2` — NIST SSDF: Missing input validation / empty catch block
   - **Recommendation:** Validate all inputs; never swallow exceptions silently.
   - **Code:** ``))),e[Vs]=Rs(i);let a=r||i.props&&i.props.type===`number`;Cs(e,t?`change`:`inpu`

3. **[NIST SSDF]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:3` — NIST SSDF: Missing input validation / empty catch block
   - **Recommendation:** Validate all inputs; never swallow exceptions silently.
   - **Code:** ``,vd=`\u2028`,yd=`\u2029`;function bd(e){let t=e,n=0,r=1,i=1,a=0,o=e=>t[e]===gd&`

4. **[NIST SSDF]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:4` — NIST SSDF: Missing input validation / empty catch block
   - **Recommendation:** Validate all inputs; never swallow exceptions silently.
   - **Code:** ``:t.breakLineCode,o=t.needIndent?t.needIndent:n!==`arrow`,s=e.helpers||[],c=Ld(e`

5. **[Clean Code]** `eslint.config.js:68` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `URL: "readonly",`

6. **[Clean Code]** `scripts/generate-report.py:2` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"""Gera relatório HTML consolidado de uma change OpenSpec.`

7. **[Clean Code]** `scripts/generate-report.py:15` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ICON = {"A": "✅", "M": "🛠️", "D": "❌", "R": "➡️", "T": "📝", "?": "📂"}`

8. **[Clean Code]** `scripts/generate-report.py:16` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `COLOR = {"A": "#16a34a", "M": "#d97706", "D": "#dc2626", "R": "#2563eb", "T": "#`

9. **[Clean Code]** `scripts/generate-report.py:20` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `r = subprocess.run(["git", "-C", repo, *args], capture_output=True, text=True)`

10. **[Clean Code]** `scripts/generate-report.py:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `names = git(repo, "diff", "--name-status", f"{base}...HEAD")`

11. **[Clean Code]** `scripts/generate-report.py:32` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `m = re.match(r"([ACDMRT])\d*\t(.+)", line)`

12. **[Clean Code]** `scripts/generate-report.py:32` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `m = re.match(r"([ACDMRT])\d*\t(.+)", line)`

13. **[Clean Code]** `scripts/generate-report.py:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `stats = git(repo, "diff", "--numstat", f"{base}...HEAD")`

14. **[Clean Code]** `scripts/generate-report.py:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `unstaged = git(repo, "diff", "--name-status", "HEAD")`

15. **[Clean Code]** `scripts/generate-report.py:48` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `m = re.match(r"([ACDMRT ])\t(.+)", line)`

16. **[Clean Code]** `scripts/generate-report.py:48` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `m = re.match(r"([ACDMRT ])\t(.+)", line)`

17. **[Clean Code]** `scripts/generate-report.py:51` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `stats_u = git(repo, "diff", "--numstat", "HEAD")`

18. **[Clean Code]** `scripts/generate-report.py:83` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `is_file = i == len(parts) - 1`

19. **[Clean Code]** `scripts/generate-report.py:105` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"""HTML recursivo estilo árvore (detalhes aninhados)."""`

20. **[Clean Code]** `scripts/generate-report.py:110` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `icon = ICON.get(status, "📄")`

21. **[Clean Code]** `scripts/generate-report.py:111` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `color = COLOR.get(status, "#64748b")`

22. **[Clean Code]** `scripts/generate-report.py:144` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `m = re.match(r"```(\w+)?\n(.*?)\n```$", block, flags=re.S)`

23. **[Clean Code]** `scripts/generate-report.py:163` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s = html.escape(s)`

24. **[Clean Code]** `scripts/generate-report.py:164` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s = re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", s)`

25. **[Clean Code]** `scripts/generate-report.py:165` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s = re.sub(r"`([^`]+)`", r"<code>\1</code>", s)`

26. **[Clean Code]** `scripts/generate-report.py:166` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s = re.sub(r"\[([^\]]+)\]\(([^)]+)\)", r'<a href="\2">\1</a>', s)`

27. **[Clean Code]** `scripts/generate-report.py:176` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `m = re.match(r"qa-report-(\d+)(?:-final)?\.md$", name)`

28. **[Clean Code]** `scripts/generate-report.py:184` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"status": "PASS" if re.search(r"^PASS\b", content, re.M) else ("FAIL" if re.sear`

29. **[Clean Code]** `scripts/generate-report.py:200` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `p = os.path.join(repo, rel)`

30. **[Clean Code]** `scripts/generate-report.py:213` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ap = argparse.ArgumentParser(description="Relatório HTML OpenSpec")`

31. **[Clean Code]** `scripts/generate-report.py:216` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ap.add_argument("--base", default=None, help="commit base do diff (padrão: merge`

32. **[Clean Code]** `scripts/generate-report.py:224` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `base = args.base or git(repo, "merge-base", "main", "HEAD") or git(repo, "rev-pa`

33. **[Clean Code]** `scripts/generate-report.py:235` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `badge = 'class="badge pass"' if r["status"] == "PASS" else ('class="badge fail"'`

34. **[Clean Code]** `scripts/generate-report.py:255` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `html_doc = f"""<!DOCTYPE html>`

35. **[Clean Code]** `scripts/generate-report.py:293` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `<p class="meta">Totais: A={totals['A']} M={totals['M']} D={totals['D']} R={total`

36. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:86` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("Plex não configurado (URL/Token vazio) — pulando ciclo de poll`

37. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:115` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(m => new MarkerInfo(m.Kind, m.StartMs, m.EndMs))`

38. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:118` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var upcoming = markers.Where(m => session.PositionMs < m.StartMs)`

39. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:119` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderBy(m => m.StartMs)`

40. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:151` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(m => new MarkerInfo(m.Kind, m.StartMs, m.EndMs))`

41. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:209` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(v => v.Attribute("viewOffset") != null && v.Attribute("ratingKey") != nul`

42. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:220` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var player = video.Elements("Player").FirstOrDefault(p => p.Attribute("state")?.`

43. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:306` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("Trying PMS proxy seek for {Product} (machineId={Mid})", sessio`

44. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:313` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Skip não suportado para {Product} — {Platform} ({Version`

45. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:357` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Seek via PMS proxy ok ({Product} {Mid}, ->{Ms}ms)", sess`

46. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:361` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("PMS proxy seek returned {StatusCode} ({Product} {Mid})", respo`

47. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexAutoSkipBackgroundService.cs:365` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug(ex, "PMS proxy seek failed ({Product} {Mid})", session.Product,`

48. **[Clean Code]** `src/PlexAutoplay.Web/vite.config.ts:10` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function cspNoncePlugin(): Plugin {`

49. **[Clean Code]** `src/PlexAutoplay.Web/tailwind.config.js:25` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DEFAULT: 'var(--success-text)',`

50. **[Clean Code]** `src/PlexAutoplay.Web/tailwind.config.js:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DEFAULT: 'var(--warning-text)',`

51. **[Clean Code]** `src/PlexAutoplay.Web/tailwind.config.js:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DEFAULT: 'var(--danger-text)',`

52. **[Clean Code]** `src/PlexAutoplay.Web/tailwind.config.js:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DEFAULT: 'var(--info-text)',`

53. **[Clean Code]** `src/PlexAutoplay.Api/Program.cs:45` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `builder.Host.ConfigureServices(s => s.Configure<HostOptions>(o => o.BackgroundSe`

54. **[Clean Code]** `src/PlexAutoplay.Api/Program.cs:129` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log.Fatal("DISABLE_RATE_LIMITING=true é ignorado em Production. Rate limiting pe`

55. **[Clean Code]** `src/PlexAutoplay.Api/Program.cs:134` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log.Information("Rate limiting: ENABLED");`

56. **[Clean Code]** `src/PlexAutoplay.Api/Program.cs:139` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log.Warning("Rate limiting: DISABLED (não-Production)");`

57. **[Clean Code]** `src/PlexAutoplay.Application/PasswordPolicy.cs:46` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (opts.RequireSpecialChar && !password.Any(c => !char.IsLetterOrDigit(c)))`

58. **[Clean Code]** `src/PlexAutoplay.Application/LibraryLocationResolver.cs:122` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `foreach (var loc in lib.Locations.Where(l => !string.IsNullOrEmpty(l)))`

59. **[Clean Code]** `src/PlexAutoplay.Application/LibraryLocationResolver.cs:240` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var lastNonEmpty = parts.Reverse().FirstOrDefault(p => !string.IsNullOrWhiteSpac`

60. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:109` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] Iniciando filesystem-aware sync (mode={Mode})", re`

61. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:114` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError("[FSA] DeltaEpisode mode requer EpisodeRatingKey");`

62. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:128` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var showLibraries = librariesResult.Failed ? (IReadOnlyList<PlexLibraryDto>)[] :`

63. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:132` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var libraryDict = showLibraries.ToDictionary(l => l.Key, l => l);`

64. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:149` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `targetSeries = seriesIndex.FirstOrDefault(i => i.Series.RatingKey == request.Ser`

65. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:152` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("[FSA] Série {SeriesKey} não encontrada no Plex", request.Ser`

66. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:159` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] Disco: {DiskSeries} séries indexadas de disco, {Pl`

67. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:170` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Marcadores existentes carregados em bulk: {Count} pares `

68. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:175` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] Série do disco: {Series} ({Count} episódios)", sca`

69. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:181` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("[FSA] Série não encontrada no Plex: {Series}", scan.SeriesNa`

70. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:205` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(e => !string.IsNullOrEmpty(e.ParentRatingKey) && e.ParentRatingKey.Contai`

71. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:209` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Batch fetch: {Count} episódios obtidos por sectionKey {S`

72. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:214` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Batch fetch retornou 0 para esta série, fallback para pe`

73. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:220` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Batch fetch falhou ou vazio, fallback para per-series");`

74. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:226` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Batch fetch exception: {Error}, fallback para per-series`

75. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:232` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("[FSA] Falha ao buscar episódios de {Series}: {Error}", plexS`

76. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:257` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Biblioteca persistida: {Title} ({Key})", plexLib.Title, `

77. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:287` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var plexEp = plexEpisodes.FirstOrDefault(e =>`

78. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:292` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("[FSA] Episódio não encontrado no Plex: {EpId} (S{Season}E{Ep`

79. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:349` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] SKIP ({Mode}): {EpId}", scanForce, epId);`

80. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:366` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] SKIP (intro existente): {EpId}", epId);`

81. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:378` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("[FSA] Arquivo não encontrado: {Path}", localPath ?? "null");`

82. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:406` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] episodesToDetect.Count={Count}", episodesToDetect.`

83. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:409` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Processando {Count} episódios em paralelo (4 FFmpeg)", e`

84. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:439` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] Detectando marcadores: {EpId} ({Path})", epId, loc`

85. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:442` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] Detectados {Count} marcadores para {EpId}", marker`

86. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:492` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `markers.Select(m => new Marker`

87. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:511` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] Marcadores inseridos atomicamente: {EpId} | {Inser`

88. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:516` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "[FSA] Erro ao persistir episódio/marcadores {EpId}: {Error`

89. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:519` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (ex.Message.Contains("UNIQUE") || ex.Message.Contains("constraint"))`

90. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:528` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Episódio/marcadores já existem (ignora): {EpId}", epId);`

91. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:559` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `introStartMs = markers.FirstOrDefault(m => m.Kind == "intro")?.StartMs,`

92. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:560` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `introEndMs = markers.FirstOrDefault(m => m.Kind == "intro")?.EndMs,`

93. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:561` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `creditsStartMs = markers.FirstOrDefault(m => m.Kind == "credits")?.StartMs,`

94. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:562` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `creditsEndMs = markers.FirstOrDefault(m => m.Kind == "credits")?.EndMs`

95. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:576` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "[FSA] Erro ao detectar marcadores: {EpId}", epId);`

96. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:610` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[FSA] Conclusão: {Series} séries, {Episodes} episódios, `

97. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:648` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("[FSA] Falha ao carregar séries da biblioteca {Library} ({Key`

98. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:690` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var target = index.FirstOrDefault(i => i.Series.RatingKey == request.SeriesKey);`

99. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:697` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(i => !string.IsNullOrEmpty(scan.LibraryKey) && i.Library.Key == scan.Libr`

100. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:701` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var exact = preferred.FirstOrDefault(i => i.NormalizedTitle == diskName)`

101. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:702` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `?? index.FirstOrDefault(i => i.NormalizedTitle == diskName);`

102. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:708` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(i => NameMatches(diskName, i.NormalizedTitle))`

103. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:709` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderByDescending(i => ScoreTokens(diskName, i.NormalizedTitle))`

104. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:716` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] Lookup fuzzy: disco '{Disk}' ↔ Plex '{Plex}' ({Library})`

105. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:726` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return diskTokens.Count(t => plexTokens.Contains(t));`

106. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:739` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[FSA] EnqueueEpisodeTrace: {EpisodeTitle}", episodeTitle);`

107. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:787` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var shared = diskTokens.Count(t => plexSet.Contains(t));`

108. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:811` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (var i = 0; i + 1 < text.Length; i++)`

109. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:828` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System`

110. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:891` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(d => !System.IO.Path.GetFileName(d).StartsWith('.'))`

111. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:909` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var lib = libraries.FirstOrDefault(l => l.Key == request.LibraryKey);`

112. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:948` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(f => IsVideoFile(f))`

113. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:964` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var lib = libraries.FirstOrDefault(l => l.Key == request.LibraryKey);`

114. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:1026` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(d => !System.IO.Path.GetFileName(d).StartsWith('.'))`

115. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", "═══ INÍCIO SINCRONIZAÇÃO UNIFICADA ═══");`

116. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:81` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[CACHE] {markersWithExistingMarkers.Count} episódios já pos`

117. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:85` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", "[CACHE] AVISO: nenhum episódio com marcadores encontrado `

118. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:96` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var showLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToLis`

119. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:97` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var movieLibraries = librariesResult.Libraries.Where(l => l.Type == "movie").ToL`

120. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:112` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[BIBLIOTECA] Iniciando: \"{lib.Title}\" (Key: {lib.Key})");`

121. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:116` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var existingLib = localLibs.FirstOrDefault(l => l.RatingKey == lib.Key);`

122. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:127` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[BIBLIOTECA] ✓ INSERIDA: \"{lib.Title}\" (Key: {lib.Key})")`

123. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:139` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[BIBLIOTECA] ↻ ATUALIZADA: \"{lib.Title}\" (Key: {lib.Key})`

124. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:146` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", $"[BIBLIOTECA {lib.Key}] Falha ao buscar séries: {seriesRe`

125. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:153` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var plexSeriesKeys = plexSeries.Select(s => s.RatingKey).ToHashSet();`

126. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:154` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var localSeriesKeys = localSeriesList.Select(s => s.RatingKey).ToHashSet();`

127. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:170` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var existingSeries = localSeriesList.FirstOrDefault(s => s.RatingKey == plexSeri`

128. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:183` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[SÉRIE] ✓ INSERIDA: \"{plexSerie.Title}\" (Key: {plexSerie.`

129. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:197` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[SÉRIE] ↻ ATUALIZADA: \"{plexSerie.Title}\" (Key: {plexSeri`

130. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:202` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(e => !string.IsNullOrEmpty(e.ParentRatingKey) && e.ParentRatingKey == ple`

131. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:206` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var plexEpisodeKeys = plexEpisodes.Select(e => e.RatingKey).ToHashSet();`

132. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:211` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("[BIBLIOTECA {LibKey}] Série {SeriesKey} não retornou episódi`

133. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:220` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `plexEpisodeKeys = plexEpisodes.Select(e => e.RatingKey).ToHashSet();`

134. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:224` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var localEpisodeKeys = localEpisodes.Select(e => e.RatingKey).ToHashSet();`

135. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:264` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[EP {plexEp.RatingKey}] ⏭ PULADO (já tem marcadores): S{ple`

136. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:285` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[EP {plexEp.RatingKey}] 🎬 INTRO: {detectionResult.IntroStar`

137. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:297` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[EP {plexEp.RatingKey}] 🎬 CREDITS: {detectionResult.Credits`

138. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:318` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "error", $"[EP {plexEp.RatingKey}] ✗ ERRO: {detectionResult.ErrorMess`

139. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:327` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanEp = localEpisodes.FirstOrDefault(e => e.RatingKey == orphanKey);`

140. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:330` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", $"[EP] ✗ REMOVIDO (órfão): \"{orphanEp?.Title ?? "desconhe`

141. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:341` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanSeries = localSeriesList.FirstOrDefault(s => s.RatingKey == orphanKey)`

142. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:344` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", $"[SÉRIE] ✗ REMOVIDA (órfã): \"{orphanSeries?.Title ?? "de`

143. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:347` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"[BIBLIOTECA {lib.Key}] Concluída - {FormatDuration(libStopw`

144. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:351` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var allLocalLibs = (await _libraryRepo.GetAllAsync()).Where(l => l.Type == "show`

145. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:352` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var allPlexLibKeys = showLibraries.Select(l => l.Key).ToHashSet();`

146. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:353` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanLibKeys = allLocalLibs.Where(l => !allPlexLibKeys.Contains(l.RatingKey`

147. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:358` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanLib = allLocalLibs.FirstOrDefault(l => l.RatingKey == orphanKey);`

148. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:361` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", $"[BIBLIOTECA] ✗ REMOVIDA (órfã): \"{orphanLib?.Title ?? "`

149. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:371` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var existingLib = localLibs.FirstOrDefault(l => l.RatingKey == lib.Key);`

150. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:397` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var allLocalMovieLibs = (await _libraryRepo.GetAllAsync()).Where(l => l.Type == `

151. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:398` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var allPlexMovieLibKeys = movieLibraries.Select(l => l.Key).ToHashSet();`

152. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:399` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanMovieLibKeys = allLocalMovieLibs.Where(l => !allPlexMovieLibKeys.Conta`

153. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:404` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanLib = allLocalMovieLibs.FirstOrDefault(l => l.RatingKey == orphanKey);`

154. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:425` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "info", $"═══ FIM SINCRONIZAÇÃO UNIFICADA - {FormatDuration(overallSt`

155. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:453` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", "═══ SINCRONIZAÇÃO CANCELADA ═══");`

156. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:474` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "error", $"═══ FIM SINCRONIZAÇÃO (FALHA) - {ex.Message} ═══");`

157. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:524` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "debug", $"[BIBLIOTECA {libraryKey}] Bulk fetch: {bulkResult.Episodes`

158. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:529` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", $"[BIBLIOTECA {libraryKey}] Bulk fetch falhou/vazio, fallb`

159. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs:541` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log(jobId, "warning", $"[BIBLIOTECA {libraryKey}] Fallback per-series falhou par`

160. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:59` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[EP {RatingKey}] ⏭ SKIP (fast path - known markers set): {Epis`

161. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:69` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[EP {RatingKey}] ⏭ SKIP (fallback path - db check): {EpisodeId`

162. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:91` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (_chromaprintDetector?.IsAvailable == true && !chapterMarkers.Any(m => m.Kind`

163. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:104` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (_blackFrameDetector?.IsAvailable == true && !chapterMarkers.Any(m => m.Kind `

164. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:144` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `markers.Select(m => m with { Origin = origin ?? m.Origin }));`

165. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:146` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var detectedTypes = markers.Select(m => m.Kind).Distinct().ToList();`

166. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:172` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[EP {RatingKey}] ✅ PROCESSADO COM SUCESSO: {EpisodeId} |`

167. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:177` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[EP {RatingKey}] = INALTERADO (marcadores já existentes)`

168. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:189` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "[EP {RatingKey}] ✗ ERRO DETECÇÃO: {EpisodeId} | {Error}", `

169. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:225` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var rollCredits = segments.Where(s => s.Kind == "roll_credits").ToList();`

170. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:226` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var cardCredits = segments.Where(s => s.Kind == "card").ToList();`

171. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:229` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `? rollCredits.OrderByDescending(s => s.DurationMs).First()`

172. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/MarkerDetectionService.cs:230` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `: cardCredits.OrderByDescending(s => s.DurationMs).First();`

173. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:42` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", "═══ INÍCIO MARCADORES ═══", jobId, scanJobLogs);`

174. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:49` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"═══ FIM MARCADORES (FALHA) - {FormatDuration(overallStopwatch.Elap`

175. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:53` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToL`

176. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:73` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("warning", $"[BIBLIOTECA {lib.Key}] Falha ao buscar episódios: {episodesResu`

177. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:77` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA {lib.Key}] \"{lib.Title}\" - {episodesResult.Episodes.`

178. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:80` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var seeds = episodesResult.Episodes.Select(e => new EpisodeSeed(`

179. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:94` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA {lib.Key}] Concluída: processados={summary.Processed} `

180. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:95` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA {lib.Key}] Total - {FormatDuration(libStopwatch.Elapse`

181. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:100` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("error", $"[BIBLIOTECA {lib.Key}] Erro ao escanear: {ex.Message} - {FormatDu`

182. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/EpisodeMarkerSyncUseCase.cs:106` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"═══ FIM MARCADORES - {FormatDuration(overallStopwatch.Elapsed)} ══`

183. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:53` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"═══ FIM CATÁLOGO (FALHA) - {FormatDuration(overallStopwatch.Elapse`

184. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:57` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToL`

185. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:58` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var movieLibraries = librariesResult.Libraries.Where(l => l.Type == "movie").ToL`

186. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:64` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var plexLibraryKeys = new HashSet<string>(allLibs.Select(l => l.Key));`

187. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:66` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var localLibraryKeys = new HashSet<string>(localLibraries.Select(l => l.RatingKe`

188. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA] Coletada: \"{plexLib.Title}\" (Key: {plexLib.Key}, Ti`

189. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:96` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanLib = localLibraries.FirstOrDefault(l => l.RatingKey == orphanKey);`

190. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:99` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("warning", $"[BIBLIOTECA] ✗ REMOVIDA (órfã): \"{orphanLib?.Title ?? "desconh`

191. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:105` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA] Bulk upsert: {librariesToUpsert.Count} coletadas, {li`

192. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:120` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("warning", $"[BIBLIOTECA {lib.Key}] Falha ao buscar séries: {seriesResult.Er`

193. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:124` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA {lib.Key}] \"{lib.Title}\" - {seriesResult.Items.Count`

194. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:126` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var plexSeriesKeys = new HashSet<string>(seriesResult.Items.Select(s => s.Rating`

195. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:128` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var localSeriesKeys = new HashSet<string>(localSeries.Select(s => s.RatingKey));`

196. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:158` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanSeriesEntity = localSeries.FirstOrDefault(s => s.RatingKey == orphanKe`

197. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:161` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("warning", $"[SÉRIE] ✗ REMOVIDA (órfã): \"{orphanSeriesEntity?.Title ?? "des`

198. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:164` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA {lib.Key}] Concluída - {FormatDuration(libStopwatch.El`

199. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:178` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA {lib.Key}] \"{lib.Title}\" - {moviesResult.Items.Count`

200. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:180` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var plexMovieKeys = new HashSet<string>(moviesResult.Items.Select(m => m.RatingK`

201. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:182` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var localMovieKeys = new HashSet<string>(localMovies.Select(m => m.RatingKey));`

202. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:201` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[FILME] Coletado: \"{plexMovie.Title}\" (Key: {plexMovie.RatingKey`

203. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:214` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var orphanMovie = localMovies.FirstOrDefault(m => m.RatingKey == orphanKey);`

204. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:217` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("warning", $"[FILME] ✗ REMOVIDO (órfão): \"{orphanMovie?.Title ?? "desconhec`

205. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:220` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[BIBLIOTECA {lib.Key}] Concluída - {FormatDuration(libStopwatch.El`

206. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/CatalogSyncUseCase.cs:225` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"═══ FIM CATÁLOGO - {FormatDuration(overallStopwatch.Elapsed)} ═══"`

207. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:70` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[ESCANEAMENTO] {episodeList.Count} episódios para processar (paral`

208. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:73` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var episodeRatingKeys = episodeList.Select(e => e.RatingKey).ToList();`

209. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:96` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[EP {seed.RatingKey}] ⏭ PULADO (já tem marcador): S{seed.SeasonNum`

210. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:106` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[ESCANEAMENTO] Concluído: 0 processados, {skipped} pulados, 0 erro`

211. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:110` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[ESCANEAMENTO] {toProcess.Count} episódios precisam de detecção, {`

212. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:142` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("warning", $"[EP {ratingKey}] ⏭ PULADO (arquivo não encontrado): {episodeId}`

213. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:168` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[EP {ratingKey}] 🗂 CACHE HIT (skip ffprobe): {episodeId} — {Format`

214. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:201` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[EP {ratingKey}] ⚠ NENHUM MARCADOR DETECTADO: {episodeId} - Total:`

215. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:217` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[EP {ratingKey}] ✓ MARCADOR {marker.Kind.ToUpper()} ADICIONADO: {e`

216. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:221` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[EP {ratingKey}] = MARCADOR {marker.Kind.ToUpper()} JÁ EXISTE: {ep`

217. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:227` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[EP {ratingKey}] ✅ PROCESSADO COM SUCESSO: {episodeId} | Marcadore`

218. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:231` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[EP {ratingKey}] = INALTERADO (marcadores já existentes): {episode`

219. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:241` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("error", $"[EP {ratingKey}] ✗ ERRO: {episodeId} - {FormatDuration(episodeSto`

220. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/LibraryScanUseCase.cs:255` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Log("info", $"[ESCANEAMENTO] Concluído: {processed} processados, {skipped} pulad`

221. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/BlackFrameDetectionService.cs:58` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var rollCredits = segments.Where(s => s.Kind == "roll_credits").ToList();`

222. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/BlackFrameDetectionService.cs:59` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var cardCredits = segments.Where(s => s.Kind == "card").ToList();`

223. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/BlackFrameDetectionService.cs:63` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `? rollCredits.OrderByDescending(s => s.DurationMs).First()`

224. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/BlackFrameDetectionService.cs:64` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `: cardCredits.OrderByDescending(s => s.DurationMs).First();`

225. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/SynchronizationUseCase.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await LogTimedAsync("info", "═══ FIM SINCRONIZAÇÃO (FALHA) ═══", overallStopwatc`

226. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/SynchronizationUseCase.cs:117` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await LogTimedAsync("info", $"═══ FIM SINCRONIZAÇÃO ({job.Status.ToUpper()}) ═══`

227. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/SynchronizationUseCase.cs:127` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await LogTimedAsync("info", "═══ FIM SINCRONIZAÇÃO (CANCELADO) ═══", overallStop`

228. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/SynchronizationUseCase.cs:139` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await LogTimedAsync("info", "═══ FIM SINCRONIZAÇÃO (ERRO) ═══", overallStopwatch`

229. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/SaveMarkerUseCase.cs:39` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.FirstOrDefault(m => string.Equals(m.Kind, kind, StringComparison.OrdinalIgnoreC`

230. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:49` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(e => e.SeasonNumber == seasonNumber)`

231. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:50` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderBy(e => e.EpisodeNumber)`

232. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:144` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(r => r.DurationMs >= 75_000 && r.DurationMs <= 105_000)`

233. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:147` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(r => r.DurationMs >= 120_000)`

234. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:165` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `seasonNumber, episodes.Count, consensusResults.Count(r => r.IntroStartMs.HasValu`

235. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:173` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return intros.OrderByDescending(r => r.Confidence).First();`

236. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:179` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var maxDuration = credits.Max(r => r.DurationMs);`

237. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:180` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return credits.FirstOrDefault(r => r.DurationMs == maxDuration);`

238. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:190` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(r => r.IntroStartMs.HasValue)`

239. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:199` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `int similarCount = introsWithEpisodes.Count(r =>`

240. **[Clean Code]** `src/PlexAutoplay.Application/UseCases/ChromaprintDetectionService.cs:207` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return results.Select(r =>`

241. **[Clean Code]** `src/PlexAutoplay.Api/Configuration/ServiceCollectionExtensions.cs:276` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `services.PostConfigure<PlexUrlValidatorOptions>(o => o.AllowedHosts = allowedHos`

242. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/JwtAuthenticationMiddleware.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (path == "/api/theme" && context.Request.Method == "GET")`

243. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CorrelationIdMiddleware.cs:44` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `using var activity = new Activity("HTTP " + context.Request.Method);`

244. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:53` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var isStreaming = StreamingPaths.Any(p => path.StartsWith(p, StringComparison.Or`

245. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:94` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `body = Regex.Replace(body, @"<script([^>]*)>", m => {`

246. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:134` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var scriptSrc = directives.First(d => d.StartsWith("script-src"));`

247. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:141` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var styleSrc = directives.First(d => d.StartsWith("style-src"));`

248. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:148` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var imgSrc = directives.First(d => d.StartsWith("img-src"));`

249. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:155` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var fontSrc = directives.First(d => d.StartsWith("font-src"));`

250. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:162` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var connectSrc = directives.First(d => d.StartsWith("connect-src"));`

251. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:169` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var connectSrc = directives.First(d => d.StartsWith("connect-src"));`

252. **[Clean Code]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:192` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var connectSrc = directives.First(d => d.StartsWith("connect-src"));`

253. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TraceEndpoints.cs:223` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var result = entries.OrderBy(e => e.Timestamp).Select(e => new`

254. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/SessionEndpoints.cs:26` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `recentSkips = (await skipHistory.GetRecentAsync(50)).Select(s => new`

255. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/SessionEndpoints.cs:59` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `recentSkips = (await skipHistory.GetRecentAsync(50)).Select(s => new`

256. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/SeriesEndpoints.cs:30` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var resultItems = items.Select(s => new`

257. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/SeriesEndpoints.cs:66` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var localEpisodeDict = localEpisodes.ToDictionary(e => e.RatingKey);`

258. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/SeriesEndpoints.cs:68` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var result = episodesResult.Episodes.Select(e =>`

259. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"info" or "information" => "INFORMATION",`

260. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"warn" or "warning" => "WARNING",`

261. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"debug" => "DEBUG",`

262. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:42` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"error" => "ERROR",`

263. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:43` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"fatal" => "FATAL",`

264. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:50` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(l =>`

265. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:55` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(l => new`

266. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:92` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"info" or "information" => "INFORMATION",`

267. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:93` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"warn" or "warning" => "WARNING",`

268. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:94` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"debug" => "DEBUG",`

269. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:95` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"error" => "ERROR",`

270. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:96` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"fatal" => "FATAL",`

271. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs:113` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var logFormatter = new Func<TelemetryLogEntry, object>(l => new`

272. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/MarkerEndpoints.cs:21` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return Results.Ok(markers.Select(m => new { m.RatingKey, m.Kind, m.StartMs, m.En`

273. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/MarkerEndpoints.cs:27` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return Results.Ok(markers.Select(m => new { m.RatingKey, m.Kind, m.StartMs, m.En`

274. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:28` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(j => j.Status == "failed")`

275. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:29` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(j => (DateTime.UtcNow - j.CreatedAt).TotalDays <= 7)`

276. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:30` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderByDescending(j => j.CreatedAt)`

277. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:68` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(l => l.Level == "WARNING" || l.Level == "WARN")`

278. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:68` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(l => l.Level == "WARNING" || l.Level == "WARN")`

279. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:69` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(l => (DateTime.UtcNow - l.Timestamp).TotalHours <= 24)`

280. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:71` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(l => new`

281. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:75` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `title = l.Level == "WARNING" ? "Aviso do sistema" : "Alerta",`

282. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:77` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `severity = l.Level == "WARNING" ? "medium" : "high",`

283. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:92` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var duplicate = notifications.FirstOrDefault(n =>`

284. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:118` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `title = "Plex URL não configurada",`

285. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:119` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `message = "A URL do Plex não está configurada. A sincronização automática não fu`

286. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/NotificationsEndpoints.cs:167` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderByDescending(n => GetJsonValue(n, "createdAt")?.ToString())`

287. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/DashboardEndpoints.cs:63` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.FirstOrDefault(j => j.Trigger == "refresh" && (j.Status == "queued" || j.Status`

288. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/DashboardEndpoints.cs:137` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return Results.Ok(jobs.Select(j => new`

289. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/PlexEndpoints.cs:26` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var showLibraries = result.Libraries.Where(l => l.Type == "show").ToList();`

290. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/PlexIdentityEndpoint.cs:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `logger.LogWarning("SSRF validation failed for Plex URL: {Url}, Error: {Error}", `

291. **[Clean Code]** `src/PlexAutoplay.Api/Endpoints/PlexIdentityEndpoint.cs:65` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `log.LogInformation("Plex identity check: URL={Url}, Success={Success}", request.`

292. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/LoginView-sGU0eIBl.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,N as r,O as i,S as a,T as o,X as s,_ as c,c as l,j a`

293. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/LoginView-sGU0eIBl.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,N as r,O as i,S as a,T as o,X as s,_ as c,c as l,j a`

294. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/LibrariesView-CxBz4oTi.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{C as e,D as t,G as n,N as r,O as i,P as a,S as o,T as s,V as c,X as l,c a`

295. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/LibrariesView-CxBz4oTi.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{C as e,D as t,G as n,N as r,O as i,P as a,S as o,T as s,V as c,X as l,c a`

296. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SeriesMarkersView-D0t568UP.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,H as a,J as o,N as s,O as c,P as l,S a`

297. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SeriesMarkersView-D0t568UP.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,H as a,J as o,N as s,O as c,P as l,S a`

298. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/NotificationsView-C7oFr11V.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,j a`

299. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/NotificationsView-C7oFr11V.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,j a`

300. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/TelemetryView-Do080Xbo.js:1` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,J as a,K as o,M as s,N as c,O as l,P a`

301. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/TelemetryView-Do080Xbo.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,J as a,K as o,M as s,N as c,O as l,P a`

302. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/TelemetryView-Do080Xbo.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,J as a,K as o,M as s,N as c,O as l,P a`

303. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Icon-nPVl_4Tf.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const __vite__mapDeps=(i,m=__vite__mapDeps,d=(m.f||(m.f=["assets/vendor-CdKbV_Lo`

304. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Icon-nPVl_4Tf.js:2` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,G as n,J as r,L as i,N as a,O as o,T as s,Y as c}from"./ven`

305. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Icon-nPVl_4Tf.js:2` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,G as n,J as r,L as i,N as a,O as o,T as s,Y as c}from"./ven`

306. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/ChangePasswordView-DFTi9633.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,c a`

307. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/ChangePasswordView-DFTi9633.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,c a`

308. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Card-C8Ac1gIt.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{F as e,J as t,N as n,O as r,T as i}from"./vendor-CdKbV_Lo.js";var a=r({__`

309. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Modal-BNnqf9QA.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,F as r,J as i,N as a,O as o,S as s,T as c,V as l,X a`

310. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Modal-BNnqf9QA.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,F as r,J as i,N as a,O as o,S as s,T as c,V as l,X a`

311. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Breadcrumb-Be2j_XpA.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,J as t,N as n,O as r,P as i,S as a,T as o,X as s,c,r as l,w as u,y`

312. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/Breadcrumb-Be2j_XpA.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,J as t,N as n,O as r,P as i,S as a,T as o,X as s,c,r as l,w as u,y`

313. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SetupView-BxxNq2g6.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,c a`

314. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SetupView-BxxNq2g6.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,E as t,G as n,J as r,N as i,O as a,P as o,S as s,T as c,X as l,c a`

315. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/DashboardView-DKpTpxha.js:1` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,J as a,M as o,N as s,O as ee,P as c,S `

316. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/DashboardView-DKpTpxha.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,J as a,M as o,N as s,O as ee,P as c,S `

317. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/DashboardView-DKpTpxha.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,J as a,M as o,N as s,O as ee,P as c,S `

318. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:1` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";function t(e){let t=Object.cr`

319. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";function t(e){let t=Object.cr`

320. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";function t(e){let t=Object.cr`

321. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:2` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``))),e[Vs]=Rs(i);let a=r||i.props&&i.props.type===`number`;Cs(e,t?`change`:`inpu`

322. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:2` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``))),e[Vs]=Rs(i);let a=r||i.props&&i.props.type===`number`;Cs(e,t?`change`:`inpu`

323. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:2` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``))),e[Vs]=Rs(i);let a=r||i.props&&i.props.type===`number`;Cs(e,t?`change`:`inpu`

324. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:3` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``,vd=`\u2028`,yd=`\u2029`;function bd(e){let t=e,n=0,r=1,i=1,a=0,o=e=>t[e]===gd&`

325. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:3` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``,vd=`\u2028`,yd=`\u2029`;function bd(e){let t=e,n=0,r=1,i=1,a=0,o=e=>t[e]===gd&`

326. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:3` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``,vd=`\u2028`,yd=`\u2029`;function bd(e){let t=e,n=0,r=1,i=1,a=0,o=e=>t[e]===gd&`

327. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:4` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``:t.breakLineCode,o=t.needIndent?t.needIndent:n!==`arrow`,s=e.helpers||[],c=Ld(e`

328. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:4` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``:t.breakLineCode,o=t.needIndent?t.needIndent:n!==`arrow`,s=e.helpers||[],c=Ld(e`

329. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:4` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** ``:t.breakLineCode,o=t.needIndent?t.needIndent:n!==`arrow`,s=e.helpers||[],c=Ld(e`

330. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/DefaultLayout-Y9lXGzMN.js:1` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,G as t,H as n,I as r,J as i,M as a,N as o,O as s,P as c,S as l,T a`

331. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/DefaultLayout-Y9lXGzMN.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,G as t,H as n,I as r,J as i,M as a,N as o,O as s,P as c,S as l,T a`

332. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/DefaultLayout-Y9lXGzMN.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{D as e,G as t,H as n,I as r,J as i,M as a,N as o,O as s,P as c,S as l,T a`

333. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SettingsView-B_INDPTw.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,H as a,J as o,N as s,O as c,P as l,S a`

334. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SettingsView-B_INDPTw.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,H as a,J as o,N as s,O as c,P as l,S a`

335. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/auth-BSZKky7H.js:1` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";import{G as t,n,u as r,x as i`

336. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/auth-BSZKky7H.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";import{G as t,n,u as r,x as i`

337. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/auth-BSZKky7H.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";import{G as t,n,u as r,x as i`

338. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/useApi-CXW84CJl.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const __vite__mapDeps=(i,m=__vite__mapDeps,d=(m.f||(m.f=["assets/auth-BSZKky7H.j`

339. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/useApi-CXW84CJl.js:2` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{n as e,t}from"./preload-helper-1fNQfOlR.js";var n=``,r=null;function i(e)`

340. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/useApi-CXW84CJl.js:2` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{n as e,t}from"./preload-helper-1fNQfOlR.js";var n=``,r=null;function i(e)`

341. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/useApi-CXW84CJl.js:2` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{n as e,t}from"./preload-helper-1fNQfOlR.js";var n=``,r=null;function i(e)`

342. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/TraceView-IL_N-PbD.js:1` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,H as a,J as o,M as s,N as c,O as l,P a`

343. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/TraceView-IL_N-PbD.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,H as a,J as o,M as s,N as c,O as l,P a`

344. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/TraceView-IL_N-PbD.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,E as r,G as i,H as a,J as o,M as s,N as c,O as l,P a`

345. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/PasswordInput-38XIySOj.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{A as e,D as t,G as n,N as r,O as i,R as a,S as o,T as s,x as c}from"./ven`

346. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/PasswordInput-38XIySOj.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{A as e,D as t,G as n,N as r,O as i,R as a,S as o,T as s,x as c}from"./ven`

347. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/index-8jJMUIBq.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const __vite__mapDeps=(i,m=__vite__mapDeps,d=(m.f||(m.f=["assets/LoginView-sGU0e`

348. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/index-8jJMUIBq.js:2` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,G as n,N as r,O as i,a,f as o,i as s,l as c,o as l,q as u,u`

349. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/index-8jJMUIBq.js:2` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,G as n,N as r,O as i,a,f as o,i as s,l as c,o as l,q as u,u`

350. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/index-8jJMUIBq.js:2` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,G as n,N as r,O as i,a,f as o,i as s,l as c,o as l,q as u,u`

351. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SeriesListView-B9pysAOW.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,G as r,M as ee,N as i,O as a,P as o,S as s,T as c,V `

352. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/SeriesListView-B9pysAOW.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{B as e,C as t,D as n,G as r,M as ee,N as i,O as a,P as o,S as s,T as c,V `

353. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/useTraceOrdering-BuIbM-8R.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{G as e}from"./vendor-CdKbV_Lo.js";function t(t=!0,n=50){let r=e(t),i=e(nu`

354. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/useTraceOrdering-BuIbM-8R.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{G as e}from"./vendor-CdKbV_Lo.js";function t(t=!0,n=50){let r=e(t),i=e(nu`

355. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/preload-helper-1fNQfOlR.js:1` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{G as e,x as t}from"./vendor-CdKbV_Lo.js";var n=e([]),r=0;function i(){let`

356. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/preload-helper-1fNQfOlR.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{G as e,x as t}from"./vendor-CdKbV_Lo.js";var n=e([]),r=0;function i(){let`

357. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/preload-helper-1fNQfOlR.js:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `import{G as e,x as t}from"./vendor-CdKbV_Lo.js";var n=e([]),r=0;function i(){let`

358. **[Clean Code]** `src/PlexAutoplay.Api/wwwroot/assets/rolldown-runtime-P3Pd_6ND.js:1` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var e=Object.defineProperty,t=(t,n)=>{let r=Object.setPrototypeOf({},null);for(v`

359. **[Clean Code]** `src/PlexAutoplay.Web/src/router/index.ts:162` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const t = i18n.global.t`

360. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/locale.ts:16` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function init() {`

361. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/theme.ts:22` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function applyTheme() {`

362. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/theme.ts:33` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function syncWithApi() {`

363. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/theme.ts:47` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadFromApi() {`

364. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/theme.ts:59` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function init() {`

365. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:46` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function checkAuth() {`

366. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `data = JSON.parse(responseText)`

367. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:114` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const err = JSON.parse(responseText)`

368. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:120` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.error('[login] Non-JSON error response', response.status)`

369. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:126` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `data = JSON.parse(responseText)`

370. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:152` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const t = i18n.global.t`

371. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:164` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const err = JSON.parse(responseText)`

372. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:171` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.error('[setupPassword] Non-JSON error response', response.status)`

373. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:177` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `result = JSON.parse(responseText)`

374. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:207` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const t = i18n.global.t`

375. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:219` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const err = JSON.parse(errBody)`

376. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:225` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.error('[setup] Non-JSON error response', response.status)`

377. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:250` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const t = i18n.global.t`

378. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:262` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const err = JSON.parse(responseText)`

379. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:270` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.error('[changePassword] Non-JSON error response', response.status)`

380. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:283` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function checkSetupStatus() {`

381. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:306` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `data = JSON.parse(responseText)`

382. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:326` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function logout() {`

383. **[Clean Code]** `src/PlexAutoplay.Web/src/stores/auth.ts:342` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function consumeRedirectPath(): string | null {`

384. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:17` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const url = new URL(path, API_BASE || window.location.origin)`

385. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:31` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function refreshAccessToken(): Promise<Response> {`

386. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `method: 'POST',`

387. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:139` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `export function useApi() {`

388. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:142` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `request<T>(path, { method: 'GET', params }),`

389. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:145` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `request<T>(path, { method: 'POST', body: JSON.stringify(body), params }),`

390. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:148` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `request<T>(path, { method: 'PUT', body: JSON.stringify(body), params }),`

391. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:151` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `request<T>(path, { method: 'PATCH', body: JSON.stringify(body), params }),`

392. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useApi.ts:154` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `request<T>(path, { method: 'DELETE', params }),`

393. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useConsoleScroll.ts:15` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function scrollToBottom() {`

394. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useConsoleScroll.ts:20` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function handleScroll() {`

395. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useConsoleScroll.ts:31` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function resumeAutoFollow() {`

396. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useToast.ts:16` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `export function useToast() {`

397. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useToast.ts:32` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const index = toasts.value.findIndex(t => t.id === id)`

398. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTimeMask.ts:1` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `export function useTimeMask() {`

399. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTraceOrdering.ts:11` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `export function useTraceOrdering() {`

400. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTraceOrdering.ts:25` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const sorted = entries.map(e => ({`

401. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTraceFilters.ts:15` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function clearEventType() {`

402. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTelemetrySse.ts:49` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const data = JSON.parse(event.data)`

403. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTelemetrySse.ts:63` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function disconnect() {`

404. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useConfirm.ts:11` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `export function useConfirm() {`

405. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTelemetryFilters.ts:60` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function resetFilters() {`

406. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useSyncStatus.ts:18` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function fetchSyncStatus() {`

407. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTraceItemDetail.ts:31` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const parsed = JSON.parse(details)`

408. **[Clean Code]** `src/PlexAutoplay.Web/src/composables/useTraceItemDetail.ts:62` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `code: entry.errorCode || 'UNKNOWN',`

409. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TelemetryView.vue:64` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function clearLogs() {`

410. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TelemetryView.vue:71` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function confirmClear() {`

411. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TelemetryView.vue:101` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function onFiltersChanged() {`

412. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SettingsView.vue:27` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function getInitialTab(): string {`

413. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SettingsView.vue:72` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadSettings() {`

414. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SettingsView.vue:94` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function testPlexConnection() {`

415. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SettingsView.vue:124` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function addMediaRoot() {`

416. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SettingsView.vue:142` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function changePassword() {`

417. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SettingsView.vue:172` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function saveSettings() {`

418. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SettingsView.vue:199` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function saveTheme() {`

419. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SetupView.vue:24` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function handleSubmit() {`

420. **[Clean Code]** `src/PlexAutoplay.Web/src/views/NotificationsView.vue:17` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadNotifications() {`

421. **[Clean Code]** `src/PlexAutoplay.Web/src/views/NotificationsView.vue:59` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const d = new Date(iso)`

422. **[Clean Code]** `src/PlexAutoplay.Web/src/views/NotificationsView.vue:79` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const n = notifications.value.find(n => n.id === id)`

423. **[Clean Code]** `src/PlexAutoplay.Web/src/views/NotificationsView.vue:85` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function markAllAsRead() {`

424. **[Clean Code]** `src/PlexAutoplay.Web/src/views/NotificationsView.vue:91` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `notifications.value = notifications.value.map(n => ({ ...n, read: true }))`

425. **[Clean Code]** `src/PlexAutoplay.Web/src/views/NotificationsView.vue:100` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `notifications.value = notifications.value.filter(n => n.id !== id)`

426. **[Clean Code]** `src/PlexAutoplay.Web/src/views/NotificationsView.vue:105` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function clearAll() {`

427. **[Clean Code]** `src/PlexAutoplay.Web/src/views/ChangePasswordView.vue:24` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function handleSubmit() {`

428. **[Clean Code]** `src/PlexAutoplay.Web/src/views/ChangePasswordView.vue:49` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function goBack() {`

429. **[Clean Code]** `src/PlexAutoplay.Web/src/views/LoginView.vue:27` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function handleSubmit() {`

430. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesMarkersView.vue:48` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadEpisodes() {`

431. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesMarkersView.vue:80` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return markersCache.value[ratingKey]?.find(m => m.kind === kind)`

432. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesMarkersView.vue:88` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const h = hours ? `${hours}:` : ''`

433. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesMarkersView.vue:162` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function goBack() {`

434. **[Clean Code]** `src/PlexAutoplay.Web/src/views/LibrariesView.vue:15` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadLibraries() {`

435. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TraceView.vue:117` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function startSync() {`

436. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TraceView.vue:143` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function stopSync() {`

437. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TraceView.vue:162` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function resetTraceView() {`

438. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TraceView.vue:184` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const data = JSON.parse(event.data)`

439. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TraceView.vue:198` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.error('Failed to parse SSE trace:', err)`

440. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TraceView.vue:203` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.debug('SSE trace error:', err)`

441. **[Clean Code]** `src/PlexAutoplay.Web/src/views/TraceView.vue:207` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadActiveTrace() {`

442. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:22` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function getStaleThresholdMinutes(): number {`

443. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:27` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const d = new Date(iso)`

444. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:70` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadDashboard() {`

445. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:101` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function setupEventSource() {`

446. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:110` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const data = JSON.parse(event.data)`

447. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:120` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.error('Failed to parse SSE message:', err)`

448. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:125` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.debug('SSE connection error, will retry...', err)`

449. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:189` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function stopPolling() {`

450. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:200` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function startSync() {`

451. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:239` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function isStale(): boolean {`

452. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:250` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadSettings() {`

453. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:265` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function startStatusPolling() {`

454. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:271` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function fetchSyncStatus() {`

455. **[Clean Code]** `src/PlexAutoplay.Web/src/views/DashboardView.vue:313` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function scanLibraries() {`

456. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesListView.vue:75` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function onSearch() {`

457. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesListView.vue:80` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadMore() {`

458. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesListView.vue:102` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function setupObserver() {`

459. **[Clean Code]** `src/PlexAutoplay.Web/src/views/SeriesListView.vue:141` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function goBack() {`

460. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Table.vue:53` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function getEmptyIcon() {`

461. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Table.vue:58` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (!props.columns.find(c => c.key === key)?.sortable) return`

462. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Icon.vue:39` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function loadIconAsync() {`

463. **[Clean Code]** `src/PlexAutoplay.Web/src/components/FileBrowserModal.vue:63` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function selectCurrentPath() {`

464. **[Clean Code]** `src/PlexAutoplay.Web/src/components/FileBrowserModal.vue:68` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function goToParent() {`

465. **[Clean Code]** `src/PlexAutoplay.Web/src/components/FileBrowserModal.vue:74` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function close() {`

466. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Navbar.vue:24` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function checkNotifications() {`

467. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Navbar.vue:59` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function handleScroll() {`

468. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Navbar.vue:72` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `async function logout() {`

469. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Navbar.vue:76` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.error('[Navbar] Logout API error:', e)`

470. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TraceDetailDrawer.vue:70` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `<span class="badge" :class="log.level?.toUpperCase() === 'ERROR' ? 'badge-error'`

471. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TraceDetailDrawer.vue:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `{{ (log.level || 'INFO').toUpperCase() }}`

472. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TraceDetailDrawer.vue:98` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `<span class="text-text-primary">{{ JSON.stringify(value).slice(0, 80) }}</span>`

473. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TraceItemPopup.vue:23` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function close() {`

474. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TraceItemPopup.vue:27` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function handleOverlayClick() {`

475. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Modal.vue:33` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function handleOverlayClick() {`

476. **[Clean Code]** `src/PlexAutoplay.Web/src/components/Modal.vue:39` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function close() {`

477. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:19` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DEBUG: 0, INFO: 1, INFORMATION: 1, WARNING: 2, WARN: 2, ERROR: 3, FATAL: 4`

478. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:24` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function toggleSort() {`

479. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:91` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'DEBUG': return 'badge-ghost'`

480. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:92` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'INFORMATION': case 'INFO': return 'badge-info'`

481. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:93` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'WARNING': case 'WARN': return 'badge-warning'`

482. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:94` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'ERROR': return 'badge-error'`

483. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:95` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'FATAL': return 'badge-error'`

484. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TablePanel.vue:146` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `{{ (log.level || 'INFO').toUpperCase() }}`

485. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TimelinePanel.vue:19` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'DEBUG': return 'badge-ghost'`

486. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TimelinePanel.vue:20` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'INFORMATION': case 'INFO': return 'badge-info'`

487. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TimelinePanel.vue:21` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'WARNING': case 'WARN': return 'badge-warning'`

488. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TimelinePanel.vue:22` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'ERROR': return 'badge-error'`

489. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TimelinePanel.vue:23` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'FATAL': return 'badge-error'`

490. **[Clean Code]** `src/PlexAutoplay.Web/src/components/TimelinePanel.vue:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `{{ (log.level || 'INFO').toUpperCase() }}`

491. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ConsolePanel.vue:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'DEBUG': return 'text-gray-500'`

492. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ConsolePanel.vue:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'INFORMATION': case 'INFO': return 'text-green-500'`

493. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ConsolePanel.vue:28` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'WARNING': case 'WARN': return 'text-yellow-500'`

494. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ConsolePanel.vue:29` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'ERROR': return 'text-red-500'`

495. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ConsolePanel.vue:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `case 'FATAL': return 'text-red-500 font-bold'`

496. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ConsolePanel.vue:99` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `[{{ (log.level || 'INFO').toUpperCase().padEnd(7) }}]`

497. **[Clean Code]** `src/PlexAutoplay.Web/src/components/PasswordInput.vue:17` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function toggle() {`

498. **[Clean Code]** `src/PlexAutoplay.Web/src/components/FilterBar.vue:20` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function handleReset() {`

499. **[Clean Code]** `src/PlexAutoplay.Web/src/components/FilterBar.vue:24` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function handleChange() {`

500. **[Clean Code]** `src/PlexAutoplay.Web/src/components/LocaleSelect.vue:22` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const currentIndex = computed(() => locales.findIndex(l => l.value === localeSto`

501. **[Clean Code]** `src/PlexAutoplay.Web/src/components/LocaleSelect.vue:25` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function cycleLocale() {`

502. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ThemeSelect.vue:21` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const currentIndex = computed(() => themes.findIndex(t => t.value === themeStore`

503. **[Clean Code]** `src/PlexAutoplay.Web/src/components/ThemeSelect.vue:24` — Clean Code: Function may be too simple to name (consider inlining)
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `function cycleTheme() {`

504. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Auth/RefreshTokenService.cs:101` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogCritical("REFRESH TOKEN THEFT DETECTED for user {UserId}, family {Fam`

505. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:34` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `throw new InvalidOperationException("JWT secret is not configured. Set a strong `

506. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `throw new InvalidOperationException($"JWT secret must be at least 32 bytes (256 `

507. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:90` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning(ex, "Token JWT inválido");`

508. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Auth/InMemoryFailedLoginTracker.cs:42` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var validAttempts = existing.AttemptTimes.Where(t => now - t < _window).ToList()`

509. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Auth/InMemoryFailedLoginTracker.cs:63` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var validAttempts = info.AttemptTimes.Where(t => now - t < _window).Count();`

510. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Auth/InMemoryFailedLoginTracker.cs:84` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return info.AttemptTimes.Count(t => now - t < _window);`

511. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexResponseParser.cs:57` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var locations = item.Locations?.Select(loc => loc.Path ?? "").Where(p => !string`

512. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexResponseParser.cs:97` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(p => !string.IsNullOrEmpty(p))`

513. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexResponseParser.cs:303` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return PlexIdentityResult.FailedResult("Resposta XML inválida: raiz não encontra`

514. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexResponseParser.cs:316` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return PlexIdentityResult.FailedResult("Erro ao parsear resposta XML do Plex: " `

515. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:49` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `activity?.SetTag("http.method", "GET");`

516. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Plex API retornou status {statusCode} ao buscar bibliotecas`

517. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex API returned {StatusCode} for GetLibraries", statusCode`

518. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:74` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Plex API call: GetLibraries {@Data}", new { external_ser`

519. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:84` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Falha ao contatar a API do Plex: {ex.Message}. Verifique se`

520. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:85` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "Plex API call failed: GetLibraries {@Data}", new { externa`

521. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:94` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `activity?.SetTag("http.method", "GET");`

522. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:108` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Plex API retornou status {statusCode} ao buscar episódios d`

523. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:109` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex API returned {StatusCode} for GetEpisodes", statusCode)`

524. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:119` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Plex API call: GetEpisodes {@Data}", new { external_serv`

525. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:129` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Falha ao contatar a API do Plex ao buscar episódios da seçã`

526. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:130` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "Plex API call failed: GetEpisodes {@Data}", new { external`

527. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:139` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `activity?.SetTag("http.method", "GET");`

528. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:156` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Plex API retornou status {statusCode} ao validar identidade`

529. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:157` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex API returned {StatusCode} for GetIdentity", statusCode)`

530. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:167` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Plex API call: GetIdentity {@Data}", new { external_serv`

531. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:177` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Falha ao contatar a API do Plex para validar identidade: {e`

532. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.cs:178` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "Plex API call failed: GetIdentity {@Data}", new { external`

533. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Movies.cs:17` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `activity?.SetTag("http.method", "GET");`

534. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Movies.cs:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex API returned {StatusCode} for GetMovies", (int)response`

535. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Movies.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Plex API call: GetMovies {@Data}", new { external_servic`

536. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Movies.cs:57` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "Plex API call failed: GetMovies {@Data}", new { external_s`

537. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:17` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `activity?.SetTag("http.method", "GET");`

538. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:44` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex API returned {StatusCode} for GetSeries", (int)response`

539. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return PlexSeriesPage.FailedResult($"Plex API retornou status {(int)response.Sta`

540. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:54` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Plex API call: GetSeries {@Data}", new { external_servic`

541. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "Plex API call failed: GetSeries {@Data}", new { external_s`

542. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:73` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `activity?.SetTag("http.method", "GET");`

543. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Plex API retornou status {statusCode} ao buscar episódios d`

544. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:88` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex API returned {StatusCode} for GetSeriesEpisodes", statu`

545. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:98` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("Plex API call: GetSeriesEpisodes {@Data}", new { externa`

546. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:108` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var errorMessage = $"Falha ao contatar a API do Plex ao buscar episódios da séri`

547. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexApiClient.Series.cs:109` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "Plex API call failed: GetSeriesEpisodes {@Data}", new { ex`

548. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/PlexRequestHandler.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"PlexApiClient deve montar URL absoluta a partir de PLEX_URL antes de enviar a r`

549. **[Clean Code]** `src/PlexAutoplay.Infrastructure/PlexProxy/ImageProxyService.cs:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `throw new InvalidOperationException("Invalid Plex URL configured");`

550. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Telemetry/TelemetryLogSink.cs:62` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `p => p.Name,`

551. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Telemetry/TelemetryLogSink.cs:63` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `p => FormatPropertyValue(p.Value)),`

552. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Telemetry/MemoryLogBuffer.cs:94` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var sorted = allEntries.OrderByDescending(e => e.Sequence).ToList();`

553. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Telemetry/MemoryLogBuffer.cs:128` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(e => e.Timestamp > since)`

554. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Telemetry/MemoryLogBuffer.cs:129` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderByDescending(e => e.Timestamp)`

555. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Telemetry/MemoryLogBuffer.cs:207` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderByDescending(e => e.Sequence)`

556. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:194` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[WATCHER] Arquivo não-vídeo ignorado: {Path}", e.FullPath);`

557. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:199` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("[WATCHER] Arquivo detectado: {Path} (pasta: {Folder})", e.Full`

558. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:211` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[WATCHER] Arquivo deletado: {Path} (pasta: {Folder})", e`

559. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:223` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[WATCHER] Arquivo renomeado: {OldName} → {NewPath}", e.O`

560. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:279` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[WATCHER] Processando arquivo após debounce: {Path} ({Ty`

561. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:333` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[WATCHER] Job {JobId} enfileirado (trigger=watcher): {Ti`

562. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:338` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "[WATCHER] Erro ao processar arquivo após debounce: {Path}"`

563. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:417` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[WATCHER] Recarregando watchers");`

564. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:420` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("[WATCHER] Watchers recarregados com sucesso");`

565. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:434` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var watcherPaths = watchers.Select(w => w.Path).OrderBy(p => p).ToList();`

566. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:435` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var newPaths = newRoots.OrderBy(r => r).ToList();`

567. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Library (`

568. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

569. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:28` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

570. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:29` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Type TEXT NOT NULL,`

571. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Agent TEXT NOT NULL,`

572. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:31` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))`

573. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Series (`

574. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:36` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

575. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

576. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:38` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

577. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

578. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

579. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

580. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:42` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now')),`

581. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:43` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

582. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Markers (`

583. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:48` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL,`

584. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:49` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Kind TEXT NOT NULL,`

585. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:50` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `StartMs INTEGER NOT NULL,`

586. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:51` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EndMs INTEGER NOT NULL,`

587. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:52` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Origin TEXT NOT NULL DEFAULT 'manual',`

588. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:53` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PRIMARY KEY (RatingKey, Kind)`

589. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:57` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS UserThemePreferences (`

590. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:58` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UserId TEXT NOT NULL PRIMARY KEY,`

591. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:59` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AccentColor TEXT NOT NULL,`

592. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:60` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Mode TEXT NOT NULL`

593. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(5, "ALTER TABLE Markers ADD COLUMN Origin TEXT NOT NULL DEFAULT 'manual'", true`

594. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:65` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS AuthCredential (`

595. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:66` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UserId TEXT NOT NULL PRIMARY KEY,`

596. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:67` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PasswordHash TEXT NOT NULL,`

597. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:68` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))`

598. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS AppSetting (`

599. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:73` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Key TEXT NOT NULL PRIMARY KEY,`

600. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:74` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Value TEXT NOT NULL,`

601. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:75` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))`

602. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS ScanJob (`

603. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:80` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `JobId TEXT NOT NULL PRIMARY KEY,`

604. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:81` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Status TEXT NOT NULL,`

605. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Trigger TEXT NOT NULL DEFAULT 'scheduled',`

606. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:83` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Processed INTEGER NOT NULL DEFAULT 0,`

607. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:84` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Skipped INTEGER NOT NULL DEFAULT 0,`

608. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:85` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Errors INTEGER NOT NULL DEFAULT 0,`

609. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:86` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ErrorMessage TEXT,`

610. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

611. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:88` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))`

612. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:92` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS ScanJobLog (`

613. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:93` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Id INTEGER PRIMARY KEY AUTOINCREMENT,`

614. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:94` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `JobId TEXT NOT NULL,`

615. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:95` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Timestamp TEXT NOT NULL DEFAULT (datetime('now')),`

616. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:96` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Level TEXT NOT NULL COLLATE NOCASE,`

617. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:97` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Message TEXT NOT NULL COLLATE NOCASE,`

618. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:98` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Suggestion TEXT,`

619. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:99` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (JobId) REFERENCES ScanJob(JobId) ON DELETE CASCADE`

620. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:102` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(10, "CREATE INDEX IF NOT EXISTS IX_ScanJobLog_Timestamp ON ScanJobLog(Timestamp`

621. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:103` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(11, "CREATE INDEX IF NOT EXISTS IX_ScanJobLog_JobId ON ScanJobLog(JobId)", true`

622. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:104` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(12, "CREATE INDEX IF NOT EXISTS IX_ScanJobLog_Level ON ScanJobLog(Level)", true`

623. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:106` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS SkipHistory (`

624. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:107` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Id INTEGER PRIMARY KEY AUTOINCREMENT,`

625. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:108` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Timestamp TEXT NOT NULL,`

626. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:109` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `MachineIdentifier TEXT NOT NULL,`

627. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:110` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Product TEXT NOT NULL,`

628. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:111` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Platform TEXT NOT NULL,`

629. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:112` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey INTEGER NOT NULL,`

630. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:113` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `MarkerKind TEXT NOT NULL,`

631. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:114` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SkippedFromMs INTEGER NOT NULL,`

632. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:115` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SkippedToMs INTEGER NOT NULL`

633. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:118` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(14, "CREATE INDEX IF NOT EXISTS IX_SkipHistory_Timestamp ON SkipHistory(Timesta`

634. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:119` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(15, "ALTER TABLE Series ADD COLUMN Genre TEXT NOT NULL DEFAULT ''", true),`

635. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:121` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS SeriesEpisode (`

636. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:122` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

637. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:123` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeriesRatingKey TEXT NOT NULL,`

638. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:124` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeasonNumber INTEGER NOT NULL,`

639. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:125` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EpisodeNumber INTEGER NOT NULL,`

640. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:126` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

641. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:127` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

642. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:128` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

643. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:129` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

644. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:130` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Watched INTEGER NOT NULL DEFAULT 0,`

645. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:131` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WatchProgress INTEGER NOT NULL DEFAULT 0,`

646. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:132` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

647. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:133` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

648. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:134` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (SeriesRatingKey) REFERENCES Series(RatingKey) ON DELETE CASCADE`

649. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:137` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(17, "CREATE INDEX IF NOT EXISTS IX_SeriesEpisode_SeriesRatingKey ON SeriesEpiso`

650. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:138` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(18, "ALTER TABLE UserThemePreferences DROP COLUMN AccentColor", true),`

651. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:140` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Movie (`

652. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:141` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

653. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:142` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

654. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:143` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

655. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:144` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

656. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:145` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

657. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:146` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

658. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:147` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

659. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:148` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

660. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:149` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

661. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:150` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

662. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:153` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(20, "CREATE INDEX IF NOT EXISTS IX_Movie_LibraryRatingKey ON Movie(LibraryRatin`

663. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:154` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(21, "ALTER TABLE ScanJob ADD COLUMN Trigger TEXT NOT NULL DEFAULT 'scheduled'",`

664. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:155` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(22, "ALTER TABLE ScanJob ADD COLUMN CurrentStep TEXT", true),`

665. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:156` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(23, "ALTER TABLE ScanJob ADD COLUMN CurrentLibraryKey TEXT", true),`

666. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:157` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(24, "ALTER TABLE ScanJob ADD COLUMN CurrentLibraryTitle TEXT", true),`

667. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:158` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(25, "ALTER TABLE ScanJob ADD COLUMN CurrentSeriesKey TEXT", true),`

668. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:159` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(26, "ALTER TABLE ScanJob ADD COLUMN CurrentSeriesTitle TEXT", true),`

669. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:160` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(27, "ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeKey TEXT", true),`

670. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:161` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(28, "ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeTitle TEXT", true),`

671. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:162` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(29, "ALTER TABLE ScanJob ADD COLUMN CurrentSeasonNumber INTEGER", true),`

672. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:163` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(30, "ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeNumber INTEGER", true),`

673. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:164` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(31, "ALTER TABLE ScanJob ADD COLUMN StepStartedAt TEXT", true),`

674. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:165` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(32, "ALTER TABLE ScanJob ADD COLUMN CurrentMarkerStatus TEXT", true),`

675. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:166` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(33, "ALTER TABLE ScanJob ADD COLUMN CurrentMarkerDetails TEXT", true),`

676. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:167` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(34, "ALTER TABLE ScanJob ADD COLUMN CurrentMarkerError TEXT", true),`

677. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:169` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Markers_new (`

678. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:170` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL,`

679. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:171` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Kind TEXT NOT NULL,`

680. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:172` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `StartMs INTEGER NOT NULL,`

681. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:173` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EndMs INTEGER NOT NULL,`

682. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:174` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Origin TEXT NOT NULL,`

683. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:175` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PRIMARY KEY (RatingKey, Kind),`

684. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:176` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (RatingKey) REFERENCES SeriesEpisode(RatingKey) ON DELETE CASCADE`

685. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:179` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(36, "INSERT INTO Markers_new SELECT * FROM Markers", true),`

686. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:180` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(37, "DROP TABLE Markers", true),`

687. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:181` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(38, "ALTER TABLE Markers_new RENAME TO Markers", true),`

688. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:183` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS RefreshToken (`

689. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:184` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `TokenHash TEXT NOT NULL PRIMARY KEY,`

690. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:185` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UserId TEXT NOT NULL,`

691. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:186` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ExpiresAt TEXT NOT NULL,`

692. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:187` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CreatedAt TEXT NOT NULL,`

693. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:188` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RevokedAt TEXT,`

694. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:189` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ReplacedByTokenHash TEXT,`

695. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:190` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FamilyId TEXT NOT NULL`

696. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:193` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(40, "CREATE INDEX IF NOT EXISTS IX_RefreshToken_UserId ON RefreshToken(UserId)"`

697. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:194` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(41, "CREATE INDEX IF NOT EXISTS IX_RefreshToken_ExpiresAt ON RefreshToken(Expir`

698. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:195` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(42, "CREATE INDEX IF NOT EXISTS IX_RefreshToken_FamilyId ON RefreshToken(Family`

699. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:197` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS PasswordHistory (`

700. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:198` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Id INTEGER PRIMARY KEY AUTOINCREMENT,`

701. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:199` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UserId TEXT NOT NULL,`

702. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:200` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PasswordHash TEXT NOT NULL,`

703. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:201` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))`

704. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:204` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(44, "CREATE INDEX IF NOT EXISTS IX_PasswordHistory_UserId ON PasswordHistory(Us`

705. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:206` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS SyncTraceEntry (`

706. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:207` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Id INTEGER PRIMARY KEY AUTOINCREMENT,`

707. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:208` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `JobId TEXT NOT NULL,`

708. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:209` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EventType TEXT NOT NULL,`

709. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:210` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT,`

710. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:211` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Subtitle TEXT,`

711. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:212` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Status TEXT,`

712. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:213` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryKey TEXT,`

713. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:214` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryTitle TEXT,`

714. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:215` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeriesKey TEXT,`

715. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:216` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeriesTitle TEXT,`

716. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:217` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EpisodeKey TEXT,`

717. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:218` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeasonNumber TEXT,`

718. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:219` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EpisodeNumber TEXT,`

719. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:220` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `MarkerDetails TEXT,`

720. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:221` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Timestamp TEXT NOT NULL DEFAULT (datetime('now'))`

721. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:224` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(46, "CREATE INDEX IF NOT EXISTS IX_SyncTraceEntry_JobId_Timestamp ON SyncTraceE`

722. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:225` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(47, "ALTER TABLE Markers ADD COLUMN SyncedAt TEXT DEFAULT (datetime('now'))", t`

723. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:226` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(48, "ALTER TABLE Movie ADD COLUMN SyncedAt TEXT NOT NULL DEFAULT (datetime('now`

724. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:227` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(49, "ALTER TABLE SeriesEpisode ADD COLUMN SyncedAt TEXT NOT NULL DEFAULT (datet`

725. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:229` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS MarkerFileCache (`

726. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:230` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FilePath TEXT NOT NULL PRIMARY KEY,`

727. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:231` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LastSize INTEGER NOT NULL,`

728. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:232` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LastHash TEXT NOT NULL,`

729. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:233` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LastMtimeTicks INTEGER NOT NULL,`

730. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:234` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LastDetected TEXT NOT NULL DEFAULT (datetime('now'))`

731. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:242` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Markers_new (`

732. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:243` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL,`

733. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:244` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Kind TEXT NOT NULL,`

734. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:245` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `StartMs INTEGER NOT NULL,`

735. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:246` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EndMs INTEGER NOT NULL,`

736. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:247` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Origin TEXT NOT NULL,`

737. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:248` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT DEFAULT (datetime('now')),`

738. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:249` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PRIMARY KEY (RatingKey, Kind)`

739. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:252` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(52, "INSERT OR REPLACE INTO Markers_new SELECT * FROM Markers", true),`

740. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:253` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(53, "DROP TABLE IF EXISTS Markers", true),`

741. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:254` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(54, "ALTER TABLE Markers_new RENAME TO Markers", true),`

742. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:256` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(55, "ALTER TABLE Markers ADD COLUMN Source INTEGER NOT NULL DEFAULT 0", true),`

743. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:259` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS ChromaprintFingerprints (`

744. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:260` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

745. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:261` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FileHash TEXT NOT NULL,`

746. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:262` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FingerprintData BLOB NOT NULL,`

747. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:263` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))`

748. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:267` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(57, "ALTER TABLE ScanJob ADD COLUMN ScanMode TEXT", true),`

749. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:270` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentLibraryKey TEXT;`

750. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:271` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentLibraryTitle TEXT;`

751. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:272` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentSeriesKey TEXT;`

752. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:273` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentSeriesTitle TEXT;`

753. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:274` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeKey TEXT;`

754. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:275` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeTitle TEXT;`

755. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:276` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentSeasonNumber INTEGER;`

756. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:277` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeNumber INTEGER;`

757. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:278` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN StepStartedAt TEXT;`

758. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:279` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentMarkerStatus TEXT;`

759. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:280` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentMarkerDetails TEXT;`

760. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:281` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ALTER TABLE ScanJob ADD COLUMN CurrentMarkerError TEXT;`

761. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:301` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("PRAGMA journal_mode=WAL");`

762. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:302` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("PRAGMA busy_timeout=5000");`

763. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:303` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("PRAGMA foreign_keys=ON");`

764. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:305` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"CREATE TABLE IF NOT EXISTS _Migrations (Version INTEGER NOT NULL PRIMARY KEY, A`

765. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:307` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var applied = (await conn.QueryAsync<int>("SELECT Version FROM _Migrations")).To`

766. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/DatabaseInitializer.cs:324` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"INSERT INTO _Migrations (Version) VALUES (@Version)",`

767. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:38` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent, SyncedAt)`

768. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @Title, @Type, @Agent, datetime('now'))`

769. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

770. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:69` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre, S`

771. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:70` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb, @Genre, datetim`

772. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

773. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:102` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Movie (RatingKey, LibraryRatingKey, Title, Summary, Thumb,`

774. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:104` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb,`

775. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:106` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

776. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:137` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT OR IGNORE INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin)`

777. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:138` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @Kind, @StartMs, @EndMs, @Origin)`

778. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:168` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey IN (`

779. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:169` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RatingKey FROM Series WHERE LibraryRatingKey IN @Keys`

780. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:176` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string deleteMarkersSql = "DELETE FROM Markers WHERE RatingKey IN @Episode`

781. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:182` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM SeriesEpisode WHERE SeriesRatingKey IN (`

782. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:183` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RatingKey FROM Series WHERE LibraryRatingKey IN @Keys`

783. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:190` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM Series WHERE LibraryRatingKey IN @Keys`

784. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:196` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM Library WHERE RatingKey IN @Keys`

785. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:224` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM Markers WHERE RatingKey IN @Keys`

786. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:248` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO SeriesEpisode (RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumb`

787. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:251` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @SeriesRatingKey, @SeasonNumber, @EpisodeNumber,`

788. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs:254` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

789. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:70` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("PlexWebSocketListener: Plex URL or token not configured, wai`

790. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:229` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("PlexWebSocketListener: attempting SSE fallback...");`

791. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:242` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("PlexWebSocketListener: SSE fallback returned {StatusCode}", `

792. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:250` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogInformation("PlexWebSocketListener: SSE fallback connected to {Masked`

793. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:268` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (sb.ToString().Contains("}}")) // SSE data is complete JSON`

794. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:276` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning(ex, "PlexWebSocketListener: failed to parse SSE notification"`

795. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:298` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning(ex, "PlexWebSocketListener: SSE fallback error");`

796. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:96` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var creditsSegment = silenceSegments.LastOrDefault(s => s.StartMs >= creditsThre`

797. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:132` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var chapter = chapters.FirstOrDefault(c => MatchesName(c.Title, names));`

798. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:150` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return names.Any(n => normalized == n || normalized.StartsWith(n + " "));`

799. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:158` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(s => s.EndMs - s.StartMs >= 1000 && s.StartMs >= 20_000 && s.StartMs <= 3`

800. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:159` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.OrderBy(s => s.StartMs)`

801. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:165` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < gaps.Count - 1; i++)`

802. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:266` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var match = Regex.Match(output, @"RMS level dB:\s*([-0-9.]+)");`

803. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:286` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Arguments = $"-v error -show_chapters -of csv=p=0 \"{filePath}\"",`

804. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:329` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Arguments = $"-hide_banner -nostats -nostdin -i \"{filePath}\" -vn -sn -dn -af s`

805. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegMarkerDetector.cs:380` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Arguments = $"-v error -show_entries format=duration -of csv=p=0 \"{filePath}\""`

806. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:90` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (var i = -_config.InvertedIndexShift; i <= _config.InvertedIndexShift; i++)`

807. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:122` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return MergeOverlappingRegions(regions.DistinctBy(r => (r.EpisodeId, r.StartMs, `

808. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:128` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < fingerprint.Length; i++)`

809. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:153` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < upperLimit; i++)`

810. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:192` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < minLen; i++)`

811. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:205` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `foreach (var group in regions.GroupBy(r => r.EpisodeId))`

812. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:207` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var sorted = group.OrderBy(r => r.StartMs).ToList();`

813. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:210` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 1; i < sorted.Count; i++)`

814. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:242` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return merged.Where(r =>`

815. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:286` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = quoteStart + 1; i < line.Length; i++)`

816. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:288` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var c = line[i];`

817. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:289` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `if (c == '"') break;`

818. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:297` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < bytes.Length; i++)`

819. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:301` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < result.Length; i++)`

820. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:101` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Where(s => s.DurationMs >= _config.MinCreditsDurationMs)`

821. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:229` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var m = keyframeRegex.Match(line);`

822. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:259` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var signalRegex = new Regex(@"frame:\s*(\d+)\s+pts:\s*([-0-9.]+)\s+YV12:.*?YMIN=`

823. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:263` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var m = signalRegex.Match(line);`

824. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:291` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < keyframes.Count; i++)`

825. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:367` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return scenes.Where(s => s.AverageBlackPercentage >= _config.BlackFrameMinimumPe`

826. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:379` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = keyframes.Count - 1; i >= 0; i--)`

827. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:407` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < keyframes.Count; i++)`

828. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/FileSystemAuthorizationService.cs:163` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (var i = 1; i < normalizedRoots.Count && common.Length > 0; i++)`

829. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/FileSystemAuthorizationService.cs:169` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (var j = 0; j < limit; j++)`

830. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:44` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return PlexUrlValidationResult.Failure("URL cannot be empty");`

831. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:50` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return PlexUrlValidationResult.Failure("Invalid URL format");`

832. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return PlexUrlValidationResult.Failure("URL must use HTTP or HTTPS scheme");`

833. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:65` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return PlexUrlValidationResult.Failure("URL must have a host");`

834. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex URL host not in allowlist: {Host}", host);`

835. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:86` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning("Plex URL resolves to private IP (blocked by configuration): `

836. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:93` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogError(ex, "Failed to resolve DNS for Plex URL host: {Host}", host);`

837. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/PlexUrlValidator.cs:102` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogDebug("Plex URL validated successfully: {Url} -> {Ips}", url, string.`

838. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/HaveIBeenPwnedClient.cs:76` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning(ex, "HaveIBeenPwned API request failed - fail-open (allowing `

839. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Security/HaveIBeenPwnedClient.cs:81` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.LogWarning(ex, "HaveIBeenPwned API timeout - fail-open (allowing passwor`

840. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:22` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO ScanJobLog (JobId, Timestamp, Level, Message, Suggestion)`

841. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:23` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@JobId, @Timestamp, @Level, @Message, @Suggestion)`

842. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `where.Add("l.JobId LIKE @JobId COLLATE NOCASE");`

843. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:69` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `where.Add("l.Message LIKE @TextFilter COLLATE NOCASE");`

844. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:73` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";`

845. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:77` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT l.Timestamp, l.Level, l.Message, l.Suggestion, l.JobId, j.Status AS JobSt`

846. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:78` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM ScanJobLog l`

847. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LEFT JOIN ScanJob j ON j.JobId = l.JobId`

848. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:81` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY l.Timestamp DESC`

849. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT @PageSize OFFSET @Offset`

850. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:91` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return rows.Select(r => new ScanLogEntry(`

851. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:103` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string sql = "DELETE FROM ScanJobLog";`

852. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:114` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string deleteLogsSql = "DELETE FROM ScanJobLog WHERE Timestamp < @Cutoff";`

853. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:116` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string deleteOrphanJobsSql = "DELETE FROM ScanJob WHERE JobId NOT IN (SELE`

854. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqlitePasswordHistoryRepository.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO PasswordHistory (UserId, PasswordHash, CreatedAt)`

855. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqlitePasswordHistoryRepository.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@UserId, @PasswordHash, datetime('now'))",`

856. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqlitePasswordHistoryRepository.cs:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT PasswordHash FROM PasswordHistory`

857. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqlitePasswordHistoryRepository.cs:36` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE UserId = @UserId`

858. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqlitePasswordHistoryRepository.cs:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY CreatedAt DESC`

859. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqlitePasswordHistoryRepository.cs:38` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT @Count",`

860. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:34` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre`

861. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM Series`

862. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:36` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE LibraryRatingKey = @LibraryRatingKey`

863. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AND Title LIKE @Query`

864. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:38` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY Title`

865. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT @Limit OFFSET @Offset",`

866. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:43` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT COUNT(*) FROM Series`

867. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:44` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE LibraryRatingKey = @LibraryRatingKey`

868. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AND Title LIKE @Query",`

869. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre FROM Series WH`

870. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre,`

871. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb, @Genre, datetim`

872. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:65` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

873. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Series WHERE RatingKey = @RatingKey",`

874. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey FROM Series WHERE LibraryRatingKey = @LibraryRatingKey",`

875. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:93` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",`

876. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:98` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Markers WHERE RatingKey = @RatingKey",`

877. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:104` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM SeriesEpisode WHERE SeriesRatingKey IN (SELECT RatingKey FROM Serie`

878. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:107` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Series WHERE LibraryRatingKey = @LibraryRatingKey",`

879. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:115` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",`

880. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:120` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Markers WHERE RatingKey = @RatingKey",`

881. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:125` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",`

882. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:128` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Series WHERE RatingKey = @RatingKey",`

883. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesRepository.cs:135` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Series");`

884. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey, Title, Type, Agent FROM Library");`

885. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey, Title, Type, Agent FROM Library WHERE RatingKey = @RatingKey"`

886. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO Library (RatingKey, Title, Type, Agent, SyncedAt)`

887. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:42` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @Title, @Type, @Agent, datetime('now'))`

888. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:43` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

889. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:56` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey FROM Series WHERE LibraryRatingKey = @LibraryRatingKey",`

890. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",`

891. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:68` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Markers WHERE RatingKey = @RatingKey",`

892. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:74` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("DELETE FROM SeriesEpisode WHERE SeriesRatingKey IN (SEL`

893. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:75` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("DELETE FROM Series WHERE LibraryRatingKey = @LibraryRat`

894. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:76` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("DELETE FROM Library WHERE RatingKey = @RatingKey", new `

895. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteLibraryRepository.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Library WHERE Ty`

896. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:22` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Key, Value FROM AppSetting");`

897. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:62` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO AppSetting (Key, Value) VALUES (@Key, @Value)`

898. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value, UpdatedAt = datetime('now`

899. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:90` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await connection.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM AppS`

900. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:110` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"INSERT INTO AppSetting (Key, Value) VALUES (@Key, @Value)",`

901. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:134` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Value FROM AppSetting WHERE Key = @Key",`

902. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:139` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Console.WriteLine($"[SEEDER] JWT_SECRET already exists (len={existing.Length}), `

903. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:143` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Console.WriteLine("[SEEDER] JWT_SECRET missing or empty — generating new one.");`

904. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:147` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO AppSetting (Key, Value) VALUES (@Key, @Value)`

905. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAppSettingsStore.cs:148` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(Key) DO UPDATE SET Value = @Value, UpdatedAt = datetime('now')`

906. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:28` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT FilePath, LastSize, LastHash, LastMtimeTicks, LastDetected " +`

907. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:29` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"FROM MarkerFileCache WHERE FilePath = @FilePath AND LastDetected > datetime('no`

908. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:48` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT OR REPLACE INTO MarkerFileCache`

909. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:50` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@FilePath, @LastSize, @LastHash, @LastMtimeTicks, @LastDetected)`

910. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:66` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM MarkerFileCache WHERE LastDetected < datetime('now', '-24 hours')")`

911. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:76` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT OR REPLACE INTO ChromaprintFingerprints`

912. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:78` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @FileHash, @FingerprintData, datetime('now'))`

913. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:92` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT FileHash, FingerprintData, CreatedAt FROM ChromaprintFingerprints WHERE `

914. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:105` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM ChromaprintFingerprints WHERE RatingKey = @RatingKey",`

915. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs:113` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(1) FROM ChromaprintFingerprints WHERE RatingKey = @RatingKey",`

916. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:25` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber, Title, Summary`

917. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM SeriesEpisode`

918. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE RatingKey = @RatingKey",`

919. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber, Title, Summary`

920. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:36` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM SeriesEpisode`

921. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE SeriesRatingKey = @SeriesRatingKey`

922. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:38` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY SeasonNumber, EpisodeNumber",`

923. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO SeriesEpisode (RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNu`

924. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @SeriesRatingKey, @SeasonNumber, @EpisodeNumber, @Title, @Su`

925. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:48` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

926. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("PRAGMA foreign_keys = OFF");`

927. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:78` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO SeriesEpisode (RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNu`

928. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @SeriesRatingKey, @SeasonNumber, @EpisodeNumber, @Title, @Su`

929. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:80` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

930. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:100` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"INSERT INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin) VALUES (@RatingKe`

931. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:112` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("PRAGMA foreign_keys = ON");`

932. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:127` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"UPDATE SeriesEpisode`

933. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:128` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SET Watched = @Watched, WatchProgress = @WatchProgress, UpdatedAt = datetime('no`

934. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:129` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE RatingKey = @RatingKey",`

935. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:137` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",`

936. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:144` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM SeriesEpisode");`

937. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSeriesEpisodeRepository.cs:151` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM SeriesEpisode WHERE RatingKey = @RatingKey",`

938. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSkipHistoryRepository.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO SkipHistory (Timestamp, MachineIdentifier, Product, Platform, Rati`

939. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSkipHistoryRepository.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@Timestamp, @MachineIdentifier, @Product, @Platform, @RatingKey, @Marker`

940. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSkipHistoryRepository.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT Timestamp, MachineIdentifier, Product, Platform, RatingKey, MarkerKind,`

941. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSkipHistoryRepository.cs:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM SkipHistory`

942. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSkipHistoryRepository.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY Id DESC`

943. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSkipHistoryRepository.cs:48` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT @Limit",`

944. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:22` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO SyncTraceEntry (JobId, EventType, Title, Subtitle, Status, LibraryKe`

945. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:25` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@JobId, @EventType, @Title, @Subtitle, @Status, @LibraryKey, @LibraryTit`

946. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:57` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT JobId, EventType, Title, Subtitle, Status, LibraryKey, LibraryTitle,`

947. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:60` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM SyncTraceEntry`

948. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:61` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE JobId = @JobId`

949. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:62` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY Timestamp DESC`

950. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT @Limit`

951. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:78` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM SyncTraceEntry`

952. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE ROWID NOT IN (`

953. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:80` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT ROWID FROM SyncTraceEntry`

954. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:81` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY Timestamp DESC`

955. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteSyncTraceEntryRepository.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT @KeepLast`

956. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:22` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO ScanJob (JobId, Status, Trigger, Processed, Skipped, Errors, ErrorMe`

957. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@JobId, @Status, @Trigger, @Processed, @Skipped, @Errors, @ErrorMessage,`

958. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM ScanJob WHERE Status = 'queued'");`

959. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:44` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM ScanJob WHERE RowId IN (`

960. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RowId FROM ScanJob WHERE Status = 'queued'`

961. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY CreatedAt ASC LIMIT @RemovedCount`

962. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:83` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string sql = "SELECT * FROM ScanJob WHERE JobId = @JobId";`

963. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:98` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string sql = "SELECT * FROM ScanJob ORDER BY UpdatedAt DESC LIMIT 1";`

964. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:111` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string sql = "SELECT * FROM ScanJob ORDER BY CreatedAt DESC";`

965. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:125` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT * FROM ScanJob`

966. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:126` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Status IN ('running', 'queued')`

967. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:127` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY CASE WHEN CurrentStep IS NOT NULL THEN 0 ELSE 1 END,`

968. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:128` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CASE WHEN Status = 'running' THEN 0 ELSE 1 END,`

969. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:129` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CreatedAt DESC`

970. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:130` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT 1`

971. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:142` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT * FROM ScanJob`

972. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:143` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Status NOT IN ('completed', 'failed', 'cancelled', 'interrupted')`

973. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:144` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY CASE WHEN CurrentStep IS NOT NULL THEN 0 ELSE 1 END,`

974. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:145` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt DESC`

975. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:146` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT 1`

976. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:156` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string sql = "SELECT * FROM ScanJob ORDER BY UpdatedAt DESC LIMIT @Limit O`

977. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:180` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var row = await conn.QueryFirstOrDefaultAsync("SELECT Processed, Skipped, Errors`

978. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:191` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UPDATE ScanJob`

979. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:192` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SET CurrentStep = @Step,`

980. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:209` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE JobId = @JobId`

981. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:240` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UPDATE ScanJob`

982. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:241` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SET Status = @Status, Trigger = @Trigger, Processed = @Processed, Skipped = @Ski`

983. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:243` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE JobId = @JobId`

984. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:267` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const string sql = "DELETE FROM ScanJob";`

985. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:278` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UPDATE ScanJob`

986. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:279` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SET Status = 'queued', ErrorMessage = @ErrorMessage, UpdatedAt = @UpdatedAt`

987. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:280` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Status = 'running'`

988. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:281` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AND replace(replace(UpdatedAt, 'T', ' '), 'Z', '') < replace(datetime('now', '-1`

989. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:299` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT * FROM ScanJob`

990. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:300` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Status = 'queued'`

991. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:301` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ORDER BY CASE WHEN Trigger = 'manual' THEN 0 ELSE 1 END, CreatedAt ASC`

992. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:302` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LIMIT 1`

993. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:317` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM ScanJob`

994. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:318` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Trigger = 'manual' AND Status IN ('queued', 'running')`

995. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:329` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM ScanJob`

996. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:330` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Trigger = 'watcher' AND Status = 'queued'`

997. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:347` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM ScanJob`

998. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:348` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Trigger = @TriggerType AND Status IN ('queued', 'running')`

999. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:359` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DELETE FROM ScanJob`

1000. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:360` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE CurrentSeriesKey = @SeriesKey`

1001. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:361` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AND Status = 'queued'`

1002. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:362` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AND (@ExcludeJobId IS NULL OR JobId != @ExcludeJobId)`

1003. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:374` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT COUNT(*) FROM ScanJob`

1004. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:375` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE Trigger = @TriggerType`

1005. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:376` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AND Status IN ('queued', 'running')`

1006. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:377` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AND (CurrentEpisodeKey = @Identifier OR CurrentLibraryKey = @Identifier)`

1007. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:389` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UPDATE ScanJob`

1008. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:390` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SET Status = 'cancelled', UpdatedAt = @UpdatedAt`

1009. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobRepository.cs:391` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE JobId = @JobId AND Status IN ('running', 'queued')`

1010. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:32` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey, Kind, StartMs, EndMs, Origin FROM Markers");`

1011. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT RatingKey, Kind, StartMs, EndMs, Origin FROM Markers WHERE RatingKey = @`

1012. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"INSERT INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin) VALUES (@RatingKe`

1013. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"UPDATE Markers SET StartMs = @StartMs, EndMs = @EndMs WHERE RatingKey = @Rating`

1014. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Markers WHERE RatingKey = @RatingKey AND Kind = @Kind",`

1015. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Markers WHERE RatingKey = @RatingKey AND Kind = @Kind",`

1016. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Markers");`

1017. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT m1.RatingKey`

1018. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:88` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM Markers m1`

1019. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:89` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INNER JOIN Markers m2 ON m1.RatingKey = m2.RatingKey`

1020. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:90` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE m1.Kind = 'intro' AND m2.Kind = 'credits'`

1021. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:91` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `GROUP BY m1.RatingKey`

1022. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:99` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var rows = await conn.QueryAsync("SELECT RatingKey, Kind FROM Markers WHERE Kind`

1023. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:114` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"DELETE FROM Markers WHERE RatingKey = @RatingKey",`

1024. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:126` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (var i = 0; i < keys.Count; i += chunkSize)`

1025. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:132` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var cmd = new StringBuilder("SELECT RatingKey, Kind FROM Markers WHERE RatingKey`

1026. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:134` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (var j = 0; j < chunk.Count; j++)`

1027. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:141` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `cmd.Append(") AND Kind IN ('intro', 'credits')");`

1028. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:159` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"INSERT INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin) VALUES (@RatingKe`

1029. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAuthCredentialStore.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT EXISTS(SELECT 1 FROM AuthCredential WHERE UserId = @UserId)",`

1030. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAuthCredentialStore.cs:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT PasswordHash FROM AuthCredential WHERE UserId = @UserId",`

1031. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAuthCredentialStore.cs:43` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"INSERT OR IGNORE INTO AuthCredential (UserId, PasswordHash, UpdatedAt) VALUES (`

1032. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteAuthCredentialStore.cs:52` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"UPDATE AuthCredential SET PasswordHash = @PasswordHash, UpdatedAt = datetime('n`

1033. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO RefreshToken (TokenHash, UserId, ExpiresAt, CreatedAt, RevokedAt, `

1034. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:28` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@TokenHash, @UserId, @ExpiresAt, @CreatedAt, @RevokedAt, @ReplacedByToke`

1035. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:36` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT TokenHash, UserId, ExpiresAt, CreatedAt, RevokedAt, ReplacedByTokenHash`

1036. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM RefreshToken WHERE TokenHash = @TokenHash",`

1037. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"UPDATE RefreshToken SET RevokedAt = datetime('now'), ReplacedByTokenHash = @Re`

1038. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE TokenHash = @TokenHash",`

1039. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:54` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"UPDATE RefreshToken SET RevokedAt = datetime('now')`

1040. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE FamilyId = @FamilyId AND RevokedAt IS NULL",`

1041. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"UPDATE RefreshToken SET RevokedAt = datetime('now')`

1042. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHERE UserId = @UserId AND RevokedAt IS NULL",`

1043. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteRefreshTokenRepository.cs:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"DELETE FROM RefreshToken WHERE ExpiresAt < datetime('now')");`

1044. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:25` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, DurationSeconds, Ge`

1045. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FROM Movie WHERE RatingKey = @RatingKey",`

1046. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var sql = "SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, DurationSe`

1047. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:34` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var countSql = "SELECT COUNT(*) FROM Movie WHERE LibraryRatingKey = @LibraryRati`

1048. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `sql += " AND Title LIKE @Query";`

1049. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `countSql += " AND Title LIKE @Query";`

1050. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:41` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var q = $"%{query}%";`

1051. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:42` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var items = await conn.QueryAsync<Movie>(sql + " ORDER BY Title LIMIT @Limit OFF`

1052. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var allItems = await conn.QueryAsync<Movie>(sql + " ORDER BY Title LIMIT @Limit `

1053. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:56` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `@"INSERT INTO Movie (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Duratio`

1054. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:57` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb, @DurationSecond`

1055. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:58` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(RatingKey) DO UPDATE SET`

1056. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("DELETE FROM Movie WHERE RatingKey = @RatingKey", new { `

1057. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:78` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await conn.ExecuteAsync("DELETE FROM Movie WHERE LibraryRatingKey = @LibraryRati`

1058. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMovieRepository.cs:84` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Movie");`

1059. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SQLiteConnectionGuard.cs:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(ex.Message.Contains("BUSY") || ex.Message.Contains("LOCKED")) &&`

1060. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SQLiteConnectionGuard.cs:113` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(ex.Message.Contains("BUSY") || ex.Message.Contains("LOCKED") ||`

1061. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteUserThemeRepository.cs:24` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT UserId, Mode FROM UserThemePreferences WHERE UserId = @UserId",`

1062. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteUserThemeRepository.cs:31` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `await connection.ExecuteAsync(@"INSERT INTO UserThemePreferences (UserId, Mode)`

1063. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteUserThemeRepository.cs:32` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES (@UserId, @Mode)`

1064. **[Clean Code]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteUserThemeRepository.cs:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `ON CONFLICT(UserId) DO UPDATE SET Mode = excluded.Mode", preference);`

1065. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:38` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_chromaprintDetectorMock.Setup(d => d.IsAvailable).Returns(false);`

1066. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:39` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_blackFrameDetectorMock.Setup(d => d.IsAvailable).Returns(false);`

1067. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:40` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_fileCacheMock.Setup(c => c.GetFingerprintAsync(It.IsAny<string>(), It.IsAny<Can`

1068. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:53` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).Retu`

1069. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:82` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12345", "intro")).ReturnsAsync(true); // Fal`

1070. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:83` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12345", "credits")).ReturnsAsync(true);`

1071. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:95` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1072. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:96` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12345", "intro"), Times.Never); // Fallback`

1073. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:97` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12345", "credits"), Times.Never);`

1074. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:98` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepoMock.Verify(e => e.UpsertAsync(It.IsAny<SeriesEpisode>()), Times.Nev`

1075. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:109` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.F`

1076. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:113` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12346", "intro")).ReturnsAsync(true);`

1077. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:114` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12346", "credits")).ReturnsAsync(false);`

1078. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:125` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12346", "intro"), Times.Once);`

1079. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:126` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12346", "credits"), Times.Once);`

1080. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:129` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1081. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:140` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.F`

1082. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:144` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12347", "intro")).ReturnsAsync(true);`

1083. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:154` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12347", "intro"), Times.Once);`

1084. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:155` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12347", "credits"), Times.Once);`

1085. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:158` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1086. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:169` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.F`

1087. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:173` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12348", "intro")).ReturnsAsync(false);`

1088. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:174` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12348", "credits")).ReturnsAsync(true);`

1089. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:184` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12348", "intro"), Times.Once);`

1090. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:185` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12348", "credits"), Times.Once);`

1091. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:188` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1092. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:199` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.F`

1093. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:203` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12349", "intro")).ReturnsAsync(false);`

1094. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:204` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync("12349", "credits")).ReturnsAsync(false);`

1095. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:207` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Setup(d => d.Detect(filePath))`

1096. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:220` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12349", "intro"), Times.AtLeastOnce);`

1097. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:221` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12349", "credits"), Times.AtLeastOnce);`

1098. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:224` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(filePath), Times.Once);`

1099. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:227` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepoMock.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1100. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:228` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "12349"),`

1101. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:248` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12350", "intro"), Times.Never);`

1102. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:249` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync("12350", "credits"), Times.Never);`

1103. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:250` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1104. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:269` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Verify(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>()), Tim`

1105. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:270` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1106. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:297` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.F`

1107. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:300` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync(ratingKey, "intro")).ReturnsAsync(hasIntro);`

1108. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:301` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repoMock.Setup(r => r.ExistsAsync(ratingKey, "credits")).ReturnsAsync(hasCredit`

1109. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:305` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Setup(d => d.Detect(filePath))`

1110. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:317` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never,`

1111. **[Clean Code]** `tests/PlexAutoplay.Tests/MarkerDetectionServiceTests.cs:324` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detectorMock.Verify(d => d.Detect(filePath), Times.Once,`

1112. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAuthorizationServiceTests.cs:29` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(s => s.GetAsync())`

1113. **[Clean Code]** `tests/PlexAutoplay.Tests/ImageProxyServiceTests.cs:30` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(s => s.GetAsync())`

1114. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:34` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(h => h.IsAvailableAsync(It.IsAny<CancellationToken>()))`

1115. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:50` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Verify(r => r.PushAsync(_testEvent, It.IsAny<CancellationToken>()), T`

1116. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:51` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<Cancellati`

1117. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:58` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))`

1118. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:66` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Verify(r => r.PushAsync(_testEvent, It.IsAny<CancellationToken>()), T`

1119. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:67` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.PushAsync(_testEvent, It.IsAny<CancellationToken>())`

1120. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:75` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))`

1121. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:89` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.PushAsync(_testEvent, It.IsAny<CancellationToken>())`

1122. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:104` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(r => r.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))`

1123. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:112` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Verify(r => r.PopAsync(TimeSpan.FromSeconds(5), It.IsAny<Cancellation`

1124. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:113` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<Cancellation`

1125. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:128` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(h => h.IsAvailableAsync(It.IsAny<CancellationToken>()))`

1126. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:132` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))`

1127. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:143` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Verify(r => r.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationTok`

1128. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:144` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.PopAsync(TimeSpan.FromSeconds(5), It.IsAny<Cancellat`

1129. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:158` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(r => r.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))`

1130. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:162` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))`

1131. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:170` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Verify(r => r.PopAsync(TimeSpan.FromSeconds(5), It.IsAny<Cancellation`

1132. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:171` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.PopAsync(TimeSpan.FromSeconds(5), It.IsAny<Cancellat`

1133. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:194` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.SetupSequence(r => r.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>`

1134. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:200` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))`

1135. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:214` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `r => r.PopAsync(TimeSpan.FromSeconds(5), It.IsAny<CancellationToken>()),`

1136. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:217` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `m => m.PopAsync(TimeSpan.FromSeconds(5), It.IsAny<CancellationToken>()),`

1137. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:225` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(r => r.GetCountAsync(It.IsAny<CancellationToken>()))`

1138. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:233` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Verify(r => r.GetCountAsync(It.IsAny<CancellationToken>()), Times.Onc`

1139. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:234` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.GetCountAsync(It.IsAny<CancellationToken>()), Times.`

1140. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:242` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))`

1141. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:246` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(m => m.GetCountAsync(It.IsAny<CancellationToken>()))`

1142. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:258` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.GetCountAsync(It.IsAny<CancellationToken>()), Times.`

1143. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:259` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Verify(r => r.GetCountAsync(It.IsAny<CancellationToken>()), Times.Nev`

1144. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:266` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(h => h.IsAvailableAsync(It.IsAny<CancellationToken>()))`

1145. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:270` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))`

1146. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:281` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_inMemoryMock.Verify(m => m.PopAsync(TimeSpan.FromSeconds(5), It.IsAny<Cancellat`

1147. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:296` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))`

1148. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:300` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))`

1149. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:309` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_healthCheckMock.Setup(h => h.IsAvailableAsync(It.IsAny<CancellationToken>())).R`

1150. **[Clean Code]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:314` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_healthCheckMock.Verify(h => h.IsAvailableAsync(It.IsAny<CancellationToken>()), `

1151. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:41` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).Re`

1152. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:42` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>()`

1153. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:81` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>()`

1154. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:96` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep2`

1155. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:98` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(ep2Path))`

1156. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:109` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep2")), Ti`

1157. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:110` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Verify(d => d.Detect(ep2Path), Times.Once);`

1158. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:111` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Verify(d => d.Detect(It.Is<string>(s => s.Contains("ep1"))), Times.Nev`

1159. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:121` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<s`

1160. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:131` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1161. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:151` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep1`

1162. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:153` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep2`

1163. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:155` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep3`

1164. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:158` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(ep1Path))`

1165. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:160` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(ep2Path))`

1166. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:162` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(ep3Path))`

1167. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:174` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep1")), Ti`

1168. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:175` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep2")), Ti`

1169. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:176` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep3")), Ti`

1170. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:188` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>()`

1171. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:207` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1172. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:225` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep1`

1173. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:227` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep2`

1174. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:230` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(ep1Path))`

1175. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:232` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(ep2Path))`

1176. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:243` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep2")), Ti`

1177. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:257` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<s`

1178. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:259` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(ep1Path))`

1179. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:269` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Verify(d => d.Detect(ep1Path), Times.Once);`

1180. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:270` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep1")), Ti`

1181. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:286` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.ExistsAsync(seed.RatingKey, "intro")).ReturnsAsync(true`

1182. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:287` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.ExistsAsync(seed.RatingKey, "credits")).ReturnsAsync(tr`

1183. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:297` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>()`

1184. **[Clean Code]** `tests/PlexAutoplay.Tests/LibraryScanUseCaseTests.cs:306` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);`

1185. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:32` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `conn.Execute("PRAGMA foreign_keys = ON");`

1186. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Library (`

1187. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:36` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1188. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1189. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:38` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Type TEXT NOT NULL,`

1190. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Agent TEXT NOT NULL,`

1191. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))`

1192. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Series (`

1193. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1194. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

1195. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:48` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1196. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:49` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1197. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:50` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1198. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:51` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

1199. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:52` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1200. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:53` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

1201. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:58` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS SeriesEpisode (`

1202. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:59` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1203. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:60` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeriesRatingKey TEXT NOT NULL,`

1204. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:61` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeasonNumber INTEGER NOT NULL,`

1205. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:62` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EpisodeNumber INTEGER NOT NULL,`

1206. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1207. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1208. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:65` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1209. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:66` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

1210. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:67` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Watched INTEGER NOT NULL DEFAULT 0,`

1211. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:68` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WatchProgress INTEGER NOT NULL DEFAULT 0,`

1212. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:69` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1213. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:70` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1214. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (SeriesRatingKey) REFERENCES Series(RatingKey) ON DELETE CASCADE`

1215. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:76` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Markers (`

1216. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:77` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL,`

1217. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:78` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Kind TEXT NOT NULL,`

1218. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:79` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `StartMs INTEGER NOT NULL,`

1219. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:80` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EndMs INTEGER NOT NULL,`

1220. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:81` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Origin TEXT NOT NULL DEFAULT 'manual',`

1221. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PRIMARY KEY (RatingKey, Kind)`

1222. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Movie (`

1223. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:88` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1224. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:89` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

1225. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:90` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1226. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:91` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1227. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:92` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1228. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:93` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

1229. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:94` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

1230. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:95` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1231. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:96` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1232. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:97` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

1233. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:115` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `conn.Execute("PRAGMA foreign_keys = ON");`

1234. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:145` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library");`

1235. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:150` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Title FROM Library ORDER BY RatingKey")).ToList();`

1236. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:177` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Title, Type, Agent FROM Library WHERE RatingKey = 'lib-upsert-1'");`

1237. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:191` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(i => new Library`

1238. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:205` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library");`

1239. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:238` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series");`

1240. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:242` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Title FROM Series ORDER BY RatingKey")).ToList();`

1241. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:275` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Title, Summary, Thumb, Genre FROM Series WHERE RatingKey = 'ser-us-1'");`

1242. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:295` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(i => new Series`

1243. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:311` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series");`

1244. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:337` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers");`

1245. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:341` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Kind FROM Markers WHERE RatingKey = 'm-1'")).ToList();`

1246. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:371` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Markers WHERE RatingKey = 'm-dup' AND Kind = 'intro'");`

1247. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:376` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT StartMs FROM Markers WHERE RatingKey = 'm-dup' AND Kind = 'intro'");`

1248. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:387` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(i => new Marker`

1249. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:401` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers");`

1250. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:452` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library")).Should().Be(`

1251. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:453` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<string>("SELECT Title FROM Library")).Should().Be(`

1252. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:454` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series")).Should().Be(1`

1253. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:455` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<string>("SELECT Title FROM Series")).Should().Be("`

1254. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:456` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM SeriesEpisode")).Should`

1255. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:457` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<string>("SELECT Title FROM SeriesEpisode")).Should`

1256. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:458` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers")).Should().Be(`

1257. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:459` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<string>("SELECT Kind FROM Markers")).Should().Be("`

1258. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:480` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library")).Should().Be(`

1259. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:481` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<string>("SELECT Title FROM Library")).Should().Be(`

1260. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:497` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TRIGGER lib_check_bad_type`

1261. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:498` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEFORE INSERT ON Library`

1262. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:499` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHEN NEW.Type LIKE '%BAD%'`

1263. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:500` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEGIN`

1264. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:501` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RAISE(ABORT, 'Invalid type');`

1265. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:502` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `END;`

1266. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:516` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"o trigger RAISE(ABORT) deve lançar SqliteException");`

1267. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:520` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Library WHERE RatingKey LIKE 'trigger-lib-%'");`

1268. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:535` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent)`

1269. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:536` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES ('trigger-lib-ser', 'Test Lib', 'show', 'agent')`

1270. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:540` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TRIGGER ser_check_bad_title`

1271. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:541` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEFORE INSERT ON Series`

1272. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:542` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHEN NEW.Title LIKE '%BAD%'`

1273. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:543` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEGIN`

1274. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:544` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RAISE(ABORT, 'Invalid title');`

1275. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:545` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `END;`

1276. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:562` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Series WHERE RatingKey LIKE 'ser-trigger-%'");`

1277. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:632` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Library WHERE RatingKey = 'keep-lib-empty'");`

1278. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:653` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Library WHERE RatingKey = 'keep-lib-notexist'");`

1279. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:657` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT Title FROM Library WHERE RatingKey = 'keep-lib-notexist'");`

1280. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:702` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library WHERE RatingKey`

1281. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:704` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series WHERE LibraryRat`

1282. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:706` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM SeriesEpisode WHERE Ser`

1283. **[Clean Code]** `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs:708` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `(await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers WHERE RatingKey`

1284. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:51` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.GetByHashAsync("valid_hash")).ReturnsAsync(refreshTokenEntity`

1285. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:52` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.RevokeAsync("valid_hash", It.IsAny<string>())).Returns(Task.C`

1286. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:53` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.CreateAsync(It.IsAny<RefreshToken>())).Returns(Task.Completed`

1287. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:58` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Verify(r => r.RevokeAsync("valid_hash", It.IsAny<string>()), Times.Once);`

1288. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:59` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Verify(r => r.CreateAsync(It.IsAny<RefreshToken>()), Times.Once);`

1289. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:66` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.GetByHashAsync(hash)).ReturnsAsync((RefreshToken?)null);`

1290. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:86` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.GetByHashAsync("revoked_hash")).ReturnsAsync(refreshTokenEnti`

1291. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:105` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.GetByHashAsync("expired_hash")).ReturnsAsync(refreshTokenEnti`

1292. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:130` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.GetByHashAsync(oldHash)).ReturnsAsync(revokedToken);`

1293. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:131` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.RevokeFamilyAsync(familyId)).Returns(Task.CompletedTask);`

1294. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:136` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Verify(r => r.RevokeFamilyAsync(familyId), Times.Once);`

1295. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:151` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.GetByHashAsync("valid_hash")).ReturnsAsync(refreshTokenEntity`

1296. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:156` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Verify(r => r.RevokeFamilyAsync(It.IsAny<string>()), Times.Never);`

1297. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:162` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Setup(r => r.RevokeAllForUserAsync("admin")).Returns(Task.CompletedTask);`

1298. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:166` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_repo.Verify(r => r.RevokeAllForUserAsync("admin"), Times.Once);`

1299. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:276` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 5; i++)`

1300. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:287` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 5; i++)`

1301. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:303` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 5; i++)`

1302. **[Clean Code]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:314` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 5; i++)`

1303. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:59` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Select(e => e.GetString()!)`

1304. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:67` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");`

1305. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:80` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");`

1306. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:84` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>`

1307. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:97` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "null");`

1308. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:103` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>`

1309. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:111` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/settings", origin: "not a uri");`

1310. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:117` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>`

1311. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:125` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "http://localhost:8080");`

1312. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:131` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationT`

1313. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:139` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "HTTP://LOCALHOST:8080");`

1314. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:151` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login");`

1315. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:157` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationT`

1316. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:165` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("GET", "/api/sessions", origin: "http://evil.example.com");`

1317. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:171` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationT`

1318. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:178` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("PATCH", "/api/settings", origin: "http://evil.example.com");`

1319. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:190` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("PUT", "/api/settings", origin: "http://evil.example.com");`

1320. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:202` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("DELETE", "/api/series/42", origin: "http://evil.example.com");`

1321. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:216` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");`

1322. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:218` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_context.Request.Method.Should().Be("POST");`

1323. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:231` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/some-spa-route", origin: "http://evil.example.com");`

1324. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:254` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "http://localhost:5173");`

1325. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:260` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationT`

1326. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:268` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");`

1327. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:280` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/settings", origin: "http://localhost:5173");`

1328. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:293` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SetupRequest("POST", "/api/auth/login", origin: "null");`

1329. **[Clean Code]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:299` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>`

1330. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:30` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s => s.PushAsync(`

1331. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:31` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1332. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:58` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s => s.PushAsync(`

1333. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:59` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1334. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:87` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s => s.PushAsync(`

1335. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:88` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1336. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:118` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s => s.PushAsync(`

1337. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:119` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1338. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:148` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `s => s.PushAsync(`

1339. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:149` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1340. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:164` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(s => s.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))`

1341. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:38` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1342. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:41` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1343. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:50` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `sectionMock.Setup(s => s.Value).Returns(maxRetries.Value.ToString());`

1344. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:52` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `configMock.Setup(c => c.GetSection("SyncEventMaxRetries")).Returns(sectionMock.O`

1345. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:71` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1346. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:75` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1347. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:86` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.RunAsync(`

1348. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:94` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStore.Verify(x => x.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationT`

1349. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:104` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1350. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:108` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1351. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:119` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.RunAsync(`

1352. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:133` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1353. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:135` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `syncRunner.Setup(x => x.RunAsync(`

1354. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:144` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1355. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:159` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.PushAsync(`

1356. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:160` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e => e.EventId == originalEvent.EventId && e.RetryCount == 2),`

1357. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:170` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1358. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:172` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `syncRunner.Setup(x => x.RunAsync(`

1359. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:181` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1360. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:187` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `scanJobs.Setup(j => j.GetAsync("job-1")).ReturnsAsync(testJob);`

1361. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:200` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `scanJobs.Verify(x => x.GetAsync("job-1"), Times.Once());`

1362. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:202` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.UpdateAsync(`

1363. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:203` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<ScanJob>(j => j.Status == "failed" && j.ErrorMessage != null &&`

1364. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:207` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStore.Verify(x => x.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationT`

1365. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:215` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1366. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:217` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `syncRunner.Setup(x => x.RunAsync(`

1367. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:226` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1368. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:244` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.PushAsync(`

1369. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:245` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e => e.EventId == originalEvent.EventId && e.RetryCount == 1),`

1370. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:250` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.Log(`

1371. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:265` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1372. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:267` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `syncRunner.Setup(x => x.RunAsync(`

1373. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:276` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1374. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:292` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.Log(`

1375. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:306` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);`

1376. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:308` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `syncRunner.Setup(x => x.RunAsync(`

1377. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:317` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))`

1378. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:334` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `scanJobs.Verify(x => x.GetAsync(It.IsAny<string>()), Times.Never());`

1379. **[Clean Code]** `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs:335` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `scanJobs.Verify(x => x.UpdateAsync(It.IsAny<ScanJob>()), Times.Never());`

1380. **[Clean Code]** `tests/PlexAutoplay.Tests/PasswordResetSignalTests.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `[InlineData("FALSE")]`

1381. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:67` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()))`

1382. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:70` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `libraryRepo.Setup(r => r.GetByRatingKeyAsync(It.IsAny<string>())).ReturnsAsync((`

1383. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:71` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `markerRepo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).Ret`

1384. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:72` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `markerRepo.Setup(r => r.GetAllExistingMarkerPairsAsync()).ReturnsAsync(new HashS`

1385. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:74` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(d => d.Detect(It.IsAny<string>()))`

1386. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:78` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `plexClient.Setup(c => c.GetLibrariesAsync()).ReturnsAsync(new PlexLibrariesResul`

1387. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:81` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `plexClient.Setup(c => c.GetSeriesAsync("6", It.IsAny<int>(), It.IsAny<int>()))`

1388. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:85` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `plexClient.Setup(c => c.GetSeriesEpisodesAsync("5250"))`

1389. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:108` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1390. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:109` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-1" && s.SeasonNumber == 2 && s.Epis`

1391. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:111` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1392. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:112` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-2" && s.SeasonNumber == 2 && s.Epis`

1393. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:114` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1394. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:115` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3" && s.SeasonNumber == 2 && s.Epis`

1395. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:117` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1396. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:118` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-7" && s.SeasonNumber == 2 && s.Epis`

1397. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:50` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<s`

1398. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:54` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_libraryRepo.Setup(r => r.GetByRatingKeyAsync(It.IsAny<string>())).ReturnsAsync(`

1399. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:55` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).Re`

1400. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:56` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_markerRepo.Setup(r => r.GetAllExistingMarkerPairsAsync()).ReturnsAsync(new Hash`

1401. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:58` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepo.Setup(e => e.UpsertEpisodeWithMarkersAsync(`

1402. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:68` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_detector.Setup(d => d.Detect(It.IsAny<string>()))`

1403. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:77` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_plexClient.Setup(c => c.GetLibrariesAsync()).ReturnsAsync(new PlexLibrariesResu`

1404. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:81` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_plexClient.Setup(c => c.GetSeriesAsync("6", It.IsAny<int>(), It.IsAny<int>()))`

1405. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:83` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_plexClient.Setup(c => c.GetSeriesAsync("5", It.IsAny<int>(), It.IsAny<int>()))`

1406. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:87` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_plexClient.Setup(c => c.GetSeriesEpisodesAsync("5250"))`

1407. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:93` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_plexClient.Setup(c => c.GetSeriesEpisodesAsync("4779"))`

1408. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:120` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "4779" &`

1409. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:122` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "5250" &`

1410. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:126` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1411. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:127` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3"),`

1412. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:141` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1413. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:142` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-1" && s.SeasonNumber == 2 && s.Epis`

1414. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:144` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1415. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:145` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-2" && s.SeasonNumber == 2 && s.Epis`

1416. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:148` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1417. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:149` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3" && s.SeasonNumber == 1 && s.Epis`

1418. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:163` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `System.Console.Error.WriteLine($"[DEBUG] SeriesScanned={result.SeriesScanned}, E`

1419. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:167` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "5250" &`

1420. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:168` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "4779"))`

1421. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:184` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1422. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:185` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3"),`

1423. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:187` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(`

1424. **[Clean Code]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncUseCaseTests.cs:188` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SeriesEpisode>(s => s.RatingKey == "ep-1"),`

1425. **[Clean Code]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:56` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (var i = 0; i < 3; i++)`

1426. **[Clean Code]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:191` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 3; i++)`

1427. **[Clean Code]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:219` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 5; i++)`

1428. **[Clean Code]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:228` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 2; i++)`

1429. **[Clean Code]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:329` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < count; i++)`

1430. **[Clean Code]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:333` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < count; i++)`

1431. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:32` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStoreMock.SetupSequence(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<Canc`

1432. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:43` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStoreMock.Verify(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<Cancellatio`

1433. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:46` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `processorMock.Verify(x => x.ProcessAsync(eventToReturn, It.IsAny<CancellationTok`

1434. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:62` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStoreMock.Setup(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<Cancellation`

1435. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:79` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `loggerMock.Verify(x =>`

1436. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:88` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `loggerMock.Verify(x =>`

1437. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:109` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStoreMock.Setup(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<Cancellation`

1438. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:129` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStoreMock.Verify(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<Cancellatio`

1439. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:132` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `loggerMock.Verify(x =>`

1440. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:142` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `processorMock.Verify(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<Cancell`

1441. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:167` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `eventStoreMock.SetupSequence(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<Canc`

1442. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:181` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(`

1443. **[Clean Code]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:182` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1444. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:29` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Setup(r => r.GetDatabase()).Returns(_dbMock.Object);`

1445. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:30` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint`

1446. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:31` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(_serverMock.Obj`

1447. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:53` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1448. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:55` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1449. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:61` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `d => d.ListRightPushAsync(`

1450. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:63` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<RedisValue>(v => v.ToString().Contains("test-event-id")),`

1451. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:80` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1452. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:82` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLeftPopAsync("sync:events", default))`

1453. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:84` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1454. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:89` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Verify(d => d.ListLeftPopAsync("sync:events", default), Times.Once);`

1455. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:91` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `d => d.ListRightPushAsync(`

1456. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:93` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<RedisValue>(v => v.ToString().Contains("new-event")),`

1457. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:109` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1458. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:111` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1459. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:116` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Verify(d => d.ListLeftPopAsync("sync:events", default), Times.Never);`

1460. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:126` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLeftPopAsync("sync:events", (long)TimeSpan.FromSeconds(`

1461. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:141` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLeftPopAsync("sync:events", (long)TimeSpan.FromSeconds(`

1462. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:154` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLeftPopAsync("sync:events", (long)timeout.TotalMillisec`

1463. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:160` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `d => d.ListLeftPopAsync("sync:events", (long)timeout.TotalMilliseconds, CommandF`

1464. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:168` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1465. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:180` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_serverMock.Setup(s => s.PingAsync(default))`

1466. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:192` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_serverMock.Setup(s => s.PingAsync(default))`

1467. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:211` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1468. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:213` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1469. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:232` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1470. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:234` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1471. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:254` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1472. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:256` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1473. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:275` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1474. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:277` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1475. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:296` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1476. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:298` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1477. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:318` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1478. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:320` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1479. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:343` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1480. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:345` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1481. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:355` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[0]);`

1482. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:374` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLengthAsync("sync:events", default))`

1483. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:376` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListLeftPopAsync("sync:events", default))`

1484. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:378` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), d`

1485. **[Clean Code]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:383` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `_dbMock.Verify(d => d.ListLeftPopAsync("sync:events", default), Times.Once);`

1486. **[Clean Code]** `tests/e2e/global-setup.ts:9` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `page.on('console', msg => console.log('BROWSER CONSOLE:', msg.type(), msg.text()`

1487. **[Clean Code]** `tests/e2e/global-setup.ts:10` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `page.on('pageerror', err => console.log('BROWSER ERROR:', err.message));`

1488. **[Clean Code]** `tests/e2e/global-setup.ts:15` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('API RESPONSE:', response.url(), response.status());`

1489. **[Clean Code]** `tests/e2e/global-setup.ts:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('URL after login:', page.url());`

1490. **[Clean Code]** `tests/e2e/global-setup.ts:67` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('Auth store state:', JSON.stringify(authState, null, 2));`

1491. **[Clean Code]** `tests/e2e/global-setup.ts:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('Cookies after login:', JSON.stringify(cookies, null, 2));`

1492. **[Clean Code]** `tests/e2e/utils/auth.ts:21` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('Cookies after login:', cookies.filter(c => c.name.includes('auth') `

1493. **[Clean Code]** `tests/e2e/utils/auth.ts:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `return JSON.stringify(await page.context().storageState());`

1494. **[Clean Code]** `tests/e2e/utils/auth.ts:51` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('clearAuth - password reset to default via API');`

1495. **[Clean Code]** `tests/e2e/utils/auth.ts:66` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('clearAuth - after reload, URL:', page.url());`

1496. **[Clean Code]** `tests/e2e/utils/auth.ts:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('clearAuth - after goto, URL:', page.url());`

1497. **[Clean Code]** `tests/e2e/utils/auth.ts:74` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('clearAuth - after waitForURL, URL:', page.url());`

1498. **[Clean Code]** `tests/e2e/tests/libraries.spec.ts:7` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('LIB-01: Lista 2 bibliotecas com contadores', async ({ page }) => {`

1499. **[Clean Code]** `tests/e2e/tests/libraries.spec.ts:17` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('LIB-02: Scan manual → toast → badge running', async ({ page }) => {`

1500. **[Clean Code]** `tests/e2e/tests/libraries.spec.ts:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('LIB-03: Sync status badge (completed/running/failed)', async ({ page }) =>`

1501. **[Clean Code]** `tests/e2e/tests/libraries.spec.ts:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('LIB-04: Ver logs abre drawer com paginação/filtro', async ({ page }) => {`

1502. **[Clean Code]** `tests/e2e/tests/sync.spec.ts:4` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test.describe('Sync API (/api/sync/run) - UI Integration', () => {`

1503. **[Clean Code]** `tests/e2e/tests/sync.spec.ts:9` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SYNC-01: Dashboard sync button → calls /api/sync/run with mode All and sho`

1504. **[Clean Code]** `tests/e2e/tests/sync.spec.ts:20` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SYNC-02: Dashboard sync shows success toast', async ({ page }) => {`

1505. **[Clean Code]** `tests/e2e/tests/sync.spec.ts:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SYNC-03: Dashboard sync handles error gracefully', async ({ page }) => {`

1506. **[Clean Code]** `tests/e2e/tests/series.spec.ts:7` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SER-01: Lista paginada (24/page), busca por título', async ({ page }) => {`

1507. **[Clean Code]** `tests/e2e/tests/series.spec.ts:22` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SER-02: Abre drawer episódios (season/episode, watched, progress, thumb)',`

1508. **[Clean Code]** `tests/e2e/tests/series.spec.ts:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SER-03: Toggle watched → API call → UI update', async ({ page }) => {`

1509. **[Clean Code]** `tests/e2e/tests/series.spec.ts:49` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SER-04: Slider progress → salva → reload mantém', async ({ page }) => {`

1510. **[Clean Code]** `tests/e2e/tests/series.spec.ts:70` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SER-05: Autoplay toggle em Settings → persiste', async ({ page }) => {`

1511. **[Clean Code]** `tests/e2e/tests/dashboard.spec.ts:7` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('DASH-01: Cards estatísticas (libraries=2, series=23, episodes=115, markers`

1512. **[Clean Code]** `tests/e2e/tests/dashboard.spec.ts:19` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('DASH-02: Tabela sessões ativas (colunas visíveis)', async ({ page }) => {`

1513. **[Clean Code]** `tests/e2e/tests/dashboard.spec.ts:28` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('DASH-03: Último processamento (status, processed, skipped, errors)', async`

1514. **[Clean Code]** `tests/e2e/tests/dashboard.spec.ts:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('DASH-04: Botões ação rápida navegam corretamente', async ({ page }) => {`

1515. **[Clean Code]** `tests/e2e/tests/settings.spec.ts:10` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SET-01: Plex — media roots persistem após salvar + reload', async ({ page `

1516. **[Clean Code]** `tests/e2e/tests/settings.spec.ts:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SET-02: Plex — URL + token salvos, validação identity sucesso/erro', async`

1517. **[Clean Code]** `tests/e2e/tests/settings.spec.ts:53` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SET-03: Theme — radio auto/light/dark aplica + persiste reload', async ({ `

1518. **[Clean Code]** `tests/e2e/tests/settings.spec.ts:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('SET-04: Security — troca de senha: muda, loga com a nova, restaura', async`

1519. **[Clean Code]** `tests/e2e/tests/markers.spec.ts:6` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('MRK-01: Lista marcadores (RatingKey, Kind, Start, End, Origin)', async ({ `

1520. **[Clean Code]** `tests/e2e/tests/markers.spec.ts:16` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('MRK-02: Criar marker via modal → aparece na tabela', async ({ page }) => {`

1521. **[Clean Code]** `tests/e2e/tests/markers.spec.ts:32` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('MRK-03: Editar marker → timestamps alterados', async ({ page }) => {`

1522. **[Clean Code]** `tests/e2e/tests/markers.spec.ts:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('MRK-04: Deletar marker → confirm modal → removido', async ({ page }) => {`

1523. **[Clean Code]** `tests/e2e/tests/markers.spec.ts:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('MRK-05: Sync markers → job completed → contadores atualizados', async ({ p`

1524. **[Clean Code]** `tests/e2e/tests/markers.spec.ts:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('MRK-06: Reprocess série → job → markers detectados', async ({ page }) => {`

1525. **[Clean Code]** `tests/e2e/tests/markers.spec.ts:73` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('MRK-07: Reprocess biblioteca → todas séries processadas', async ({ page })`

1526. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:12` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('DEBUG: check auth/me in fresh context', async ({ page }) => {`

1527. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:16` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('Cookies before:', cookiesBefore.filter(c => c.name.includes('auth')`

1528. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:21` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('After goto login, URL:', page.url());`

1529. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:25` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('Cookies after:', cookiesAfter.filter(c => c.name.includes('auth') |`

1530. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:37` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('AUTH-02: Login existente → login → dashboard', async ({ page }) => {`

1531. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('After goto login, URL:', page.url());`

1532. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:50` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('AUTH-03: Senha incorreta → erro no formulário', async ({ page }) => {`

1533. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:59` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('AUTH-04: Troca de senha logado → success → logout → login com nova', async`

1534. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:62` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('After login, URL:', page.url());`

1535. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `console.log('After gotoChangePassword, URL:', page.url());`

1536. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:97` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('AUTH-05: Logout → redirect login', async ({ page }) => {`

1537. **[Clean Code]** `tests/e2e/tests/auth.spec.ts:107` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `test('AUTH-06: Persistência tema/locale após reload', async ({ page }) => {`

1538. **[Clean Code]** `tests/e2e/mocks/index.ts:113` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const url = new URL(route.request().url());`

1539. **[Clean Code]** `tests/e2e/mocks/index.ts:133` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const body = JSON.parse(request.postData() || '{}') as { mode: string; libraryKe`

1540. **[Clean Code]** `tests/e2e/mocks/filesystem-mock.ts:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `const url = new URL(request.url);`

1541. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:31` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);`

1542. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:32` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint(`

1543. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:33` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Objec`

1544. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:64` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.SetupSequence(d => d.ListLeftPopAsync(`

1545. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:72` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.Setup(d => d.ListLengthAsync("sync:events", default)).ReturnsAsync(0L);`

1546. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:94` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(`

1547. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:95` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1548. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:111` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);`

1549. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:112` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint(`

1550. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:113` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Objec`

1551. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:132` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var eventJsons = events.Select(e =>`

1552. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:140` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.SetupSequence(d => d.ListLeftPopAsync(`

1553. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:149` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.Setup(d => d.ListLengthAsync("sync:events", default)).ReturnsAsync(0L);`

1554. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:167` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "e2e-multi-1"), It.IsAny<`

1555. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:170` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "e2e-multi-2"), It.IsAny<`

1556. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:173` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "e2e-multi-3"), It.IsAny<`

1557. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:185` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);`

1558. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:186` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint(`

1559. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:187` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Objec`

1560. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:198` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.Setup(d => d.ListLeftPopAsync(It.IsAny<RedisKey>(), It.IsAny<long>(), It.`

1561. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:214` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.Log(`

1562. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:223` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.Log(`

1563. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:233` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()),`

1564. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `conn.Execute("PRAGMA foreign_keys = ON");`

1565. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:29` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Library (`

1566. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1567. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:31` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1568. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:32` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Type TEXT NOT NULL,`

1569. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Agent TEXT NOT NULL,`

1570. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:34` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))`

1571. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:39` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Series (`

1572. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1573. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

1574. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:42` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1575. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:43` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1576. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:44` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1577. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

1578. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1579. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

1580. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:52` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS SeriesEpisode (`

1581. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:53` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1582. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:54` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeriesRatingKey TEXT NOT NULL,`

1583. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeasonNumber INTEGER NOT NULL,`

1584. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:56` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EpisodeNumber INTEGER NOT NULL,`

1585. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:57` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1586. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:58` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1587. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:59` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1588. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:60` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

1589. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:61` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Watched INTEGER NOT NULL DEFAULT 0,`

1590. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:62` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WatchProgress INTEGER NOT NULL DEFAULT 0,`

1591. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1592. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1593. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:65` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (SeriesRatingKey) REFERENCES Series(RatingKey) ON DELETE CASCADE`

1594. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:70` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Markers (`

1595. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL,`

1596. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Kind TEXT NOT NULL,`

1597. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:73` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `StartMs INTEGER NOT NULL,`

1598. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:74` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EndMs INTEGER NOT NULL,`

1599. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:75` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Origin TEXT NOT NULL DEFAULT 'manual',`

1600. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:76` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PRIMARY KEY (RatingKey, Kind)`

1601. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:81` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Movie (`

1602. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1603. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:83` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

1604. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:84` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1605. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:85` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1606. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:86` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1607. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

1608. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:88` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

1609. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:89` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1610. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:90` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1611. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:91` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

1612. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:107` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `conn.Execute("PRAGMA foreign_keys = ON");`

1613. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:127` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TRIGGER lib_invalid_ratingkey_check`

1614. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:128` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEFORE INSERT ON Library`

1615. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:129` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHEN NEW.RatingKey LIKE '%INVALID%'`

1616. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:130` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEGIN`

1617. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:131` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RAISE(ABORT, 'Invalid RatingKey');`

1618. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:132` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `END;`

1619. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:138` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 100; i++)`

1620. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:152` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey = "INVALID-RATING-KEY",`

1621. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:165` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Library WHERE RatingKey LIKE 'atomic-lib-%'");`

1622. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:169` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Library WHERE RatingKey = 'INVALID-RATING-KEY'");`

1623. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:173` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var totalCount = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library`

1624. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:187` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TRIGGER series_empty_title_check`

1625. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:188` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEFORE INSERT ON Series`

1626. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:189` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHEN NEW.Title = ''`

1627. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:190` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEGIN`

1628. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:191` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RAISE(ABORT, 'Title cannot be empty');`

1629. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:192` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `END;`

1630. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:197` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('atomic-lib-ref', 'R`

1631. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:201` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 50; i++)`

1632. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:217` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey = "atomic-ser-BAD",`

1633. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:231` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Series WHERE RatingKey LIKE 'atomic-ser-%'");`

1634. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:245` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('ep-atomic-lib', 'Re`

1635. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:248` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre)`

1636. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:249` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES ('ep-atomic-ser', 'ep-atomic-lib', 'Ref', 's', 't', 'd')`

1637. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:253` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TRIGGER ep_unique_check`

1638. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:254` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEFORE INSERT ON SeriesEpisode`

1639. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:255` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHEN NEW.RatingKey = 'ep-atomic-DUP'`

1640. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:256` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEGIN`

1641. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:257` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RAISE(ABORT, 'Duplicate not allowed in this batch');`

1642. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:258` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `END;`

1643. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:262` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 30; i++)`

1644. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:282` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey = "ep-atomic-DUP",`

1645. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:300` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM SeriesEpisode WHERE RatingKey LIKE 'ep-atomic-%'");`

1646. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:314` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TRIGGER marker_start_before_end_check`

1647. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:315` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEFORE INSERT ON Markers`

1648. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:316` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHEN NEW.StartMs >= NEW.EndMs`

1649. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:317` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEGIN`

1650. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:318` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RAISE(ABORT, 'StartMs must be < EndMs');`

1651. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:319` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `END;`

1652. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:323` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 40; i++)`

1653. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:337` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey = "m-atomic-BAD",`

1654. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:349` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Markers WHERE RatingKey LIKE 'm-atomic-%'");`

1655. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:362` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('mv-atomic-lib', 'Re`

1656. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:366` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TRIGGER mv_negative_duration_check`

1657. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:367` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEFORE INSERT ON Movie`

1658. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:368` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WHEN NEW.DurationSeconds < 0`

1659. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:369` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `BEGIN`

1660. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:370` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SELECT RAISE(ABORT, 'Duration cannot be negative');`

1661. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:371` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `END;`

1662. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:375` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 25; i++)`

1663. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:392` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey = "mv-atomic-BAD",`

1664. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:407` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Movie WHERE RatingKey LIKE 'mv-atomic-%'");`

1665. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:421` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('good-atomic-lib', '`

1666. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:425` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 20; i++)`

1667. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertAtomicityTests.cs:445` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `"SELECT COUNT(*) FROM Series WHERE RatingKey LIKE 'good-ser-%'");`

1668. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:31` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);`

1669. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:32` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint(`

1670. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:33` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Objec`

1671. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:42` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `serverMock.Setup(s => s.PingAsync(default))`

1672. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:84` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(`

1673. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:85` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `It.Is<SyncEvent>(e =>`

1674. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:101` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);`

1675. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:102` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint(`

1676. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:103` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Objec`

1677. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:114` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `serverMock.Setup(s => s.PingAsync(default))`

1678. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:143` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "recover-1"), It.IsAny<Ca`

1679. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:146` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "recover-2"), It.IsAny<Ca`

1680. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:149` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "recover-3"), It.IsAny<Ca`

1681. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:161` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);`

1682. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:162` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint(`

1683. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:163` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Objec`

1684. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:174` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `serverMock.Setup(s => s.PingAsync(default))`

1685. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:178` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.Setup(d => d.ListLeftPopAsync(It.IsAny<RedisKey>(), It.IsAny<long>(), It.`

1686. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:180` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.Setup(d => d.ListLengthAsync("sync:events", default)).ReturnsAsync(0L);`

1687. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:195` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>()))`

1688. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:203` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `dbMock.SetupSequence(d => d.ListLeftPopAsync(`

1689. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:218` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "healthy-001"), It.IsAny<`

1690. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:26` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `conn.Execute("PRAGMA journal_mode = WAL");`

1691. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:27` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `conn.Execute("PRAGMA synchronous = NORMAL");`

1692. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:30` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Library (`

1693. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:31` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1694. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:32` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1695. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:33` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Type TEXT NOT NULL,`

1696. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:34` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Agent TEXT NOT NULL,`

1697. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:35` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))`

1698. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:40` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Series (`

1699. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:41` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1700. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:42` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

1701. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:43` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1702. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:44` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1703. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:45` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1704. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:46` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

1705. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:47` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SyncedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1706. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:48` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

1707. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:53` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS SeriesEpisode (`

1708. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:54` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1709. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:55` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeriesRatingKey TEXT NOT NULL,`

1710. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:56` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `SeasonNumber INTEGER NOT NULL,`

1711. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:57` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EpisodeNumber INTEGER NOT NULL,`

1712. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:58` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1713. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:59` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1714. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:60` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1715. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:61` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

1716. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:62` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Watched INTEGER NOT NULL DEFAULT 0,`

1717. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:63` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `WatchProgress INTEGER NOT NULL DEFAULT 0,`

1718. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:64` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1719. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:65` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1720. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:66` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (SeriesRatingKey) REFERENCES Series(RatingKey) ON DELETE CASCADE`

1721. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:71` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Markers (`

1722. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:72` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL,`

1723. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:73` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Kind TEXT NOT NULL,`

1724. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:74` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `StartMs INTEGER NOT NULL,`

1725. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:75` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `EndMs INTEGER NOT NULL,`

1726. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:76` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Origin TEXT NOT NULL DEFAULT 'manual',`

1727. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:77` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `PRIMARY KEY (RatingKey, Kind)`

1728. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:82` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `CREATE TABLE IF NOT EXISTS Movie (`

1729. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:83` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `RatingKey TEXT NOT NULL PRIMARY KEY,`

1730. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:84` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `LibraryRatingKey TEXT NOT NULL,`

1731. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:85` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Title TEXT NOT NULL,`

1732. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:86` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Summary TEXT NOT NULL,`

1733. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:87` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Thumb TEXT NOT NULL,`

1734. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:88` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `DurationSeconds INTEGER NOT NULL DEFAULT 0,`

1735. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:89` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `Genre TEXT NOT NULL DEFAULT '',`

1736. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:90` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `AddedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1737. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:91` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),`

1738. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:92` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE`

1739. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:108` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `conn.Execute("PRAGMA foreign_keys = ON");`

1740. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:123` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 1000; i++)`

1741. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:188` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `adminConn.Execute("PRAGMA foreign_keys = ON");`

1742. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:190` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('perf-ser-lib', 'Per`

1743. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:194` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 1000; i++)`

1744. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:213` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await adminConn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series")`

1745. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:234` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `adminConn.Execute("PRAGMA foreign_keys = ON");`

1746. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:236` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('perf-ep-lib', 'Perf`

1747. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:239` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre)`

1748. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:240` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `VALUES ('perf-ep-ser', 'perf-ep-lib', 'Perf Series', 's', 't', 'd')`

1749. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:244` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 2000; i++)`

1750. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:267` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await adminConn.QuerySingleAsync<int>("SELECT COUNT(*) FROM SeriesEp`

1751. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:286` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 500; i++)`

1752. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:305` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = await adminConn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers"`

1753. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:326` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `adminBulk.Execute("PRAGMA foreign_keys = ON");`

1754. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:328` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('perf-mv-lib', 'Perf`

1755. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:332` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < movieCount; i++)`

1756. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:355` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `adminInd.Execute("PRAGMA foreign_keys = ON");`

1757. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:357` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('perf-mv-lib', 'Perf`

1758. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:376` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var bulkCount = await adminBulk.QuerySingleAsync<int>("SELECT COUNT(*) FROM Movi`

1759. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/BulkInsertPerformanceTests.cs:379` — Clean Code: Possible constant naming issue — consider if this should be UPPER_SNAKE_CASE
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var indCount = await adminInd.QuerySingleAsync<int>("SELECT COUNT(*) FROM Movie"`

1760. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:34` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>())`

1761. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:49` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 10; i++)`

1762. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:85` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 10; i++)`

1763. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:91` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var count = processedEvents.Count(e => e == expectedId);`

1764. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:97` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-000" && e.Typ`

1765. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:100` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-001" && e.Typ`

1766. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:103` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-002" && e.Typ`

1767. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:106` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-003" && e.Typ`

1768. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:122` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>())`

1769. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:137` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `for (int i = 0; i < 50; i++)`

1770. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:177` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `.Setup(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>())`

1771. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:197` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var s = seq;`

1772. **[Clean Code]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:222` — Clean Code: Single-letter variable name
   - **Recommendation:** Refactor to improve readability.
   - **Code:** `var sortedOrder = processingOrder.OrderBy(x => x).ToList();`

1773. **[SOLID]** `src/PlexAutoplay.Api/Program.cs:31` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var _telemetryBuffer = new MemoryLogBuffer();`

1774. **[SOLID]** `src/PlexAutoplay.Api/Program.cs:33` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `Log.Logger = new LoggerConfiguration()`

1775. **[SOLID]** `src/PlexAutoplay.Application/PasswordPolicy.cs:13` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var opts = options ?? new PasswordPolicyOptions();`

1776. **[SOLID]** `src/PlexAutoplay.Api/Configuration/ServiceCollectionExtensions.cs:66` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `services.AddSingleton<IPasswordHasher>(new Pbkdf2PasswordHasher());`

1777. **[SOLID]** `src/PlexAutoplay.Api/Configuration/ServiceCollectionExtensions.cs:73` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var signal = new PasswordResetSignal();`

1778. **[SOLID]** `src/PlexAutoplay.Api/Configuration/ServiceCollectionExtensions.cs:297` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `return new InMemorySyncEventStore();`

1779. **[SOLID]** `src/PlexAutoplay.Api/Configuration/ServiceCollectionExtensions.cs:307` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `return new InMemorySyncEventStore();`

1780. **[SOLID]** `src/PlexAutoplay.Api/Configuration/ServiceCollectionExtensions.cs:313` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `new InMemorySyncEventStore(),`

1781. **[SOLID]** `src/PlexAutoplay.Api/Middleware/CspMiddleware.cs:69` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `await using var memoryStream = new MemoryStream();`

1782. **[SOLID]** `src/PlexAutoplay.Api/Endpoints/MarkerEndpoints.cs:52` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `effective = body ?? new SaveMarkerRequest();`

1783. **[SOLID]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:1` — SOLID/OCP: Type-switch pattern — consider polymorphism or strategy pattern
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `import{t as e}from"./rolldown-runtime-P3Pd_6ND.js";function t(e){let t=Object.cr`

1784. **[SOLID]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:3` — SOLID/OCP: Type-switch pattern — consider polymorphism or strategy pattern
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** ``,vd=`\u2028`,yd=`\u2029`;function bd(e){let t=e,n=0,r=1,i=1,a=0,o=e=>t[e]===gd&`

1785. **[SOLID]** `src/PlexAutoplay.Api/wwwroot/assets/vendor-CdKbV_Lo.js:4` — SOLID/OCP: Type-switch pattern — consider polymorphism or strategy pattern
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** ``:t.breakLineCode,o=t.needIndent?t.needIndent:n!==`arrow`,s=e.helpers||[],c=Ld(e`

1786. **[SOLID]** `src/PlexAutoplay.Web/src/composables/useTelemetrySse.ts:29` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `const params = new URLSearchParams()`

1787. **[SOLID]** `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:62` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `return new JwtSecurityTokenHandler().WriteToken(token);`

1788. **[SOLID]** `src/PlexAutoplay.Infrastructure/Auth/JwtTokenService.cs:74` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var handler = new JwtSecurityTokenHandler();`

1789. **[SOLID]** `src/PlexAutoplay.Infrastructure/Cache/RedisSyncEventStore.cs:20` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `Converters = { new JsonStringEnumConverter() }`

1790. **[SOLID]** `src/PlexAutoplay.Infrastructure/Telemetry/OpenTelemetryService.cs:39` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `.SetSampler(new AlwaysOnSampler()))`

1791. **[SOLID]** `src/PlexAutoplay.Infrastructure/Telemetry/MemoryLogBuffer.cs:111` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1792. **[SOLID]** `src/PlexAutoplay.Infrastructure/Media/MediaFileWatcherService.cs:237` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1793. **[SOLID]** `src/PlexAutoplay.Infrastructure/Sync/SyncCancellationManager.cs:23` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `_cts = new CancellationTokenSource();`

1794. **[SOLID]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:152` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `_webSocket = new ClientWebSocket();`

1795. **[SOLID]** `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs:252` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var sb = new StringBuilder();`

1796. **[SOLID]** `src/PlexAutoplay.Infrastructure/Sync/DebounceManager.cs:36` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1797. **[SOLID]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegChromaprintDetector.cs:25` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `_config = config ?? new ChromaprintConfig();`

1798. **[SOLID]** `src/PlexAutoplay.Infrastructure/Detection/FfmpegBlackFrameDetector.cs:24` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `_config = config ?? new BlackFrameConfig();`

1799. **[SOLID]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteScanJobLogStore.cs:41` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var parameters = new DynamicParameters();`

1800. **[SOLID]** `src/PlexAutoplay.Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs:143` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var parameters = new DynamicParameters();`

1801. **[SOLID]** `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs:10` — SOLID/SRP: Class has 305 lines (threshold: 100)
   - **Recommendation:** Split into smaller, focused classes (Single Responsibility Principle).

1802. **[SOLID]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:404` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var options = new RefreshTokenOptions();`

1803. **[SOLID]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:416` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var options = new PlexUrlValidatorOptions();`

1804. **[SOLID]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:432` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var validator = CreateValidator(new PlexUrlValidatorOptions());`

1805. **[SOLID]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:463` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var validator = CreateValidator(new PlexUrlValidatorOptions());`

1806. **[SOLID]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:503` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var options = new RateLimitOptions();`

1807. **[SOLID]** `tests/PlexAutoplay.Tests/SecurityFeaturesTests.cs:517` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var options = new PasswordPolicyOptions();`

1808. **[SOLID]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:29` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `_context = new DefaultHttpContext();`

1809. **[SOLID]** `tests/PlexAutoplay.Tests/OriginCheckMiddlewareTests.cs:31` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `_context.Response.Body = new MemoryStream();`

1810. **[SOLID]** `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs:12` — SOLID/SRP: Class has 168 lines (threshold: 100)
   - **Recommendation:** Split into smaller, focused classes (Single Responsibility Principle).

1811. **[SOLID]** `tests/PlexAutoplay.Tests/PasswordResetSignalTests.cs:63` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var signal = new PasswordResetSignal();`

1812. **[SOLID]** `tests/PlexAutoplay.Tests/FileSystemAwareSyncFilenameParsingTests.cs:64` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var libraryResolver = new LibraryLocationResolver();`

1813. **[SOLID]** `tests/PlexAutoplay.Tests/FfmpegBlackFrameDetectorTests.cs:18` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var detector = new FfmpegBlackFrameDetector();`

1814. **[SOLID]** `tests/PlexAutoplay.Tests/FfmpegChromaprintDetectorTests.cs:18` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `_detector = new FfmpegChromaprintDetector(new ChromaprintConfig());`

1815. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:25` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1816. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:43` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1817. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:72` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1818. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:90` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1819. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:109` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1820. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:119` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1821. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:134` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1822. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:149` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1823. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:247` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1824. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:261` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1825. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:262` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `using var cts = new CancellationTokenSource();`

1826. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:275` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `ISyncEventStore store = new InMemorySyncEventStore();`

1827. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:289` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1828. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:325` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1829. **[SOLID]** `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs:348` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var store = new InMemorySyncEventStore();`

1830. **[SOLID]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:19` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1831. **[SOLID]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:61` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1832. **[SOLID]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:106` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1833. **[SOLID]** `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs:153` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1834. **[SOLID]** `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs:36` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var config = new ConfigurationBuilder()`

1835. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:36` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();`

1836. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:42` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1837. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:116` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();`

1838. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:122` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1839. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:190` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();`

1840. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/RedisDbSyncWorkerEndToEndTests.cs:196` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1841. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:36` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();`

1842. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:39` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var inMemoryStore = new InMemorySyncEventStore();`

1843. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:51` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1844. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:106` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();`

1845. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:109` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var inMemoryStore = new InMemorySyncEventStore();`

1846. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:120` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1847. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:166` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();`

1848. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:169` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var inMemoryStore = new InMemorySyncEventStore();`

1849. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/DynamicFallbackEndToEndTests.cs:185` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1850. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:27` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var eventStore = new InMemorySyncEventStore();`

1851. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:41` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1852. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:114` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var eventStore = new InMemorySyncEventStore();`

1853. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:119` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var processedLock = new object();`

1854. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:129` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

1855. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:169` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var eventStore = new InMemorySyncEventStore();`

1856. **[SOLID]** `tests/PlexAutoplay.Tests/Integration/ConcurrentTriggerTests.cs:186` — SOLID/DIP: Direct dependency instantiation — consider dependency injection
   - **Recommendation:** Refactor to align with SOLID principles.
   - **Code:** `var cts = new CancellationTokenSource();`

