using System.Net;
using System.Text.Json;
using NUnit.Framework;
using ProjectAegis.Delegation.Core;
using ProjectAegis.Delegation.Decision;
using ProjectAegis.Delegation.Hindsight;
using ProjectAegis.Delegation.Orchestration;
using ProjectAegis.Delegation.Policy;
using ProjectAegis.Delegation.Sim;
using ProjectAegis.Delegation.Targets;
using ProjectAegis.Delegation.Tests.Helpers;
using ProjectAegis.Delegation.Traits;
using ProjectAegis.Delegation.Trust;
using ProjectAegis.Sim.Policy;

namespace ProjectAegis.Delegation.Tests.Hindsight;

[TestFixture]
public sealed class HindsightSessionFinalizerAsyncTests
{
    [Test]
    public async Task OnScenarioFinalizedAsync_retains_and_reflects_returning_Succeeded()
    {
        var client = new StubHindsightMemoryClient
        {
            ReflectResponse = "Agent a1 maintained ROE discipline.",
        };
        var options = new HindsightOptions
        {
            Enabled = true,
            ScenarioSlug = "baltic",
            RunId = "run-001",
            AarReflectQuery = "Summarize ROE performance",
        };
        var finalizer = new HindsightSessionFinalizer(client, options);
        var log = new DecisionLog();
        var signals = new[] { new TrustSignal("a1", "roe_compliance", 1.0) };

        var result = await finalizer.OnScenarioFinalizedAsync(log, signals, missionSucceeded: true, objectivesMetRatio: 1.0);

        Assert.That(result.Status, Is.EqualTo(HindsightFinalizeStatus.Succeeded));
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.AarBankId, Is.EqualTo("aar-baltic-run-001"));
        Assert.That(result.ReflectionText, Is.EqualTo("Agent a1 maintained ROE discipline."));
        Assert.That(result.Error, Is.Null);
        Assert.That(client.RetainAsyncCalls.Select(c => c.BankId), Is.EqualTo(new[]
        {
            "aar-baltic-run-001",
            "agent-xp-a1",
        }));
        Assert.That(client.FireAndForgetCalls, Is.Empty);
    }

    [Test]
    public async Task OnScenarioFinalizedAsync_when_reflect_throws_HttpRequestException_returns_Unavailable_without_mutating_log()
    {
        var client = new StubHindsightMemoryClient
        {
            ReflectException = new HttpRequestException("Connection refused"),
        };
        var options = new HindsightOptions
        {
            Enabled = true,
            ScenarioSlug = "baltic",
            RunId = "run-002",
            AarReflectQuery = "Summarize AAR",
        };
        var finalizer = new HindsightSessionFinalizer(client, options);
        var log = new DecisionLog();
        log.AppendModeChange(new ModeChangeRecord(0, 1.0, 1, "Planning", "Executing"));
        var beforeFingerprint = log.ComputeFingerprint();

        var result = await finalizer.OnScenarioFinalizedAsync(log, Array.Empty<TrustSignal>(), false, 0.25);

        Assert.That(result.Status, Is.EqualTo(HindsightFinalizeStatus.Unavailable));
        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.AarBankId, Is.EqualTo("aar-baltic-run-002"));
        Assert.That(result.ReflectionText, Is.Null);
        Assert.That(result.Error, Does.Contain("Connection refused"));
        Assert.That(log.ComputeFingerprint(), Is.EqualTo(beforeFingerprint));
    }

    [Test]
    public async Task OnScenarioFinalizedAsync_when_retain_throws_HttpRequestException_returns_Unavailable()
    {
        var client = new StubHindsightMemoryClient
        {
            RetainException = new HttpRequestException("Sidecar down"),
        };
        var options = new HindsightOptions
        {
            Enabled = true,
            ScenarioSlug = "baltic",
            RunId = "run-003",
            AarReflectQuery = "Summarize AAR",
        };
        var finalizer = new HindsightSessionFinalizer(client, options);

        var result = await finalizer.OnScenarioFinalizedAsync(
            new DecisionLog(), Array.Empty<TrustSignal>(), true, 1.0);

        Assert.That(result.Status, Is.EqualTo(HindsightFinalizeStatus.Unavailable));
        Assert.That(result.Error, Does.Contain("Sidecar down"));
    }

    [Test]
    public async Task OnScenarioFinalizedAsync_when_reflect_is_cancelled_or_timed_out_returns_Unavailable()
    {
        var client = new StubHindsightMemoryClient
        {
            ReflectException = new TaskCanceledException("Request timed out"),
        };
        var options = new HindsightOptions
        {
            Enabled = true,
            ScenarioSlug = "baltic",
            RunId = "run-004",
            AarReflectQuery = "Summarize AAR",
        };
        var finalizer = new HindsightSessionFinalizer(client, options);

        var result = await finalizer.OnScenarioFinalizedAsync(
            new DecisionLog(), Array.Empty<TrustSignal>(), true, 1.0);

        Assert.That(result.Status, Is.EqualTo(HindsightFinalizeStatus.Unavailable));
        Assert.That(result.Error, Does.Contain("Request timed out"));
    }

    [Test]
    public async Task OnScenarioFinalizedAsync_when_reflect_returns_null_returns_Unavailable()
    {
        var client = new StubHindsightMemoryClient
        {
            ReflectResponse = null,
        };
        var options = new HindsightOptions
        {
            Enabled = true,
            ScenarioSlug = "baltic",
            RunId = "run-005",
            AarReflectQuery = "Summarize AAR",
        };
        var finalizer = new HindsightSessionFinalizer(client, options);

        var result = await finalizer.OnScenarioFinalizedAsync(
            new DecisionLog(), Array.Empty<TrustSignal>(), true, 1.0);

        Assert.That(result.Status, Is.EqualTo(HindsightFinalizeStatus.Unavailable));
        Assert.That(result.Error, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public async Task OnScenarioFinalizedAsync_returns_Disabled_or_Skipped_when_disabled_or_no_query()
    {
        var client = new StubHindsightMemoryClient();
        var log = new DecisionLog();

        var disabled = new HindsightSessionFinalizer(client, new HindsightOptions { Enabled = false });
        var disabledResult = await disabled.OnScenarioFinalizedAsync(log, Array.Empty<TrustSignal>(), true, 1.0);
        Assert.That(disabledResult.Status, Is.EqualTo(HindsightFinalizeStatus.Disabled));
        Assert.That(client.RetainAsyncCalls, Is.Empty);

        var skipped = new HindsightSessionFinalizer(client, new HindsightOptions
        {
            Enabled = true,
            ScenarioSlug = "baltic",
            RunId = "run-006",
            AarReflectQuery = null,
        });
        var skippedResult = await skipped.OnScenarioFinalizedAsync(log, Array.Empty<TrustSignal>(), true, 1.0);
        Assert.That(skippedResult.Status, Is.EqualTo(HindsightFinalizeStatus.Skipped));
        Assert.That(client.RetainAsyncCalls, Has.Count.EqualTo(1));
    }

    [Test]
    public void OnScenarioFinalized_sync_path_still_uses_fire_and_forget_and_does_not_call_RetainAsync()
    {
        var client = new StubHindsightMemoryClient
        {
            RetainException = new HttpRequestException("async retain must not run on the sync path"),
            ReflectException = new HttpRequestException("async reflect must not affect the sync path"),
        };
        var options = new HindsightOptions
        {
            Enabled = true,
            ScenarioSlug = "baltic",
            RunId = "run-sync",
            AarReflectQuery = "Summarize AAR",
        };
        var finalizer = new HindsightSessionFinalizer(client, options);
        var log = new DecisionLog();
        var signals = new[] { new TrustSignal("a1", "roe_compliance", 1.0) };
        var beforeFingerprint = log.ComputeFingerprint();

        Assert.DoesNotThrow(() =>
            finalizer.OnScenarioFinalized(log, signals, missionSucceeded: true, objectivesMetRatio: 1.0));

        Assert.That(client.FireAndForgetCalls.Select(c => c.BankId), Is.EqualTo(new[]
        {
            "aar-baltic-run-sync",
            "agent-xp-a1",
        }));
        Assert.That(client.RetainAsyncCalls, Is.Empty);
        Assert.That(log.ComputeFingerprint(), Is.EqualTo(beforeFingerprint));
    }

    [Test]
    public async Task Order_log_fingerprint_is_identical_with_hindsight_off_on_or_unreachable()
    {
        static string RunOrchestrator(HindsightOptions? hindsightOptions)
        {
            var orchestrator = new DelegationOrchestrator(99, policyEvaluator: null, hindsight: hindsightOptions);
            var unit = new UnitTarget(new TargetId("u1"));
            var agent = orchestrator.CreateAgent(
                new AgentId("a1"),
                PersonalityCatalog.All[0].Traits,
                AutonomyLevel.FullAutonomous,
                policy: new EngageOnlyPolicy());
            orchestrator.AssignAgentToTarget(agent, unit, EffectivePolicy.DefaultFree);
            orchestrator.Register(unit);
            orchestrator.BeginExecution();
            for (var t = 0; t < 4; t++)
            {
                orchestrator.Tick(MvpObservedStates.EngageTick(t));
            }

            return orchestrator.DecisionLog.ComputeFingerprint();
        }

        var fpOff = RunOrchestrator(null);
        // Unreachable local port (nothing listening on port 19888)
        var unreachableOptions = new HindsightOptions
        {
            Enabled = true,
            BaseUrl = "http://127.0.0.1:19888",
            ScenarioSlug = "baltic",
            RunId = "det-test",
            AarReflectQuery = "Check AAR",
        };
        var fpUnreachable = RunOrchestrator(unreachableOptions);

        Assert.That(fpUnreachable, Is.EqualTo(fpOff));

        var integration = HindsightIntegration.TryCreate(unreachableOptions);
        Assert.That(integration, Is.Not.Null);
        var log = new DecisionLog();
        var before = log.ComputeFingerprint();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var result = await integration!.OnScenarioFinalizedAsync(log, Array.Empty<TrustSignal>(), true, 1.0, cts.Token);
        Assert.That(result.Status, Is.EqualTo(HindsightFinalizeStatus.Unavailable));
        Assert.That(log.ComputeFingerprint(), Is.EqualTo(before));
    }

    [Test]
    public async Task OnScenarioFinalizedAsync_waits_for_synchronous_retain_before_reflecting()
    {
        var sidecar = new InMemoryHindsightSidecar();
        using (var http = new HttpClient(sidecar))
        {
            http.BaseAddress = new Uri("http://hindsight.test/");
            var inner = new HindsightHttpMemoryClient(http);
            IHindsightMemoryClient client = new HindsightSynchronousRetainClient(inner, http);
            var options = new HindsightOptions
            {
                Enabled = true,
                ScenarioSlug = "baltic",
                RunId = "run-ingest",
                AarReflectQuery = "Summarize AAR",
            };
            var finalizer = new HindsightSessionFinalizer(client, options);
            var log = new DecisionLog();
            log.AppendModeChange(new ModeChangeRecord(0, 1.0, 1, "Planning", "Executing"));
            var fingerprint = log.ComputeFingerprint();

            var result = await finalizer.OnScenarioFinalizedAsync(
                log, Array.Empty<TrustSignal>(), missionSucceeded: true, objectivesMetRatio: 1.0);

            Assert.That(sidecar.RetainAsyncFlags, Is.Not.Empty);
            Assert.That(sidecar.RetainAsyncFlags, Is.All.False);
            Assert.That(sidecar.ReflectSawIngestedFacts, Is.True);
            Assert.That(result.Status, Is.EqualTo(HindsightFinalizeStatus.Succeeded));
            Assert.That(result.ReflectionText, Does.Contain(fingerprint));
            Assert.That(log.ComputeFingerprint(), Is.EqualTo(fingerprint));
        }
    }

    [Test]
    public void TryCreate_uses_synchronous_retain_client_for_awaitable_finalize()
    {
        var integration = HindsightIntegration.TryCreate(new HindsightOptions
        {
            Enabled = true,
            BaseUrl = "http://127.0.0.1:19888",
            ScenarioSlug = "baltic",
            RunId = "run-wire",
        });

        Assert.That(integration, Is.Not.Null);
        Assert.That(integration!.Client, Is.InstanceOf<HindsightSynchronousRetainClient>());
    }

    private sealed class EngageOnlyPolicy : IPolicy
    {
        public IReadOnlyList<ScoredIntent> GenerateCandidates(PerceivedState perceived, TraitVector traits) =>
            [new ScoredIntent(OrderKind.Engage, 1.0, RiskLevel.High)];
    }

    private sealed class StubHindsightMemoryClient : IHindsightMemoryClient
    {
        public List<(string BankId, string Content)> FireAndForgetCalls { get; } = new();
        public List<(string BankId, string Content)> RetainAsyncCalls { get; } = new();
        public Exception? RetainException { get; init; }
        public Exception? ReflectException { get; init; }
        public string? ReflectResponse { get; init; }

        public void RetainFireAndForget(string bankId, string content, string? context = null) =>
            FireAndForgetCalls.Add((bankId, content));

        public Task RetainAsync(string bankId, string content, CancellationToken cancellationToken = default)
        {
            if (RetainException is not null)
            {
                return Task.FromException(RetainException);
            }

            RetainAsyncCalls.Add((bankId, content));
            return Task.CompletedTask;
        }

        public Task<string?> ReflectAsync(string bankId, string query, CancellationToken cancellationToken = default)
        {
            if (ReflectException is not null)
            {
                return Task.FromException<string?>(ReflectException);
            }

            return Task.FromResult(ReflectResponse);
        }
    }

    /// <summary>
    /// Deterministic stand-in for Hindsight: <c>async: true</c> retain returns before facts
    /// exist; <c>async: false</c> retain completes ingestion before the HTTP response.
    /// </summary>
    private sealed class InMemoryHindsightSidecar : HttpMessageHandler
    {
        private readonly Dictionary<string, string> _ingestedContent = new(StringComparer.Ordinal);

        public List<bool> RetainAsyncFlags { get; } = new();

        public bool ReflectSawIngestedFacts { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (path.EndsWith("/memories/retain", StringComparison.Ordinal))
            {
                var body = request.Content is null
                    ? "{}"
                    : await request.Content.ReadAsStringAsync().ConfigureAwait(false);
                using var doc = JsonDocument.Parse(body);
                var asyncRetain = doc.RootElement.GetProperty("async").GetBoolean();
                RetainAsyncFlags.Add(asyncRetain);
                var bankId = BankIdFromPath(path, "/memories/retain");
                var content = doc.RootElement.GetProperty("items")[0].GetProperty("content").GetString() ?? string.Empty;
                if (!asyncRetain)
                {
                    _ingestedContent[bankId] = content;
                }

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"success\":true}"),
                };
            }

            if (path.EndsWith("/reflect", StringComparison.Ordinal))
            {
                var bankId = BankIdFromPath(path, "/reflect");
                var ingested = _ingestedContent.TryGetValue(bankId, out var content);
                ReflectSawIngestedFacts = ingested;
                var text = ingested
                    ? content!
                    : "reflection omitted current session summary";
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"text\":" + JsonSerializer.Serialize(text) + "}"),
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static string BankIdFromPath(string path, string suffix)
        {
            const string prefix = "/v1/default/banks/";
            var start = path.IndexOf(prefix, StringComparison.Ordinal);
            if (start < 0)
            {
                return string.Empty;
            }

            start += prefix.Length;
            var end = path.IndexOf(suffix, start, StringComparison.Ordinal);
            return end < 0 ? string.Empty : Uri.UnescapeDataString(path[start..end]);
        }
    }
}
