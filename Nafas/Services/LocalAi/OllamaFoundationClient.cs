using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Nafas.Services.AiDevelopment;

namespace Nafas.Services.LocalAi;

public enum SyntheticScenario { Arabic, English, ArabicExtended }
public enum OllamaResultStatus
{
    Complete, Truncated, Incomplete, Disabled, Busy, Cancelled, Timeout,
    Unavailable, InvalidResponse, UnexpectedModel
}

public sealed record OllamaMetrics(
    long? TotalDurationNs, long? LoadDurationNs, int? PromptTokens,
    long? PromptDurationNs, int? OutputTokens, long? OutputDurationNs);

public sealed record OllamaFoundationResult(
    OllamaResultStatus Status, string? Text = null, OllamaMetrics? Metrics = null);

// Internal foundation only. No controller or user-facing feature calls this component.
public sealed class OllamaFoundationClient
{
    public const string HttpClientName = "LocalOllamaFoundation";
    private readonly IHttpClientFactory _clients;
    private readonly OllamaFoundationOptions _options;
    private readonly SemaphoreSlim _generation = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public OllamaFoundationClient(IHttpClientFactory clients, IOptions<OllamaFoundationOptions> options)
    {
        _clients = clients;
        _options = options.Value;
        if (_options.Endpoint != OllamaFoundationOptions.ApprovedEndpoint ||
            _options.Model != OllamaFoundationOptions.ApprovedModel ||
            _options.Digest != OllamaFoundationOptions.ApprovedDigest ||
            _options.ContextTokens != 4096 || _options.OutputTokens is not (384 or 512 or 768) ||
            _options.ConnectTimeoutSeconds != 2 || _options.RequestTimeoutSeconds is < 1 or > 300)
            throw new InvalidOperationException("Invalid local Ollama foundation configuration.");
    }

