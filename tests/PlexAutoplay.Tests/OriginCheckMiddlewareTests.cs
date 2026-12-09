using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using PlexAutoplay.Api.Middleware;
using PlexAutoplay.Application.Events;
using Xunit;

namespace PlexAutoplay.Tests;

/// <summary>
/// H2 — OriginCheckMiddleware (defesa CSRF): bloqueia state-changing requests
/// em /api/* com Origin foraneia ou inválida (fail-closed); passa sem Origin
/// (não-navegador), same-origin e métodos sem estado (GET).
/// </summary>
public class OriginCheckMiddlewareTests
{
    private readonly Mock<ISecurityEventLogger> _logger = new();
    private readonly OriginCheckMiddleware _middleware;
    private readonly DefaultHttpContext _context;
    private bool _nextCalled;

    public OriginCheckMiddlewareTests()
    {
        _middleware = new OriginCheckMiddleware(
            async _ => { _nextCalled = true; await Task.CompletedTask; },
            _logger.Object,
            Array.Empty<string>());
        _context = new DefaultHttpContext();
        // DefaultHttpContext usa Stream.Null por padrão (aceita writes, lê vazio).
        _context.Response.Body = new MemoryStream();
    }

    private void SetupRequest(string method, string path, string? origin = null)
    {
        _context.Request.Method = method;
        _context.Request.Path = path;
        _context.Request.Scheme = "http";
        _context.Request.Host = new HostString("localhost", 8080);
        if (origin is not null)
        {
            _context.Request.Headers.Origin = origin;
        }
    }

    private async Task<(int StatusCode, string Body)> InvokeAsync(OriginCheckMiddleware? middleware = null)
    {
        await (middleware ?? _middleware).InvokeAsync(_context);
        _context.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(_context.Response.Body);
        return (_context.Response.StatusCode, await reader.ReadToEndAsync());
    }

    private static void AssertForbiddenBody(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var errors = doc.RootElement.GetProperty("errors");
        var values = errors.EnumerateArray()
            .Select(e => e.GetString()!)
            .ToArray();
        values.Should().Contain("forbiddenOrigin");
    }

    [Fact]
    public async Task Post_Api_ForeignOrigin_Returns403ForbiddenOrigin()
    {
        SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");

        var (status, body) = await InvokeAsync();

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        _context.Response.ContentType.Should().StartWith("application/json");
        AssertForbiddenBody(body);
    }

