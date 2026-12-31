using System.Text.Json;
using System.Text.Json.Nodes;

namespace Amiki.Domain.Assistant;

/// <summary>
/// One item being added, edited or removed. An edit only holds the fields that change, so anything
/// you did to the item since she suggested it stays.
/// </summary>
/// <param name="Values">The new item, or an edit's changed fields; null to remove it.</param>
public sealed record EntityChange(EntityKind Kind, Guid Id, JsonObject? Values, bool IsNew = false)
{
    private static readonly JsonSerializerOptions Json = AmikiJson.Create();

    public static EntityChange Add<T>(EntityKind kind, T item) where T : class, IEntity
    {
        var values = ToJson(item);
        // The device fills these in when you say yes; the server's clock isn't on your time.
        values.Remove("createdAt");
        values.Remove("updatedAt");
        return new(kind, item.Id, values, IsNew: true);
    }

    /// <summary>Null when nothing is different.</summary>
    public static EntityChange? Edit<T>(EntityKind kind, T before, T after) where T : class, IEntity
    {
        var (old, changed) = (ToJson(before), ToJson(after));
        foreach (var same in old.Where(p => JsonNode.DeepEquals(p.Value, changed[p.Key])).Select(p => p.Key).ToList()) changed.Remove(same);
        return changed.Count == 0 ? null : new(kind, before.Id, changed);
    }

    public static EntityChange Remove(EntityKind kind, Guid id) => new(kind, id, null);

    /// <summary>The item with this change made to it. <paramref name="current"/> itself isn't touched.</summary>
    public T ApplyTo<T>(T? current) where T : class, IEntity
    {
        var json = current is null ? [] : ToJson(current);
        foreach (var (name, value) in Values!) json[name] = value?.DeepClone();
        return json.Deserialize<T>(Json)!;
    }

    private static JsonObject ToJson<T>(T item) => JsonSerializer.SerializeToNode(item, Json)!.AsObject();
}
