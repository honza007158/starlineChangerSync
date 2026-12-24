using System.Text.Json.Serialization;

namespace starlineChangerBackend.Models;

public sealed class SyncEntry
{
    [JsonPropertyName("finish_id")]
    public int FinishId { get; set; }

    [JsonPropertyName("owner_id")]
    public string OwnerId { get; set; } = string.Empty;

    [JsonPropertyName("def_index")]
    public int DefIndex { get; set; }

    [JsonPropertyName("updated_at")]
    public double UpdatedAt { get; set; }
}

public sealed class SyncPushRequest
{
    [JsonPropertyName("room")]
    public string Room { get; set; } = "default";

    [JsonPropertyName("client_id")]
    public string ClientId { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public long Version { get; set; }

    [JsonPropertyName("entries")]
    public Dictionary<string, SyncEntry>? Entries { get; set; } = new();
}

public sealed class SyncPullResponse
{
    [JsonPropertyName("version")]
    public long Version { get; set; }

    [JsonPropertyName("entries")]
    public Dictionary<string, SyncEntry> Entries { get; set; } = new();
}

public sealed class SyncPushResponse
{
    [JsonPropertyName("version")]
    public long Version { get; set; }
}
