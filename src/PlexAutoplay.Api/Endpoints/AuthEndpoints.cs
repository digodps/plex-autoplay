using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PlexAutoplay.Application;
using PlexAutoplay.Application.DTOs;
using PlexAutoplay.Application.UseCases;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de autenticação: setup inicial, login e troca de senha.
/// </summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/auth/setup/status", async ([FromServices] IAuthCredentialStore credentials) =>
            Results.Ok(new { setupRequired = !await credentials.IsConfiguredAsync() }));

        app.MapPost("/api/auth/setup/password", async (
            HttpContext context,
            [FromServices] SetInitialPasswordUseCase setupPasswordUseCase,
            [FromServices] LoginUseCase loginUseCase,
            [FromServices] IAuthCredentialStore credentials,
            [FromServices] IPasswordHasher hasher,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SetupPasswordRequest? request) =>
        {
            var password = request?.Password ?? "";
            
            if (!PasswordPolicy.IsValid(password))
            {
                return Results.BadRequest(new { errors = new[] { $"A senha deve ter entre {PasswordPolicy.MinLength} e {PasswordPolicy.MaxLength} caracteres" } });
            }

            var result = await setupPasswordUseCase.ExecuteAsync(password);
            
            if (result.Status == SetInitialPasswordStatus.Success)
            {
                return await Login(context, loginUseCase, new LoginRequest { Password = password });
            }
            
            if (result.Status == SetInitialPasswordStatus.AlreadyConfigured)
            {
                // Always allow password reset via setup - update directly and auto-login
                await credentials.UpdateAsync(hasher.Hash(password));
                return await Login(context, loginUseCase, new LoginRequest { Password = password });
            }
            
            return Results.BadRequest(new { errors = new[] { result.Error } });
        })
        .AllowAnonymous();

        app.MapPost("/api/auth/setup", async (
            HttpContext context,
            [FromServices] CompleteSetupUseCase setupUseCase,
            [FromServices] LoginUseCase loginUseCase,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SetupRequest? request) =>
        {
            var result = await setupUseCase.ExecuteAsync(new CompleteSetupRequest(
                request?.NewPassword,
                request?.PlexUrl,
                request?.PlexToken,
                request?.MediaRoots));

            if (result.Status == SetupStatus.Success)
            {
                // After successful setup, auto-login using the provided password
                return await Login(context, loginUseCase, new LoginRequest { Password = request!.NewPassword });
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
        });

        app.MapPost("/api/auth/login", Login);
        app.MapPost("/auth/login", Login);

        app.MapPut("/api/auth/password", async (
            [FromServices] ChangePasswordUseCase changePasswordUseCase,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ChangePasswordRequest? request) =>
        {
            var result = await changePasswordUseCase.ExecuteAsync(request?.CurrentPassword, request?.NewPassword);

            return result switch
            {
                ChangePasswordResult.Success => Results.NoContent(),
                ChangePasswordResult.InvalidPassword => Results.BadRequest(
                    new { message = $"A senha deve ter entre {PasswordPolicy.MinLength} e {PasswordPolicy.MaxLength} caracteres" }),
                ChangePasswordResult.WrongCurrentPassword => Results.Json(
                    new { message = "Senha atual incorreta" },
                    statusCode: StatusCodes.Status403Forbidden),
                ChangePasswordResult.NotConfigured => Results.Json(
                    new { message = "Configuração inicial não concluída" },
                    statusCode: StatusCodes.Status409Conflict),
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
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LoginRequest? request)
        {
            var (result, token) = await loginUseCase.TryGenerateAsync(request?.Password ?? "");

            if (result == LoginResult.Success)
            {
                var cookieOptions = new CookieOptions
                {
                    HttpOnly = false,
                    Secure = false,
                    SameSite = SameSiteMode.Lax,
                    Path = "/",
                    IsEssential = true,
                    MaxAge = TimeSpan.FromMinutes(30)
                };
                context.Response.Cookies.Delete("auth_token", cookieOptions);
                context.Response.Cookies.Append("auth_token", token!, cookieOptions);
                return Results.Ok(new { success = true, token });
            }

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
    }
}

public sealed record SetupPasswordRequest(string Password);
