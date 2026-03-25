namespace MetrumCopilotChartSkill.Options;

public sealed class SkillManifestOptions
{
    public string Name { get; set; } = "MetrumCopilotChartSkill";
    public string Description { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string PluginPath { get; set; } = "/manifest/plugin.json";
    public string OpenApiPath { get; set; } = "/manifest/openapi.json";
}
