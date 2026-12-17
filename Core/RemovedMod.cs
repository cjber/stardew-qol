using Newtonsoft.Json;

namespace StardewQol.Core;

/// <summary>One mod folder held in the removed folder.</summary>
public sealed class RemovedMod
{
    public string FolderName { get; set; } = "";
    public string Name { get; set; } = "";
    public string? UniqueId { get; set; }
    public string? VersionText { get; set; }
    public string RelativePath { get; set; } = "";
    public string? Kind { get; set; }
    public string? Reason { get; set; }

    [JsonIgnore]
    public string Label => string.IsNullOrEmpty(this.VersionText) ? this.Name : $"{this.Name} {this.VersionText}";
}
