using System.Text.Json.Nodes;

namespace ScenarioValidation.Api.Services;

public sealed record ValidationIssue(string Path, string Message);
public sealed record ValidationResponse(bool IsValid, IReadOnlyList<ValidationIssue> Errors, IReadOnlyList<ValidationIssue> Warnings);

public sealed class ScenarioValidator
{
    public ValidationResponse Validate(JsonNode scenario)
    {
        var errors = new List<ValidationIssue>();
        var warnings = new List<ValidationIssue>();
        var root = scenario as JsonObject;

        if (root is null)
        {
            return new(false, [new("$", "Scenario must be a JSON object.")], []);
        }

        if (root["schemaVersion"]?.GetValue<string>() != "0.1.0")
            errors.Add(new("schemaVersion", "Only schema version 0.1.0 is supported."));

        var scenarioInfo = root["scenario"] as JsonObject;
        var startStateId = RequireString(scenarioInfo, "startStateId", "scenario", errors);
        RequireString(scenarioInfo, "id", "scenario", errors);
        RequireString(scenarioInfo, "version", "scenario", errors);
        RequireString(scenarioInfo, "status", "scenario", errors);

        var measurementIds = CollectIds(root["measurements"] as JsonArray, "measurements", errors);
        var states = root["states"] as JsonArray;
        if (states is null || states.Count == 0)
        {
            errors.Add(new("states", "At least one state is required."));
            return new(false, errors, warnings);
        }

        var stateIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (state, index) in states.Select((node, index) => (node as JsonObject, index)))
        {
            var path = $"states[{index}]";
            if (state is null)
            {
                errors.Add(new(path, "State must be an object."));
                continue;
            }

            var stateId = RequireString(state, "id", path, errors);
            if (stateId is not null && !stateIds.Add(stateId))
                errors.Add(new($"{path}.id", $"Duplicate state id '{stateId}'."));

            var type = RequireString(state, "type", path, errors);
            if (type is not null && type is not ("interaction" or "end"))
                errors.Add(new($"{path}.type", "State type must be interaction or end."));

            if (type != "end") ValidateInteraction(state["interaction"] as JsonObject, path, errors);
            ValidateEvaluation(state["evaluation"] as JsonObject, measurementIds, path, errors);
        }

        if (startStateId is not null && !stateIds.Contains(startStateId))
            errors.Add(new("scenario.startStateId", $"Start state '{startStateId}' does not exist."));

        ValidateTransitions(
            root["transitions"] as JsonArray,
            stateIds,
            startStateId,
            errors,
            warnings);
        return new(errors.Count == 0, errors, warnings);
    }

    private static void ValidateInteraction(JsonObject? interaction, string statePath, List<ValidationIssue> errors)
    {
        if (interaction is null)
        {
            errors.Add(new($"{statePath}.interaction", "Interaction configuration is required."));
            return;
        }

        var mode = RequireString(interaction, "mode", $"{statePath}.interaction", errors);
        RequireString(interaction, "prompt", $"{statePath}.interaction", errors);
        if (mode is not ("free_text" or "single_choice" or "multi_choice"))
            errors.Add(new($"{statePath}.interaction.mode", "Mode must be free_text, single_choice or multi_choice."));

        if (mode is "single_choice" or "multi_choice")
        {
            if (interaction["options"] is not JsonArray { Count: >= 2 })
                errors.Add(new($"{statePath}.interaction.options", "Choice modes require at least two options."));
        }
    }

    private static void ValidateEvaluation(JsonObject? evaluation, HashSet<string> measurementIds, string statePath, List<ValidationIssue> errors)
    {
        if (evaluation is null)
        {
            errors.Add(new($"{statePath}.evaluation", "Evaluation configuration is required."));
            return;
        }

        if (evaluation["measurements"] is not JsonArray measures || measures.Count == 0)
        {
            errors.Add(new($"{statePath}.evaluation.measurements", "At least one measurement is required."));
            return;
        }

        var totalWeight = 0;
        foreach (var (measure, index) in measures.Select((node, index) => (node as JsonObject, index)))
        {
            var path = $"{statePath}.evaluation.measurements[{index}]";
            var id = RequireString(measure, "measurementId", path, errors);
            if (id is not null && !measurementIds.Contains(id)) errors.Add(new($"{path}.measurementId", $"Unknown measurement '{id}'."));
            if (measure?["weight"]?.GetValue<int?>() is not int weight || weight is < 0 or > 100)
                errors.Add(new($"{path}.weight", "Weight must be an integer from 0 to 100."));
            else totalWeight += weight;
        }
        if (totalWeight != 100) errors.Add(new($"{statePath}.evaluation.measurements", "Measurement weights must total 100."));

        if (evaluation["criticalRules"] is not null)
        {
            if (evaluation["criticalRules"] is not JsonArray criticalRules)
            {
                errors.Add(new($"{statePath}.evaluation.criticalRules", "Critical rules must be an array."));
                return;
            }

            var ruleIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (rule, index) in criticalRules.Select((node, index) => (node as JsonObject, index)))
            {
                var path = $"{statePath}.evaluation.criticalRules[{index}]";
                var id = RequireString(rule, "id", path, errors);
                RequireString(rule, "description", path, errors);
                if (id is not null && !ruleIds.Add(id))
                    errors.Add(new($"{path}.id", $"Duplicate critical-rule id '{id}'."));
            }
        }
    }

    private static void ValidateTransitions(
        JsonArray? transitions,
        HashSet<string> stateIds,
        string? startStateId,
        List<ValidationIssue> errors,
        List<ValidationIssue> warnings)
    {
        if (transitions is null || transitions.Count == 0)
        {
            errors.Add(new("transitions", "At least one transition is required."));
            return;
        }
        foreach (var (transition, index) in transitions.Select((node, index) => (node as JsonObject, index)))
        {
            var path = $"transitions[{index}]";
            var from = RequireString(transition, "fromStateId", path, errors);
            var to = RequireString(transition, "toStateId", path, errors);
            if (from is not null && !stateIds.Contains(from)) errors.Add(new($"{path}.fromStateId", $"Unknown state '{from}'."));
            if (to is not null && to != "END" && !stateIds.Contains(to)) errors.Add(new($"{path}.toStateId", $"Unknown state '{to}'."));
            if (transition?["condition"] is not JsonObject condition || RequireString(condition, "type", $"{path}.condition", errors) is null)
                errors.Add(new($"{path}.condition", "A transition condition is required."));
        }
        var destinations = transitions.OfType<JsonObject>().Select(t => t["toStateId"]?.GetValue<string>()).Where(x => x is not null).ToHashSet();
        foreach (var id in stateIds.Where(id => !destinations.Contains(id) && id != startStateId))
            warnings.Add(new($"transitions.incoming.{id}", $"State '{id}' has no incoming transition."));
    }

    private static HashSet<string> CollectIds(JsonArray? values, string path, List<ValidationIssue> errors)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (values is null || values.Count == 0) { errors.Add(new(path, "At least one item is required.")); return ids; }
        foreach (var (value, index) in values.Select((node, index) => (node as JsonObject, index)))
        {
            var id = RequireString(value, "id", $"{path}[{index}]", errors);
            if (id is not null && !ids.Add(id)) errors.Add(new($"{path}[{index}].id", $"Duplicate id '{id}'."));
        }
        return ids;
    }

    private static string? RequireString(JsonObject? obj, string property, string path, List<ValidationIssue> errors)
    {
        if (obj?[property]?.GetValue<string>() is not string value || string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new($"{path}.{property}", "A non-empty string is required."));
            return null;
        }
        return value;
    }
}
