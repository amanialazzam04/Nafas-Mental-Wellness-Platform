namespace Nafas.Services.LocalAi;

public sealed class OllamaFoundationOptions
{
    public const string SectionName = "OllamaFoundation";
    public const string ApprovedEndpoint = "http://127.0.0.1:11434";
    public const string ApprovedModel = "qwen3:8b-q4_K_M";
    public const string ApprovedDigest = "500a1f067a9f782620b40bee6f7b0c89e17ae61f686b92c24933e4ca4b2b8b41";

    public bool Enabled { get; set; }
    public string Endpoint { get; set; } = ApprovedEndpoint;
    public string Model { get; set; } = ApprovedModel;
    public string Digest { get; set; } = ApprovedDigest;
    public int ContextTokens { get; set; } = 4096;
    public int OutputTokens { get; set; } = 384;
    public int ConnectTimeoutSeconds { get; set; } = 2;
    public int RequestTimeoutSeconds { get; set; } = 60;
}
