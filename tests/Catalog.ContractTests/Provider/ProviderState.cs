using System.Text.Json;

namespace eShop.Catalog.ContractTests.Provider;

/// <summary>
/// Pact may send provider-state params as numbers or strings; bind loosely via <see cref="JsonElement"/>.
/// </summary>
internal sealed class ProviderState
{
    public string? State { get; init; }

    public string? Action { get; init; }

    public Dictionary<string, JsonElement>? Params { get; init; }

    public string? GetParam(string key)
    {
        if (Params is null || !Params.TryGetValue(key, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.ToString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => null,
            _ => value.ToString()
        };
    }
}
