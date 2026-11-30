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
    /// The id tail in a new element's file name, as schema-dist publishes its cases
    /// (<c>codegen/schema-dist/fixtures/folder-writer/id-tail.cases.json</c>, held to the vendored <c>MANIFEST.json</c>):
    /// each id, one character named Bob, written alone by the folder writer into an empty folder, lands at exactly the
    /// case's path. The tail is the id's last eight code points (an emoji is two UTF-16 units and one code point); when
    /// that cut begins with <c>-</c> or holds <c>--</c>, it is cut instead from the id with every <c>-</c> removed.
    /// </summary>
    public class OWIdTailCasesTests
    {
        private const string CasesPath = "fixtures/folder-writer/id-tail.cases.json";

        private const int WrittenCount = 9;

        private string _parent;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-id-tail-cases-" + Guid.NewGuid().ToString("N"));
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

        [Test]
        public void TheCasesFile_IsTheDists()
        {
            var want = TestPackage.DistSha256(CasesPath);
            Assert.IsNotNull(want, "MANIFEST.json records the cases file");
            Assert.AreEqual(want, TestPackage.Sha256Of(FixturePath),
                "the vendored cases are not the dist's bytes: re-vendor them (a checkout's line endings change the bytes)");
            Assert.AreEqual(1, (int)Doc()["version"], "the cases' version");
        }

        [Test]
        public void EveryCase_IsWrittenAtItsPath()
        {
            var written = Doc()["written"].Cast<JObject>().ToList();
            Assert.AreEqual(WrittenCount, written.Count, "the cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in written)
            {
                var folder = Path.Combine(_parent, "case-" + (number++).ToString("00"), "world");
                var body = new JObject { ["id"] = (string)c["id"], ["type"] = "character", ["name"] = (string)c["name"] };
                var label = $"{JsonConvert.ToString((string)c["id"])}, name \"{(string)c["name"]}\"";
                try
                {
                    OWFolderWriter.Write(folder, new[] { body });
                }
                catch (OWFolderFormatException e)
                {
                    off.Add($"{label}: refused: {e.Message}");
                    continue;
                }

                var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                    .Select(f => f.Substring(folder.Length + 1).Replace('\\', '/')).ToList();
                var want = (string)c["path"];
                if (files.Count != 1 || files[0] != want) off.Add($"{label}: wanted {want}, wrote {string.Join(", ", files)}");
            }

            Assert.IsEmpty(off, string.Join("\n", off));
        }
    }
}
