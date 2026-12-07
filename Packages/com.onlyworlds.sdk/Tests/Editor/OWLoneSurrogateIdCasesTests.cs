using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The folder writer's lone-surrogate id cases, as schema-dist publishes them
    /// (<c>codegen/schema-dist/fixtures/folder-writer/lone-surrogate-ids.cases.json</c>, held to the vendored
    /// <c>MANIFEST.json</c>; the same bytes as the TypeScript SDK's and the Python package's): two ids, each holding half of
    /// a surrogate pair, refused in the file's words with nothing written. The file keeps them apart from
    /// <c>unsafe-ids.cases.json</c> because not every JSON reader can hold such a string.
    /// </summary>
    /// <remarks>
    /// This package's JSON reader cannot: Newtonsoft turns a lone <c>\ud800</c> or <c>\udc00</c> escape into U+FFFD, so a
    /// row parsed from the file reaches the writer as <c>abc</c> + U+FFFD, an id the writer writes (it is a written case of
    /// <c>unsafe-ids.cases.json</c>). The two ids are therefore built in C#, each checked against the file's own spelling of
    /// it, and posed with the row's name and words. <see cref="TheParsedIds_BecomeUFFFD_SoTheIdsAreBuiltInCSharp"/> holds
    /// the reason: if the reader ever keeps the half, that test fails and the rows can be read as they are.
    /// </remarks>
    public class OWLoneSurrogateIdCasesTests
    {
        private const string CasesPath = "fixtures/folder-writer/lone-surrogate-ids.cases.json";

        private const int RefusedCount = 2;
        private const int WrittenCount = 0;

        /// <summary>The file's refused ids in its order: each built in C#, and the escape the file spells it with.</summary>
        private static readonly (string Built, string Spelled)[] Ids =
        {
            ("abc\ud800", "abc\\ud800"),
            ("abc\udc00", "abc\\udc00"),
        };

        private string _parent;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-lone-surrogate-id-cases-" + Guid.NewGuid().ToString("N"));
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

        private static string Units(string s) => string.Join(" ", s.Select(c => ((int)c).ToString("x4")));

        /// <summary>The id as the file spells it: printable ASCII as itself, every other UTF-16 unit as <c>\uXXXX</c>.</summary>
        private static string Escaped(string s)
            => string.Concat(s.Select(c => c >= 0x20 && c < 0x7f && c != '"' && c != '\\' ? c.ToString() : "\\u" + ((int)c).ToString("x4")));

        [Test]
        public void TheCasesFile_IsTheDists()
        {
            var want = TestPackage.DistSha256(CasesPath);
            Assert.IsNotNull(want, "MANIFEST.json records the cases file");
            Assert.AreEqual(want, TestPackage.Sha256Of(FixturePath),
                "the vendored cases are not the dist's bytes: re-vendor them (a checkout's line endings change the bytes)");
            var doc = Doc();
            Assert.AreEqual(RefusedCount, doc["refused"].Count(), "the refused cases' count");
            Assert.AreEqual(WrittenCount, doc["written"].Count(), "the written cases' count");
        }

        [Test]
        public void TheParsedIds_BecomeUFFFD_SoTheIdsAreBuiltInCSharp()
        {
            var refused = Doc()["refused"].Cast<JObject>().ToList();
            Assert.AreEqual(Ids.Length, refused.Count, "one built id per row");
            for (var i = 0; i < refused.Count; i++)
                Assert.AreEqual("abc�", (string)refused[i]["id"],
                    $"row {i}: OWJson.ParseObject (Newtonsoft) reads the file's \"{Ids[i].Spelled}\" as abc + U+FFFD "
                    + $"(units {Units((string)refused[i]["id"])}), so a parsed row cannot carry half of a surrogate pair to "
                    + "the writer and this class builds the id in C#. If this fails, the reader now keeps the half: read the "
                    + "ids from the file instead.");
        }

        [Test]
        public void TheBuiltIds_AreTheFilesIds_AsItSpellsThem()
        {
            var text = File.ReadAllText(FixturePath);
            var at = 0;
            foreach (var (built, spelled) in Ids)
            {
                Assert.AreEqual(spelled, Escaped(built), $"{spelled}: the built id is the one the file spells (units {Units(built)})");
                var found = text.IndexOf("\"id\": \"" + spelled + "\"", at, StringComparison.Ordinal);
                Assert.That(found, Is.GreaterThanOrEqualTo(0), $"{spelled}: the file spells this id, after the one before it");
                at = found + 1;
            }
        }

        [Test]
        public void EveryRefusedCase_BuiltInCSharp_IsRefused_InTheFilesWords_AndNothingIsWritten()
        {
            var refused = Doc()["refused"].Cast<JObject>().ToList();
            Assert.AreEqual(Ids.Length, refused.Count, "one built id per row");
            var off = new List<string>();
            for (var i = 0; i < refused.Count; i++)
            {
                var c = refused[i];
                var id = Ids[i].Built;
                var name = (string)c["name"];
                var label = $"\"{Ids[i].Spelled}\", name \"{name}\"";
                var parent = Path.Combine(_parent, "case-" + i.ToString("00"));
                Directory.CreateDirectory(Path.Combine(parent, "box"));
                var body = new JObject { ["id"] = id, ["type"] = "character", ["name"] = name };
                OWFolderFormatException e = null;
                try
                {
                    OWFolderWriter.Write(Path.Combine(parent, "box", "world"), new[] { body });
                }
                catch (OWFolderFormatException x)
                {
                    e = x;
                }

                var files = Directory.GetFiles(parent, "*", SearchOption.AllDirectories)
                    .Select(f => f.Substring(parent.Length + 1).Replace('\\', '/'))
                    .OrderBy(f => f, StringComparer.Ordinal).ToList();
                if (files.Count > 0) off.Add($"{label}: wrote {string.Join(", ", files)}");
                if (e == null)
                {
                    off.Add($"{label}: not refused");
                    continue;
                }

                // The id as JSON text, the half written as the escape the file spells it with.
                var want = $"character element id \"{Ids[i].Spelled}\" cannot be a file name: {(string)c["why"]}.";
                if (e.Message != want) off.Add($"{label}: wanted {want} got {e.Message}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }
    }
}
