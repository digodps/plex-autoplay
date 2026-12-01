using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using PlexAutoplay.Application;
using PlexAutoplay.Application.DTOs;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Application.Events;
using System.Text.Json;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de autenticação: setup inicial, login, refresh, logout e troca de senha.
/// </summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/auth/setup/status", async ([FromServices] IAuthCredentialStore credentials, [FromServices] IPasswordResetSignal resetSignal) =>
            // Com a variável de ambiente PASSWORD_RESET definida, o app entra em modo de setup
            // (redefinição de senha de uso único) mesmo com a credencial já configurada.
            Results.Ok(new { setupRequired = !await credentials.IsConfiguredAsync() || resetSignal.Pending }));

        app.MapPost("/api/auth/setup/password", async (
            HttpContext context,
            [FromServices] SetInitialPasswordUseCase setupPasswordUseCase,
            [FromServices] LoginUseCase loginUseCase,
            [FromServices] IAuthCredentialStore credentials,
            [FromServices] IPasswordHasher hasher,
            [FromServices] IPasswordResetSignal resetSignal,
            [FromServices] ISecurityEventLogger securityEventLogger,
            [FromServices] IOptions<PasswordPolicyOptions> passwordPolicyOptions,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SetupPasswordRequest? request) =>
        {
            try
            {
                var password = request?.Password ?? "";
                
                var validation = PasswordPolicy.Validate(password, passwordPolicyOptions.Value);
                if (!validation.IsValid)
                {
                    return Results.BadRequest(new { errors = validation.Errors });
                }

                var result = await setupPasswordUseCase.ExecuteAsync(password);
                
                if (result.Status == SetInitialPasswordStatus.Success)
                {
                    return await Login(context, loginUseCase, securityEventLogger, new LoginRequest { Password = password });
                }
                
                if (result.Status == SetInitialPasswordStatus.AlreadyConfigured)
                {
                    if (resetSignal.Pending)
                    {
                        // One-shot reset via PASSWORD_RESET env var: overwrite the credential,
                        // consume the signal (single use) and auto-login.
                        await credentials.UpdateAsync(hasher.Hash(password));
                        resetSignal.Consume();
                        await LogSecurityEventAsync(securityEventLogger, context, "auth.password_reset", "success", "one_shot_env_var");
                        return await Login(context, loginUseCase, securityEventLogger, new LoginRequest { Password = password });
                    }

                    // Sem a variável PASSWORD_RESET, o setup já concluído não pode ser refeito
                    // (não existe mais reset aberto pela interface).
                    await LogSecurityEventAsync(securityEventLogger, context, "auth.password_reset", "failure", "no_pending_reset");
                    return Results.BadRequest(new { errors = new[] { "Redefinição de senha indisponível: a variável de ambiente PASSWORD_RESET não está definida." } });
                }
                
                return Results.BadRequest(new { errors = new[] { result.Error } });
            }
            catch (Exception ex)
            {
                // Log the exception but don't expose details
                var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogError(ex, "Error in setup password endpoint");
                return Results.Json(new { error = "An internal error occurred" }, statusCode: StatusCodes.Status500InternalServerError);
            }
        })
        .AllowAnonymous();

        app.MapPost("/api/auth/setup", async (
            HttpContext context,
            [FromServices] CompleteSetupUseCase setupUseCase,
            [FromServices] LoginUseCase loginUseCase,
            [FromServices] ISecurityEventLogger securityEventLogger,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SetupRequest? request) =>
        {
            try
            {
                var result = await setupUseCase.ExecuteAsync(new CompleteSetupRequest(
                    request?.NewPassword,
                    request?.PlexUrl,
                    request?.PlexToken,
                    request?.MediaRoots));

                if (result.Status == SetupStatus.Success)
                {
                    // After successful setup, auto-login using the provided password
                    return await Login(context, loginUseCase, securityEventLogger, new LoginRequest { Password = request!.NewPassword });
                }

                return result.Status switch
                {
                    SetupStatus.InvalidPassword => Results.BadRequest(new { errors = result.Errors }),
                    SetupStatus.InvalidSettings => Results.BadRequest(new { errors = result.Errors }),
                    SetupStatus.AlreadyConfigured => Results.Json(
                        new { message = "Configuração inicial já concluída" },
                        statusCode: StatusCodes.Status409Conflict),
                    _ => Results.StatusCode(StatusCodes.Status500InternalServerError)
                };
            }
            catch (Exception ex)
            {
                var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogError(ex, "Error in setup endpoint");
                return Results.Json(new { error = "An internal error occurred" }, statusCode: StatusCodes.Status500InternalServerError);
            }
        });

        app.MapPost("/api/auth/login", async (
            HttpContext context,
            [FromServices] LoginUseCase loginUseCase,
            [FromServices] ISecurityEventLogger securityEventLogger,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LoginRequest? request) =>
        {
            return await Login(context, loginUseCase, securityEventLogger, request);
        });
        app.MapPost("/auth/login", async (
            HttpContext context,
            [FromServices] LoginUseCase loginUseCase,
            [FromServices] ISecurityEventLogger securityEventLogger,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LoginRequest? request) =>
        {
            return await Login(context, loginUseCase, securityEventLogger, request);
        });

        // Refresh endpoint - uses refresh token cookie to get new access token
        app.MapPost("/api/auth/refresh", async (
            HttpContext context,
            [FromServices] IRefreshTokenService refreshTokenService,
            [FromServices] ISecurityEventLogger securityEventLogger) =>
        {
            var refreshToken = context.Request.Cookies["refresh_token"];
            if (string.IsNullOrEmpty(refreshToken))
            {
                await LogSecurityEventAsync(securityEventLogger, context, "auth.token.validation_failed", "failure", "missing_refresh_token");
                return Results.Unauthorized();
            }

            // Hash the presented refresh token
            var tokenHash = HashToken(refreshToken);
            
            // Check for theft first
            var theftDetected = await refreshTokenService.DetectTheftAsync(tokenHash);
            if (theftDetected)
            {
                ClearAuthCookies(context);
                await LogSecurityEventAsync(securityEventLogger, context, "auth.token.validation_failed", "failure", "token_theft_detected");
                return Results.Unauthorized();
            }

            // Rotate refresh token
            var newRefreshToken = await refreshTokenService.RotateAsync(tokenHash);
            if (newRefreshToken == null)
            {
                ClearAuthCookies(context);
                await LogSecurityEventAsync(securityEventLogger, context, "auth.token.validation_failed", "failure", "refresh_token_invalid_or_expired");
                return Results.Unauthorized();
            }

            // Generate new access token
            var tokenService = context.RequestServices.GetRequiredService<ITokenService>();
            var newAccessToken = tokenService.GenerateToken();

            // Set new cookies
            SetAuthCookies(context, newAccessToken, newRefreshToken);

            await LogSecurityEventAsync(securityEventLogger, context, "auth.token.refreshed", "success");
            return Results.Ok(new { success = true });
        });

        // Logout endpoint - revokes refresh tokens and clears cookies
        app.MapPost("/api/auth/logout", async (
            HttpContext context,
            [FromServices] IRefreshTokenService refreshTokenService,
            [FromServices] ISecurityEventLogger securityEventLogger) =>
        {
            await refreshTokenService.RevokeAllForUserAsync("admin");
            ClearAuthCookies(context);
            await LogSecurityEventAsync(securityEventLogger, context, "auth.logout", "success");
            return Results.Ok(new { success = true });
        });

        app.MapPut("/api/auth/password", async (
            [FromServices] ChangePasswordUseCase changePasswordUseCase,
            [FromServices] ISecurityEventLogger securityEventLogger,
            HttpContext context,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ChangePasswordRequest? request) =>
        {
            var (result, validation) = await changePasswordUseCase.ExecuteAsync(request?.CurrentPassword, request?.NewPassword);

            var outcome = result == ChangePasswordResult.Success ? "success" : "failure";
            var reason = result switch
            {
                ChangePasswordResult.InvalidPassword => "invalid_password",
                ChangePasswordResult.WrongCurrentPassword => "wrong_current_password",
                ChangePasswordResult.NotConfigured => "not_configured",
                ChangePasswordResult.PasswordReused => "password_reused",
                ChangePasswordResult.BreachedPassword => "breached_password",
                _ => "unknown"
            };

            await LogSecurityEventAsync(securityEventLogger, context, "auth.password.changed", outcome, reason);

            return result switch
            {
                ChangePasswordResult.Success => Results.NoContent(),
                ChangePasswordResult.InvalidPassword => Results.BadRequest(new { errors = validation?.Errors ?? Array.Empty<string>() }),
                ChangePasswordResult.WrongCurrentPassword => Results.Json(
                    new { errors = new[] { "wrongCurrentPassword" } },
                    statusCode: StatusCodes.Status403Forbidden),
                ChangePasswordResult.NotConfigured => Results.Json(
                    new { errors = new[] { "notConfigured" } },
                    statusCode: StatusCodes.Status409Conflict),
                ChangePasswordResult.PasswordReused => Results.Json(
                    new { errors = new[] { "passwordReused" } },
                    statusCode: StatusCodes.Status400BadRequest),
                ChangePasswordResult.BreachedPassword => Results.Json(
                    new { errors = new[] { "breachedPassword" } },
                    statusCode: StatusCodes.Status400BadRequest),
                _ => Results.StatusCode(StatusCodes.Status500InternalServerError)
            };
        });

        app.MapGet("/api/auth/me", async ([FromServices] IAuthCredentialStore credentials) =>
        {
            // Só chega aqui com token válido (JWT middleware). App é single-admin.
            var isConfigured = await credentials.IsConfiguredAsync();
            return Results.Ok(new { userId = "admin", isConfigured });
        });

        async Task<IResult> Login(
            HttpContext context,
            [FromServices] LoginUseCase loginUseCase,
            [FromServices] ISecurityEventLogger securityEventLogger,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LoginRequest? request)
        {
            try
            {
                var (result, token) = await loginUseCase.TryGenerateAsync(request?.Password ?? "");

                if (result == LoginResult.Success)
                {
                    // Enforce single concurrent session: revoke all existing tokens for this user
                    var refreshTokenService = context.RequestServices.GetRequiredService<IRefreshTokenService>();
                    await refreshTokenService.RevokeAllForUserAsync("admin");
                    
                    // Generate new refresh token
                    var refreshToken = await refreshTokenService.GenerateRefreshTokenAsync("admin");

                    SetAuthCookies(context, token!, refreshToken);

                    await LogSecurityEventAsync(securityEventLogger, context, "auth.login.success", "success");
                    return Results.Ok(new { success = true, token });
                }

                var reason = result switch
                {
                    LoginResult.InvalidPassword => "invalid_password",
                    LoginResult.NotConfigured => "not_configured",
                    _ => "unknown"
                };

                await LogSecurityEventAsync(securityEventLogger, context, "auth.login.failed", "failure", reason);

                if (result == LoginResult.InvalidPassword)
                {
                    return Results.Json(new { message = "Senha incorreta" }, statusCode: StatusCodes.Status401Unauthorized);
                }

                if (result == LoginResult.NotConfigured)
                {
                    return Results.Json(new { message = "Configuração inicial não concluída" }, statusCode: StatusCodes.Status409Conflict);
                }

                return Results.Unauthorized();
            }
            catch (Exception ex)
            {
                var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogError(ex, "Error in login endpoint");
                return Results.Json(new { error = "An internal error occurred" }, statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        // Helper methods for cookie management
        static void SetAuthCookies(HttpContext context, string accessToken, string refreshToken)
        {
            // Secure/SameSite acompanham o transporte real do request, não o
            // ASPNETCORE_ENVIRONMENT: em HTTP puro (acesso via LAN) o cookie
            // NAO pode ser Secure, senão o navegador descarta e o /me fica 401.
            // Se um reverse proxy terminar TLS no futuro, configurar
            // ForwardedHeaders para IsHttps refletir o esquema original.
            var secure = context.Request.IsHttps;
            var sameSite = secure ? SameSiteMode.Strict : SameSiteMode.Lax;

            var accessCookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = secure,
                SameSite = sameSite,
                Path = "/",
                IsEssential = true,
                MaxAge = TimeSpan.FromMinutes(15) // Access token expiry
            };
            
            var refreshCookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = secure,
                SameSite = sameSite,
                Path = "/",
                IsEssential = true,
                MaxAge = TimeSpan.FromDays(30) // Refresh token expiry
            };

            context.Response.Cookies.Delete("auth_token", new CookieOptions { Path = "/", Secure = secure, SameSite = sameSite });
            context.Response.Cookies.Delete("refresh_token", new CookieOptions { Path = "/", Secure = secure, SameSite = sameSite });
            
            context.Response.Cookies.Append("auth_token", accessToken, accessCookieOptions);
            context.Response.Cookies.Append("refresh_token", refreshToken, refreshCookieOptions);
        }

        static void ClearAuthCookies(HttpContext context)
        {
            var secure = context.Request.IsHttps;
            var sameSite = secure ? SameSiteMode.Strict : SameSiteMode.Lax;
            
            var cookieOptions = new CookieOptions
            {
                Path = "/",
                Secure = secure,
                SameSite = sameSite
            };
            
            context.Response.Cookies.Delete("auth_token", cookieOptions);
            context.Response.Cookies.Delete("refresh_token", cookieOptions);
        }

        static string HashToken(string token)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(token);
            var hash = System.Security.Cryptography.SHA256.HashData(bytes);
            return Convert.ToBase64String(hash);
        }

        static async Task LogSecurityEventAsync(ISecurityEventLogger logger, HttpContext context, string eventType, string outcome, string? reason = null)
        {
            var correlationId = context.Items["X-Correlation-ID"]?.ToString() ?? "unknown";
            var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            
            var details = new Dictionary<string, object?>();
            if (reason != null)
            {
                details["reason"] = reason;
            }

            await logger.LogAsync(new SecurityEvent
            {
                EventType = eventType,
                UserId = "admin",
                IpAddress = ipAddress,
                CorrelationId = correlationId,
                Outcome = outcome,
                Details = details,
                Timestamp = DateTime.UtcNow
            });
        }
    }
}

public sealed record SetupPasswordRequest(string Password);