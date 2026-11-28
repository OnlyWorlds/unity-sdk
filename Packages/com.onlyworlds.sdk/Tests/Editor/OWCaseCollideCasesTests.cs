using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The TypeScript SDK's and the Python package's shared case-collide cases
    /// (<c>Fixtures/case-collide/case-collide.cases.json</c>, the same bytes, held by its sha256), each run through the
    /// folder writer and the API export: a refused pair is refused before any file lands, in their words; a written
    /// pair lands at their paths.
    /// </summary>
    public class OWCaseCollideCasesTests
    {
        /// <summary>The cases file's sha256, as the TypeScript and Python suites hold it (npm SDK 4.224.1).</summary>
        private const string CasesSha256 = "e3992a35b1389188edd6c95aec24a727920644d01fff802eb243c01f0ff9f427";

        private const int RefusedCount = 14;
        private const int WrittenCount = 7;

        private string _parent;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-case-collide-cases-" + Guid.NewGuid().ToString("N"));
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
                var path = Path.Combine(root, "Tests", "Editor", "Fixtures", "case-collide", "case-collide.cases.json");
                Assert.IsTrue(File.Exists(path), path);
                return path;
            }
        }

        private static JObject Doc() => OWJson.ParseObject(File.ReadAllText(FixturePath));

        private static List<JObject> Bodies(JObject c)
            => c["elements"].Cast<JObject>()
                .Select(e => new JObject { ["id"] = (string)e["id"], ["type"] = (string)e["type"], ["name"] = (string)e["name"] })
                .ToList();

        /// <summary>Every file under a folder, relative to it, in code point order.</summary>
        private static List<string> Files(string root)
            => Directory.Exists(root)
                ? Directory.GetFiles(root, "*", SearchOption.AllDirectories)
                    .Select(f => f.Substring(root.Length + 1).Replace('\\', '/'))
                    .OrderBy(f => f, OWCodePointComparer.Instance).ToList()
                : new List<string>();

        /// <summary>Writes one case's elements into a fresh <c>w/world</c> inside the temporary folder.</summary>
        private OWFolderFormatException Write(JObject c, int number, out List<string> files)
        {
            var parent = Path.Combine(_parent, "write-" + number.ToString("00"));
            Directory.CreateDirectory(parent);
            OWFolderFormatException refused = null;
            try
            {
                OWFolderWriter.Write(Path.Combine(parent, "world"), Bodies(c));
            }
            catch (OWFolderFormatException e)
            {
                refused = e;
            }

            files = Files(parent);
            return refused;
        }

        /// <summary>Exports one case's elements, served one page per type, into a fresh <c>e/world</c>.</summary>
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
        public void TheCasesFile_IsTheSharedBytes()
        {
            using var sha = SHA256.Create();
            var hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(FixturePath))).Replace("-", "").ToLowerInvariant();
            Assert.AreEqual(CasesSha256, hash,
                "the vendored cases are not the packages' bytes: re-vendor them (a checkout's line endings change the bytes)");
        }

        [Test]
        public async Task EveryRefusedCase_IsRefused_InThePackagesWords_AndNothingIsWritten()
        {
            var refused = Doc()["refused"].Cast<JObject>().ToList();
            Assert.AreEqual(RefusedCount, refused.Count, "the shared cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in refused)
            {
                var want = (string)c["message"];
                var e = Write(c, number, out var files);
                if (files.Count > 0) off.Add($"{Label(c)}: the writer wrote {string.Join(", ", files)}");
                if (e == null) off.Add($"{Label(c)}: the writer did not refuse");
                else if (e.Reason != OWWorldArchiveReason.Collision) off.Add($"{Label(c)}: the writer's reason {e.Reason}");
                else if (e.Message != want) off.Add($"{Label(c)}: the writer: wanted {want} got {e.Message}");

                var (x, exported) = await Export(c, number++);
                if (exported.Count > 0) off.Add($"{Label(c)}: the export wrote {string.Join(", ", exported)}");
                if (x == null) off.Add($"{Label(c)}: the export did not refuse");
                else if (x.Reason != OWWorldArchiveReason.Collision) off.Add($"{Label(c)}: the export's reason {x.Reason}");
                else if (x.Message != want) off.Add($"{Label(c)}: the export: wanted {want} got {x.Message}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }

        [Test]
        public async Task EveryWrittenCase_LandsAtThePackagesPaths()
        {
            var written = Doc()["written"].Cast<JObject>().ToList();
            Assert.AreEqual(WrittenCount, written.Count, "the shared cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in written)
            {
                var paths = c["paths"].Select(p => "world/" + (string)p).ToList();
                var e = Write(c, number, out var files);
                if (e != null) off.Add($"{Label(c)}: the writer refused: {e.Message}");
                else if (!files.SequenceEqual(paths)) off.Add($"{Label(c)}: the writer wrote {string.Join(", ", files)}");

                // The export writes world.json too; the cases give every path but it.
                var (x, exported) = await Export(c, number++);
                var want = paths.Append("world/world.json").OrderBy(p => p, OWCodePointComparer.Instance).ToList();
                if (x != null) off.Add($"{Label(c)}: the export refused: {x.Message}");
                else if (!exported.SequenceEqual(want)) off.Add($"{Label(c)}: the export wrote {string.Join(", ", exported)}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }
    }
}
