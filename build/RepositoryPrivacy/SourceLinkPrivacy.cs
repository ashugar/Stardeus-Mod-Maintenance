using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Text.Json;

internal static partial class Program
{
    private const string SourceLinkLegacyBaseline = "6e23e872f7e0a43fe815557a7bb147d12f4318e6";
    private const string SourceLinkPathCategory = "pe-source-link-machine-path";
    private static readonly Guid SourceLinkId = new("cc110556-a091-4d38-9fec-25ab9a351a6a");

    private static bool InspectSourceLink(MetadataReader pdb)
    {
        bool seen = false, path = false;
        foreach (CustomDebugInformationHandle handle in pdb.CustomDebugInformation)
        {
            CustomDebugInformation info = pdb.GetCustomDebugInformation(handle);
            if (pdb.GetGuid(info.Kind) != SourceLinkId) continue;
            if (seen || MetadataTokens.GetToken(info.Parent) != 1 || info.Value.IsNil)
                throw new GuardFailure("invalid-source-link");
            seen = true;
            path = InspectSourceLinkJson(pdb.GetBlobBytes(info.Value));
        }
        return path;
    }

    private static bool InspectSourceLinkJson(byte[] bytes)
    {
        bool path = false;
        void Inspect(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new GuardFailure("invalid-source-link");
            if (HighConfidenceSecret.IsMatch(text)) throw new GuardFailure("source-link-secret");
            path |= ContainsMachinePath(text);
        }
        try
        {
            using JsonDocument json = JsonDocument.Parse(bytes);
            JsonElement root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1 ||
                !root.TryGetProperty("documents", out JsonElement documents) || documents.ValueKind != JsonValueKind.Object)
                throw new GuardFailure("invalid-source-link");
            HashSet<string> keys = new(StringComparer.Ordinal);
            foreach (JsonProperty mapping in documents.EnumerateObject())
            {
                if (!keys.Add(mapping.Name) || mapping.Value.ValueKind != JsonValueKind.String)
                    throw new GuardFailure("invalid-source-link");
                Inspect(mapping.Name);
                Inspect(mapping.Value.GetString()!);
            }
            return path;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        { throw new GuardFailure("invalid-source-link"); }
    }
}
