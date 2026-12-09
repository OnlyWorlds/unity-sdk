using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The folder writer's unsafe-id cases, as schema-dist publishes them
    /// (<c>codegen/schema-dist/fixtures/folder-writer/unsafe-ids.cases.json</c>, held to the vendored <c>MANIFEST.json</c>;
    /// the same bytes as the TypeScript SDK's and the Python package's), each run through the folder writer: a refused id
    /// is refused before any file lands, in the TypeScript SDK's words; a written id lands at its path. An id is checked
    /// as <c>&lt;id&gt;.json</c>, whatever the element's name, so <c>con</c> named Bob is refused though its file would be
    /// <c>bob--con.json</c>.
    /// </summary>
    /// <remarks>
    /// One case parts from the packages on purpose. An empty id meets the writer's own no-id refusal first, which tells a
    /// maker what to do (set an id; a writer mints none): the dist's page binds no writer's words, and the packages'
    /// <c>it is empty</c> is their guard's word for the same refusal.
    /// </remarks>
    public class OWUnsafeIdCasesTests
    {
        private const string CasesPath = "fixtures/folder-writer/unsafe-ids.cases.json";

        private const int RefusedCount = 39;
        private const int WrittenCount = 16;

        private string _parent;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-unsafe-id-cases-" + Guid.NewGuid().ToString("N"));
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
                var path = TestPackage.DistFile(CasesPath);
                if (path == null) Assert.Ignore("No vendored schema-dist beside the package (an installed copy).");
                return path;
            }
        }

        private static JObject Doc() => OWJson.ParseObject(File.ReadAllText(FixturePath));

        /// <summary>Writes one case's element into a fresh <c>box/world</c> two levels inside the temporary folder.</summary>
        private OWFolderFormatException Write(JObject c, int number, out List<string> files)
        {
            var parent = Path.Combine(_parent, "case-" + number.ToString("00"));
            Directory.CreateDirectory(Path.Combine(parent, "box"));
            var body = new JObject { ["id"] = (string)c["id"], ["type"] = "character", ["name"] = (string)c["name"] };
            OWFolderFormatException refused = null;
            try
            {
                OWFolderWriter.Write(Path.Combine(parent, "box", "world"), new[] { body });
            }
            catch (OWFolderFormatException e)
            {
                refused = e;
            }

            files = Directory.GetFiles(parent, "*", SearchOption.AllDirectories)
                .Select(f => f.Substring(parent.Length + 1).Replace('\\', '/'))
                .OrderBy(f => f, StringComparer.Ordinal).ToList();
            return refused;
        }

        private static string Label(JObject c) => $"{JsonConvert.ToString((string)c["id"])}, name \"{(string)c["name"]}\"";

        [Test]
        public void TheCasesFile_IsTheDists()
        {
            var want = TestPackage.DistSha256(CasesPath);
            Assert.IsNotNull(want, "MANIFEST.json records the cases file");
            Assert.AreEqual(want, TestPackage.Sha256Of(FixturePath),
                "the vendored cases are not the dist's bytes: re-vendor them (a checkout's line endings change the bytes)");
        }

        [Test]
        public void EveryRefusedCase_IsRefused_InTheTypeScriptSdksWords_AndNothingIsWritten()
        {
            var refused = Doc()["refused"].Cast<JObject>().ToList();
            Assert.AreEqual(RefusedCount, refused.Count, "the shared cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in refused)
            {
                var id = (string)c["id"];
                var e = Write(c, number++, out var files);
                if (files.Count > 0) off.Add($"{Label(c)}: wrote {string.Join(", ", files)}");
                if (e == null)
                {
                    off.Add($"{Label(c)}: not refused");
                    continue;
                }

                if (id.Length == 0)
                {
                    // By design: an empty id keeps the writer's no-id refusal, which runs first and tells a maker what to
                    // do (set an id; a writer mints none). The dist's page binds no writer's words; the packages' "it is
                    // empty" is their guard's word for the same refusal.
                    if (!e.Message.StartsWith("Cannot write an element with no id.", StringComparison.Ordinal))
                        off.Add($"{Label(c)}: {e.Message}");
                    continue;
                }

                var want = $"character element id {JsonConvert.ToString(id)} cannot be a file name: {(string)c["why"]}.";
                if (e.Message != want) off.Add($"{Label(c)}: wanted {want} got {e.Message}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }

        [Test]
        public void EveryWrittenCase_LandsAtItsPath()
        {
            var written = Doc()["written"].Cast<JObject>().ToList();
            Assert.AreEqual(WrittenCount, written.Count, "the shared cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in written)
            {
                var e = Write(c, number++, out var files);
                var want = new List<string> { "box/world/" + (string)c["path"] };
                if (e != null) off.Add($"{Label(c)}: refused: {e.Message}");
                else if (!files.SequenceEqual(want)) off.Add($"{Label(c)}: wanted {want[0]}, wrote {string.Join(", ", files)}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }
    }
}
