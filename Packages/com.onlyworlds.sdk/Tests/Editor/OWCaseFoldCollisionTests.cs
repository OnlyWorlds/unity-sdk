using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// Two elements of one type whose file names are one once case is folded (NFC, then simple case folding, the
    /// archive's own fold, folder spec §4.7 OW-18) are refused by the folder writer and by the API export, before
    /// anything is written. For ids like these the collision rule's full-id form folds like the short one, so it cannot
    /// settle them: written, one landed over the other on NTFS with no word (measured 2026-11-28, Ab1/ab1, Ä1/ä1, Σ1/σ1).
    /// Pairs the fold keeps apart (ß/ss, İ/i) are both written.
    /// </summary>
    public class OWCaseFoldCollisionTests
    {
        private string _temp;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "ow-casefold-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_temp);
        }

        [TearDown]
        public void TearDown()
        {
            if (_temp != null && Directory.Exists(_temp)) Directory.Delete(_temp, recursive: true);
        }

        /// <summary>Joined by the fold: ASCII, Latin-1, a titlecase letter, the Kelvin sign, and three sigmas.</summary>
        private static readonly string[][] Joined =
        {
            new[] { "Ab1", "ab1" }, new[] { "Ä1", "ä1" }, new[] { "ǅ1", "ǆ1" },
            new[] { "K1", "k1" }, new[] { "Σ1", "σ1", "ς1" },
        };

        /// <summary>Kept apart by the fold: ß is not ss (that is full folding), İ is not i (simple folding has no row for it).</summary>
        private static readonly string[][] Apart = { new[] { "ß1", "ss1" }, new[] { "İ1", "i1" } };

        private static IEnumerable<TestCaseData> Cases(string[][] pairs)
        {
            foreach (var name in new[] { null, "Bob" })
                foreach (var pair in pairs)
                    yield return new TestCaseData(pair, name).SetName($"{{m}}({string.Join("/", pair)}, {name ?? "unnamed"})");
        }

        private static IEnumerable<TestCaseData> JoinedCases() => Cases(Joined);

        private static IEnumerable<TestCaseData> ApartCases() => Cases(Apart);

        private static JObject Body(string id, string name)
        {
            var body = new JObject { ["id"] = id, ["type"] = "character" };
            if (name != null) body["name"] = name;
            return body;
        }

        private static string Page(IEnumerable<JObject> bodies)
            => "{\"data\":[" + string.Join(",", bodies.Select(b => b.ToString(Newtonsoft.Json.Formatting.None)))
               + "],\"has_more\":false,\"next_cursor\":null}";

        private static Task<OWFolderExportReport> Export(string folder, string[] ids, string name)
        {
            var transport = new RouteTransport { World = "{\"id\":\"w-1\",\"name\":\"W\"}" }
                .Type("character", Page(ids.Select(id => Body(id, name))));
            var client = new OWClient(new OWClientConfig
            {
                ApiKey = "ow_w_s3cr3tkeyvalue", ApiPin = "4242", Transport = transport, BaseUrl = "https://example.test/api/v2",
            });
            return OWFolderExport.ExportAsync(client, folder, new OWFolderExportOptions { IncludeMedia = false });
        }

        /// <summary>Each element file of the folder's character folder, by the id it holds.</summary>
        private static Dictionary<string, string> IdsOnDisk(string folder)
        {
            var dir = Path.Combine(folder, "elements", "character");
            return Directory.GetFiles(dir).ToDictionary(
                f => (string)JObject.Parse(File.ReadAllText(f))["id"], Path.GetFileName, StringComparer.Ordinal);
        }

        [TestCaseSource(nameof(JoinedCases))]
        public void Write_TwoIdsOneOnceFolded_IsRefused_AndNothingIsWritten(string[] ids, string name)
        {
            var folder = Path.Combine(_temp, "w");

            var e = Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.Write(folder, ids.Select(id => Body(id, name))));

            Assert.AreEqual(OWWorldArchiveReason.Collision, e.Reason);
            StringAssert.StartsWith("character elements ", e.Message);
            Assert.IsFalse(Directory.Exists(folder), "nothing written: " + folder);
        }

        [TestCaseSource(nameof(JoinedCases))]
        public async Task Export_TwoIdsOneOnceFolded_IsRefused_AndNothingIsWritten(string[] ids, string name)
        {
            var folder = Path.Combine(_temp, "e");
            OWFolderFormatException refused = null;
            try
            {
                await Export(folder, ids, name);
            }
            catch (OWFolderFormatException e)
            {
                refused = e;
            }

            Assert.IsNotNull(refused, "the export was not refused");
            Assert.AreEqual(OWWorldArchiveReason.Collision, refused.Reason);
            StringAssert.StartsWith("character elements ", refused.Message);
            CollectionAssert.IsEmpty(Directory.GetFileSystemEntries(_temp), "nothing written, nor a build folder left");
        }

        [TestCaseSource(nameof(ApartCases))]
        public void Write_TwoIdsApartOnceFolded_WritesBoth(string[] ids, string name)
        {
            var folder = Path.Combine(_temp, "w");

            OWFolderWriter.Write(folder, ids.Select(id => Body(id, name)));

            CollectionAssert.AreEquivalent(ids, IdsOnDisk(folder).Keys);
        }

        [TestCaseSource(nameof(ApartCases))]
        public async Task Export_TwoIdsApartOnceFolded_WritesBoth(string[] ids, string name)
        {
            var folder = Path.Combine(_temp, "e");

            await Export(folder, ids, name);

            CollectionAssert.AreEquivalent(ids, IdsOnDisk(folder).Keys);
        }

        [Test]
        public void Write_TheRefusal_NamesTheTypeBothIdsAndBothPaths()
        {
            var e = Assert.Throws<OWFolderFormatException>(
                () => OWFolderWriter.Write(Path.Combine(_temp, "w"), new[] { Body("ab1", "Bob"), Body("Ab1", "Bob") }));

            Assert.AreEqual(
                "character elements \"Ab1\" and \"ab1\" would be written at elements/character/bob--Ab1.json and "
                + "elements/character/bob--ab1.json, one file name once case is folded (NFC, then simple case folding), "
                + "and a writer never writes one element over another; nothing was written.", e.Message);
        }

        [Test]
        public async Task Export_TheRefusal_NamesTheTypeBothIdsAndBothPaths()
        {
            OWFolderFormatException refused = null;
            try
            {
                await Export(Path.Combine(_temp, "e"), new[] { "σ1", "Σ1" }, null);
            }
            catch (OWFolderFormatException e)
            {
                refused = e;
            }

            Assert.IsNotNull(refused);
            Assert.AreEqual(
                "character elements \"Σ1\" and \"σ1\" would be written at elements/character/Σ1.json and "
                + "elements/character/σ1.json, one file name once case is folded (NFC, then simple case folding), "
                + "and a writer never writes one element over another; nothing was written.", refused.Message);
        }

        [Test]
        public void WriteElement_OverAnotherElementsFileOnceFolded_IsRefused_AndTheFileKeepsItsBytes()
        {
            var folder = Path.Combine(_temp, "w");
            var held = OWFolderWriter.WriteElement(folder, Body("Ab1", null));
            var before = File.ReadAllBytes(held);

            var e = Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(folder, Body("ab1", null)));

            Assert.AreEqual(OWWorldArchiveReason.Collision, e.Reason);
            StringAssert.Contains("\"Ab1\" and \"ab1\"", e.Message);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(held));
            Assert.AreEqual(1, Directory.GetFiles(Path.GetDirectoryName(held)).Length);
        }

        [Test]
        public void Write_TwoUuidsSharingATail_StillTakeTheFullIdForm()
        {
            // The ordinary collision rule is unchanged: two ids that differ beyond case keep both files.
            var folder = Path.Combine(_temp, "w");
            const string a = "0191f3a2-7c4e-7b1a-9d2e-aaaa00000001", b = "0191f3a2-7c4e-7b1a-9d2e-bbbb00000001";

            OWFolderWriter.Write(folder, new[] { Body(b, "Bob"), Body(a, "Bob") });

            var names = IdsOnDisk(folder);
            Assert.AreEqual("bob--00000001.json", names[a]);
            Assert.AreEqual("bob--" + b + ".json", names[b]);
        }
    }
}
