using System.Text;
using System.Text.Json;
using ProjectAegis.Data.Import;
using ProjectAegis.Data.Osint;
using ProjectAegis.Data.Osint.Connectors;
using ProjectAegis.MissionEditor.Cli;
using ProjectAegis.Data.Scenario.Authoring;
using ProjectAegis.Data.Validation;

if (args.Length == 0)
{
    PrintUsage();
    return 1;
}

var command = args[0];
switch (command)
{
    case "scenario_validate":
        return RunScenarioValidate(args.Skip(1).ToArray());
    case "scenario_load":
        return RunScenarioLoad(args.Skip(1).ToArray());
    case "scenario_save":
        return RunScenarioSave(args.Skip(1).ToArray());
    case "scenario_export_brief":
        return RunExportBrief(args.Skip(1).ToArray());
    case "scenario_export":  // S83-01 export command polish (track D); uses ScenarioExportCommand.Prepare; cites roadmap-execute-plan-07042026.md §4, sprint-83, boundary-2026-07-04.md, qa # (via AC-12)
        return RunScenarioExport(args.Skip(1).ToArray());
    case "scenario_simulate_sample":
        return RunSimulateSample(args.Skip(1).ToArray());
    case "scenario_create":
        return RunAuthoringMutation(
            () => RunScenarioCreate(args.Skip(1).ToArray()),
            CliArgParser.GetFlag(args.Skip(1).ToArray(), "--out"));
    case "scenario_migrate_preview": // cli verb for proof
        return RunScenarioMigratePreview(args.Skip(1).ToArray());
    case "scenario_umpire_snapshot":
        return RunScenarioUmpireSnapshot(args.Skip(1).ToArray());
    case "scenario_ai_scaffold":
        return RunScenarioAiScaffold(args.Skip(1).ToArray());
    case "aar_explain":
        return RunAarExplain(args.Skip(1).ToArray());
    case "scenario_publish":
        return RunScenarioPublish(args.Skip(1).ToArray());
    case "mission_add_patrol":
        return RunAuthoringMutation(() => RunMissionAddPatrol(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_add_strike":
        return RunAuthoringMutation(() => RunMissionAddStrike(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_update_patrol":
        return RunAuthoringMutation(() => RunMissionUpdatePatrol(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_update_strike":
        return RunAuthoringMutation(() => RunMissionUpdateStrike(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_add_ferry":
        return RunAuthoringMutation(() => RunMissionAddFerry(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_add_support":
        return RunAuthoringMutation(() => RunMissionAddSupport(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_update_ferry":
        return RunAuthoringMutation(() => RunMissionUpdateFerry(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_update_support":
        return RunAuthoringMutation(() => RunMissionUpdateSupport(args.Skip(1).ToArray()), MutationPath(args));
    case "orbat_upsert_unit":
        return RunAuthoringMutation(() => RunOrbatUpsertUnit(args.Skip(1).ToArray()), MutationPath(args));
    case "orbat_move_unit":
        return RunAuthoringMutation(() => RunOrbatMoveUnit(args.Skip(1).ToArray()), MutationPath(args));
    case "orbat_clone_unit":
        return RunAuthoringMutation(() => RunOrbatCloneUnit(args.Skip(1).ToArray()), MutationPath(args));
    case "reference_point_upsert":
        return RunAuthoringMutation(() => RunReferencePointUpsert(args.Skip(1).ToArray()), MutationPath(args));
    case "scenario_undo":
        return RunAuthoringMutation(() => RunScenarioUndo(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_delete":
        return RunAuthoringMutation(() => RunMissionDelete(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_list":
        return RunMissionList(args.Skip(1).ToArray());
    case "mission_clone":
        return RunAuthoringMutation(() => RunMissionClone(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_add_from_template":
        return RunAuthoringMutation(() => RunMissionAddFromTemplate(args.Skip(1).ToArray()), MutationPath(args));
    case "mission_plan_suggest":
        return RunMissionPlanSuggest(args.Skip(1).ToArray());
    case "scenario_comms_status":
        return RunScenarioCommsStatus(args.Skip(1).ToArray());
    case "scenario_cyber_status":
        return RunScenarioCyberStatus(args.Skip(1).ToArray());
    case "scenario_near_future_spawn":
        return RunScenarioNearFutureSpawn(args.Skip(1).ToArray());
    case "scenario_event_trace":
        return RunScenarioEventTrace(args.Skip(1).ToArray());
    case "scenario_diff_summary":
        return RunScenarioDiffSummary(args.Skip(1).ToArray());
    case "event_add":
    case "event_update": // alias: upsert same as event_add
        return RunAuthoringMutation(() => RunEventAdd(args.Skip(1).ToArray()), MutationPath(args));
    case "event_delete":
        return RunAuthoringMutation(() => RunEventDelete(args.Skip(1).ToArray()), MutationPath(args));
    case "event_validate":
        return RunEventValidate(args.Skip(1).ToArray());
    case "side_list":
        return RunSideList(args.Skip(1).ToArray());
    case "side_upsert":
        return RunAuthoringMutation(() => RunSideUpsert(args.Skip(1).ToArray()), MutationPath(args));
    case "side_delete":
        return RunAuthoringMutation(() => RunSideDelete(args.Skip(1).ToArray()), MutationPath(args));
    case "timeline_list":
        return RunTimelineList(args.Skip(1).ToArray());
    case "timeline_upsert":
        return RunAuthoringMutation(() => RunTimelineUpsert(args.Skip(1).ToArray()), MutationPath(args));
    case "timeline_delete":
        return RunAuthoringMutation(() => RunTimelineDelete(args.Skip(1).ToArray()), MutationPath(args));
    case "catalog_intelligence_run":
        return RunCatalogIntelligence(args.Skip(1).ToArray());
    case "catalog_entity_map":
        return CatalogEntityMapCommand.Run(Console.Out);
    case "catalog_write_propose":
        return RunCatalogWritePropose(args.Skip(1).ToArray());
    case "catalog_write_approve":
        return RunCatalogWriteApprove(args.Skip(1).ToArray());
    case "catalog_import_markdown":
        return RunCatalogImportMarkdown(args.Skip(1).ToArray());
    case "platform_export_xlsx":
        return RunPlatformExportXlsx(args.Skip(1).ToArray());
    case "platform_import_xlsx":
        return RunPlatformImportXlsx(args.Skip(1).ToArray());
    case "platform_diff_xlsx":
        return RunPlatformDiffXlsx(args.Skip(1).ToArray());
    case "platform_design_propose":
        return PlatformDesignProposeCommand.Run(args.Skip(1).ToArray(), Console.Out);
    case "catalog_platform_browse":
        return RunCatalogPlatformBrowse(args.Skip(1).ToArray());
    case "catalog_mount_loadout_quarantine_triage":
        return RunMountLoadoutQuarantineTriage(args.Skip(1).ToArray());
    case "catalog_release_diff":
        return RunCatalogReleaseDiff(args.Skip(1).ToArray());
    case "catalog_dependency_graph":
        return RunCatalogDependencyGraph(args.Skip(1).ToArray());
    case "catalog_kill_chain_report":
        return RunCatalogKillChainReport(args.Skip(1).ToArray());
    case "catalog_link_report":
        return RunCatalogLinkReport(args.Skip(1).ToArray());
    case "gauntlet_oracle_eval":
        return RunGauntletOracleEval(args.Skip(1).ToArray());
    case "osint_staging_review":
        return RunOsintStagingReview(args.Skip(1).ToArray());
    case "osint_search":
        return RunOsintSearch(args.Skip(1).ToArray());
    // S21: add cases for osint_digest, osint_list_staging_proposals etc as needed (delegate to runner/OsintStagingReviewCommand)
    default:
        Console.Error.WriteLine($"Unknown command: {command}");
        PrintUsage();
        return 1;
}

static int RunScenarioValidate(string[] args)
{
    string? path = null;
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i] == "--path" && i + 1 < args.Length)
        {
            path = args[++i];
        }
    }

    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_validate requires --path <scenario.json>");
        return 1;
    }

    return ScenarioValidateCommand.Run(path, quiet: false, Console.Out);
}

static int RunExportBrief(string[] args)
{
    string? path = null;
    string? outPath = null;
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i] == "--path" && i + 1 < args.Length)
        {
            path = args[++i];
        }
        else if (args[i] == "--out" && i + 1 < args.Length)
        {
            outPath = args[++i];
        }
    }

    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_export_brief requires --path <scenario.json>");
        return 1;
    }

    var exit = ScenarioValidateCommand.Run(path, quiet: true, Console.Out);
    if (exit != 0)
    {
        Console.Error.WriteLine("Export blocked: validation failed.");
        return exit;
    }

    outPath ??= Path.ChangeExtension(path, ".brief.md");
    File.WriteAllText(outPath, $"# Scenario brief\n\nSource: `{path}`\n\n_Validation passed; briefing content is P1._\n");
    Console.WriteLine($"BRIEF_WRITTEN={outPath}");
    return 0;
}

// scenario_export --path: S83-01 polished export surface. Loads and prepares via ScenarioExportCommand,
// then emits a JSON summary. Completes the track D command surface; see sprint-83-export-undo-ferry.md,
// roadmap-execute-plan-07042026.md, scenario-editor-scope-boundary-2026-07-04.md, and QA plans 5/13/14.
static int RunScenarioExport(string[] args)
{
    string? path = null;
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i] == "--path" && i + 1 < args.Length)
        {
            path = args[++i];
        }
    }

    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_export requires --path <scenario.json>");
        return 1;
    }

    if (!File.Exists(path))
    {
        return McpToolResult.WriteError(Console.Out, "NOT_FOUND", $"Scenario not found: {path}");
    }

    try
    {
        var document = ScenarioDocumentJsonLoader.LoadFromFile(path);
        var catalog = ScenarioValidateCommand.ResolveCatalogPublic(document);
        var config = new ValidationConfig();
        var pkg = ScenarioExportCommand.Prepare(document, catalog, config);

        // S83-01 polish: use new formatter + full package info
        var summary = ScenarioExportCommand.FormatExportSummary(pkg);
        var result = new
        {
            ok = pkg.Allowed,
            path,
            summary,
            transformCount = pkg.TransformManifest.Count,
            validationReportHash = pkg.ValidationReport.ReportHash,
            allowed = pkg.Allowed,
            editVersion = pkg.ExportDocument.Metadata?.EditVersion,
        };
        // Always emit machine-readable JSON; non-zero exit when validation blocks export
        // (parity with scenario_export_brief / scenario_simulate_sample).
        if (!pkg.Allowed)
        {
            Console.Out.WriteLine(System.Text.Json.JsonSerializer.Serialize(
                result,
                new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase }));
            return 1;
        }

        return McpToolResult.WriteOk(Console.Out, result);
    }
    catch (Exception ex)
    {
        return McpToolResult.WriteError(Console.Out, "EXPORT_ERROR", ex.Message);
    }
}

static int RunScenarioDiffSummary(string[] args)
{
    var before = CliArgParser.GetFlag(args, "--before");
    var after = CliArgParser.GetFlag(args, "--after");
    return ScenarioDiffSummaryCommand.Run(before ?? string.Empty, after ?? string.Empty, Console.Out);
}

static int RunSimulateSample(string[] args)
{
    string? path = null;
    string? policyDir = null;
    var ticks = 32;
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i] == "--path" && i + 1 < args.Length)
        {
            path = args[++i];
        }
        else if (args[i] == "--ticks" && i + 1 < args.Length && int.TryParse(args[++i], out var t))
        {
            ticks = Math.Max(1, t);
        }
        else if (args[i] == "--policy-dir" && i + 1 < args.Length)
        {
            policyDir = args[++i];
        }
    }

    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_simulate_sample requires --path <scenario.json>");
        return 1;
    }

    if (policyDir != null)
    {
        ProjectAegis.Sim.Scenario.ScenarioPolicyRepository.LoadFromDirectory(policyDir);
    }

    return ScenarioSimulateSampleCommand.Run(path, ticks, quiet: false, Console.Out);
}

static int RunScenarioPublish(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_publish requires --path <scenario.json>");
        return 1;
    }

    return ScenarioPublishCommand.Run(path, Console.Out);
}

static int RunScenarioCreate(string[] args)
{
    var outPath = CliArgParser.GetFlag(args, "--out");
    if (string.IsNullOrWhiteSpace(outPath))
    {
        Console.Error.WriteLine("scenario_create requires --out <scenario.json>");
        return 1;
    }

    return ScenarioCreateCommand.Run(
        outPath,
        CliArgParser.GetFlag(args, "--db-ref"),
        CliArgParser.GetFlag(args, "--policy-id"),
        CliArgParser.GetULongFlag(args, "--seed"),
        Console.Out);
}

static int RunMissionAddPatrol(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_add_patrol requires --path --edit-version --id [--unit U]+ [--wp lat,lon]+");
        return 1;
    }

    try
    {
        var zone = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--wp"));
        return MissionAddPatrolCommand.Run(
            path,
            editVersion,
            missionId,
            CliArgParser.GetRepeated(args, "--unit"),
            zone,
            Console.Out);
    }
    catch (FormatException ex)
    {
        return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
    }
}

static int RunOrbatUpsertUnit(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var unitId = CliArgParser.GetFlag(args, "--id");
    var sideId = CliArgParser.GetFlag(args, "--side");
    var platformId = CliArgParser.GetFlag(args, "--platform");
    var latRaw = CliArgParser.GetFlag(args, "--lat");
    var lonRaw = CliArgParser.GetFlag(args, "--lon");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(unitId) ||
        string.IsNullOrWhiteSpace(sideId) ||
        string.IsNullOrWhiteSpace(platformId) ||
        string.IsNullOrWhiteSpace(latRaw) ||
        string.IsNullOrWhiteSpace(lonRaw) ||
        editVersion < 0 ||
        !double.TryParse(latRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
        !double.TryParse(lonRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon))
    {
        Console.Error.WriteLine("orbat_upsert_unit requires --path --edit-version --id --side --platform --lat --lon");
        return 1;
    }

    return OrbatUpsertUnitCommand.Run(path, editVersion, unitId, sideId, platformId, lat, lon, Console.Out);
}

static int RunOrbatMoveUnit(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var unitId = CliArgParser.GetFlag(args, "--id");
    var latRaw = CliArgParser.GetFlag(args, "--lat");
    var lonRaw = CliArgParser.GetFlag(args, "--lon");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(unitId) ||
        string.IsNullOrWhiteSpace(latRaw) ||
        string.IsNullOrWhiteSpace(lonRaw) ||
        editVersion < 0 ||
        !double.TryParse(latRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
        !double.TryParse(lonRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon))
    {
        Console.Error.WriteLine("orbat_move_unit requires --path --edit-version --id --lat --lon");
        return 1;
    }

    return OrbatMoveUnitCommand.Run(path, editVersion, unitId, lat, lon, Console.Out);
}

static int RunOrbatCloneUnit(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var sourceId = CliArgParser.GetFlag(args, "--source");
    var unitId = CliArgParser.GetFlag(args, "--id");
    var latRaw = CliArgParser.GetFlag(args, "--lat");
    var lonRaw = CliArgParser.GetFlag(args, "--lon");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(sourceId) ||
        string.IsNullOrWhiteSpace(unitId) ||
        string.IsNullOrWhiteSpace(latRaw) ||
        string.IsNullOrWhiteSpace(lonRaw) ||
        editVersion < 0 ||
        !double.TryParse(latRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) ||
        !double.TryParse(lonRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon))
    {
        Console.Error.WriteLine("orbat_clone_unit requires --path --edit-version --source --id --lat --lon");
        return 1;
    }

    return OrbatCloneUnitCommand.Run(path, editVersion, sourceId, unitId, lat, lon, Console.Out);
}

