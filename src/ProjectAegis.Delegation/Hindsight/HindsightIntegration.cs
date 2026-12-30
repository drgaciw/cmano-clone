namespace ProjectAegis.Delegation.Hindsight;

using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>Wires Hindsight retain on order-log append and session finalize (Phase A/B).</summary>
public sealed class HindsightIntegration
{
    private readonly HindsightSessionFinalizer _finalizer;

    private HindsightIntegration(
        IHindsightOrderLogHook orderLogHook,
        HindsightSessionFinalizer finalizer,
        IHindsightMemoryClient client)
    {
        OrderLogHook = orderLogHook;
        _finalizer = finalizer;
        Client = client;
    }

    public IHindsightOrderLogHook OrderLogHook { get; }

    public IHindsightMemoryClient Client { get; }

    public static HindsightIntegration? TryCreate(HindsightOptions? options)
    {
        if (options is null || !options.Enabled)
        {
            return null;
        }

        var http = new HttpClient
        {
            BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(30),
        };
        var inner = new HindsightHttpMemoryClient(http, options.ApiKey);
        IHindsightMemoryClient client = new HindsightSynchronousRetainClient(inner, http, options.ApiKey);
        IHindsightOrderLogHook hook = options.RetainAgentDecisions
            ? new HindsightOrderLogHook(client)
            : NullHindsightOrderLogHook.Instance;
        var finalizer = new HindsightSessionFinalizer(client, options);
        return new HindsightIntegration(hook, finalizer, client);
    }

    /// <summary>ADR-019: takes the read-only order-log view — AAR must not mutate the log.</summary>
    public void OnScenarioFinalized(
        Decision.IReadOnlyOrderLog log,
        IReadOnlyList<Trust.TrustSignal> trustSignals,
        bool missionSucceeded,
        double objectivesMetRatio) =>
        _finalizer.OnScenarioFinalized(log, trustSignals, missionSucceeded, objectivesMetRatio);

    /// <summary>DRG-746: awaitable session finalization beside <see cref="OnScenarioFinalized"/>.</summary>
    public Task<HindsightFinalizeResult> OnScenarioFinalizedAsync(
        Decision.IReadOnlyOrderLog log,
        IReadOnlyList<Trust.TrustSignal> trustSignals,
        bool missionSucceeded,
        double objectivesMetRatio,
        CancellationToken cancellationToken = default) =>
        _finalizer.OnScenarioFinalizedAsync(log, trustSignals, missionSucceeded, objectivesMetRatio, cancellationToken);
}

/// <summary>
/// DRG-746: awaitable retain waits for Hindsight fact extraction (<c>async: false</c>)
/// so a subsequent reflect sees the current session. Tick-path fire-and-forget still
/// delegates to the existing async retain client.
/// </summary>
public sealed class HindsightSynchronousRetainClient : IHindsightMemoryClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IHindsightMemoryClient _inner;
    private readonly HttpClient _http;
    private readonly string? _apiKey;

    /// <summary>Wraps <paramref name="inner"/> so <see cref="RetainAsync"/> waits for ingestion.</summary>
    public HindsightSynchronousRetainClient(
        IHindsightMemoryClient inner,
        HttpClient http,
        string? apiKey = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _apiKey = apiKey;
    }

    /// <inheritdoc />
    public void RetainFireAndForget(string bankId, string content, string? context = null) =>
        _inner.RetainFireAndForget(bankId, content, context);

    /// <inheritdoc />
    public async Task RetainAsync(string bankId, string content, CancellationToken cancellationToken = default)
    {
        var path = $"/v1/default/banks/{Uri.EscapeDataString(bankId)}/memories/retain";
        var body = new RetainRequestDto(
            [new RetainItemDto(content, Context: null)],
            Async: false);

        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Content = JsonContent.Create(body, options: JsonOptions);
        if (!string.IsNullOrEmpty(_apiKey))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _apiKey);
        }

        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
    }

    /// <inheritdoc />
    public Task<string?> ReflectAsync(
        string bankId,
        string query,
        CancellationToken cancellationToken = default) =>
        _inner.ReflectAsync(bankId, query, cancellationToken);

    private sealed record RetainRequestDto(RetainItemDto[] Items, bool Async);

    private sealed record RetainItemDto(string Content, string? Context);
}
