namespace ProjectAegis.Data.Tests.Architecture;

using System.Text.RegularExpressions;
using NUnit.Framework;

/// <summary>
/// DRG-187 pin: the kill-chain traceability matrix must stay aligned with the
/// code it cites, and it must keep unverified transitions and missing
/// explanations visible. Docs-only honesty gate — no production symbols.
/// </summary>
[TestFixture]
public sealed class KillChainTraceabilityMatrixPinsTests
{
    private static readonly string[] RequiredF2T2EaStages =
    [
        "Find",
        "Fix",
        "Track",
        "Target",
        "Engage",
        "Assess",
    ];

    private static readonly string[] RequiredCrossCuttingLanes =
    [
        "OODA",
        "Authority",
        "Sensor-to-Shooter",
        "Information Quality",
        "Mission-Command",
        "BDA",
        "ROE",
    ];

    private static readonly string[] RequiredCitedSources =
    [
        "src/ProjectAegis.Delegation/Projection/KillChainContactState.cs",
        "src/ProjectAegis.Delegation/Projection/KillChainContactStateProjection.cs",
        "src/ProjectAegis.Delegation/Projection/ContactProvenanceProjection.cs",
        "src/ProjectAegis.Delegation/SensorToShooter/SensorToShooterProjection.cs",
        "src/ProjectAegis.Delegation/TargetabilityAccept/TargetabilityAcceptProjection.cs",
        "src/ProjectAegis.Delegation/Projection/EngageExplainProjection.cs",
        "src/ProjectAegis.Delegation/BdaAssess/BdaAssessProjection.cs",
        "src/ProjectAegis.Delegation/TrackCustody/TrackCustodyProjection.cs",
        "src/ProjectAegis.Delegation/IdentityClass/IdentityClassProjection.cs",
        "src/ProjectAegis.Delegation.UnityAdapter/Bridge/KillChainContactStateBridge.cs",
        "src/ProjectAegis.Delegation.UnityAdapter/Bridge/SliceAContactFrame.cs",
        "src/ProjectAegis.Delegation.UnityAdapter/Bridge/CombatPresentationFrame.cs",
        "unity/ProjectAegis/Assets/Scripts/Runtime/ContactDetailPanelHost.cs",
        "unity/ProjectAegis/Assets/Scripts/Runtime/SensorToShooterPanelHost.cs",
        "unity/ProjectAegis/Assets/Scripts/Runtime/EngageExplainPanelHost.cs",
    ];

    private static readonly string[] RequiredUnverifiedGapIds =
    [
        "KCM-GAP-01",
        "KCM-GAP-02",
        "KCM-GAP-03",
        "KCM-GAP-04",
        "KCM-GAP-05",
        "KCM-GAP-06",
        "KCM-GAP-07",
        "KCM-GAP-08",
    ];