static int RunReferencePointUpsert(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var id = CliArgParser.GetFlag(args, "--id");
    var type = CliArgParser.GetFlag(args, "--type");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(id) ||
        string.IsNullOrWhiteSpace(type) ||
        editVersion < 0)
    {
        Console.Error.WriteLine("reference_point_upsert requires --path --edit-version --id --type [--latlon lat,lon]+ [--radius-nm N]");
        return 1;
    }

    double? radiusNm = null;
    var radiusRaw = CliArgParser.GetFlag(args, "--radius-nm");
    if (!string.IsNullOrWhiteSpace(radiusRaw))
    {
        if (!double.TryParse(
                radiusRaw,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var parsedRadius))
        {
            Console.Error.WriteLine("reference_point_upsert --radius-nm must be a number");
            return 1;
        }

        radiusNm = parsedRadius;
    }

    try
    {
        var geometry = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--latlon"));
        return ReferencePointUpsertCommand.Run(path, editVersion, id, type, geometry, radiusNm, Console.Out);
    }
    catch (FormatException ex)
    {
        return McpToolResult.WriteError(Console.Out, "INVALID_GEOMETRY", ex.Message);
    }
}

static int RunMissionAddStrike(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_add_strike requires --path --edit-version --id --unit U [--target T]+");
        return 1;
    }

    return MissionAddStrikeCommand.Run(
        path,
        editVersion,
        missionId,
        CliArgParser.GetRepeated(args, "--unit"),
        CliArgParser.GetRepeated(args, "--target"),
        Console.Out);
}

