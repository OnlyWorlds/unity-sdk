using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// Answers by route: <c>/world/</c> and <c>/&lt;type&gt;/</c>, each a queue of pages, any other type an empty one.
    /// </summary>
    internal class RouteTransport : IOWTransport
    {
        public readonly List<OWRequest> Calls = new List<OWRequest>();
        public string World = "{}";
        public readonly Dictionary<string, Queue<string>> Pages = new Dictionary<string, Queue<string>>();

        /// <summary>A route that answers with this status and body instead.</summary>
        public readonly Dictionary<string, (int Status, string Body)> Refusals = new Dictionary<string, (int, string)>();

        public RouteTransport Type(string type, params string[] pages)
        {
            Pages[type] = new Queue<string>(pages);
            return this;
        }

        public Task<OWResponse> SendAsync(OWRequest request, CancellationToken ct = default)
        {
            Calls.Add(request);
            var path = new Uri(request.Url).AbsolutePath;
            var route = path.Substring(path.IndexOf("/v2/", StringComparison.Ordinal) + 4).Trim('/');

            if (Refusals.TryGetValue(route, out var refusal))
            {
                return Task.FromResult(new OWResponse { Status = refusal.Status, Body = refusal.Body, Headers = new Dictionary<string, string>() });
            }

            var body = route == "world"
                ? World
                : Pages.TryGetValue(route, out var queue) && queue.Count > 0
                    ? queue.Dequeue()
                    : "{\"data\":[],\"has_more\":false,\"next_cursor\":null}";
            return Task.FromResult(new OWResponse { Status = 200, Body = body, Headers = new Dictionary<string, string>() });
        }
    }

    /// <summary>
    /// The export, against the onlyworlds Python package it ports: the bytes and names below are what the
    /// package's <c>write_folder</c> wrote for the same wire bodies (run 2026-10-16, onlyworlds folder.py
    /// v0.3.7; the stamp moved to v0.3.8 with the package's 0.5.0, its <c>world_for_disk</c> re-run 2026-10-17 on the
    /// three world cases below: only <c>format_version</c> changed; v0.3.9 with the package's 0.7.0, the three cases and
    /// Testmoor's <c>world.json</c> with <c>source</c> re-run 2026-10-19 through its <c>world_for_disk</c> and <c>write_folder</c>;
    /// v0.3.12 with the package's 0.10.4, the three cases re-run 2026-10-21: only <c>format_version</c> changed; v0.3.13
    /// with the package's 0.15.0, the three cases re-run 2026-10-22: only <c>format_version</c> changed; v0.3.14 with the
    /// package's 0.16.0, the four cases re-run 2026-10-22: only <c>format_version</c> changed, and Testmoor's
    /// <c>world.json</c> gains <c>producer</c> where the package's <c>export_world</c> puts it, this package's tool and
    /// version in it; v0.3.15 with the package's 0.32.0, the four cases re-run 2026-10-23: only <c>format_version</c>
    /// changed; v0.3.16 with the package's 0.33.0, the four world cases re-run 2026-10-23 through its
    /// <c>world_for_disk</c>: only <c>format_version</c> changed, and the three <c>origin</c> cases below are its output
    /// too; v0.3.17 with the package's 0.38.0, the four world cases re-run 2026-10-23: only <c>format_version</c>
    /// changed; v0.3.18 with the package's 0.42.0, the same four the same day: only <c>format_version</c>
    /// changed; v0.3.19, the six world cases re-run 2026-10-27 against the package's <c>world_for_disk</c> at
    /// <c>FORMAT_VERSION</c> 0.3.19: only <c>format_version</c> changed; v0.3.20 with the package's 0.82.0, the six re-run 2026-10-28: only <c>format_version</c> changed; v0.3.21 with the package's 0.88.0, the six world cases re-run 2026-10-29: only <c>format_version</c> changed; v0.3.22 with the package's 0.119.0, read in its diff 2026-11-12, not re-run: only <c>FORMAT_VERSION</c> moved; v0.3.25 with the package's 0.126.0, four world cases re-run 2026-11-14 through its <c>world_for_disk</c>: only <c>format_version</c> changed, and its folder module's diff from 0.125.0 is <c>FORMAT_VERSION</c> and the spec line alone; v0.3.26 with schema-dist serial 150, ahead of the package, which stamps 0.3.25 until its next release: only <c>format_version</c> differs from its comments below), not what this SDK happens to write. Its known-of stubs (v0.3.10) are <see cref="OWKnownOfTests"/>.
    /// </summary>
    public class OWFolderExportTests
    {
        private const string Key = "ow_w_s3cr3tkeyvalue";
        // Ten digits, not four: every exported file is searched for the PIN's text, and four digits can turn up inside a
        // random id (a media id holding "4242" failed the test once, 2026-12-09).
        private const string Pin = "7305918264";

        private string _parent;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-folder-export-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_parent);
            _folder = Path.Combine(_parent, "world");
        }

        [TearDown]
        public void TearDown()
        {
            if (_parent != null && Directory.Exists(_parent)) Directory.Delete(_parent, recursive: true);
        }

        private static OWClient Client(IOWTransport transport) => new OWClient(new OWClientConfig
        {
            ApiKey = Key,
            ApiPin = Pin,
            Transport = transport,
            BaseUrl = "https://example.test/api/v2",
        });

        private static string Page(params string[] bodies) => Page(false, null, bodies);

        private static string Page(bool hasMore, string next, params string[] bodies)
            => "{\"data\":[" + string.Join(",", bodies) + "],\"has_more\":" + (hasMore ? "true" : "false")
               + ",\"next_cursor\":" + (next == null ? "null" : "\"" + next + "\"") + "}";

        private static string Text(string path) => File.ReadAllText(path, new UTF8Encoding(false));

        private static string[] Keys(JObject o) => o.Properties().Select(p => p.Name).ToArray();

        private static OWFolderExportOptions NoMedia => new OWFolderExportOptions { IncludeMedia = false };

        /// <summary>Everything left in the parent: the folder and any temp beside it.</summary>
        private string[] Leftovers() => Directory.GetFileSystemEntries(_parent).Select(Path.GetFileName).ToArray();

        // -- WorldForDisk: the package's world_for_disk, case for case -------------------------------

        [Test]
        public void WorldForDisk_RenamesTheNowInPlace_AndStampsTheVersionLast()
        {
            var wire = JObject.Parse("{\"id\":\"w\",\"name\":\"n\",\"time_range_current\":3,\"x\":1}");

            var disk = OWFolderExport.WorldForDisk(wire);

            // package: {'id': 'w', 'name': 'n', 'time_current': 3, 'x': 1, 'format_version': '0.3.25'}
            CollectionAssert.AreEqual(new[] { "id", "name", "time_current", "x", "format_version" }, Keys(disk));
            Assert.AreEqual(3, (int)disk["time_current"]);
            Assert.AreEqual("0.3.35", (string)disk["format_version"]);
        }

        [Test]
        public void FormatVersion_IsThePinnedFolderLints()
        {
            var lint = TestPackage.DistFile("walk/lint_folder.py");
            if (lint == null) Assert.Ignore("No vendored schema-dist beside the package (an installed copy).");
            var m = Regex.Match(File.ReadAllText(lint), "^FORMAT_VERSION = \"([^\"]+)\"", RegexOptions.Multiline);
            Assert.IsTrue(m.Success, "the pinned folder lint names its FORMAT_VERSION");
            Assert.AreEqual(m.Groups[1].Value, OWFolderExport.FormatVersion,
                "a re-pin that moves the folder format moves the writer's stamp with it");
        }

        [Test]
        public void WorldForDisk_BothSpellingsPresent_KeepsBoth()
        {
            var wire = JObject.Parse("{\"id\":\"w\",\"name\":\"\",\"time_range_current\":3,\"time_current\":4}");

            var disk = OWFolderExport.WorldForDisk(wire);

            // package: {'id': 'w', 'name': '', 'time_range_current': 3, 'time_current': 4, 'format_version': '0.3.25'}
            CollectionAssert.AreEqual(new[] { "id", "name", "time_range_current", "time_current", "format_version" }, Keys(disk));
            Assert.AreEqual(3, (int)disk["time_range_current"]);
            Assert.AreEqual(4, (int)disk["time_current"]);
        }

        [Test]
        public void WorldForDisk_KeepsACarriedFormatVersion_EvenNull()
        {
            var disk = OWFolderExport.WorldForDisk(JObject.Parse("{\"id\":\"w\",\"name\":\"n\",\"format_version\":null}"));

            // package: {'id': 'w', 'name': 'n', 'format_version': None}
            Assert.AreEqual(JTokenType.Null, disk["format_version"].Type);
        }

        [Test]
        public void WorldForDisk_SnapshotCountsWithoutSnapshotOf_IsDropped()
        {
            var disk = OWFolderExport.WorldForDisk(
                JObject.Parse("{\"id\":\"w\",\"name\":\"n\",\"snapshot_counts\":{\"a\":1}}"),
                new Dictionary<string, int> { { "character", 2 } });

            Assert.IsFalse(disk.ContainsKey("snapshot_counts"));
        }

        [Test]
        public void WorldForDisk_ASnapshotsCounts_AreRecountedInPlace_ZerosLeftOut()
        {
            var disk = OWFolderExport.WorldForDisk(
                JObject.Parse("{\"id\":\"w\",\"name\":\"n\",\"snapshot_of\":\"o\",\"snapshot_counts\":{\"a\":9}}"),
                new Dictionary<string, int> { { "character", 2 }, { "map", 0 } });

            // package: {..., 'snapshot_of': 'o', 'snapshot_counts': {'character': 2}, 'format_version': '0.3.25'}
            CollectionAssert.AreEqual(new[] { "id", "name", "snapshot_of", "snapshot_counts", "format_version" }, Keys(disk));
            Assert.AreEqual("{\"character\":2}", disk["snapshot_counts"].ToString(Newtonsoft.Json.Formatting.None));
        }

        [Test]
        public void WorldForDisk_ASnapshotsCounts_WithNoCountsGiven_AreDropped()
        {
            var disk = OWFolderExport.WorldForDisk(
                JObject.Parse("{\"id\":\"w\",\"name\":\"n\",\"snapshot_of\":\"o\",\"snapshot_counts\":{\"a\":9}}"));

            Assert.IsFalse(disk.ContainsKey("snapshot_counts"));
        }

        [Test]
        public void WorldForDisk_LeavesItsInputAlone()
        {
            var wire = JObject.Parse("{\"id\":\"w\",\"name\":\"n\",\"time_range_current\":3,\"x\":{\"deep\":[1]}}");
            var before = wire.ToString();

            var disk = OWFolderExport.WorldForDisk(wire);
            ((JArray)disk["x"]["deep"]).Add(2);

            Assert.AreEqual(before, wire.ToString());
        }

        [TestCase("{\"name\":\"n\"}")]
        [TestCase("{\"id\":\"\",\"name\":\"n\"}")]
        [TestCase("{\"id\":7,\"name\":\"n\"}")]
        [TestCase("{\"id\":\"w\"}")]
        [TestCase("{\"id\":\"w\",\"name\":null}")]
        public void WorldForDisk_RefusesAWorldWithoutItsTwoRequiredKeys(string wire)
        {
            Assert.Throws<OWFolderFormatException>(() => OWFolderExport.WorldForDisk(JObject.Parse(wire)));
        }

        // -- origin (§4.2, v0.3.16): the world's first import, carried as given, never derived ---------

        private const string FirstImport =
            "{\"source\":{\"server\":\"https://www.onlyworlds.com\",\"world\":\"w0\",\"at\":\"2026-10-01T09:00:00Z\"},"
            + "\"producer\":{\"tool\":\"atlas\",\"version\":\"1.82.0\",\"input\":\"bare\"}}";

        private const string ThisFoldersSource =
            "{\"server\":\"https://www.onlyworlds.com\",\"world\":\"w\",\"at\":\"2026-10-19T21:00:00Z\"}";

        [Test]
        public void WorldForDisk_CarriesOrigin_AsGiven_BesideTheFoldersOwnSource()
        {
            var disk = OWFolderExport.WorldForDisk(OWFolderWriter.Parse(
                "{\"id\":\"w\",\"name\":\"n\",\"origin\":" + FirstImport + ",\"source\":" + ThisFoldersSource + "}"));

            // package: {'id': 'w', 'name': 'n', 'origin': first, 'source': src, 'format_version': '0.3.25'}
            CollectionAssert.AreEqual(new[] { "id", "name", "origin", "source", "format_version" }, Keys(disk));
            Assert.IsTrue(JToken.DeepEquals(OWFolderWriter.Parse(FirstImport), disk["origin"]), "the first import, as given");
            Assert.IsTrue(JToken.DeepEquals(OWFolderWriter.Parse(ThisFoldersSource), disk["source"]), "beside this folder's own line");
        }

        [Test]
        public void WorldForDisk_DerivesNoOrigin_FromSourceOrProducer()
        {
            var disk = OWFolderExport.WorldForDisk(OWFolderWriter.Parse(
                "{\"id\":\"w\",\"name\":\"n\",\"source\":" + ThisFoldersSource
                + ",\"producer\":{\"tool\":\"atlas\",\"version\":\"1.82.0\",\"input\":\"bare\"}}"));

            // package: {'id': 'w', 'name': 'n', 'source': src, 'producer': {...}, 'format_version': '0.3.25'}
            CollectionAssert.AreEqual(new[] { "id", "name", "source", "producer", "format_version" }, Keys(disk));
        }

        [Test]
        public void WorldForDisk_KeepsTheWorldsExtensionStore_AndAnOriginOfNulls()
        {
            // The World's own extension keys sit at the top level of its body, beside origin; both ride along.
            var disk = OWFolderExport.WorldForDisk(OWFolderWriter.Parse(
                "{\"id\":\"w\",\"name\":\"n\",\"origin\":{\"source\":null,\"producer\":null},"
                + "\"x_names\":{\"version\":1},\"atlas_c\":1,\"shadow_s\":[1]}"));

            // package: {'id': 'w', 'name': 'n', 'origin': {'source': None, 'producer': None}, 'x_names': {'version': 1},
            //           'atlas_c': 1, 'shadow_s': [1], 'format_version': '0.3.25'}
            CollectionAssert.AreEqual(new[] { "id", "name", "origin", "x_names", "atlas_c", "shadow_s", "format_version" }, Keys(disk));
            Assert.AreEqual("{\"source\":null,\"producer\":null}", disk["origin"].ToString(Newtonsoft.Json.Formatting.None));
            Assert.AreEqual("{\"version\":1}", disk["x_names"].ToString(Newtonsoft.Json.Formatting.None));
        }

        [Test]
        public void AFoldersWorldJson_KeepsOriginAndTheExtensionStore_AndWritesThemBackAsRead()
        {
            // A reader tolerates both and keeps them: a folder rewritten from a read one carries them byte for byte.
            var text = "{\n  \"id\": \"w\",\n  \"name\": \"n\",\n"
                       + "  \"origin\": {\n    \"source\": null,\n    \"producer\": {\n      \"tool\": \"atlas\",\n"
                       + "      \"version\": \"1.82.0\",\n      \"input\": \"bare\"\n    }\n  },\n"
                       + "  \"x_names\": {\n    \"types\": {\n      \"character\": {\n        \"one\": \"Villager\"\n      }\n    }\n  },\n"
                       + "  \"atlas_color\": \"#8b0000\",\n  \"shadow_seen\": [],\n  \"format_version\": \"0.3.16\"\n}\n";
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, "world.json"), text, new UTF8Encoding(false));

            var world = OWFolderReader.Read(_folder).World;

            Assert.AreEqual("atlas", (string)world["origin"]["producer"]["tool"]);
            Assert.AreEqual(JTokenType.Null, world["origin"]["source"].Type, "a null is kept, never dropped");
            Assert.AreEqual("Villager", (string)world["x_names"]["types"]["character"]["one"]);
            Assert.AreEqual(text, OWFolderWriter.Serialize(OWFolderExport.WorldForDisk(world)));
        }

        // -- The folder, in the package's bytes ------------------------------------------------------

        private const string WireWorld =
            "{\"id\":\"0695db52-0000-7000-8000-000000000001\",\"name\":\"Testmoor\",\"description\":\"A moor, Jos\\u00e9's.\","
            + "\"time_range_min\":0,\"time_range_current\":453,\"length_unit\":\"\",\"public_read\":true,\"owner_character\":null,"
            + "\"created_at\":\"2026-01-07T01:21:41.262478+00:00\",\"updated_at\":\"2026-10-11T11:53:28.489198+00:00\"}";

        private const string WireCharacter =
            "{\"id\":\"01a1206b-0000-7000-8000-00000000c001\",\"type\":\"character\",\"name\":\"Ann \\u00c1\",\"level\":2.50,"
            + "\"weight\":1.0,\"big\":1e21,\"tiny\":0.000001,\"tags\":[],\"x_tool\":{\"b\":1,\"a\":[]},\"location\":null,"
            + "\"created_at\":\"2026-01-07T01:21:41.262478+00:00\"}";

        private const string WireMap =
            "{\"id\":\"069620b8-0000-7000-8000-00000000a001\",\"type\":\"map\",\"name\":\"The Moor\","
            + "\"image_url\":\"https://media.example.test/w/maps/the%20moor.webp?v=2\"}";

        private RouteTransport Testmoor() => new RouteTransport { World = WireWorld }
            .Type("character", Page(WireCharacter))
            .Type("map", Page(WireMap));

        [Test]
        public async Task Export_WritesThePackagesBytes()
        {
            var options = new OWFolderExportOptions
            {
                IncludeMedia = false, Clock = () => new DateTimeOffset(2026, 10, 19, 21, 0, 0, 5, TimeSpan.Zero),
            };
            await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options);

            Assert.AreEqual(
                "{\n  \"id\": \"0695db52-0000-7000-8000-000000000001\",\n  \"name\": \"Testmoor\",\n"
                + "  \"description\": \"A moor, Jos\u00e9's.\",\n  \"time_range_min\": 0,\n  \"time_current\": 453,\n"
                + "  \"length_unit\": \"\",\n  \"public_read\": true,\n  \"owner_character\": null,\n"
                + "  \"created_at\": \"2026-01-07T01:21:41.262478+00:00\",\n"
                + "  \"updated_at\": \"2026-10-11T11:53:28.489198+00:00\",\n"
                + "  \"source\": {\n    \"server\": \"https://example.test\",\n"
                + "    \"world\": \"0695db52-0000-7000-8000-000000000001\",\n    \"at\": \"2026-10-19T21:00:00.005Z\"\n  },\n"
                + "  \"producer\": {\n    \"tool\": \"com.onlyworlds.sdk\",\n    \"version\": \"" + OWFolderExport.ProducerVersion + "\",\n"
                + "    \"input\": \"server\"\n  },\n"
                + "  \"format_version\": \"0.3.35\"\n}\n",
                Text(Path.Combine(_folder, "world.json")));

            Assert.AreEqual(
                "{\n  \"id\": \"01a1206b-0000-7000-8000-00000000c001\",\n  \"type\": \"character\",\n"
                + "  \"name\": \"Ann \u00c1\",\n  \"level\": 2.5,\n  \"weight\": 1,\n  \"big\": 1e+21,\n  \"tiny\": 0.000001,\n"
                + "  \"tags\": [],\n  \"x_tool\": {\n    \"b\": 1,\n    \"a\": []\n  },\n  \"location\": null,\n"
                + "  \"created_at\": \"2026-01-07T01:21:41.262478+00:00\"\n}\n",
                Text(Path.Combine(_folder, "elements", "character", "ann-a--0000c001.json")));

            Assert.AreEqual(
                "{\n  \"id\": \"069620b8-0000-7000-8000-00000000a001\",\n  \"type\": \"map\",\n  \"name\": \"The Moor\",\n"
                + "  \"image_url\": \"https://media.example.test/w/maps/the%20moor.webp?v=2\"\n}\n",
                Text(Path.Combine(_folder, "elements", "map", "the-moor--0000a001.json")));

            // No BOM, and nothing else in the tree: two type directories, no media, no temp beside it.
            Assert.AreEqual((byte)'{', File.ReadAllBytes(Path.Combine(_folder, "world.json"))[0]);
            CollectionAssert.AreEquivalent(new[] { "elements", "world.json" }, Directory.GetFileSystemEntries(_folder).Select(Path.GetFileName));
            CollectionAssert.AreEquivalent(new[] { "character", "map" }, Directory.GetDirectories(Path.Combine(_folder, "elements")).Select(Path.GetFileName));
            CollectionAssert.AreEqual(new[] { "world" }, Leftovers());
        }

        // -- The served-trimmed mark (§4.4 rule 6, v0.3.19): kept exactly as served, read back as trimmed ----

        [Test]
        public async Task Export_KeepsTheServedTrimmedMarkAsServed_AndTheFolderReadsItBackAsTrimmed()
        {
            const string trimmed =
                "{\"id\":\"019a3b10-0000-7000-8000-000000000c01\",\"type\":\"narrative\",\"name\":\"Hello\","
                + "\"supertype\":\"Message\",\"narrator\":null,\"characters\":[],"
                + "\"x_served_trimmed\":[\"characters\",\"narrator\"]}";
            await OWFolderExport.ExportAsync(Client(Testmoor().Type("narrative", Page(trimmed))), _folder, NoMedia);

            var file = Text(Path.Combine(_folder, "elements", "narrative", "hello--00000c01.json"));
            StringAssert.Contains("  \"x_served_trimmed\": [\n    \"characters\",\n    \"narrator\"\n  ]\n", file);

            var body = OWFolderReader.Read(_folder).Elements.Single(e => e.Type == "narrative").Body;
            Assert.AreEqual("[\"characters\",\"narrator\"]", body["x_served_trimmed"].ToString(Newtonsoft.Json.Formatting.None));
            Assert.AreEqual(true, OWMessage.HasUnseenRecipients(body), "a field the mark names reads as trimmed, never as empty");
        }

        // -- The door history (v0.3.21): a member's snapshot keeps `doors` as served ---------------------------

        [Test]
        public async Task Export_KeepsTheServedDoorsAsServed_OnAWholeElementAndOnAStubThatHoldsThem()
        {
            // The package's write_folder (0.88.0) keeps both bodies' `doors` byte for byte, a stub's too (a set value is kept).
            const string whole =
                "{\"id\":\"01a1206b-0000-7000-8000-00000000c003\",\"type\":\"character\",\"name\":\"Cy\","
                + "\"changed_via\":\"mcp\",\"changed_client\":\"atlas\","
                + "\"doors\":{\"atlas\":\"2026-10-29T10:00:00+00:00\",\"mcp\":\"2026-10-28T09:00:00+00:00\"}}";
            const string stub =
                "{\"id\":\"01a1206b-0000-7000-8000-00000000c004\",\"type\":\"character\",\"name\":\"Di\","
                + "\"known_of\":true,\"doors\":{\"atlas\":\"2026-10-29T10:00:00+00:00\"},\"physicality\":\"\"}";
            await OWFolderExport.ExportAsync(Client(Testmoor().Type("character", Page(whole, stub))), _folder, NoMedia);

            var doors = "  \"doors\": {\n    \"atlas\": \"2026-10-29T10:00:00+00:00\",\n";
            var wholeFile = Text(Path.Combine(_folder, "elements", "character", "cy--0000c003.json"));
            StringAssert.Contains(doors + "    \"mcp\": \"2026-10-28T09:00:00+00:00\"\n  }\n", wholeFile);
            var stubFile = Text(Path.Combine(_folder, "elements", "character", "di--0000c004.json"));
            StringAssert.Contains("  \"doors\": {\n    \"atlas\": \"2026-10-29T10:00:00+00:00\"\n  },\n  \"known_of\": true\n}\n", stubFile);
            StringAssert.DoesNotContain("physicality", stubFile);

            var read = OWFolderReader.Read(_folder).Elements.Single(e => e.Id == "01a1206b-0000-7000-8000-00000000c003").Body;
            Assert.AreEqual("atlas", ((JObject)read["doors"]).Properties().First().Name);
        }

        // -- The key a tool sends back (v0.3.29): kept with its copy on disk, read back, sent in a write's body -----------

        /// <summary>
        /// The one key of the vendored <c>server_fields.json</c>'s <c>sent_back</c>, and the own-fields case whose body
        /// carries it (a Character served with ids left out), both read from the pinned dist.
        /// </summary>
        private static (string Key, JObject Body) SentBackCase()
        {
            var list = TestPackage.DistFile("server_fields.json");
            var cases = TestPackage.DistFile("fixtures/folder-reader/own-fields.cases.json");
            if (list == null || cases == null) Assert.Ignore("No vendored schema-dist beside the package (an installed copy).");
            var sentBack = OWJson.ParseObject(Text(list))["sent_back"].Select(e => (string)e["name"]).ToArray();
            CollectionAssert.AreEqual(new[] { "left_out_seal" }, sentBack, "server_fields.json's sent_back");
            var body = OWJson.ParseObject(Text(cases))["cases"].Select(c => (JObject)c["body"]).Single(b => b.ContainsKey(sentBack[0]));
            return (sentBack[0], body);
        }

        [Test]
        public async Task Export_KeepsTheSealWithItsCopy_TheFolderReadsItBack_AndAWriteSendsIt()
        {
            var (key, served) = SentBackCase();
            var id = (string)served["id"];
            var seal = (string)served[key];
            await OWFolderExport.ExportAsync(Client(Testmoor().Type("character", Page(served.ToString(Newtonsoft.Json.Formatting.None)))),
                _folder, NoMedia);

            // The export writes the copy as served, the seal beside its values, byte for byte.
            var path = Directory.GetFiles(Path.Combine(_folder, "elements", "character")).Single();
            Assert.AreEqual(OWFolderWriter.Serialize(served), Text(path), "the file is the served copy, every key in its order");
            StringAssert.Contains("  \"" + key + "\": \"" + seal + "\"\n", Text(path));

            // The folder reader keeps it in the body it reads.
            var read = OWFolderReader.Read(_folder).Elements.Single(e => e.Id == id).Body;
            Assert.AreEqual(seal, (string)read[key], "the reader keeps the seal");

            // The folder writer, handed the body read, writes the same bytes into another folder.
            var again = Path.Combine(_parent, "again");
            OWFolderWriter.WriteWorld(again, new JObject { ["id"] = "w-again", ["name"] = "again" });
            var rewritten = OWFolderWriter.WriteElement(again, read);
            Assert.AreEqual(Text(path), Text(rewritten), "the writer keeps the seal with the copy's values, byte for byte");
            Assert.AreEqual(seal, (string)OWFolderReader.Read(again).Elements.Single(e => e.Id == id).Body[key]);

            // A whole replace from that copy sends the seal as a key of its cleaned body, from a JObject and from a model.
            var t = new FakeTransport();
            await Client(t).UpsertAsync<JObject>("character", id, read);
            Assert.AreEqual(seal, (string)t.LastBody[key], "a PUT's cleaned body keeps the seal");
            Assert.IsFalse(t.LastBody.ContainsKey("change_seq"), "and is cleaned (change_seq left out)");
            var model = JObject.Parse(read.ToString()).ToObject<OWCharacter>(Newtonsoft.Json.JsonSerializer.Create(OWJson.Settings));
            await Client(t).UpsertAsync<JObject>("character", id, model);
            Assert.AreEqual(seal, (string)t.LastBody[key], "a model keeps the seal in its extensions, and a PUT sends it");
        }

        [Test]
        public async Task Export_ReportsWhatItWrote()
        {
            var report = await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, NoMedia);

            Assert.AreEqual(Path.GetFullPath(_folder), report.Folder);
            Assert.AreEqual("0695db52-0000-7000-8000-000000000001", report.WorldId);
            Assert.AreEqual("Testmoor", report.WorldName);
            CollectionAssert.AreEquivalent(new Dictionary<string, int> { { "character", 1 }, { "map", 1 } }, report.Counts);
            Assert.AreEqual(2, report.Total);
        }

        [Test]
        public async Task Export_ReadsAll22Types_WithGetsOnly()
        {
            var transport = Testmoor();
            await OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia);

            Assert.IsTrue(transport.Calls.All(c => c.Method == "GET"));
            var routes = transport.Calls.Select(c => new Uri(c.Url).AbsolutePath).ToList();
            Assert.AreEqual("/api/v2/world/", routes[0]);
            Assert.AreEqual("/api/v2/me/", routes[1], "which slice the key reads, for exported_as");
            CollectionAssert.AreEqual(OWElementTypes.Slugs.Select(t => "/api/v2/" + t + "/"), routes.Skip(2));
        }

        [Test]
        public async Task Export_CollisionRule_IdAscending_CaseFolded_WhateverTheOrder()
        {
            // Arrival order is the reverse of id order, so a writer that settles by arrival names them wrong.
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }.Type("character", Page(
                "{\"id\":\"44444444-0000-7000-8000-000000000002\",\"name\":\"\u682a\u5f0f\"}",
                "{\"id\":\"33333333-0000-7000-8000-000000000001\"}",
                "{\"id\":\"22222222-0000-7000-8000-00000000ABCD\",\"name\":\"ann\"}",
                "{\"id\":\"11111111-0000-7000-8000-00000000abcd\",\"name\":\"Ann\"}",
                "{\"id\":\"00000000-0000-7000-8000-00000000abcd\",\"name\":\"Ann\"}"));

            await OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia);

            // package resolve_filenames, same five:
            var expected = new Dictionary<string, string>
            {
                { "00000000-0000-7000-8000-00000000abcd", "ann--0000abcd.json" },
                { "11111111-0000-7000-8000-00000000abcd", "ann--11111111-0000-7000-8000-00000000abcd.json" },
                { "22222222-0000-7000-8000-00000000ABCD", "ann--22222222-0000-7000-8000-00000000ABCD.json" },
                { "33333333-0000-7000-8000-000000000001", "33333333-0000-7000-8000-000000000001.json" },
                { "44444444-0000-7000-8000-000000000002", "44444444-0000-7000-8000-000000000002.json" },
            };
            var directory = Path.Combine(_folder, "elements", "character");
            var actual = Directory.GetFiles(directory).ToDictionary(
                f => (string)OWFolderWriter.ReadJsonFile(f)["id"], Path.GetFileName);
            CollectionAssert.AreEquivalent(expected, actual);
        }

        [Test]
        public async Task Export_CollisionRule_IdAscendingByCodePoint_AboveTheBasicPlane()
        {
            // Two Anns share a tail. U+1F600 is a surrogate pair (D83D DE00), which UTF-16 code-unit order puts below
            // U+E000; by code point it is above, so the private-use id is the lowest and keeps the short form. It
            // arrives second, so a writer that settles by arrival names them wrong too.
            const string astral = "\U0001F600-0000-7000-8000-00000000abcd";
            const string privateUse = "-0000-7000-8000-00000000abcd";
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }.Type("character", Page(
                new JObject { ["id"] = astral, ["name"] = "Ann" }.ToString(Newtonsoft.Json.Formatting.None),
                new JObject { ["id"] = privateUse, ["name"] = "Ann" }.ToString(Newtonsoft.Json.Formatting.None)));

            await OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia);

            var expected = new Dictionary<string, string>
            {
                { privateUse, "ann--0000abcd.json" },
                { astral, "ann--" + astral + ".json" },
            };
            var directory = Path.Combine(_folder, "elements", "character");
            var actual = Directory.GetFiles(directory).ToDictionary(
                f => (string)OWFolderWriter.ReadJsonFile(f)["id"], Path.GetFileName);
            CollectionAssert.AreEquivalent(expected, actual);
        }

        [Test]
        public async Task Export_AnIdServedTwice_KeepsItsLastBody()
        {
            // A page walk that met a write serves the element again on a later page, newer.
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }.Type("character",
                Page(true, "c2", "{\"id\":\"a-1\",\"name\":\"Old\"}", "{\"id\":\"b-2\",\"name\":\"Bea\"}"),
                Page("{\"id\":\"a-1\",\"name\":\"New\"}"));

            var report = await OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia);

            var directory = Path.Combine(_folder, "elements", "character");
            CollectionAssert.AreEquivalent(new[] { "new--a-1.json", "bea--b-2.json" }, Directory.GetFiles(directory).Select(Path.GetFileName));
            Assert.AreEqual(2, report.Counts["character"]);
        }

        [Test]
        public void Export_OneIdUnderTwoTypes_IsRefused_AndLeavesNothing()
        {
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }
                .Type("character", Page("{\"id\":\"same\",\"name\":\"A\"}"))
                .Type("location", Page("{\"id\":\"same\",\"name\":\"B\"}"));

            Assert.ThrowsAsync<OWFolderFormatException>(() => OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia));
            CollectionAssert.IsEmpty(Leftovers());
        }

        [Test]
        public void Export_AnElementWithoutAnId_IsRefused()
        {
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }
                .Type("character", Page("{\"name\":\"Nobody\"}"));

            Assert.ThrowsAsync<OWFolderFormatException>(() => OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia));
            CollectionAssert.IsEmpty(Leftovers());
        }

        // -- A folder's birth ------------------------------------------------------------------------

        [Test]
        public void Export_RefusesAFolderThatHoldsAnything_AndTouchesIt_Not()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, "notes.txt"), "mine");
            var transport = Testmoor();

            Assert.ThrowsAsync<IOException>(() => OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia));

            CollectionAssert.IsEmpty(transport.Calls, "Refused before the first read.");
            CollectionAssert.AreEqual(new[] { "notes.txt" }, Directory.GetFileSystemEntries(_folder).Select(Path.GetFileName));
            CollectionAssert.AreEqual(new[] { "world" }, Leftovers());
        }

        [Test]
        public void Export_RefusesAPathThatIsAFile()
        {
            File.WriteAllText(_folder, "a file");

            Assert.ThrowsAsync<IOException>(() => OWFolderExport.ExportAsync(Client(Testmoor()), _folder, NoMedia));
            Assert.AreEqual("a file", File.ReadAllText(_folder));
        }

        [Test]
        public async Task Export_IntoAnEmptyDirectory_Works()
        {
            Directory.CreateDirectory(_folder);

            await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, NoMedia);

            Assert.IsTrue(File.Exists(Path.Combine(_folder, "world.json")));
            CollectionAssert.AreEqual(new[] { "world" }, Leftovers());
        }

        [Test]
        public async Task Export_IntoAFolderWhoseParentIsMissing_MakesTheParent()
        {
            var deep = Path.Combine(_parent, "a", "b", "world");

            await OWFolderExport.ExportAsync(Client(Testmoor()), deep, NoMedia);

            Assert.IsTrue(File.Exists(Path.Combine(deep, "world.json")));
            CollectionAssert.AreEqual(new[] { "world" }, Directory.GetFileSystemEntries(Path.Combine(_parent, "a", "b")).Select(Path.GetFileName));
        }

        /// <summary>A folder 170 characters long: the elements fit under Windows' 259, a Map's sidecar (about 100 below it) does not.</summary>
        private string DeepFolder()
        {
            if (Path.DirectorySeparatorChar != '\\') Assert.Ignore("The path limit is Windows'.");
            return Path.Combine(_parent, new string('d', 170 - _parent.Length - 1));
        }

        [Test]
        public void Export_TooDeepForItsFiles_IsRefusedBeforeAnyWrite()
        {
            var deep = DeepFolder();
            var fetched = 0;
            var options = new OWFolderExportOptions { FetchMedia = (url, ct) => { fetched++; return Task.FromResult(new byte[] { 1 }); } };

            var error = Assert.ThrowsAsync<PathTooLongException>(() => OWFolderExport.ExportAsync(Client(Testmoor()), deep, options));

            StringAssert.Contains("characters shorter", error.Message);
            Assert.AreEqual(0, fetched);
            CollectionAssert.IsEmpty(Leftovers());
        }

        [Test]
        public async Task Export_TheDepthCheck_CountsOnlyWhatWillBeWritten()
        {
            var deep = DeepFolder();

            var report = await OWFolderExport.ExportAsync(Client(Testmoor()), deep, NoMedia);

            Assert.AreEqual(2, report.Total);
        }

        [Test]
        public void Export_AWorldThatCannotBeWritten_RemovesTheHalfBuiltFolder()
        {
            // The elements land in the temp before world.json is refused (as in the package), so this
            // is the case that proves the temp goes.
            var transport = Testmoor();
            transport.World = "{\"name\":\"no id\"}";

            Assert.ThrowsAsync<OWFolderFormatException>(() => OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia));
            CollectionAssert.IsEmpty(Leftovers());
        }

        // -- Errors and secrets ----------------------------------------------------------------------

        [Test]
        public void Export_ARefusedRead_ThrowsTheClientsOWApiError_WithNoKeyOrPin()
        {
            var transport = Testmoor();
            transport.Refusals["location"] = (401,
                "{\"error\":{\"type\":\"authentication_error\",\"code\":\"invalid_credentials\",\"message\":\"Invalid API key or PIN.\"}}");

            var error = Assert.ThrowsAsync<OWApiError>(() => OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia));

            Assert.IsTrue(error.IsAuthError);
            StringAssert.DoesNotContain(Key, error.ToString());
            StringAssert.DoesNotContain(Pin, error.ToString());
            CollectionAssert.IsEmpty(Leftovers());
        }

        [Test]
        public async Task Export_NoFileCarriesTheKeyOrThePin()
        {
            var options = new OWFolderExportOptions { FetchMedia = (url, ct) => Task.FromResult(new byte[] { 1, 2, 3 }) };

            await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options);

            var files = Directory.GetFiles(_parent, "*", SearchOption.AllDirectories);
            Assert.That(files.Length, Is.GreaterThanOrEqualTo(5), "world, two elements, an image and its sidecar");
            foreach (var file in files)
            {
                var text = Encoding.UTF8.GetString(File.ReadAllBytes(file));
                StringAssert.DoesNotContain(Key, text, file);
                StringAssert.DoesNotContain(Pin, text, file);
            }
        }

        [Test]
        public void Export_CancelledMidMedia_ThrowsAndRemovesTheTemp()
        {
            var cts = new CancellationTokenSource();
            var options = new OWFolderExportOptions
            {
                FetchMedia = (url, ct) =>
                {
                    cts.Cancel();
                    ct.ThrowIfCancellationRequested();
                    return Task.FromResult(new byte[0]);
                },
            };

            Assert.CatchAsync<OperationCanceledException>(() =>
                OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options, ct: cts.Token));
            CollectionAssert.IsEmpty(Leftovers());
        }

        [Test]
        public void Export_CancelledBeforeTheWalk_ReadsNothingMore()
        {
            var transport = Testmoor();
            var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.CatchAsync<OperationCanceledException>(() =>
                OWFolderExport.ExportAsync(Client(transport), _folder, NoMedia, ct: cts.Token));
            Assert.That(transport.Calls.Count, Is.LessThanOrEqualTo(1));
            CollectionAssert.IsEmpty(Leftovers());
        }

        // -- Media -----------------------------------------------------------------------------------

        [Test]
        public async Task Export_KeepsAMapsImage_AsServed_WithAtlasesSidecar()
        {
            var image = new byte[] { 0x52, 0x49, 0x46, 0x46, 9, 8, 7 };
            var fetched = new List<string>();
            var options = new OWFolderExportOptions
            {
                FetchMedia = (url, ct) =>
                {
                    fetched.Add(url);
                    return Task.FromResult(image);
                },
            };

            var report = await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options);

            CollectionAssert.AreEqual(new[] { "https://media.example.test/w/maps/the%20moor.webp?v=2" }, fetched);

            // The filename as served: the path's last segment, unescaped by nobody, query cut.
            var directory = Path.Combine(_folder, "media", "069620b8-0000-7000-8000-00000000a001", "base-image");
            var imagePath = Path.Combine(directory, "the%20moor.webp");
            CollectionAssert.AreEqual(image, File.ReadAllBytes(imagePath));

            var sidecars = Directory.GetFiles(directory, "*.meta.json");
            Assert.AreEqual(1, sidecars.Length);
            var sidecar = OWFolderWriter.Parse(Text(sidecars[0]));
            CollectionAssert.AreEqual(new[] { "id", "element_id", "folder", "filename", "mime", "size_bytes", "added_at" }, Keys(sidecar));
            Assert.AreEqual(Path.GetFileName(sidecars[0]), (string)sidecar["id"] + ".meta.json");
            Assert.IsTrue(Guid.TryParse((string)sidecar["id"], out _));
            Assert.AreEqual("069620b8-0000-7000-8000-00000000a001", (string)sidecar["element_id"]);
            Assert.AreEqual("base-image", (string)sidecar["folder"]);
            Assert.AreEqual("the%20moor.webp", (string)sidecar["filename"]);
            Assert.AreEqual("image/webp", (string)sidecar["mime"]);
            Assert.AreEqual(image.Length, (int)sidecar["size_bytes"]);
            StringAssert.IsMatch(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}Z$", (string)sidecar["added_at"]);

            // Only the bytes as served: no PNG beside the WEBP (the caller's step).
            CollectionAssert.AreEquivalent(new[] { imagePath, sidecars[0] }, Directory.GetFiles(directory));
            CollectionAssert.AreEquivalent(new[] { imagePath, sidecars[0] }, report.Media);
            CollectionAssert.IsEmpty(report.MediaProblems);

            // The Map holds its picture's id, as Atlas writes it, last; every other key as served, image_url among them.
            var map = OWFolderWriter.Parse(Text(Path.Combine(_folder, "elements", "map", "the-moor--0000a001.json")));
            Assert.AreEqual((string)sidecar["id"], (string)map["image_media_id"]);
            Assert.AreEqual("image_media_id", Keys(map).Last());
            Assert.AreEqual("https://media.example.test/w/maps/the%20moor.webp?v=2", (string)map["image_url"]);
        }

        // Kills: an export whose share leaves every Map's picture at home, since nothing names it there.
        [Test]
        public async Task Export_ThenAShare_CarriesEachMapsPictureAndItsNote()
        {
            var options = new OWFolderExportOptions { FetchMedia = (url, ct) => Task.FromResult(new byte[] { 1, 2, 3 }) };
            var report = await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options);

            var left = new List<string>();
            var entries = OWWorldArchive.Pack(_folder, Path.Combine(_parent, "share.owworld"),
                new OWWorldArchivePackOptions { IncludeHidden = false, MediaLeftOut = left });

            CollectionAssert.IsEmpty(left);
            Assert.AreEqual(2, report.Media.Count);
            foreach (var file in report.Media)
                Assert.IsTrue(entries.Any(e => e.EndsWith("/base-image/" + Path.GetFileName(file))), file);
        }

        // Kills: a pointer to a picture that was not kept, another folder's pointer left standing beside the new picture, or a
        // stub's mark lost with the rewrite.
        [Test]
        public async Task Export_TheMapsPointer_IsThisExportsOwn_AndOnlyBesideAKeptPicture()
        {
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }.Type("map", Page(
                "{\"id\":\"m-1\",\"name\":\"Bad\",\"image_url\":\"https://h.test/bad.png\"}",
                "{\"id\":\"m-2\",\"image_media_id\":\"old\",\"name\":\"Good\",\"image_url\":\"https://h.test/good.png\"}",
                "{\"id\":\"m-3\",\"name\":\"Stub\",\"image_url\":\"https://h.test/stub.png\",\"known_of\":true}",
                "{\"id\":\"m-4\",\"name\":\"None\"}"));
            var options = new OWFolderExportOptions
            {
                FetchMedia = (url, ct) => url.EndsWith("bad.png")
                    ? Task.FromException<byte[]>(new InvalidOperationException("nope"))
                    : Task.FromResult(new byte[] { 1 }),
            };

            await OWFolderExport.ExportAsync(Client(transport), _folder, options);

            var maps = OWFolderReader.Read(_folder).Elements.ToDictionary(e => e.Id, e => e.Body);
            Assert.IsNull(maps["m-1"]["image_media_id"], "no picture was kept");
            Assert.IsNull(maps["m-4"]["image_media_id"], "no picture to keep");
            foreach (var id in new[] { "m-2", "m-3" })
            {
                var note = Directory.GetFiles(Path.Combine(_folder, "media", id, "base-image"), "*.meta.json").Single();
                Assert.AreEqual(Path.GetFileName(note), (string)maps[id]["image_media_id"] + ".meta.json", id);
            }

            CollectionAssert.AreEqual(new[] { "id", "image_media_id", "name", "image_url" }, Keys(maps["m-2"]), "where it stood");
            Assert.IsTrue(OWPayload.IsKnownOf(maps["m-3"]), "the stub is a stub");
        }

        [Test]
        public async Task Export_AnImageThatWillNotFetch_IsAProblemLine_NotAFailure()
        {
            var options = new OWFolderExportOptions
            {
                FetchMedia = (url, ct) => Task.FromException<byte[]>(new OWTransportError("GET " + url + " failed: HTTP 403")),
            };

            var report = await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options);

            CollectionAssert.AreEqual(
                new[] { "The Moor: GET https://media.example.test/w/maps/the%20moor.webp?v=2 failed: HTTP 403" },
                report.MediaProblems);
            CollectionAssert.IsEmpty(report.Media);
            Assert.IsFalse(Directory.Exists(Path.Combine(_folder, "media")));
            Assert.AreEqual(2, report.Total);
        }

        [Test]
        public async Task Export_OneBadImage_LeavesTheOthers()
        {
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }.Type("map", Page(
                "{\"id\":\"m-1\",\"name\":\"Good\",\"image_url\":\"https://h.test/good.png\"}",
                "{\"id\":\"m-2\",\"image_url\":\"https://h.test/bad.png\"}"));
            var options = new OWFolderExportOptions
            {
                FetchMedia = (url, ct) => url.EndsWith("bad.png")
                    ? Task.FromException<byte[]>(new InvalidOperationException("nope"))
                    : Task.FromResult(new byte[] { 1 }),
            };

            var report = await OWFolderExport.ExportAsync(Client(transport), _folder, options);

            // A Map with no name is named by its id.
            CollectionAssert.AreEqual(new[] { "m-2: nope" }, report.MediaProblems);
            Assert.IsTrue(File.Exists(Path.Combine(_folder, "media", "m-1", "base-image", "good.png")));
            Assert.IsFalse(Directory.Exists(Path.Combine(_folder, "media", "m-2")));
        }

        [Test]
        public async Task Export_NeverWritesTheThreeOsNames_AnImageOrAMapsFolder()
        {
            // Folder spec OW-4: __MACOSX, .DS_Store and Thumbs.db are the operating system's, never a world's, so an image
            // served under one of those names is named by its Map, and a Map whose id is one names no folder.
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }.Type("map", Page(
                "{\"id\":\"m-1\",\"name\":\"Thumbs\",\"image_url\":\"https://h.test/Thumbs.db\"}",
                "{\"id\":\"m-2\",\"name\":\"Store\",\"image_url\":\"https://h.test/.DS_Store\"}",
                "{\"id\":\"__MACOSX\",\"name\":\"Mac\",\"image_url\":\"https://h.test/mac.png\"}"));
            var options = new OWFolderExportOptions { FetchMedia = (url, ct) => Task.FromResult(new byte[] { 1 }) };

            var report = await OWFolderExport.ExportAsync(Client(transport), _folder, options);

            Assert.IsTrue(File.Exists(Path.Combine(_folder, "media", "m-1", "base-image", "m-1.img")));
            Assert.IsTrue(File.Exists(Path.Combine(_folder, "media", "m-2", "base-image", "m-2.img")));
            CollectionAssert.AreEqual(new[] { "Mac: its id cannot name a folder" }, report.MediaProblems);
            var junk = new[] { "__MACOSX", ".DS_Store", "Thumbs.db" };
            foreach (var path in Directory.GetFileSystemEntries(_folder, "*", SearchOption.AllDirectories))
            {
                var segments = path.Substring(_folder.Length).Split('/', '\\');
                Assert.IsFalse(segments.Any(s => junk.Contains(s)), path);
            }
        }

        [Test]
        public async Task Export_ImageUrlsThatAreNotWebAddresses_AreLeftAlone()
        {
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }.Type("map", Page(
                "{\"id\":\"m-1\",\"name\":\"Empty\",\"image_url\":\"\"}",
                "{\"id\":\"m-2\",\"name\":\"Null\",\"image_url\":null}",
                "{\"id\":\"m-3\",\"name\":\"Local\",\"image_url\":\"maps/local.png\"}",
                "{\"id\":\"m-4\",\"name\":\"None\"}"));
            var calls = 0;
            var options = new OWFolderExportOptions { FetchMedia = (url, ct) => { calls++; return Task.FromResult(new byte[0]); } };

            var report = await OWFolderExport.ExportAsync(Client(transport), _folder, options);

            Assert.AreEqual(0, calls);
            CollectionAssert.IsEmpty(report.MediaProblems);
            Assert.IsFalse(Directory.Exists(Path.Combine(_folder, "media")));
        }

        [TestCase("https://h.test/", "m-1.img")]
        [TestCase("https://h.test", "m-1.img")]
        [TestCase("https://h.test/a/b.JPG#frag", "b.JPG")]
        [TestCase("https://h.test/a/..", "m-1.img")]
        [TestCase("https://h.test/a/x%3Ay.png", "x%3Ay.png")]
        public async Task Export_TheImagesFilename_IsTheLastPathSegment_OrTheMapsId(string url, string filename)
        {
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }
                .Type("map", Page("{\"id\":\"m-1\",\"name\":\"M\",\"image_url\":\"" + url + "\"}"));
            var options = new OWFolderExportOptions { FetchMedia = (u, ct) => Task.FromResult(new byte[] { 1 }) };

            await OWFolderExport.ExportAsync(Client(transport), _folder, options);

            var directory = Path.Combine(_folder, "media", "m-1", "base-image");
            Assert.IsTrue(File.Exists(Path.Combine(directory, filename)), string.Join(", ", Directory.GetFiles(directory)));
            var sidecar = OWFolderWriter.Parse(Text(Directory.GetFiles(directory, "*.meta.json").Single()));
            Assert.AreEqual(filename.EndsWith(".JPG") ? "image/jpeg" : filename.EndsWith(".png") ? "image/png" : "application/octet-stream",
                (string)sidecar["mime"]);
        }

        /// <summary>
        /// A Map whose id is <c>..</c> would name <c>media/../base-image/</c>, outside <c>media/</c>. Before folder spec
        /// §3.2's id rule the export wrote the Map and listed the image as a problem, never fetched; now the id cannot
        /// be a file name either, so the whole export is refused before anything is fetched or written.
        /// </summary>
        [Test]
        public void Export_AMapIdThatCannotNameAFolder_RefusesTheExport_NeverAPathOutOfMedia()
        {
            var transport = new RouteTransport { World = "{\"id\":\"w\",\"name\":\"n\"}" }
                .Type("map", Page("{\"id\":\"..\",\"name\":\"Up\",\"image_url\":\"https://h.test/up.png\"}"));
            var calls = 0;
            var options = new OWFolderExportOptions { FetchMedia = (u, ct) => { calls++; return Task.FromResult(new byte[] { 1 }); } };

            var e = Assert.ThrowsAsync<OWFolderFormatException>(async () => await OWFolderExport.ExportAsync(Client(transport), _folder, options));

            Assert.AreEqual("map element id \"..\" cannot be a file name: it is . or ...", e.Message);
            Assert.AreEqual(0, calls);
            Assert.IsFalse(Directory.Exists(_folder));
            Assert.IsEmpty(Directory.GetFileSystemEntries(_parent), "nothing beside the folder either");
        }

        [Test]
        public async Task Export_WithoutMedia_NeverFetches()
        {
            var calls = 0;
            var options = new OWFolderExportOptions
            {
                IncludeMedia = false,
                FetchMedia = (url, ct) => { calls++; return Task.FromResult(new byte[] { 1 }); },
            };

            await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options);

            Assert.AreEqual(0, calls);
            Assert.IsFalse(Directory.Exists(Path.Combine(_folder, "media")));
        }

        // -- Progress --------------------------------------------------------------------------------

        private sealed class Recorder : IProgress<OWFolderExportProgress>
        {
            public readonly List<OWFolderExportProgress> Steps = new List<OWFolderExportProgress>();
            public void Report(OWFolderExportProgress value) => Steps.Add(value);
        }

        [Test]
        public async Task Export_ReportsEachStage()
        {
            var recorder = new Recorder();
            var options = new OWFolderExportOptions { FetchMedia = (url, ct) => Task.FromResult(new byte[] { 1 }) };

            await OWFolderExport.ExportAsync(Client(Testmoor()), _folder, options, recorder);

            var steps = recorder.Steps.Select(s => $"{s.Stage}:{s.Type}:{s.Done}/{s.Total}").ToList();
            var expected = new List<string> { "world::0/1", "world::1/1" };
            for (var i = 0; i < OWElementTypes.Slugs.Length; i++) expected.Add($"elements:{OWElementTypes.Slugs[i]}:{i}/22");
            expected.AddRange(new[] { "elements::22/22", "media::0/1", "media::1/1" });
            CollectionAssert.AreEqual(expected, steps);
        }

        // -- Live: Moppetopia against the package's own export ---------------------------------------

        /// <summary>A plain HttpClient transport, for a run outside Unity's loop.</summary>
        private sealed class HttpTransport : IOWTransport
        {
            private static readonly HttpClient Http = new HttpClient();

            public async Task<OWResponse> SendAsync(OWRequest request, CancellationToken ct = default)
            {
                var message = new HttpRequestMessage(new HttpMethod(request.Method), request.Url);
                foreach (var pair in request.Headers) message.Headers.TryAddWithoutValidation(pair.Key, pair.Value);
                using (var response = await Http.SendAsync(message, ct))
                {
                    return new OWResponse
                    {
                        Status = (int)response.StatusCode,
                        Body = Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync()),
                        Headers = new Dictionary<string, string>(),
                    };
                }
            }
        }

        /// <summary>
        /// Exports Moppetopia (its public demo key, read-only) and diffs it against the package's export
        /// of it. Explicit: it needs the network and the folder <c>OW_MOPPETOPIA_REFERENCE</c> names
        /// (a reference export of the world); <c>OW_EXPORT_OUT</c> keeps the export.
        /// </summary>
        [Test, Explicit("Live: reads onlyworlds.com and media.onlyworlds.com.")]
        public async Task Live_Moppetopia_MatchesThePackagesExport()
        {
            var reference = Environment.GetEnvironmentVariable("OW_MOPPETOPIA_REFERENCE");
            if (string.IsNullOrEmpty(reference) || !Directory.Exists(reference)) Assert.Ignore("OW_MOPPETOPIA_REFERENCE is not a folder.");

            var outRoot = Environment.GetEnvironmentVariable("OW_EXPORT_OUT");
            var folder = string.IsNullOrEmpty(outRoot) ? _folder : Path.Combine(outRoot, "moppetopia-" + Guid.NewGuid().ToString("N").Substring(0, 8));

            var client = new OWClient(new OWClientConfig { ApiKey = "0000000001", Transport = new HttpTransport() });
            var http = new HttpClient();
            http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "onlyworlds-unity-sdk");
            var options = new OWFolderExportOptions { FetchMedia = (url, ct) => http.GetByteArrayAsync(url) };

            var report = await OWFolderExport.ExportAsync(client, folder, options);

            var ours = Directory.GetFiles(Path.Combine(folder, "elements"), "*.json", SearchOption.AllDirectories)
                .Select(f => f.Substring(folder.Length + 1)).OrderBy(f => f, StringComparer.Ordinal).ToList();
            var theirs = Directory.GetFiles(Path.Combine(reference, "elements"), "*.json", SearchOption.AllDirectories)
                .Select(f => f.Substring(reference.Length + 1)).OrderBy(f => f, StringComparer.Ordinal).ToList();
            var differ = ours.Intersect(theirs).Where(f =>
                !File.ReadAllBytes(Path.Combine(folder, f)).SequenceEqual(File.ReadAllBytes(Path.Combine(reference, f)))).ToList();
            var worldSame = File.ReadAllBytes(Path.Combine(folder, "world.json"))
                .SequenceEqual(File.ReadAllBytes(Path.Combine(reference, "world.json")));

            TestContext.WriteLine($"folder {folder}");
            TestContext.WriteLine($"elements: ours {ours.Count}, theirs {theirs.Count}, only ours {ours.Except(theirs).Count()}, "
                                  + $"only theirs {theirs.Except(ours).Count()}, differ {differ.Count}; world.json same: {worldSame}");
            foreach (var line in report.MediaProblems) TestContext.WriteLine("media problem: " + line);
            foreach (var path in report.Media.Where(p => !p.EndsWith(".meta.json")))
            {
                var twin = Path.Combine(reference, path.Substring(folder.Length + 1));
                TestContext.WriteLine($"media {path.Substring(folder.Length + 1)}: same bytes as theirs: "
                                      + (File.Exists(twin) && File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(twin))));
            }

            CollectionAssert.AreEqual(theirs, ours);
            CollectionAssert.IsEmpty(differ);
            Assert.IsTrue(worldSame, "world.json differs from the package's");
            CollectionAssert.IsEmpty(report.MediaProblems);
        }
    }
}
