using System.Collections.Concurrent;
using starlineChangerBackend.Models;

namespace starlineChangerBackend.Services;

public sealed class RoomStore
{
    private readonly ConcurrentDictionary<string, RoomState> _rooms = new(StringComparer.Ordinal);

    private sealed class StoredEntry(SyncEntry entry, long entryVersion)
    {
        public SyncEntry Entry { get; set; } = entry;
        public long EntryVersion { get; set; } = entryVersion;
    }

    private sealed class RoomState
    {
        public object SyncRoot { get; } = new();
        public long Version { get; set; }
        public Dictionary<string, StoredEntry> Entries { get; } = new(StringComparer.Ordinal);
        public DateTime LastActivityUtc { get; set; } = DateTime.UtcNow;
    }

    private static string NormalizeRoom(string? room) =>
        string.IsNullOrWhiteSpace(room) ? "default" : room.Trim();

    private static bool IsInvalidKey(string? key) =>
        string.IsNullOrWhiteSpace(key) || key is "0" or "0:0";

    public long Upsert(SyncPushRequest req)
    {
        var roomName = NormalizeRoom(req.Room);
        var room = _rooms.GetOrAdd(roomName, static _ => new RoomState());

        lock (room.SyncRoot)
        {
            room.LastActivityUtc = DateTime.UtcNow;

            if (req.Entries is null)
            {
                return room.Version;
            }

            foreach (var (key, incoming) in req.Entries)
            {
                if (incoming is null || IsInvalidKey(key))
                {
                    continue;
                }

                if (room.Entries.TryGetValue(key, out var existing))
                {
                    if (!string.Equals(existing.Entry.OwnerId, incoming.OwnerId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    room.Version++;
                    existing.Entry = incoming;
                    existing.EntryVersion = room.Version;
                }
                else
                {
                    room.Version++;
                    room.Entries[key] = new StoredEntry(incoming, room.Version);
                }
            }

            return room.Version;
        }
    }

    public SyncPullResponse GetSince(string? room, long sinceVersion)
    {
        var roomName = NormalizeRoom(room);
        if (!_rooms.TryGetValue(roomName, out var state))
        {
            return new SyncPullResponse();
        }

        lock (state.SyncRoot)
        {
            state.LastActivityUtc = DateTime.UtcNow;

            var entries = new Dictionary<string, SyncEntry>(StringComparer.Ordinal);
            var sendAll = sinceVersion <= 0 || sinceVersion > state.Version;

            foreach (var (key, stored) in state.Entries)
            {
                if (sendAll || stored.EntryVersion > sinceVersion)
                {
                    entries[key] = stored.Entry;
                }
            }

            return new SyncPullResponse
            {
                Version = state.Version,
                Entries = entries
            };
        }
    }

    public int RemoveIdleRooms(TimeSpan maxIdle)
    {
        var cutoff = DateTime.UtcNow - maxIdle;
        var removed = 0;

        foreach (var pair in _rooms)
        {
            bool shouldRemove;
            lock (pair.Value.SyncRoot)
            {
                shouldRemove = pair.Value.LastActivityUtc < cutoff;
            }

            if (shouldRemove && _rooms.TryRemove(pair))
            {
                removed++;
            }
        }

        return removed;
    }
}