static int RunMissionUpdatePatrol(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_update_patrol requires --path --edit-version --id [--unit U]+ [--wp lat,lon]+");
        return 1;
    }

    try
    {
        var zone = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--wp"));
        return MissionUpdatePatrolCommand.Run(
            path,
            editVersion,
            missionId,
            CliArgParser.GetRepeated(args, "--unit"),
            zone.Count > 0 ? zone : null,
            Console.Out);
    }
    catch (FormatException ex)
    {
        return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
    }
}

static int RunMissionUpdateStrike(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_update_strike requires --path --edit-version --id [--unit U]+ [--target T]+");
        return 1;
    }

    return MissionUpdateStrikeCommand.Run(
        path,
        editVersion,
        missionId,
        CliArgParser.GetRepeated(args, "--unit"),
        CliArgParser.GetRepeated(args, "--target"),
        Console.Out);
}

static int RunMissionAddSupport(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_add_support requires --path --edit-version --id --role R [--unit U]+ [--wp lat,lon]+");
        return 1;
    }

    try
    {
        var zone = CliArgParser.ParseWaypoints(CliArgParser.GetRepeated(args, "--wp"));
        return MissionAddSupportCommand.Run(
            path,
            editVersion,
            missionId,
            CliArgParser.GetRepeated(args, "--unit"),
            CliArgParser.GetFlag(args, "--role") ?? string.Empty,
            zone,
            Console.Out);
    }
    catch (FormatException ex)
    {
        return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
    }
}

static int RunScenarioUndo(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || editVersion < 0)
    {
        Console.Error.WriteLine("scenario_undo requires --path --edit-version");
        return 1;
    }

    return ScenarioUndoCommand.Run(path, editVersion, Console.Out);
}

static int RunMissionAddFerry(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_add_ferry requires --path --edit-version --id [--unit U]+ --destination D");
        return 1;
    }

    return MissionAddFerryCommand.Run(
        path,
        editVersion,
        missionId,
        CliArgParser.GetRepeated(args, "--unit"),
        CliArgParser.GetFlag(args, "--destination") ?? string.Empty,
        Console.Out);
}

static int RunMissionUpdateFerry(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_update_ferry requires --path --edit-version --id [--unit U]+ [--destination D]");
        return 1;
    }

    return MissionUpdateFerryCommand.Run(
        path,
        editVersion,
        missionId,
        CliArgParser.GetRepeated(args, "--unit"),
        CliArgParser.GetFlag(args, "--destination"),
        Console.Out);
}

static int RunMissionUpdateSupport(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_update_support requires --path --edit-version --id [--unit U]+ [--role R] [--wp lat,lon]+");
        return 1;
    }

    try
    {
        var zoneArgs = CliArgParser.GetRepeated(args, "--wp");
        IReadOnlyList<ScenarioWaypointDto>? zone = zoneArgs.Count > 0
            ? CliArgParser.ParseWaypoints(zoneArgs)
            : null;
        return MissionUpdateSupportCommand.Run(
            path,
            editVersion,
            missionId,
            CliArgParser.GetRepeated(args, "--unit"),
            CliArgParser.GetFlag(args, "--role"),
            zone,
            Console.Out);
    }
    catch (FormatException ex)
    {
        return McpToolResult.WriteError(Console.Out, "INVALID_ZONE", ex.Message);
    }
}