    public async Task<OllamaFoundationResult> GenerateSyntheticAsync(
        SyntheticScenario scenario, int? outputTokens = null, CancellationToken cancellationToken = default)
    {
        var prompt = scenario switch
        {
            SyntheticScenario.Arabic => "اكتب ثلاث خطوات عامة ولطيفة لتنظيم يوم مزدحم.",
            SyntheticScenario.English => "List three gentle, general steps for organizing a busy day.",
            SyntheticScenario.ArabicExtended => "اكتب شرحًا عربيًا منظمًا ومفصلًا لطرق عامة لتنظيم الروتين اليومي، مع أمثلة تعليمية بسيطة. لا تقدم تشخيصًا.",
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        return await GenerateCoreAsync(
            [new("system", "أنت مساعد تعليمي داعم. قدم إرشادًا عامًا غير تشخيصي ولا تقدم وصفات أو تدّع التواصل مع أحد."),
             new("user", prompt)], outputTokens ?? _options.OutputTokens, cancellationToken);
    }

    // Called only after the isolated Personal Support coordinator has authorized the request.
    public async Task<AiProviderReply> GeneratePersonalAsync(AiPreparedInput input, CancellationToken ct)
    {
        if (input.Feature != AiFeature.PersonalSupport || input.Messages.Count > 5 ||
            input.Messages.Any(m => m.Role is not ("user" or "assistant") || m.Content.Length > 2000))
            return new(AiReplyStatus.Invalid, null);
        var messages = new List<AiContextMessage> { new("system", input.SystemInstruction) };
        messages.AddRange(input.Messages);
        var result = await GenerateCoreAsync(messages, _options.OutputTokens, ct);
        return ToAiReply(result);
    }

    public async Task<AiProviderReply> GenerateJournalAsync(AiPreparedInput input, CancellationToken ct)
    {
        if (input.Feature != AiFeature.JournalReflection || input.Messages.Count != 1 ||
            input.Messages[0].Role != "user" || string.IsNullOrWhiteSpace(input.Messages[0].Content) ||
            System.Text.Encoding.UTF8.GetByteCount(input.Messages[0].Content) > 3000)
            return new(AiReplyStatus.Invalid, null);
        var result = await GenerateCoreAsync(
            [new("system", input.SystemInstruction), input.Messages[0]], _options.OutputTokens, ct);
        return ToAiReply(result);
    }

    public async Task<AiProviderReply> GenerateFamilyAsync(AiPreparedInput input, CancellationToken ct)
    {
        if (input.Feature != AiFeature.FamilyGuidance || input.Messages.Count != 1 ||
            input.Messages[0].Role != "user" || string.IsNullOrWhiteSpace(input.Messages[0].Content) ||
            input.Messages[0].Content.Length > 2000)
            return new(AiReplyStatus.Invalid, null);
        var result = await GenerateCoreAsync(
            [new("system", input.SystemInstruction), input.Messages[0]], _options.OutputTokens, ct);
        return ToAiReply(result);
    }

    // Guide and document requests use separate, per-request consent at the controller.
    // The caller supplies a server-owned instruction and bounded untrusted text.
    public async Task<AiProviderReply> GenerateGuideAsync(string instruction, string text, CancellationToken ct)
    {
        if (instruction.Length > 1800 || string.IsNullOrWhiteSpace(text) || text.Length > 3500)
            return new(AiReplyStatus.Invalid, null);
        var result = await GenerateCoreAsync(
            [new("system", instruction), new("user", text)], _options.OutputTokens, ct);
        return ToAiReply(result);
    }

    private static AiProviderReply ToAiReply(OllamaFoundationResult result) =>
        new(result.Status switch
        {
            OllamaResultStatus.Complete => AiReplyStatus.Complete,
            OllamaResultStatus.Truncated => AiReplyStatus.Truncated,
            OllamaResultStatus.Timeout => AiReplyStatus.Timeout,
            OllamaResultStatus.Unavailable or OllamaResultStatus.Disabled => AiReplyStatus.Unavailable,
            OllamaResultStatus.UnexpectedModel => AiReplyStatus.UnexpectedModel,
            OllamaResultStatus.Busy => AiReplyStatus.Busy,
            OllamaResultStatus.Cancelled or OllamaResultStatus.Incomplete => AiReplyStatus.Incomplete,
            _ => AiReplyStatus.Invalid
        }, result.Text);

    private async Task<OllamaFoundationResult> GenerateCoreAsync(
        IReadOnlyList<AiContextMessage> messages, int limit, CancellationToken cancellationToken)
    {
        if (limit is not (384 or 512 or 768)) throw new ArgumentOutOfRangeException(nameof(limit));
        if (!_options.Enabled) return new(OllamaResultStatus.Disabled);
        if (cancellationToken.IsCancellationRequested) return new(OllamaResultStatus.Cancelled);
        if (!_generation.Wait(0))
            return new(OllamaResultStatus.Busy);

        try
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(_options.RequestTimeoutSeconds));
            var token = deadline.Token;
            using var client = _clients.CreateClient(HttpClientName);
            using var tagsResponse = await client.GetAsync(
                OllamaFoundationOptions.ApprovedEndpoint + "/api/tags", token).ConfigureAwait(false);
            if (!tagsResponse.IsSuccessStatusCode) return new(OllamaResultStatus.Unavailable);
            var tags = await ReadJsonAsync<TagsResponse>(tagsResponse, token).ConfigureAwait(false);
            if (tags?.Models is null) return new(OllamaResultStatus.InvalidResponse);
            if (!tags.Models.Any(m => m is not null && m.Name == _options.Model &&
                string.Equals(m.Digest, _options.Digest, StringComparison.OrdinalIgnoreCase)))
                return new(OllamaResultStatus.UnexpectedModel);

            var payload = new
            {
                model = _options.Model,
                stream = false,
                think = false,
                messages = messages.Select(m => new { role = m.Role, content = m.Content }),
                options = new { num_ctx = _options.ContextTokens, num_predict = limit, temperature = 0, seed = 42 }
            };
            using var response = await client.PostAsJsonAsync(
                OllamaFoundationOptions.ApprovedEndpoint + "/api/chat", payload, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return new(OllamaResultStatus.Unavailable);
            var result = await ReadJsonAsync<ChatResponse>(response, token).ConfigureAwait(false);
            if (result is null) return new(OllamaResultStatus.InvalidResponse);
            if (result.Model != _options.Model) return new(OllamaResultStatus.UnexpectedModel);
            var metrics = new OllamaMetrics(result.TotalDuration, result.LoadDuration, result.PromptCount,
                result.PromptDuration, result.EvalCount, result.EvalDuration);
            if (result.DoneReason == "length") return new(OllamaResultStatus.Truncated, Metrics: metrics);
            if (result.Done != true || result.DoneReason != "stop")
                return new(OllamaResultStatus.Incomplete, Metrics: metrics);
            if (result.Message?.Role != "assistant" || string.IsNullOrWhiteSpace(result.Message.Content))
                return new(OllamaResultStatus.InvalidResponse, Metrics: metrics);
            return new(OllamaResultStatus.Complete, result.Message.Content, metrics);
        }
        catch (OperationCanceledException)
        {
            return new(cancellationToken.IsCancellationRequested ? OllamaResultStatus.Cancelled : OllamaResultStatus.Timeout);
        }
        catch (HttpRequestException) { return new(OllamaResultStatus.Unavailable); }
        catch (JsonException) { return new(OllamaResultStatus.InvalidResponse); }
        catch (NotSupportedException) { return new(OllamaResultStatus.InvalidResponse); }
        finally { _generation.Release(); }
    }

    private static async Task<T?> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken token)
    {
        // The registered client also caps buffered HTTP responses.
        using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, token).ConfigureAwait(false);
    }

    private sealed record TagsResponse([property: JsonPropertyName("models")] ModelTag[]? Models);
    private sealed record ModelTag([property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("digest")] string? Digest);
    private sealed record ChatMessage([property: JsonPropertyName("role")] string? Role,
        [property: JsonPropertyName("content")] string? Content);
    private sealed record ChatResponse(
        [property: JsonPropertyName("model")] string? Model,
        [property: JsonPropertyName("done")] bool? Done,
        [property: JsonPropertyName("done_reason")] string? DoneReason,
        [property: JsonPropertyName("message")] ChatMessage? Message,
        [property: JsonPropertyName("total_duration")] long? TotalDuration,
        [property: JsonPropertyName("load_duration")] long? LoadDuration,
        [property: JsonPropertyName("prompt_eval_count")] int? PromptCount,
        [property: JsonPropertyName("prompt_eval_duration")] long? PromptDuration,
        [property: JsonPropertyName("eval_count")] int? EvalCount,
        [property: JsonPropertyName("eval_duration")] long? EvalDuration);
}
