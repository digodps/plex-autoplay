namespace PlexAutoplay.Domain.Entities;

/// <summary>
/// Configuração do detector Chromaprint (audio fingerprinting).
/// Baseado nos parâmetros do Intro Skipper.
/// </summary>
public sealed record ChromaprintConfig
{
    public const string SectionName = "Chromaprint";

    /// <summary>Ativar/desativar detecção Chromaprint.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Duração mínima da intro em ms (default: 75s).</summary>
    public int MinIntroDurationMs { get; init; } = 75_000;

    /// <summary>Duração máxima da intro em ms (default: 105s).</summary>
    public int MaxIntroDurationMs { get; init; } = 105_000;

    /// <summary>Duração mínima dos créditos em ms (default: 120s).</summary>
    public int MinCreditsDurationMs { get; init; } = 120_000;

    /// <summary>Gap máximo permitido entre runs similares em segundos (default: 5s).</summary>
    public int MaxTimeSkipSeconds { get; init; } = 5;

    /// <summary>Duração mínima de um run para ser unido ao vizinho (default: 8s).</summary>
    public int BridgeMinRunMs { get; init; } = 8_000;

    /// <summary>Gap máximo para unir dois runs (fração do menor run, default: 0.5).</summary>
    public double BridgeMaxGapShare { get; init; } = 0.5;

    /// <summary>Máximo de bits diferentes permitidos por ponto de fingerprint (default: 4).</summary>
    public int MaxFingerprintPointDifferences { get; init; } = 4;

    /// <summary>Tolerância de shift no índice invertido (default: ±100).</summary>
    public int InvertedIndexShift { get; init; } = 100;

    /// <summary>Duração máxima de uma região de créditos por join (default: 300s).</summary>
    public int MaxCreditsJoinDurationSeconds { get; init; } = 300;

    /// <summary>
    /// Número de episódios vizinhos para comparar (para intro changes no meio da temporada).
    /// Default: 2 episódios de cada lado.
    /// </summary>
    public int ConsensusNeighborRadius { get; init; } = 2;

    /// <summary>
    /// Percentual mínimo de overlap entre ranges no consenso (default: 80%).
    /// </summary>
    public double ConsensusMinimumRangeOverlap { get; init; } = 0.8;
}

/// <summary>
/// Configuração do detector Black Frame (keyframe analysis para créditos).
/// Baseado nos parâmetros do Intro Skipper.
/// </summary>
public sealed record BlackFrameConfig
{
    public const string SectionName = "BlackFrame";

    /// <summary>Ativar/desativar detecção por black frame.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Threshold de black percentage (0-255). Frames com luma média abaixo disso contam como pretos.
    /// Default: 28 (equivalente a ~11% de preto em 8-bit).
    /// </summary>
    public int BlackFrameThreshold { get; init; } = 28;

    /// <summary>Percentual mínimo de pixels pretos por frame (default: 98%).</summary>
    public int BlackFrameMinimumPercentage { get; init; } = 98;

    /// <summary>Duração mínima de credits por black frame (default: 120s).</summary>
    public int MinCreditsDurationMs { get; init; } = 120_000;

    /// <summary>Gap máximo entre keyframes pretos para manter a cena (default: 20s).</summary>
    public int MaximumRunGapSeconds { get; init; } = 20;

    /// <summary>
    /// Nível mínimo de luma para considerar que há texto (letra).
    /// Se o 10th percentile de luma está acima deste valor, o frame tem texto. (0-255).
    /// Default: 200 (textos brancos têm luma ~255, cinza ~200).
    /// </summary>
    public int TextContrastMinimum { get; init; } = 200;

    /// <summary>
    /// Spread máximo entre percentis 10 e 90 de luma para considerar card uniforme. (0-255).
    /// Default: 30 (backgrounds uniformes têm spread pequeno).
    /// </summary>
    public int BackgroundSpreadMaximum { get; init; } = 30;

    /// <summary>
    /// Saturação média máxima para considerar card. SATAVG 0-255 scale.
    /// Default: 15 (cards de créditos são tipicamente preto/branco/cinza).
    /// </summary>
    public int RollSaturationMaximum { get; init; } = 15;

    /// <summary>
    /// Tolerância de nível de preto para roll pages. Default: 5.
    /// </summary>
    public int BlackLevelTolerance { get; init; } = 5;

    /// <summary>
    /// Limiar de diferença de frame para detectar corte (cut). Default: 500.
    /// </summary>
    public int CutStartPageDifferenceMinimum { get; init; } = 500;

    /// <summary>
    /// Fraction da diferença máxima que um frame precisa ter para ser considerado cut start.
    /// Default: 0.5 (o frame precisa ter ≥50% da diferença máxima).
    /// </summary>
    public double CutStartCutShare { get; init; } = 0.5;

    /// <summary>
    /// Limiar de luma limitado para range de vídeo limitado (8-bit). Default: 16.
    /// </summary>
    public int LimitedRangeBlack { get; init; } = 16;

    /// <summary>
    /// Duração máxima da janela de créditos para scan (default: 10 min antes do fim).
    /// </summary>
    public int MaximumCreditsDurationMs { get; init; } = 600_000;
}