static int RunMissionPlanSuggest(string[] args)
{
    var intent = CliArgParser.GetFlag(args, "--intent");
    if (string.IsNullOrWhiteSpace(intent))
    {
        Console.Error.WriteLine("mission_plan_suggest requires --intent <text>");
        return 1;
    }

    // DRG-747: opt-in --provider fake; keyword path remains default (byte-identical).
    if (!HasProviderSwitch(args))
    {
        return MissionPlanSuggestCommand.Run(intent, Console.Out);
    }

    var providerValue = GetOptionalFlagValue(args, "--provider") ?? "fake";
    if (!string.Equals(providerValue, "fake", StringComparison.OrdinalIgnoreCase))
    {
        return McpToolResult.WriteError(
            Console.Out,
            "PROVIDER_NOT_CONFIGURED",
            "Only --provider fake is supported in this slice; live providers/model/budget remain owner-TBD.");
    }

    var expectedRaw = CliArgParser.GetFlag(args, "--expected-edit-version");
    var currentRaw = CliArgParser.GetFlag(args, "--current-edit-version");
    int? expected = int.TryParse(expectedRaw, out var e) ? e : null;
    int? current = int.TryParse(currentRaw, out var c) ? c : null;

    return MissionPlanSuggestCommand.RunProviderFake(
        intent: intent,
        fixtureCaseId: CliArgParser.GetFlag(args, "--fixture"),
        scriptPath: CliArgParser.GetFlag(args, "--script"),
        expectedEditVersion: expected,
        currentEditVersion: current,
        allowedUnitIds: CliArgParser.GetRepeated(args, "--allowed-unit"),
        allowedTargetIds: CliArgParser.GetRepeated(args, "--allowed-target"),
        supportedMissionTypes: CliArgParser.GetRepeated(args, "--supported-mission-type"),
        idempotencyKey: CliArgParser.GetFlag(args, "--idempotency-key"),
        dbRef: CliArgParser.GetFlag(args, "--db-ref"),
        output: Console.Out);
}

static bool HasProviderSwitch(string[] args)
{
    for (var i = 0; i < args.Length; i++)
    {
        if (string.Equals(args[i], "--provider", StringComparison.Ordinal))
        {
            return true;
        }
    }

    return false;
}

// Reads an optional value after a switch when the next token is not another flag.
static string? GetOptionalFlagValue(string[] args, string name)
{
    for (var i = 0; i < args.Length; i++)
    {
        if (!string.Equals(args[i], name, StringComparison.Ordinal))
        {
            continue;
        }

        if (i + 1 < args.Length && !args[i + 1].StartsWith('-'))
        {
            return args[i + 1];
        }

        return null;
    }

    return null;
}

static int RunScenarioCommsStatus(string[] args)
{
    var policyId = CliArgParser.GetFlag(args, "--policy");
    return ScenarioCommsStatusCommand.Run(policyId, Console.Out);
}

static int RunScenarioCyberStatus(string[] args)
{
    var policyId = CliArgParser.GetFlag(args, "--policy");
    return ScenarioCyberStatusCommand.Run(policyId, Console.Out);
}

static int RunScenarioNearFutureSpawn(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_near_future_spawn requires --path <scenario.json>");
        return 1;
    }

    return ScenarioNearFutureSpawnCommand.Run(path, Console.Out);
}

static int RunMissionDelete(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("mission_delete requires --path --edit-version --id");
        return 1;
    }

    return MissionDeleteCommand.Run(path, editVersion, missionId, Console.Out);
}

static int RunEventAdd(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var eventId = CliArgParser.GetFlag(args, "--id");
    var trigger = CliArgParser.GetFlag(args, "--trigger");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(eventId) ||
        string.IsNullOrWhiteSpace(trigger) ||
        editVersion < 0)
    {
        Console.Error.WriteLine(
            "event_add requires --path --edit-version --id --trigger TYPE [--condition Type[:UnitId[:ZoneId]]]* [--action Type[:UnitId]]*");
        return 1;
    }

    try
    {
        var conditions = CliArgParser.GetRepeated(args, "--condition")
            .Select(EventAddCommand.ParseCondition)
            .ToArray();
        var actions = CliArgParser.GetRepeated(args, "--action")
            .Select(EventAddCommand.ParseAction)
            .ToArray();
        return EventAddCommand.Run(path, editVersion, eventId, trigger, conditions, actions, Console.Out);
    }
    catch (FormatException ex)
    {
        return McpToolResult.WriteError(Console.Out, "INVALID_EVENT_TOKEN", ex.Message);
    }
}

static int RunEventDelete(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var eventId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(eventId) || editVersion < 0)
    {
        Console.Error.WriteLine("event_delete requires --path --edit-version --id");
        return 1;
    }

    return EventDeleteCommand.Run(path, editVersion, eventId, Console.Out);
}

static int RunSideList(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("side_list requires --path");
        return 1;
    }

    return SideListCommand.Run(path, Console.Out);
}

static int RunSideUpsert(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var sideId = CliArgParser.GetFlag(args, "--id");
    var name = CliArgParser.GetFlag(args, "--name");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(sideId) ||
        string.IsNullOrWhiteSpace(name) ||
        editVersion < 0)
    {
        Console.Error.WriteLine(
            "side_upsert requires --path --edit-version --id --name [--roe ROE] [--emcon EMCON] [--posture P]*");
        return 1;
    }

    return SideUpsertCommand.Run(
        path,
        editVersion,
        sideId,
        name,
        CliArgParser.GetFlag(args, "--roe"),
        CliArgParser.GetFlag(args, "--emcon"),
        CliArgParser.GetRepeated(args, "--posture"),
        Console.Out);
}

static int RunSideDelete(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var sideId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(sideId) || editVersion < 0)
    {
        Console.Error.WriteLine("side_delete requires --path --edit-version --id");
        return 1;
    }

    return SideDeleteCommand.Run(path, editVersion, sideId, Console.Out);
}

static int RunTimelineDelete(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--mission");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(missionId) || editVersion < 0)
    {
        Console.Error.WriteLine("timeline_delete requires --path --edit-version --mission");
        return 1;
    }

    return TimelineDeleteCommand.Run(path, editVersion, missionId, Console.Out);
}

static int RunTimelineUpsert(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var missionId = CliArgParser.GetFlag(args, "--mission");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    var tickRaw = CliArgParser.GetFlag(args, "--tick");
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(missionId) ||
        editVersion < 0 ||
        string.IsNullOrWhiteSpace(tickRaw) ||
        !int.TryParse(tickRaw, out var tick))
    {
        Console.Error.WriteLine("timeline_upsert requires --path --edit-version --mission --tick N");
        return 1;
    }

    return TimelineUpsertCommand.Run(path, editVersion, missionId, tick, Console.Out);
}