    private static readonly Regex CitedRepoPath = new(
        @"`((?:src|unity|data/scenarios|docs|production)/[^`\s]+\.(?:cs|json|md|uxml|uss|unity))",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex CitedTestClass = new(
        @"`([A-Za-z][A-Za-z0-9_]*Tests)`",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    [Test]
    public void Matrix_exists_and_is_linked_from_the_requirements_rtm()
    {
        var repoRoot = FindRepoRoot();
        var matrixPath = Path.Combine(repoRoot, "docs", "architecture", "kill-chain-traceability-matrix.md");
        var rtmPath = Path.Combine(repoRoot, "docs", "architecture", "requirements-traceability.md");

        Assert.That(File.Exists(matrixPath), Is.True, "docs/architecture/kill-chain-traceability-matrix.md must exist");
        Assert.That(File.Exists(rtmPath), Is.True, "docs/architecture/requirements-traceability.md must exist");

        var rtmText = File.ReadAllText(rtmPath);
        Assert.That(rtmText, Does.Contain("kill-chain-traceability-matrix.md"));
        Assert.That(rtmText, Does.Contain("DRG-187"));
    }

    [Test]
    public void Matrix_covers_f2t2ea_stages_cross_cutting_lanes_and_required_sources()
    {
        var text = ReadMatrix();

        foreach (var stage in RequiredF2T2EaStages)
        {
            Assert.That(text, Does.Contain(stage), $"Matrix missing F2T2EA stage '{stage}'");
        }

        foreach (var lane in RequiredCrossCuttingLanes)
        {
            Assert.That(text, Does.Contain(lane), $"Matrix missing cross-cutting lane '{lane}'");
        }

        foreach (var source in RequiredCitedSources)
        {
            Assert.That(text, Does.Contain($"`{source}`"), $"Matrix must cite `{source}`");
        }
    }

    [Test]
    public void Cited_repo_paths_and_test_classes_exist_on_disk()
    {
        var repoRoot = FindRepoRoot();
        var text = ReadMatrix();

        var pathMatches = CitedRepoPath.Matches(text);
        Assert.That(pathMatches.Count, Is.GreaterThanOrEqualTo(15), "Matrix must cite concrete existing repo paths");
        foreach (Match match in pathMatches)
        {
            var rel = match.Groups[1].Value;
            var full = Path.Combine(repoRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(full), Is.True, $"Cited repo path does not exist: {rel}");
        }

        var testMatches = CitedTestClass.Matches(text);
        Assert.That(testMatches.Count, Is.GreaterThanOrEqualTo(8), "Matrix must cite automated test classes");
        foreach (Match match in testMatches)
        {
            var className = match.Groups[1].Value;
            var hits = Directory.GetFiles(Path.Combine(repoRoot, "src"), className + ".cs", SearchOption.AllDirectories);
            Assert.That(hits.Length, Is.GreaterThan(0), $"Cited test class file does not exist: {className}.cs");
        }
    }

    [Test]
    public void Cited_csharp_files_still_declare_the_type_named_by_the_file()
    {
        var repoRoot = FindRepoRoot();
        var text = ReadMatrix();

        foreach (Match match in CitedRepoPath.Matches(text))
        {
            var rel = match.Groups[1].Value;
            if (!rel.EndsWith(".cs", StringComparison.Ordinal))
            {
                continue;
            }

            var typeName = Path.GetFileNameWithoutExtension(rel);
            var full = Path.Combine(repoRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            var source = File.ReadAllText(full);
            Assert.That(
                DeclaresType(source, typeName),
                Is.True,
                $"Cited file {rel} no longer declares type '{typeName}'");
        }
    }

    [Test]
    public void Matrix_phase_claims_match_KillChainPhase_and_transition_enums()
    {
        var repoRoot = FindRepoRoot();
        var text = ReadMatrix();
        var enumSource = File.ReadAllText(Path.Combine(
            repoRoot,
            "src",
            "ProjectAegis.Delegation",
            "Projection",
            "KillChainContactState.cs"));

        foreach (var phase in ReadEnumMembers(enumSource, "KillChainPhase"))
        {
            if (phase is "None")
            {
                continue;
            }

            Assert.That(text, Does.Contain(phase), $"Matrix must name KillChainPhase.{phase}");
        }

        foreach (var transition in ReadEnumMembers(enumSource, "KillChainTransitionKind"))
        {
            Assert.That(text, Does.Contain(transition), $"Matrix must name KillChainTransitionKind.{transition}");
        }

        Assert.That(
            ReadEnumMembers(enumSource, "KillChainPhase"),
            Does.Not.Contain("Engage"),
            "KillChainPhase gained Engage; update the matrix and this pin together");
        Assert.That(
            ReadEnumMembers(enumSource, "KillChainPhase"),
            Does.Not.Contain("Assess"),
            "KillChainPhase gained Assess; update the matrix and this pin together");
        Assert.That(text, Does.Contain("KillChainPhase"));
        Assert.That(text, Does.Not.Contain("KillChainPhase.Engage"));
        Assert.That(text, Does.Not.Contain("KillChainPhase.Assess"));
    }

    [Test]
    public void Matrix_flags_unverified_transitions_and_missing_explanations()
    {
        var text = ReadMatrix();

        Assert.That(text, Does.Contain("Unverified Transitions"));
        Assert.That(text, Does.Contain("unverified"));
        Assert.That(text, Does.Contain("missing explanation"));
        Assert.That(text, Does.Contain("headless-tested"));
        Assert.That(text, Does.Contain("proxy-tested"));
        Assert.That(text, Does.Contain("fixture-only"));
        Assert.That(text, Does.Contain("Editor-PlayMode"));
        Assert.That(text, Does.Contain("owner-only"));
        Assert.That(text, Does.Contain("DRG-208"));
        Assert.That(text, Does.Contain("9cd872c7"));
        Assert.That(text, Does.Contain("DRG-193"));

        foreach (var gapId in RequiredUnverifiedGapIds)
        {
            Assert.That(text, Does.Contain(gapId), $"Matrix must keep unverified gap {gapId}");
        }

        Assert.That(text, Does.Contain("Target").And.Contain("Engage"));
        Assert.That(text, Does.Contain("Engage").And.Contain("Assess"));
        Assert.That(text, Does.Contain("TrackCustodyProjection"));
        Assert.That(text, Does.Contain("IdentityClassProjection"));
        Assert.That(text, Does.Contain("ISensorToShooterShooterSource"));
        Assert.That(text, Does.Contain("ISliceAContactAuthoritySource"));
        Assert.That(text, Does.Contain("PrimaryHostileContactId"));
        Assert.That(text, Does.Contain("IfcMissionThreadVerifier"));
    }

    [Test]
    public void Unwired_or_absent_symbols_cannot_be_claimed_as_live_slice_proof()
    {
        var repoRoot = FindRepoRoot();
        var text = ReadMatrix();
        var sliceA = File.ReadAllText(Path.Combine(
            repoRoot,
            "src",
            "ProjectAegis.Delegation.UnityAdapter",
            "Bridge",
            "SliceAContactFrame.cs"));
        var adapterRoot = Path.Combine(repoRoot, "src", "ProjectAegis.Delegation.UnityAdapter");

        if (!sliceA.Contains("TrackCustody", StringComparison.Ordinal))
        {
            Assert.That(
                text,
                Does.Contain("TrackCustodyProjection").And.Contain("unverified"),
                "TrackCustody is not composed into SliceAContactFrame; matrix must flag that wiring unverified");
            Assert.That(
                AdapterMentions(adapterRoot, "TrackCustody"),
                Is.False,
                "TrackCustody appeared in UnityAdapter; update the matrix claim and this pin together");
        }

        if (!AdapterMentions(adapterRoot, "IdentityClass"))
        {
            Assert.That(
                text,
                Does.Contain("IdentityClassProjection").And.Contain("unverified"),
                "IdentityClass is not composed into UnityAdapter; matrix must flag that wiring unverified");
        }

        var ifcHits = Directory.GetFiles(repoRoot, "IfcMissionThreadVerifier.cs", SearchOption.AllDirectories);
        if (ifcHits.Length == 0)
        {
            Assert.That(
                text,
                Does.Contain("IfcMissionThreadVerifier").And.Contain("unverified"),
                "IfcMissionThreadVerifier is absent on this revision; matrix must flag DRG-193 unverified");
        }

        var unityRoot = Path.Combine(repoRoot, "unity");
        var deepLinkUnityHits = Directory.GetFiles(unityRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => File.ReadAllText(path).Contains("DecisionLogDeepLink", StringComparison.Ordinal))
            .ToArray();
        if (deepLinkUnityHits.Length == 0)
        {
            Assert.That(
                text,
                Does.Contain("DecisionLogDeepLink").And.Contain("unverified"),
                "DecisionLogDeepLink has no Unity runtime consumer; matrix must flag the explain deep-link unverified");
        }
    }

    private static string ReadMatrix()
    {
        var matrixPath = Path.Combine(FindRepoRoot(), "docs", "architecture", "kill-chain-traceability-matrix.md");
        Assert.That(File.Exists(matrixPath), Is.True, "docs/architecture/kill-chain-traceability-matrix.md must exist");
        return File.ReadAllText(matrixPath);
    }

    private static bool DeclaresType(string source, string typeName)
    {
        return source.Contains($"class {typeName}", StringComparison.Ordinal)
            || source.Contains($"record {typeName}", StringComparison.Ordinal)
            || source.Contains($"enum {typeName}", StringComparison.Ordinal)
            || source.Contains($"interface {typeName}", StringComparison.Ordinal)
            || source.Contains($"struct {typeName}", StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> ReadEnumMembers(string source, string enumName)
    {
        var match = Regex.Match(
            source,
            $@"enum\s+{Regex.Escape(enumName)}\s*\{{(?<body>.*?)\}}",
            RegexOptions.Singleline);
        Assert.That(match.Success, Is.True, $"Could not parse enum {enumName}");

        var members = new List<string>();
        foreach (Match member in Regex.Matches(match.Groups["body"].Value, @"\b([A-Za-z][A-Za-z0-9_]*)\b"))
        {
            var name = member.Groups[1].Value;
            if (name is "get" or "set")
            {
                continue;
            }

            members.Add(name);
        }

        Assert.That(members.Count, Is.GreaterThan(0), $"Enum {enumName} has no members");
        return members;
    }

    private static bool AdapterMentions(string adapterRoot, string token)
    {
        return Directory.GetFiles(adapterRoot, "*.cs", SearchOption.AllDirectories)
            .Any(path => File.ReadAllText(path).Contains(token, StringComparison.Ordinal));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ProjectAegis.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("ProjectAegis.sln not found");
    }
}