    [Fact]
    public async Task Post_Api_ForeignOrigin_LogsSecurityEvent()
    {
        SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");

        await InvokeAsync();

        _logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>
            e.EventType == "security.csrf.origin_rejected" &&
            e.Outcome == "blocked" &&
            e.Details["origin"] as string == "http://evil.example.com" &&
            e.Details["path"] as string == "/api/auth/login" &&
            e.Details["reason"] as string == "origin_mismatch"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Post_Api_NullOrigin_Returns403_Not500()
    {
        // "null" = origem opaca (iframe sandboxed / file://) — fail-closed.
        SetupRequest("POST", "/api/auth/login", origin: "null");

        var (status, _) = await InvokeAsync();

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        _logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>
            e.Details["reason"] as string == "invalid_origin"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Post_Api_MalformedOrigin_Returns403_Not500()
    {
        SetupRequest("POST", "/api/settings", origin: "not a uri");

        var (status, _) = await InvokeAsync();

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        _logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>
            e.Details["reason"] as string == "invalid_origin"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Post_Api_SameOriginOrigin_PassesThrough()
    {
        SetupRequest("POST", "/api/auth/login", origin: "http://localhost:8080");

        var (status, _) = await InvokeAsync();

        status.Should().NotBe(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeTrue();
        _logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Post_Api_SameOriginOriginCaseInsensitive_PassesThrough()
    {
        // Autoridade é comparada case-insensitive (scheme+host+porta).
        SetupRequest("POST", "/api/auth/login", origin: "HTTP://LOCALHOST:8080");

        var (status, _) = await InvokeAsync();

        status.Should().NotBe(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Post_Api_NoOrigin_PassesThrough()
    {
        // curl / Playwright / apps nativos não enviam Origin → permite.
        SetupRequest("POST", "/api/auth/login");

        var (status, _) = await InvokeAsync();

        status.Should().NotBe(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeTrue();
        _logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Get_Api_ForeignOrigin_PassesThrough()
    {
        // Só state-changing methods (POST/PUT/DELETE/PATCH) validam Origin.
        SetupRequest("GET", "/api/sessions", origin: "http://evil.example.com");

        var (status, _) = await InvokeAsync();

        status.Should().NotBe(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeTrue();
        _logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Patch_Api_ForeignOrigin_Returns403()
    {
        SetupRequest("PATCH", "/api/settings", origin: "http://evil.example.com");

        var (status, body) = await InvokeAsync();

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        AssertForbiddenBody(body);
    }

    [Fact]
    public async Task Put_Api_ForeignOrigin_Returns403()
    {
        SetupRequest("PUT", "/api/settings", origin: "http://evil.example.com");

        var (status, body) = await InvokeAsync();

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        AssertForbiddenBody(body);
    }

    [Fact]
    public async Task Delete_Api_ForeignOrigin_Returns403()
    {
        SetupRequest("DELETE", "/api/series/42", origin: "http://evil.example.com");

        var (status, body) = await InvokeAsync();

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        AssertForbiddenBody(body);
    }

    [Fact]
    public async Task PostUppercase_ForeignOrigin_IsBlocked()
    {
        // Kestrel entrega Request.Method em MAIÚSCULAS ("POST"); HttpMethods.Post
        // é "post". A comparação precisa ser case-insensitive (bug do Goldfish C).
        SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");

        _context.Request.Method.Should().Be("POST");

        var (status, body) = await InvokeAsync();

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        AssertForbiddenBody(body);
    }

    [Fact]
    public async Task Post_NonApiPath_ForeignOrigin_PassesThrough()
    {
        // Só /api/* é protegido; o SPA/estáticos não passam por aqui.
        SetupRequest("POST", "/some-spa-route", origin: "http://evil.example.com");

        var (status, _) = await InvokeAsync();

        status.Should().NotBe(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeTrue();
    }

    // --- CORS_ORIGINS allowlist (coerência CORS × CSRF; fluxo dev do Vite) ---

    private OriginCheckMiddleware CreateMiddlewareWithAllowlist(params string[] allowedOrigins)
    {
        return new OriginCheckMiddleware(
            async _ => { _nextCalled = true; await Task.CompletedTask; },
            _logger.Object,
            allowedOrigins);
    }

    [Fact]
    public async Task Post_Api_AllowlistedCrossOrigin_PassesThrough()
    {
        // Vite dev server: Origin :5173, Host reescrito p/ :8080. Listado em
        // CORS_ORIGINS → permitido (o CORS já autoriza essa origem).
        SetupRequest("POST", "/api/auth/login", origin: "http://localhost:5173");

        var (status, _) = await InvokeAsync(CreateMiddlewareWithAllowlist("http://localhost:5173"));

        status.Should().NotBe(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeTrue();
        _logger.Verify(l => l.LogAsync(It.IsAny<SecurityEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Post_Api_CrossOrigin_NotInAllowlist_Blocked()
    {
        // Origem foraneia que NÃO está no allowlist → bloqueada (CSRF).
        SetupRequest("POST", "/api/auth/login", origin: "http://evil.example.com");

        var (status, _) = await InvokeAsync(CreateMiddlewareWithAllowlist("http://localhost:5173"));

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Post_Api_AllowlistedOrigin_TrailingSlash_PassesThrough()
    {
        // Config com barra final é normalizada (comparação por autoridade).
        SetupRequest("POST", "/api/settings", origin: "http://localhost:5173");

        var (status, _) = await InvokeAsync(CreateMiddlewareWithAllowlist("http://localhost:5173/"));

        status.Should().NotBe(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Post_Api_InvalidOrigin_StillBlocked_WithAllowlist()
    {
        // Fail-closed preservado: Origin inválido ("null") é bloqueado mesmo
        // havendo allowlist.
        SetupRequest("POST", "/api/auth/login", origin: "null");

        var (status, _) = await InvokeAsync(CreateMiddlewareWithAllowlist("http://localhost:5173"));

        status.Should().Be(StatusCodes.Status403Forbidden);
        _nextCalled.Should().BeFalse();
        _logger.Verify(l => l.LogAsync(It.Is<SecurityEvent>(e =>
            e.Details["reason"] as string == "invalid_origin"), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