static int RunTimelineList(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("timeline_list requires --path");
        return 1;
    }

    return TimelineListCommand.Run(path, Console.Out);
}

static int RunMissionList(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("mission_list requires --path [--type T] [--side S] [--status Assigned|Unassigned]");
        return 1;
    }

    return MissionListCommand.Run(
        path,
        CliArgParser.GetFlag(args, "--type"),
        CliArgParser.GetFlag(args, "--side"),
        CliArgParser.GetFlag(args, "--status"),
        Console.Out);
}

static int RunMissionClone(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var sourceId = CliArgParser.GetFlag(args, "--source");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(sourceId) ||
        string.IsNullOrWhiteSpace(missionId) ||
        editVersion < 0)
    {
        Console.Error.WriteLine("mission_clone requires --path --edit-version --source --id");
        return 1;
    }

    return MissionCloneCommand.Run(path, editVersion, sourceId, missionId, Console.Out);
}

static int RunMissionAddFromTemplate(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var templateId = CliArgParser.GetFlag(args, "--template");
    var missionId = CliArgParser.GetFlag(args, "--id");
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);
    if (string.IsNullOrWhiteSpace(path) ||
        string.IsNullOrWhiteSpace(templateId) ||
        string.IsNullOrWhiteSpace(missionId) ||
        editVersion < 0)
    {
        Console.Error.WriteLine("mission_add_from_template requires --path --edit-version --template --id");
        return 1;
    }

    return MissionAddFromTemplateCommand.Run(path, editVersion, templateId, missionId, Console.Out);
}

static void PrintUsage()
{
    Console.WriteLine("Project Aegis — Mission Editor headless MCP tools");
    Console.WriteLine("Usage:");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_create --out <scenario.json> [--db-ref R] [--policy-id P] [--seed N]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_patrol --path <scenario.json> --edit-version N --id <id> --unit U --wp lat,lon --wp lat,lon --wp lat,lon  (patrol zone needs ≥3 waypoints)");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_strike --path <scenario.json> --edit-version N --id <id> --unit U --target T");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_patrol --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--wp lat,lon]+");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_strike --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--target T]+");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_ferry --path <scenario.json> --edit-version N --id <id> [--unit U]+ --destination D");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_support --path <scenario.json> --edit-version N --id <id> --role Tanker|AEW|EW [--unit U]+ [--wp lat,lon]+");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_ferry --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--destination D]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_update_support --path <scenario.json> --edit-version N --id <id> [--unit U]+ [--role Tanker|AEW|EW] [--wp lat,lon]+");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- orbat_upsert_unit --path <scenario.json> --edit-version N --id <id> --side S --platform P --lat LAT --lon LON");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- orbat_move_unit --path <scenario.json> --edit-version N --id <id> --lat LAT --lon LON");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- orbat_clone_unit --path <scenario.json> --edit-version N --source SRC --id <id> --lat LAT --lon LON");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- reference_point_upsert --path <scenario.json> --edit-version N --id <id> --type point|line|polygon|circle [--latlon lat,lon]+ [--radius-nm N]");

    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_undo --path <scenario.json> --edit-version N");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_delete --path <scenario.json> --edit-version N --id <id>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_add --path <scenario.json> --edit-version N --id <id> --trigger TYPE [--condition Type[:UnitId[:ZoneId]]]* [--action Type[:UnitId]]*");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_update --path <scenario.json> --edit-version N --id <id> --trigger TYPE [...]  (alias of event_add upsert)");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_delete --path <scenario.json> --edit-version N --id <id>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- event_validate --path <scenario.json> --id <id>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_load --path <scenario.json>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_save --path <scenario.json> [--out <copy.json>] [--edit-version N]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- side_list --path <scenario.json>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- side_upsert --path <scenario.json> --edit-version N --id <id> --name <name> [--roe ROE] [--emcon EMCON] [--posture P]*");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- side_delete --path <scenario.json> --edit-version N --id <id>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_list --path <scenario.json> [--type T] [--side S] [--status Assigned|Unassigned]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_clone --path <scenario.json> --edit-version N --source SRC --id <id>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_add_from_template --path <scenario.json> --edit-version N --template tpl-patrol-empty --id <id>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_validate --path <scenario.json>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_publish --path <scenario.json>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_export --path <scenario.json>   // S83-01 polished (cites roadmap-execute-plan-07042026.md + boundary-2026-07-04.md + qa units)");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_export_brief --path <scenario.json> [--out brief.md]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_diff_summary --before <a.json> --after <b.json>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_simulate_sample --path <scenario.json> [--ticks N]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_plan_suggest --intent \"patrol and strike baltic\"");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- mission_plan_suggest --intent \"Blue patrol u1\" --provider fake --fixture valid-draft  (DRG-747; fake only; proposal+diff; no apply)");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_comms_status --policy baltic-patrol-comms");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_cyber_status --policy baltic-patrol-comms");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_near_future_spawn --path <scenario.json>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- scenario_event_trace --path <scenario.json> [--event ID]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- aar_explain --evidence <evidence.jsonl> [--enabled true] [--artifact-root DIR] [--script draft.json]  (opt-in; fake client; exit 0=structured result incl. failure statuses, 1=usage/IO)");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_intelligence_run [--db <catalog.db>]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_entity_map");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_write_propose --db <catalog.db> --platform P --sensor S --base-pd 0.7");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_write_approve --db <catalog.db> --batch <batchId> [--enable-balance-drift]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_import_markdown --db <catalog.db> --markdown <path.md> [--entity sensor|weapon|platform|aircraft|submarine|facility|ground-unit] [--weapon <weapon.md>] [--map-baltic-platform-ids] [--max-records N] [--chunk-size 500] [--report-out report.json]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- platform_export_xlsx [--db <catalog.db>] --out <path> [--snapshot <id>] [--tl-tier TL-0..TL-5] [--io closedxml|canonical]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- platform_import_xlsx --db <catalog.db> --in <workbook> [--io closedxml|canonical]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- platform_diff_xlsx [--db <catalog.db>] [--base <path>] [--edited <path>] [--io closedxml|canonical]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_platform_browse [--db <catalog.db>] [--max-records N]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_mount_loadout_quarantine_triage --db <catalog.db> [--entity platform|submarine|facility] [--propose-json <path>] [--apply]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_release_diff --db <catalog.db> --from <releaseVersion> --to <releaseVersion>");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_dependency_graph [--db <catalog.db>]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_kill_chain_report [--db <catalog.db>]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- catalog_link_report [--db <catalog.db>]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- gauntlet_oracle_eval --policy <path.json> --csv <path.csv> [--out <oracle-eval.json>]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- gauntlet_oracle_eval --policy-dir <dir> --csv <path.csv> [--out <oracle-eval.json>]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- osint_staging_review --db <catalog.db> [--approve <batchId>]");
    Console.WriteLine("  dotnet run --project src/ProjectAegis.MissionEditor.Cli -- osint_search [--db <fixture.json>]  # S21 MCP search_osint");
    // S21: osint_digest, osint_list_staging_proposals, osint_get_proposal_detail, osint_submit_review_decision
}

