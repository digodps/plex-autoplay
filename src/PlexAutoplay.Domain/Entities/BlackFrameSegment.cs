namespace PlexAutoplay.Domain.Entities;

/// <summary>
/// Segmento detectado por análise de frames pretos (keyframe analysis).
/// Usado na detecção de créditos (roll credits = texto rolando sobre fundo preto).
/// </summary>
public readonly record struct BlackFrameSegment(
    long StartMs,
    long EndMs,
    long DurationMs,
    double BlackPercentage,
    string Kind); // "roll_credits" | "card" | "black_scene"
