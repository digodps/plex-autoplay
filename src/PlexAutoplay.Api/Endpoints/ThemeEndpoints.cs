using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Entities;

namespace PlexAutoplay.Api.Endpoints;

public static class ThemeEndpoints
{
    public static void MapThemeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/theme", async ([FromServices] GetThemeQuery themeQuery) =>
        {
            var preference = await themeQuery.GetAsync();
            return Results.Ok(preference ?? new UserThemePreference
            {
                AccentColor = "#171717",
                Mode = "system"
            });
        });

        app.MapPut("/api/theme", async ([FromServices] SaveThemeCommand themeCommand, UserThemePreference preference) =>
        {
            if (preference.Mode is not ("light" or "dark" or "system") ||
                !IsValidHexColor(preference.AccentColor))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["theme"] = ["Tema inválido."]
                });
            }

            await themeCommand.SaveAsync(preference);
            return Results.NoContent();
        });
    }

    private static bool IsValidHexColor(string color)
    {
        if (string.IsNullOrEmpty(color) || color.Length != 7 || color[0] != '#')
            return false;
        return color.Substring(1).All(c => char.IsDigit(c) || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'));
    }
}