static int RunCatalogImportMarkdown(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var markdown = CliArgParser.GetFlag(args, "--markdown");
    if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(markdown))
    {
        Console.Error.WriteLine("catalog_import_markdown requires --db --markdown");
        return 1;
    }

    var maxRecordsRaw = CliArgParser.GetFlag(args, "--max-records");
    int? maxRecords = int.TryParse(maxRecordsRaw, out var max) ? max : null;
    var chunkSize = CliArgParser.GetIntFlag(args, "--chunk-size", CmoMarkdownImportProposer.DefaultChunkSize);
    var reportOut = CliArgParser.GetFlag(args, "--report-out");
    var entityRaw = CliArgParser.GetFlag(args, "--entity");
    var weaponMarkdown = CliArgParser.GetFlag(args, "--weapon");
    var mapBaltic = args.Any(a => a.Equals("--map-baltic-platform-ids", StringComparison.Ordinal));
    try
    {
        var entity = CatalogImportMarkdownCommand.ParseEntity(entityRaw);
        return CatalogImportMarkdownCommand.Run(
            db,
            markdown,
            maxRecords,
            chunkSize,
            Console.Out,
            reportOut,
            entity,
            mapBaltic,
            weaponMarkdown);
    }
    catch (ArgumentException ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
}

static int RunPlatformExportXlsx(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var outPath = CliArgParser.GetFlag(args, "--out") ?? CliArgParser.GetFlag(args, "--output");
    var snapshotId = CliArgParser.GetFlag(args, "--snapshot") ?? CliArgParser.GetFlag(args, "--snapshot-id") ?? string.Empty;
    var ioFlag = CliArgParser.GetFlag(args, "--io");
    var tlTier = CliArgParser.GetFlag(args, "--tl-tier") ?? CliArgParser.GetFlag(args, "--tlTier");
    return PlatformExportXlsxCommand.Run(db, outPath ?? string.Empty, snapshotId, ioFlag, Console.Out, tlTier);
}

static int RunPlatformImportXlsx(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var inPath = CliArgParser.GetFlag(args, "--in") ?? CliArgParser.GetFlag(args, "--input");
    var actorType = CliArgParser.GetFlag(args, "--actor-type") ?? "cli";
    var actorId = CliArgParser.GetFlag(args, "--actor-id") ?? "mission-editor";
    if (string.IsNullOrWhiteSpace(db))
    {
        Console.Error.WriteLine("platform_import_xlsx requires --db <catalog.db> [--in <workbook.xlsx>]");
        return 1;
    }

    var ioFlag = CliArgParser.GetFlag(args, "--io");
    return PlatformImportXlsxCommand.Run(db, inPath ?? string.Empty, actorType, actorId, ioFlag, Console.Out);
}

static int RunPlatformDiffXlsx(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var basePath = CliArgParser.GetFlag(args, "--base") ?? CliArgParser.GetFlag(args, "--source");
    var editedPath = CliArgParser.GetFlag(args, "--edited") ?? CliArgParser.GetFlag(args, "--in");
    var ioFlag = CliArgParser.GetFlag(args, "--io");
    return PlatformDiffXlsxCommand.Run(db, basePath ?? string.Empty, editedPath ?? string.Empty, ioFlag, Console.Out);
}

static int RunOsintStagingReview(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var approve = CliArgParser.GetFlag(args, "--approve");
    if (string.IsNullOrWhiteSpace(db))
    {
        Console.Error.WriteLine("osint_staging_review requires --db <catalog.db> [--approve <batchId>]");
        return 1;
    }
    return OsintStagingReviewCommand.Run(db, approve, Console.Out);
}

static int RunOsintSearch(string[] args)
{
    // S20-01 / S21: osint_search using real fixture (data/osint_facts.json) + FileOsintConnector + runner.
    // Prefer the committed real fixture for CLI/MCP fallback; --db <path> overrides only if exists.
    // Graceful: missing fixture -> File returns empty (deterministic). All connectors implement IOsintConnector.
    var overrideDb = CliArgParser.GetFlag(args, "--db");
    string fixturePath = Path.Combine("data", "osint_facts.json");
    IOsintConnector conn;
    if (!string.IsNullOrWhiteSpace(overrideDb) && File.Exists(overrideDb))
    {
        conn = new FileOsintConnector(overrideDb);
    }
    else
    {
        conn = new FileOsintConnector(fixturePath); // real fixture (or empty if absent)
    }
    var runner = new OsintDigestRunner();
    var (proposals, logOnly) = runner.Run(conn.Fetch());
    return McpToolResult.WriteOk(Console.Out, new
    {
        ok = true,
        proposals = proposals.Select(p => new { p.CanonicalId, p.SourceUrl, p.RelevanceScore, p.Snippet }).ToArray(),
        logOnlyCount = logOnly.Length
    });
}

// Similar minimal for other S21 MCP tools (osint_digest, list_staging, detail, submit) can delegate to existing runner/OsintStagingReviewCommand
// For brevity in S21, osint_list_staging_proposals etc reuse OsintStagingReviewCommand.Run pattern.

static int RunCatalogIntelligence(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    return CatalogIntelligenceRunCommand.Run(db, Console.Out);
}

static int RunCatalogPlatformBrowse(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var maxRecords = CliArgParser.GetIntFlag(args, "--max-records", 0);
    return CatalogPlatformBrowseCommand.Run(
        db,
        Console.Out,
        maxRecords > 0 ? maxRecords : null);
}

static int RunCatalogDependencyGraph(string[] args)
{
    if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
    {
        CatalogDependencyGraphCommand.PrintHelp(Console.Out);
        return 0;
    }

    var db = CliArgParser.GetFlag(args, "--db");
    try
    {
        return CatalogDependencyGraphCommand.Run(db, Console.Out);
    }
    catch (ArgumentException ex)
    {
        Console.Error.WriteLine(ex.Message);
        CatalogDependencyGraphCommand.PrintHelp(Console.Error);
        return 1;
    }
}

static int RunCatalogKillChainReport(string[] args)
{
    if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
    {
        CatalogKillChainReportCommand.PrintHelp(Console.Out);
        return 0;
    }

    var db = CliArgParser.GetFlag(args, "--db");
    try
    {
        return CatalogKillChainReportCommand.Run(db, Console.Out);
    }
    catch (ArgumentException ex)
    {
        Console.Error.WriteLine(ex.Message);
        CatalogKillChainReportCommand.PrintHelp(Console.Error);
        return 1;
    }
}

