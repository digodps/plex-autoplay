namespace PlexAutoplay.Domain.ValueObjects;

/// <summary>
/// Value object para Episode Rating Key do Plex.
/// Formato esperado: string numérica (ex: "217448") ou caminho "/library/metadata/217448"
/// </summary>
public readonly record struct EpisodeRatingKey
{
    public string Value { get; }

    private EpisodeRatingKey(string value) => Value = value;

    public static EpisodeRatingKey Parse(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            throw new ArgumentException("EpisodeRatingKey não pode ser vazio", nameof(input));

        // Extrair rating key de caminhos como "/library/metadata/217448"
        var parts = input.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var key = parts.Length > 0 ? parts[^1] : input;

        if (!long.TryParse(key, out _))
            throw new ArgumentException($"EpisodeRatingKey inválido: '{input}'. Esperado ID numérico.", nameof(input));

        return new EpisodeRatingKey(key);
    }

    public static bool TryParse(string input, out EpisodeRatingKey result)
    {
        try
        {
            result = Parse(input);
            return true;
        }
        catch
        {
            result = default;
            return false;
        }
    }

    public static implicit operator string(EpisodeRatingKey key) => key.Value;
    public static implicit operator EpisodeRatingKey(string value) => Parse(value);

    public override string ToString() => Value;
}
