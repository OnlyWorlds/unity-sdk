using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The TypeScript SDK's and the Python package's shared unsafe-id cases
    /// (<c>Fixtures/unsafe-ids/unsafe-ids.cases.json</c>, the same bytes, held by its sha256), each run through the
    /// folder writer: a refused id is refused before any file lands, in their words; a written id lands at their path.
    /// </summary>
    /// <remarks>
    /// Two cases part from the packages on purpose. An empty id meets the writer's own no-id refusal first, which names
    /// what a maker has to do; the packages' <c>it is empty</c> is never reached from a write. And <c>"c-\u007f"</c>,
    /// which the packages write, is refused: the archive's name check behind their rules takes a control character as
    /// general category Cc (folder spec §4.7, OW-22), U+007F among them.
    /// </remarks>
    public class OWUnsafeIdCasesTests
    {
        /// <summary>The cases file's sha256, as the TypeScript and Python suites hold it (npm SDK 4.224.0).</summary>
        private const string CasesSha256 = "cc6c0c016b441c0ebdc2840304f28c69e05a7ddf6eb0a333b343188717eb5581";

        private const int RefusedCount = 19;
        private const int WrittenCount = 5;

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
                var root = TestPackage.Root();
                Assert.IsNotNull(root, "the package's own path is how the cases are found");
                var path = Path.Combine(root, "Tests", "Editor", "Fixtures", "unsafe-ids", "unsafe-ids.cases.json");
                Assert.IsTrue(File.Exists(path), path);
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
        public void TheCasesFile_IsTheSharedBytes()
        {
            using var sha = SHA256.Create();
            var hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(FixturePath))).Replace("-", "").ToLowerInvariant();
            Assert.AreEqual(CasesSha256, hash,
                "the vendored cases are not the packages' bytes: re-vendor them (a checkout's line endings change the bytes)");
        }

        [Test]
        public void EveryRefusedCase_IsRefused_InThePackagesWords_AndNothingIsWritten()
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
                    // By design: an empty id keeps the writer's no-id refusal, which runs first and tells a maker what
                    // to do; the packages' "it is empty" is their guard's word for the same refusal.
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
        public void EveryWrittenCase_LandsAtThePackagesPath()
        {
            var written = Doc()["written"].Cast<JObject>().ToList();
            Assert.AreEqual(WrittenCount, written.Count, "the shared cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in written)
            {
                var id = (string)c["id"];
                var e = Write(c, number++, out var files);
                if (id == "c-\u007f")
                {
                    // By design: the archive's name check, behind the packages' rules, refuses U+007F (general
                    // category Cc, folder spec §4.7, OW-22), where the packages refuse U+0000 to U+001F only.
                    if (e == null || !e.Message.StartsWith("character element id \"c-\u007f\" cannot be a file name: its file name ",
                            StringComparison.Ordinal))
                        off.Add($"{Label(c)}: wanted the name check's refusal, got {e?.Message ?? "a write"}");
                    if (files.Count > 0) off.Add($"{Label(c)}: wrote {string.Join(", ", files)}");
                    continue;
                }

                var want = new List<string> { "box/world/" + (string)c["path"] };
                if (e != null) off.Add($"{Label(c)}: refused: {e.Message}");
                else if (!files.SequenceEqual(want)) off.Add($"{Label(c)}: wanted {want[0]}, wrote {string.Join(", ", files)}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }
    }
}