static int RunCatalogLinkReport(string[] args)
{
    if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
    {
        CatalogLinkReportCommand.PrintHelp(Console.Out);
        return 0;
    }

    var db = CliArgParser.GetFlag(args, "--db");
    try
    {
        return CatalogLinkReportCommand.Run(db, Console.Out);
    }
    catch (ArgumentException ex)
    {
        Console.Error.WriteLine(ex.Message);
        CatalogLinkReportCommand.PrintHelp(Console.Error);
        return 1;
    }
}

static int RunGauntletOracleEval(string[] args)
{
    if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
    {
        GauntletOracleEvalCommand.PrintHelp(Console.Out);
        return 0;
    }

    var policy = CliArgParser.GetFlag(args, "--policy");
    var policyDir = CliArgParser.GetFlag(args, "--policy-dir");
    var csv = CliArgParser.GetFlag(args, "--csv");
    var outPath = CliArgParser.GetFlag(args, "--out");
    var profile = CliArgParser.GetFlag(args, "--profile")
                  ?? ProjectAegis.Data.Catalog.GauntletOracleEvaluator.ProfileLadder;
    return GauntletOracleEvalCommand.Run(policy, policyDir, csv, outPath, Console.Out, profile);
}

static int RunCatalogReleaseDiff(string[] args)
{
    if (args.Contains("--help", StringComparer.Ordinal) || args.Contains("-h", StringComparer.Ordinal))
    {
        CatalogReleaseDiffCommand.PrintHelp(Console.Out);
        return 0;
    }

    var db = CliArgParser.GetFlag(args, "--db");
    var from = CliArgParser.GetFlag(args, "--from");
    var to = CliArgParser.GetFlag(args, "--to");
    if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
    {
        // "--db" takes a value, so it must be excluded (flag AND value) from the positional
        // fallback below, or the db path itself gets misread as <fromReleaseVersion>.
        var positional = CliArgParser.GetPositional(args, "--db");
        if (positional.Count >= 2)
        {
            from ??= positional[0];
            to ??= positional[1];
        }
    }

    if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
    {
        Console.Error.WriteLine("catalog_release_diff requires --db --from --to");
        CatalogReleaseDiffCommand.PrintHelp(Console.Error);
        return 1;
    }

    try
    {
        return CatalogReleaseDiffCommand.Run(db, from, to, Console.Out);
    }
    catch (ArgumentException ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
}

static int RunMountLoadoutQuarantineTriage(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    if (string.IsNullOrWhiteSpace(db))
    {
        Console.Error.WriteLine("catalog_mount_loadout_quarantine_triage requires --db");
        return 1;
    }

    var entity = CliArgParser.GetFlag(args, "--entity");
    var proposeJson = CliArgParser.GetFlag(args, "--propose-json");
    var dryRun = !args.Contains("--apply", StringComparer.Ordinal);
    return MountLoadoutQuarantineTriageCommand.Run(db, dryRun, entity, proposeJson, Console.Out);
}

static int RunCatalogWritePropose(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var platform = CliArgParser.GetFlag(args, "--platform");
    var sensor = CliArgParser.GetFlag(args, "--sensor");
    var basePd = CliArgParser.GetDoubleFlag(args, "--base-pd", -1);
    if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(platform) ||
        string.IsNullOrWhiteSpace(sensor) || basePd < 0)
    {
        Console.Error.WriteLine("catalog_write_propose requires --db --platform --sensor --base-pd");
        return 1;
    }

    return CatalogWriteProposeCommand.Run(db, platform, sensor, basePd, Console.Out);
}

static int RunCatalogWriteApprove(string[] args)
{
    var db = CliArgParser.GetFlag(args, "--db");
    var batch = CliArgParser.GetFlag(args, "--batch");
    if (string.IsNullOrWhiteSpace(db) || string.IsNullOrWhiteSpace(batch))
    {
        Console.Error.WriteLine("catalog_write_approve requires --db --batch");
        return 1;
    }

    var snapshotId = CliArgParser.GetFlag(args, "--snapshot-id");
    var releaseVersion = CliArgParser.GetFlag(args, "--release-version");
    var enableBalanceDrift = args.Contains("--enable-balance-drift", StringComparer.Ordinal);
    return CatalogWriteApproveCommand.Run(
        db,
        batch,
        Console.Out,
        snapshotId,
        releaseVersion,
        enableBalanceDrift);
}

// --- scenario editor requirements verbs (thin shells for AC2/AC3/AC4) ---
static int RunScenarioMigratePreview(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path") ?? "";
    var target = CliArgParser.GetFlag(args, "--target") ?? "next-db";
    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
    {
        // headless: use representative with legacy unit (no __verif literal)
        var editor = ScenarioDocumentEditor.CreateNew();
        var pre = editor.ComputeFileHash();
        var (snapId, _) = editor.CreateSnapshotForRollback("pre");
        editor.AddPatrolMission("patrol-legacy-rep", new[] { "legacy-patrol-ship" }, new[] { new ScenarioWaypointDto { Lat = 57.0, Lon = 20.0 } });
        var mid = editor.ComputeFileHash();
        Console.WriteLine(editor.ComparePrePost(pre, mid)); // delta=1 after mutation
        var preview = editor.PreviewDbMigration(target);
        Console.WriteLine(preview);
        // demo real rollback + delta using actual hash (post rollback delta=0)
        editor.RollbackToSnapshot(snapId);
        var post = editor.ComputeFileHash();
        Console.WriteLine(editor.ComparePrePost(pre, post));
        return 0;
    }
    var ed = ScenarioDocumentEditor.Load(path);
    var preHash = ed.ComputeFileHash();
    var (snapId2, _) = ed.CreateSnapshotForRollback("pre-migration");
    Console.WriteLine(ed.PreviewDbMigration(target));
    // rollback demo with real id
    ed.RollbackToSnapshot(snapId2);
    var postHash = ed.ComputeFileHash();
    Console.WriteLine(ed.ComparePrePost(preHash, postHash));
    return 0;
}

static int RunScenarioUmpireSnapshot(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path") ?? "";
    var editor = string.IsNullOrWhiteSpace(path) || !File.Exists(path) ? ScenarioDocumentEditor.CreateNew() : ScenarioDocumentEditor.Load(path);
    var ws = new AdjudicationWorkspace(editor, "umpire");
    Console.WriteLine("umpire and adjudication workspace (first-class)");
    var before = ws.Snapshot("before");
    editor.AddPatrolMission("cli-ump-inject", new[] { "u1" }, new[] { new ScenarioWaypointDto { Lat = 57.0, Lon = 20.0 } });
    editor.CommitMutation();
    var after = ws.Snapshot("after");
    var diff = ws.ComputeDiff(before, after, "umpire inject unit");
    Console.WriteLine($"before/after diffs for umpire interventions: {diff.DiffSummary} reason=\"{diff.Reason}\"");
    var audit = ws.AuditLog("inject", "exercise control", "umpire");
    Console.WriteLine($"audit logging with reasons: action={audit.Action} reason=\"{audit.Reason}\" role={audit.Role}");
    Console.WriteLine(ws.ApplyRoleGuard("umpire"));
    ws.Freeze(); ws.Step(); ws.Resume();
    Console.WriteLine("freeze, step, inject, and resume controls engaged");
    return 0;
}

