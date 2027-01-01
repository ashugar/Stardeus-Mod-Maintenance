using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Text;

internal static partial class Program
{
    private static void TestSourceLink(Action<bool> check, Action<Action> reject)
    {
        static bool Sample(string json, int copies = 1, int parent = 1)
        {
            var metadata = new MetadataBuilder();
            for (int i = 0; i < copies; i++)
                metadata.AddCustomDebugInformation(MetadataTokens.EntityHandle(parent),
                    metadata.GetOrAddGuid(new Guid("cc110556-a091-4d38-9fec-25ab9a351a6a")),
                    metadata.GetOrAddBlob(Encoding.UTF8.GetBytes(json)));
            int[] counts = new int[MetadataTokens.TableCount];
            counts[0] = 1;
            var image = new BlobBuilder();
            new PortablePdbBuilder(metadata, ImmutableArray.CreateRange(counts), default).Serialize(image);
            using var provider = MetadataReaderProvider.FromPortablePdbImage(image.ToImmutableArray());
            return InspectSourceLink(provider.GetMetadataReader());
        }

        const string clean = """{"documents":{"/_/*":"https://example.invalid/project/*"}}""";
        const string local = @"\u0051\u003a\u005cUsers\u005cfixture\u005c*";
        check(!Sample(clean));
        check(!Sample(clean, 0));
        check(Sample(clean.Replace("/_/*", local)));
        check(Sample(clean.Replace("https://example.invalid/project/*", local)));
        reject(() => Sample(clean, 2));
        reject(() => Sample(clean, parent: 2));
        reject(() => Sample("{"));
        reject(() => Sample("""{"documents":[]}"""));
        reject(() => Sample("""{"documents":{"a":1}}"""));
        reject(() => Sample("""{"documents":{"a":"x","\u0061":"y"}}"""));
        reject(() => Sample("""{"documents":{},"documents":{}}"""));
        string secret = @"\u0067hp_" + new string('x', 36);
        reject(() => Sample(clean.Replace("/_/*", secret)));
        reject(() => Sample(clean.Replace("/_/*", local).Replace("project", secret)));

        Dictionary<string, GitCommit> history = new()
        {
            ["old"] = new("legacy", []),
            [SourceLinkLegacyBaseline] = new("baseline", ["old"]),
            ["side"] = new("intermediate", ["old"]),
            ["merge"] = new("clean", [SourceLinkLegacyBaseline, "side"])
        };
        var strict = GetRequiredRoots(history, [], ["merge"], SourceLinkLegacyBaseline);
        check(strict.SetEquals(["clean", "intermediate"]));
        check(GetRequiredRoots(history, new() { ["tag"] = "old" }, ["tag", "merge"], SourceLinkLegacyBaseline)
            .SetEquals(["legacy", "clean", "intermediate"]));
        history["side"] = new("legacy", ["old"]);
        check(GetRequiredRoots(history, [], ["merge"], SourceLinkLegacyBaseline).Contains("legacy"));
        check(GetRequiredRoots(history, [], ["merge"], "missing").Contains("baseline"));
    }
}
