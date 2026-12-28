#if UNITY_EDITOR_WIN
using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// A world whose files lie at Windows' path limit or past it (260 characters) is read, written, cleared and packed as
    /// any other. Unity's Mono lists such a file and can't open it by its plain path, so it used to be skipped as
    /// "unparseable JSON", and a <c>world.json</c> that deep refused the whole world.
    /// </summary>
    public class OWLongPathTests
    {
        private string _base;

        [SetUp]
        public void SetUp() => _base = Path.Combine(Path.GetTempPath(), "ow-long-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_base)) Directory.Delete(@"\\?\" + _base, true);
        }

        /// <summary>A folder under the test's own whose path is exactly this long.</summary>
        private string FolderOf(int length)
        {
            var folder = _base;
            while (folder.Length < length)
            {
                var left = length - folder.Length - 1;
                folder = Path.Combine(folder, new string('d', left > 101 ? 100 : left));
            }

            Assert.AreEqual(length, folder.Length);
            return folder;
        }

        private static string Put(string root, string relative, string id, string name)
        {
            var path = Path.Combine(root, relative.Replace('/', '\\'));
            Directory.CreateDirectory(@"\\?\" + Path.GetDirectoryName(path));
            File.WriteAllText(@"\\?\" + path, new JObject { ["id"] = id, ["name"] = name }.ToString());
            return path;
        }

        private static JObject OnDisk(string path) => JObject.Parse(File.ReadAllText(@"\\?\" + path));

        // elements\character\a.json is 27 characters with the slash before it: the file is at 259, 260, 261 and far past.
        [TestCase(259)]
        [TestCase(260)]
        [TestCase(261)]
        [TestCase(420)]
        public void AnElementIsRead_AtAnyDepth(int fileLength)
        {
            var root = FolderOf(fileLength - @"\elements\character\a.json".Length);
            Put(root, "world.json", "w", "W");
            var file = Put(root, "elements/character/a.json", "a", "A");
            Assert.AreEqual(fileLength, file.Length);

            var read = OWFolderReader.Read(root);

            Assert.IsEmpty(read.Skipped.Select(s => s.Reason));
            Assert.AreEqual("A", (string)read.Elements.Single().Body["name"]);
            Assert.AreEqual(file, read.Elements.Single().Path, "the path is named as the caller gave it");
        }

        [Test]
        public void AWorldJsonPastTheLimit_IsRead()
        {
            var root = FolderOf(300);
            Put(root, "world.json", "w", "W");

            Assert.AreEqual("w", (string)OWFolderReader.Read(root).World["id"]);
        }

        [Test]
        public void AFilePastTheLimitThatIsNoJson_IsStillSaidToBe()
        {
            var root = FolderOf(300);
            Put(root, "world.json", "w", "W");
            File.WriteAllText(@"\\?\" + Put(root, "elements/character/a.json", "a", "A"), "{");

            Assert.AreEqual("unparseable JSON", OWFolderReader.Read(root).Skipped.Single().Reason);
        }

        [Test]
        public void AnElementIsSavedRenamedAndRemoved_PastTheLimit()
        {
            var root = FolderOf(300);
            OWFolderWriter.WriteWorld(root, new JObject { ["id"] = "w", ["name"] = "W" });
            var first = OWFolderWriter.WriteElement(root, new JObject { ["id"] = "a", ["type"] = "character", ["name"] = "Ann" });
            Assert.AreEqual("Ann", (string)OnDisk(first)["name"]);

            var second = OWFolderWriter.WriteElement(root, new JObject { ["id"] = "a", ["type"] = "character", ["name"] = "Bea" });

            Assert.AreEqual("Bea", (string)OnDisk(second)["name"]);
            Assert.AreEqual(1, Directory.GetFiles(Path.GetDirectoryName(second)).Length, "one element, one file");
            Assert.IsTrue(OWFolderWriter.DeleteElement(root, "a"));
            Assert.IsEmpty(Directory.GetFiles(Path.GetDirectoryName(second)));
        }

        [Test]
        public void AWorldIsPackedAndTheArchiveRead_PastTheLimit()
        {
            var folder = FolderOf(300);
            var root = Path.Combine(folder, "world");
            Put(root, "world.json", "w", "W");
            Put(root, "elements/character/a.json", "a", "A");
            Put(root, "records/manifest.json", "r", "R");
            File.WriteAllText(@"\\?\" + Path.Combine(root, "records", "manifest.json"), "[]");
            File.WriteAllText(@"\\?\" + Path.Combine(root, "elements", "character", "a.json.meta"),
                "fileFormatVersion: 2\nguid: 6d1efd315f67483c84647181a48e92f9\n");
            var archive = Path.Combine(folder, "w.owworld");

            OWWorldArchive.Pack(root, archive, false, false, includeHidden: false);

            Assert.AreEqual("A", (string)OWWorldArchive.Read(archive).Elements.Single().Body["name"]);
        }

        [Test]
        public void AnExportFileIsRead_PastTheLimit()
        {
            var folder = FolderOf(300);
            var path = Put(folder, "export.json", "x", "X");
            File.WriteAllText(@"\\?\" + path, "{\"format\": \"onlyworlds-world-export\", \"world\": {\"id\": \"w\", \"name\": \"W\"}, \"elements\": {}}");

            Assert.AreEqual("w", (string)OWEnvelopeReader.Read(path).World["id"]);
        }
    }
}
#endif