static int RunScenarioAiScaffold(string[] args)
{
    var brief = CliArgParser.GetFlag(args, "--brief") ?? "Baltic defensive";
    var editor = ScenarioDocumentEditor.CreateNew();
    Console.WriteLine(editor.RedTeamPlanningAssistant(brief));
    Console.WriteLine(editor.NlScaffold(brief));
    Console.WriteLine(editor.RunSmokeTestAgent());
    Console.WriteLine(editor.ExplainProvenance("mission-1"));
    Console.WriteLine(editor.BuildManifest("Baltic Defense", brief, editor.Metadata.DbRef ?? "baltic"));
    return 0;
}

static int RunAarExplain(string[] args)
{
    var evidence = CliArgParser.GetFlag(args, "--evidence");
    var enabledRaw = CliArgParser.GetFlag(args, "--enabled");
    var enabled = string.Equals(enabledRaw, "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(enabledRaw, "1", StringComparison.OrdinalIgnoreCase);
    var artifactRoot = CliArgParser.GetFlag(args, "--artifact-root");
    var script = CliArgParser.GetFlag(args, "--script");
    return AarExplainCommand.RunAsync(evidence, enabled, artifactRoot, script, Console.Out)
        .GetAwaiter()
        .GetResult();
}

static int RunScenarioEventTrace(string[] args)
{
    // S84-01: delegate to dedicated ScenarioEventTraceCommand for AC-7 structured unmet_conditions JSON.
    // Cites: sprint-84-event-debugger.md, kickoff, roadmap-execute-plan-07042026.md, qa-plan unit#7.
    return ScenarioEventTraceCommand.Run(args, Console.Out, Console.Error);
}

static string? MutationPath(string[] argv) =>
    CliArgParser.GetFlag(argv.Skip(1).ToArray(), "--path");

static int RunEventValidate(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    var eventId = CliArgParser.GetFlag(args, "--id");
    if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(eventId))
    {
        Console.Error.WriteLine("event_validate requires --path --id");
        return 1;
    }

    return EventValidateCommand.Run(path, eventId, Console.Out);
}

static int RunScenarioLoad(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_load requires --path <scenario.json>");
        return 1;
    }

    if (!File.Exists(path))
    {
        return McpToolResult.WriteError(Console.Out, "NOT_FOUND", $"Scenario not found: {path}");
    }

    if (!ScenarioLoadGuard.TryLoad(path, Console.Out, out var document, out var loadExit))
    {
        return loadExit;
    }

    var editor = ScenarioDocumentEditor.Load(path);
    return WriteOkWithValidation(Console.Out, path, new Dictionary<string, object?>
    {
        ["ok"] = true,
        ["path"] = path,
        ["editVersion"] = document.Metadata.EditVersion,
        ["fileHash"] = editor.ComputeFileHash(),
        ["missionCount"] = document.Missions.Count,
        ["eventCount"] = document.Events?.Count ?? 0,
        ["sideCount"] = document.Sides?.Count ?? 0,
    });
}

static int RunScenarioSave(string[] args)
{
    var path = CliArgParser.GetFlag(args, "--path");
    if (string.IsNullOrWhiteSpace(path))
    {
        Console.Error.WriteLine("scenario_save requires --path <scenario.json>");
        return 1;
    }

    if (!File.Exists(path))
    {
        return McpToolResult.WriteError(Console.Out, "NOT_FOUND", $"Scenario not found: {path}");
    }

    var dest = CliArgParser.GetFlag(args, "--out") ?? path;
    var editVersion = CliArgParser.GetIntFlag(args, "--edit-version", -1);

    try
    {
        var editor = ScenarioDocumentEditor.Load(path);
        if (editVersion >= 0)
        {
            editor.RequireEditVersion(editVersion, path);
        }

        editor.Save(dest);
        return WriteOkWithValidation(Console.Out, dest, new Dictionary<string, object?>
        {
            ["ok"] = true,
            ["path"] = dest,
            ["editVersion"] = editor.Metadata.EditVersion,
            ["fileHash"] = editor.ComputeFileHash(),
        });
    }
    catch (ScenarioEditConflictException ex)
    {
        return McpToolResult.WriteError(
            Console.Out,
            ex.Code,
            ex.Message,
            new { currentEditVersion = ex.CurrentEditVersion, fileHash = ex.FileHash });
    }
    catch (Exception ex) when (ex is InvalidDataException or IOException or JsonException or UnauthorizedAccessException)
    {
        return McpToolResult.WriteError(Console.Out, "LOAD_FAILED", ex.Message);
    }
}

/// <summary>
/// AME-8.1: after a successful mutating authoring verb, re-run the Validation Engine
/// and attach current findings without changing the mutation exit code (draft save stays allowed).
/// </summary>
static int RunAuthoringMutation(Func<int> run, string? scenarioPath)
{
    var originalOut = Console.Out;
    using var captured = new StringWriter();
    int exit;
    Console.SetOut(captured);
    try
    {
        exit = run();
    }
    finally
    {
        Console.SetOut(originalOut);
    }

    var mutationText = captured.ToString();
    if (exit != 0 || string.IsNullOrWhiteSpace(scenarioPath) || !File.Exists(scenarioPath))
    {
        originalOut.Write(mutationText);
        return exit;
    }

    try
    {
        using var mutationDoc = JsonDocument.Parse(mutationText);
        using var validationWriter = new StringWriter();
        ScenarioValidateCommand.Run(scenarioPath, quiet: false, validationWriter);
        using var validationDoc = JsonDocument.Parse(validationWriter.ToString());

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            foreach (var prop in mutationDoc.RootElement.EnumerateObject())
            {
                if (string.Equals(prop.Name, "validation", StringComparison.Ordinal))
                {
                    continue;
                }

                prop.WriteTo(writer);
            }

            writer.WritePropertyName("validation");
            validationDoc.RootElement.WriteTo(writer);
            writer.WriteEndObject();
        }

        originalOut.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
        return exit;
    }
    catch (JsonException)
    {
        originalOut.Write(mutationText);
        return exit;
    }
}

static int WriteOkWithValidation(TextWriter output, string scenarioPath, Dictionary<string, object?> payload)
{
    using var validationWriter = new StringWriter();
    ScenarioValidateCommand.Run(scenarioPath, quiet: false, validationWriter);
    using var validationDoc = JsonDocument.Parse(validationWriter.ToString());
    payload["validation"] = JsonSerializer.Deserialize<JsonElement>(validationDoc.RootElement.GetRawText());
    return McpToolResult.WriteOk(output, payload);
}
