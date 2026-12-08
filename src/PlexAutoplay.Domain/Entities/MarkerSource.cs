namespace PlexAutoplay.Domain.Entities;

/// <summary>
/// Origem do marcador: capítulo embutido, Chromaprint, silêncio ou black frame.
/// </summary>
public enum MarkerSource
{
    /// <summary>Capítulo embutido no arquivo de mídia.</summary>
    Chapter = 0,

    /// <summary>Detecção por fingerprint Chromaprint (comparação de áudio entre episódios).</summary>
    Chromaprint = 1,

    /// <summary>Detecção por análise de silêncio (silencedetect).</summary>
    Silence = 2,

    /// <summary>Detecção por análise de frames pretos (keyframe black frame).</summary>
    BlackFrame = 3,

    /// <summary>Criado manualmente via UI/API.</summary>
    Manual = 4,
}
