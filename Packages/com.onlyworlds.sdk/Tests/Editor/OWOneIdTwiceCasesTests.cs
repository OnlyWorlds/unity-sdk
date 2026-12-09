using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The folder writer's one-id-twice cases: one element id handed to the writer more than once. Twice in one type,
    /// the writer writes one file for that id, from the last body handed in, and refuses nothing (folder spec §4); the
    /// file names are made after that, among the bodies left (§3.2). Under two or more types, the writer writes no file
    /// for that id and names it: the batch is refused, nothing written. Each case's bodies are handed to <see cref="OWFolderWriter.Write"/> in
    /// one batch in the order listed, since the order decides the answer, and served to the API export in that order.
    /// </summary>
    /// <remarks>
    /// The cases are a copy of schema-dist's <c>codegen/fixtures/folder-writer/one-id-twice.cases.json</c>, written for
    /// serial 156 and not yet in the vendored tree: <c>Fixtures/one-id-twice/one-id-twice.cases.json</c>, sha256
    /// <c>3d1b6af84ca0314dedf217a0ef70126f1310789248967ee263c26529eaff4f98</c>. The serial's repin reads it with
    /// <see cref="TestPackage.DistFile"/>, holds it to the MANIFEST and drops the copy.
    /// </remarks>
    public class OWOneIdTwiceCasesTests
    {
        private const string Sha256 = "3d1b6af84ca0314dedf217a0ef70126f1310789248967ee263c26529eaff4f98";
        private const int RefusedCount = 3;
        private const int WrittenCount = 5;

        private string _parent;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-one-id-twice-cases-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (_parent != null && Directory.Exists(_parent)) Directory.Delete(_parent, recursive: true);
        }

        private static string FixturePath
        {
            get
            {
                var root = TestPackage.Root();
                Assert.IsNotNull(root, "the package's own path is how the cases are found");
                var path = Path.Combine(root, "Tests", "Editor", "Fixtures", "one-id-twice", "one-id-twice.cases.json");
                Assert.IsTrue(File.Exists(path), path);
                return path;
            }
        }

        private static JObject Doc() => OWJson.ParseObject(File.ReadAllText(FixturePath));

        private static List<JObject> Bodies(JObject c)
            => c["elements"].Cast<JObject>()
                .Select(e => new JObject { ["id"] = (string)e["id"], ["type"] = (string)e["type"], ["name"] = (string)e["name"] })
                .ToList();

        /// <summary>
        /// Every file under a folder, relative to it, in code point order, each element file followed by the id and
        /// name it holds (<c>world/elements/character/bob--dup1.json=dup1 Bob</c>).
        /// </summary>
        private static List<string> Files(string root)
            => Directory.Exists(root)
                ? Directory.GetFiles(root, "*", SearchOption.AllDirectories)
                    .Select(f => f.Substring(root.Length + 1).Replace('\\', '/'))
                    .OrderBy(f => f, OWCodePointComparer.Instance)
                    .Select(f =>
                    {
                        if (!f.Contains("/elements/")) return f;
                        var body = JObject.Parse(File.ReadAllText(Path.Combine(root, f)));
                        return $"{f}={(string)body["id"]} {(string)body["name"]}";
                    })
                    .ToList()
                : new List<string>();

        /// <summary>
        /// The files a case wants, under <c>world/</c>: each path holds the last body of the one id whose last name
        /// gives its slug and whose id (or its tail) ends its stem.
        /// </summary>
        private static List<string> Wanted(JObject c)
        {
            var last = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var e in c["elements"]) last[(string)e["id"]] = (string)e["name"];
            return c["paths"].Select(p =>
            {
                var path = (string)p;
                var stem = Path.GetFileNameWithoutExtension(path);
                var holds = last.Where(pair =>
                {
                    var tail = pair.Key.Length > 8 ? pair.Key.Substring(pair.Key.Length - 8) : pair.Key;
                    var slug = OWFolderWriter.Slugify(pair.Value);
                    return stem == slug + "--" + pair.Key || stem == slug + "--" + tail;
                }).Select(pair => $"{pair.Key} {pair.Value}").SingleOrDefault();
                return $"world/{path}={holds}";
            }).ToList();
        }

        private List<string> Write(JObject c, int number, out OWFolderFormatException refused)
        {
            var parent = Path.Combine(_parent, "write-" + number.ToString("00"));
            Directory.CreateDirectory(parent);
            refused = null;
            try
            {
                OWFolderWriter.Write(Path.Combine(parent, "world"), Bodies(c));
            }
            catch (OWFolderFormatException e)
            {
                refused = e;
            }

            return Files(parent);
        }

        private async Task<(OWFolderFormatException Refused, List<string> Files)> Export(JObject c, int number)
        {
            var parent = Path.Combine(_parent, "export-" + number.ToString("00"));
            Directory.CreateDirectory(parent);
            var transport = new RouteTransport { World = "{\"id\":\"w-1\",\"name\":\"W\"}" };
            foreach (var group in Bodies(c).GroupBy(b => (string)b["type"]))
            {
                transport.Type(group.Key, "{\"data\":[" + string.Join(",", group.Select(b => b.ToString(Formatting.None)))
                                          + "],\"has_more\":false,\"next_cursor\":null}");
            }

            var client = new OWClient(new OWClientConfig
            {
                ApiKey = "ow_w_s3cr3tkeyvalue", ApiPin = "4242", Transport = transport, BaseUrl = "https://example.test/api/v2",
            });
            OWFolderFormatException refused = null;
            try
            {
                await OWFolderExport.ExportAsync(client, Path.Combine(parent, "world"), new OWFolderExportOptions { IncludeMedia = false });
            }
            catch (OWFolderFormatException e)
            {
                refused = e;
            }

            return (refused, Files(parent));
        }

        private static string Label(JObject c)
            => string.Join(" / ", c["elements"].Cast<JObject>()
                .Select(e => $"{(string)e["type"]} {JsonConvert.ToString((string)e["id"])} name \"{(string)e["name"]}\""));

        [Test]
        public void TheCasesFile_IsTheCopyNamed()
        {
            Assert.AreEqual(Sha256, TestPackage.Sha256Of(FixturePath),
                "the cases are not the copy this test names (a checkout's line endings change the bytes)");
            Assert.AreEqual(RefusedCount, Doc()["refused"].Count(), "the refused cases' count");
        }

        /// <summary>The writer's words for a case's one id given under two or more types: its types in ordinal order.</summary>
        private static string TwoTypesWords(JObject c)
        {
            var id = (string)c["ids"][0];
            var types = c["elements"].Where(e => (string)e["id"] == id).Select(e => (string)e["type"]).Distinct()
                .OrderBy(t => t, StringComparer.Ordinal).ToList();
            var under = string.Join(", ", types.Take(types.Count - 1)) + " and " + types.Last();
            if (types.Count == 2) under = "both " + under;
            return $"Element id {id} was given under {under}; nothing was written.";
        }

        [Test]
        public async Task EveryRefusedCase_WritesNothing_AndNamesTheId()
        {
            var refused = Doc()["refused"].Cast<JObject>().ToList();
            Assert.AreEqual(RefusedCount, refused.Count, "the shared cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in refused)
            {
                if (c["ids"].Count() != 1) off.Add($"{Label(c)}: names {c["ids"].Count()} ids");
                var want = TwoTypesWords(c);
                var files = Write(c, number, out var e);
                if (files.Count > 0) off.Add($"{Label(c)}: the writer wrote {string.Join(", ", files)}");
                if (e == null) off.Add($"{Label(c)}: the writer did not refuse");
                else if (e.Message != want) off.Add($"{Label(c)}: the writer: wanted {want} got {e.Message}");

                var (x, exported) = await Export(c, number++);
                if (exported.Count > 0) off.Add($"{Label(c)}: the export wrote {string.Join(", ", exported)}");
                if (x == null) off.Add($"{Label(c)}: the export did not refuse");
                else if (!x.Message.StartsWith($"Element id {(string)c["ids"][0]} came back under both ", StringComparison.Ordinal))
                    off.Add($"{Label(c)}: the export: {x.Message}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }

        [Test]
        public void ThreeTypes_AreNamedInOrder()
        {
            var c = new JObject
            {
                ["elements"] = new JArray(
                    new JObject { ["id"] = "dup1", ["type"] = "pin", ["name"] = "Ann" },
                    new JObject { ["id"] = "dup1", ["type"] = "location", ["name"] = "Bob" },
                    new JObject { ["id"] = "dup1", ["type"] = "character", ["name"] = "Cid" }),
            };
            var files = Write(c, 99, out var e);
            Assert.IsEmpty(files, "nothing written");
            Assert.IsNotNull(e, "refused");
            Assert.AreEqual("Element id dup1 was given under character, location and pin; nothing was written.", e.Message);
        }

        [Test]
        public async Task EveryCase_WritesTheLastBody_Once()
        {
            var written = Doc()["written"].Cast<JObject>().ToList();
            Assert.AreEqual(WrittenCount, written.Count, "the shared cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in written)
            {
                var want = Wanted(c);
                var files = Write(c, number, out var e);
                if (e != null) off.Add($"{Label(c)}: the writer refused: {e.Message}");
                else if (!files.SequenceEqual(want)) off.Add($"{Label(c)}: the writer wrote {string.Join(", ", files)}");

                // The export writes world.json too; the cases give every path but it.
                var (x, exported) = await Export(c, number++);
                var wantExport = want.Append("world/world.json").OrderBy(p => p, OWCodePointComparer.Instance).ToList();
                if (x != null) off.Add($"{Label(c)}: the export refused: {x.Message}");
                else if (!exported.SequenceEqual(wantExport)) off.Add($"{Label(c)}: the export wrote {string.Join(", ", exported)}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }
    }
}
