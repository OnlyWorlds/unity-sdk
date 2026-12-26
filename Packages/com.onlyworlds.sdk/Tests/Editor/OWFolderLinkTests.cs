using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// A world folder is read, packed, written and cleared through no link: not a symbolic link, nor on Windows a junction
    /// or mount point. The path the caller gives may be one. What is no link and only carries the attribute links carry
    /// (OneDrive's files, an app alias) is read as any file is.
    /// </summary>
    /// <remarks>
    /// The cases the TypeScript SDK (<c>folder-links.test.mjs</c>) and the Python package (<c>test_links.py</c>) hold for a
    /// link that stands there. A test makes its own links in a temp folder and takes each away by the link itself before
    /// the folder is deleted. A junction needs no rights on Windows; a link to a file does, and a test of one says so and
    /// is ignored where the system makes none.
    /// </remarks>
    public class OWFolderLinkTests
    {
        private const string Outside = "From Outside The World";

        private static readonly bool Windows = Path.DirectorySeparatorChar == '\\';

        private string _base;
        private string _root;
        private string _outside;
        private List<(string path, bool folder)> _links;

        [SetUp]
        public void SetUp()
        {
            _base = Path.Combine(Path.GetTempPath(), "ow-links-" + Guid.NewGuid().ToString("N"));
            _root = Path.Combine(_base, "world");
            _outside = Path.Combine(_base, "outside");
            _links = new List<(string, bool)>();

            Put(_root, "world.json", "w", "W");
            Put(_root, "elements/character/a.json", "a", "A");
            Put(_root, "elements/character/b.json", "b", "B");
            Put(_root, "elements/location/l.json", "l", "L");

            Put(_outside, "world.json", "w", Outside);
            Put(_outside, "character/a.json", "a", Outside);
            Put(_outside, "character/z.json", "z", Outside);
            Put(_outside, "pin/p.json", "p", Outside);
            Directory.CreateDirectory(Path.Combine(_outside, "notes"));
            File.WriteAllText(Path.Combine(_outside, "notes", "secret.md"), Outside);
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _links.Count - 1; i >= 0; i--) RemoveLink(_links[i].path, _links[i].folder);
            foreach (var (path, _) in _links)
            {
                if (Directory.Exists(path) || File.Exists(path))
                    throw new InvalidOperationException($"'{path}' still stands, so '{_base}' is not deleted: that could follow it.");
            }

            if (Directory.Exists(_base)) Directory.Delete(_base, true);
        }

        // -- The folder and its links ---------------------------------------------------------------------------

        private static string At(string root, string relative)
            => Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

        private static string Json(string id, string name) => new JObject { ["id"] = id, ["name"] = name }.ToString();

        private static void Put(string root, string relative, string id, string name)
        {
            var path = At(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Json(id, name));
        }

        private static int Run(string program, string arguments)
        {
            using (var process = Process.Start(new ProcessStartInfo(program, arguments)
                   {
                       UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                   }))
            {
                process.StandardOutput.ReadToEnd();
                process.StandardError.ReadToEnd();
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        private void LinkFolder(string at, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(at));
            var made = Windows ? Run("cmd.exe", $"/c mklink /J \"{at}\" \"{to}\"") : Run("ln", $"-s \"{to}\" \"{at}\"");
            Assert.AreEqual(0, made, $"the link '{at}' is made");
            _links.Add((at, true));
        }

        private void LinkFile(string at, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(at));
            var made = Windows ? Run("cmd.exe", $"/c mklink \"{at}\" \"{to}\"") : Run("ln", $"-s \"{to}\" \"{at}\"");
            if (made != 0) Assert.Ignore("Skipped: this system makes no link to a file without more rights.");
            _links.Add((at, false));
        }

        /// <summary>Takes the link away, never what it leads to (<c>rmdir</c> without <c>/s</c>, <c>del</c>, <c>rm</c>).</summary>
        private static void RemoveLink(string at, bool folder)
        {
            if (Windows) Run("cmd.exe", folder ? $"/c rmdir \"{at}\"" : $"/c del /f /q \"{at}\"");
            else Run("rm", $"-f \"{at}\"");
        }

        private void DeleteReal(string relative)
        {
            var path = At(_root, relative);
            if (File.Exists(path)) File.Delete(path);
            else Directory.Delete(path, true);
        }

        private static string[] Names(OWFolderReadResult read)
            => read.Elements.Concat(read.LegacyElements).Select(e => (string)e.Body["name"])
                .OrderBy(n => n, StringComparer.Ordinal).ToArray();

        /// <summary>The skipped links, as paths inside the world.</summary>
        private string[] Links(OWFolderReadResult read)
            => read.Skipped.Where(s => s.Reason.StartsWith("a link:", StringComparison.Ordinal))
                .Select(s => s.Path.Substring(_root.Length + 1).Replace('\\', '/')).ToArray();

        /// <summary>The pack refuses with <c>link</c>, names the path, and leaves no file.</summary>
        private void AssertPackRefuses(string named, OWWorldArchivePackOptions options = null)
        {
            var archive = Path.Combine(_base, "out.owworld");
            var e = Assert.Throws<OWFolderFormatException>(() => OWWorldArchive.Pack(_root, archive, options));
            Assert.AreEqual(OWWorldArchiveReason.Link, e.Reason, e.Message);
            StringAssert.Contains($"'{named}'", e.Message);
            Assert.IsFalse(File.Exists(archive), "nothing is written");
        }

        private void AssertOutsideIsWhole()
        {
            Assert.AreEqual(Json("w", Outside), File.ReadAllText(At(_outside, "world.json")));
            Assert.AreEqual(Json("a", Outside), File.ReadAllText(At(_outside, "character/a.json")));
            Assert.AreEqual(Json("z", Outside), File.ReadAllText(At(_outside, "character/z.json")));
            Assert.AreEqual(Json("p", Outside), File.ReadAllText(At(_outside, "pin/p.json")));
            Assert.AreEqual(5, Directory.GetFiles(_outside, "*", SearchOption.AllDirectories).Length, "no file more, none less");
        }

        // -- 1. A link inside the world -------------------------------------------------------------------------

        [Test]
        public void ATypeFolderThatIsALink_IsNamedAndNotRead_AndThePackRefuses()
        {
            DeleteReal("elements/character");
            LinkFolder(At(_root, "elements/character"), At(_outside, "character"));

            var read = OWFolderReader.Read(_root);
            CollectionAssert.AreEqual(new[] { "L" }, Names(read));
            CollectionAssert.AreEqual(new[] { "elements/character" }, Links(read));
            AssertPackRefuses("elements/character");
            AssertPackRefuses("elements/character", new OWWorldArchivePackOptions { IncludeHidden = false });
        }

        [Test]
        public void ElementsThatIsALink_IsNamedAndNotRead_AndThePackRefuses()
        {
            DeleteReal("elements");
            LinkFolder(At(_root, "elements"), _outside);

            var read = OWFolderReader.Read(_root);
            Assert.IsEmpty(Names(read));
            CollectionAssert.AreEqual(new[] { "elements" }, Links(read));
            AssertPackRefuses("elements");
        }

        [Test]
        public void SpatialThatIsALink_IsNamedAndNotRead_AndNotLookedAtWhenNotAskedFor()
        {
            LinkFolder(At(_root, "spatial"), _outside);

            var read = OWFolderReader.Read(_root);
            CollectionAssert.AreEqual(new[] { "A", "B", "L" }, Names(read));
            CollectionAssert.AreEqual(new[] { "spatial" }, Links(read));
            Assert.IsEmpty(OWFolderReader.Read(_root, includeLegacySpatial: false).Skipped);
            AssertPackRefuses("spatial");
        }

        [Test]
        public void ATypeFolderOfSpatialThatIsALink_IsNamedAndNotRead_AndThePackRefuses()
        {
            LinkFolder(At(_root, "spatial/pin"), At(_outside, "pin"));

            var read = OWFolderReader.Read(_root);
            CollectionAssert.AreEqual(new[] { "A", "B", "L" }, Names(read));
            CollectionAssert.AreEqual(new[] { "spatial/pin" }, Links(read));
            AssertPackRefuses("spatial/pin");
        }

        [Test]
        public void AnElementsFileThatIsALink_IsNamedAndNotRead_AndThePackRefuses()
        {
            DeleteReal("elements/character/a.json");
            LinkFile(At(_root, "elements/character/a.json"), At(_outside, "character/a.json"));

            var read = OWFolderReader.Read(_root);
            CollectionAssert.AreEqual(new[] { "B", "L" }, Names(read));
            CollectionAssert.AreEqual(new[] { "elements/character/a.json" }, Links(read));
            AssertPackRefuses("elements/character/a.json");
        }

        [Test]
        public void ALinkToAFolderWhereAnElementsFileWouldBe_IsNamed()
        {
            LinkFolder(At(_root, "elements/character/d.json"), At(_outside, "character"));

            var read = OWFolderReader.Read(_root);
            CollectionAssert.AreEqual(new[] { "A", "B", "L" }, Names(read));
            CollectionAssert.AreEqual(new[] { "elements/character/d.json" }, Links(read));
        }

        [Test]
        public void AFolderThatIsNoTypeAndALink_IsNamedAndNotListed()
        {
            LinkFolder(At(_root, "elements/old"), At(_outside, "character"));

            var read = OWFolderReader.Read(_root);
            CollectionAssert.AreEqual(new[] { "A", "B", "L" }, Names(read));
            CollectionAssert.AreEqual(new[] { "elements/old" }, Links(read));
            Assert.AreEqual(1, read.Skipped.Count, "the files behind it are not listed");
        }

        [Test]
        public void ALinkThatLeadsNowhere_IsNamed()
        {
            DeleteReal("elements/character");
            var gone = Path.Combine(_base, "gone");
            Directory.CreateDirectory(gone);
            LinkFolder(At(_root, "elements/character"), gone);
            Directory.Delete(gone);

            var read = OWFolderReader.Read(_root);
            CollectionAssert.AreEqual(new[] { "L" }, Names(read));
            CollectionAssert.AreEqual(new[] { "elements/character" }, Links(read));
            AssertPackRefuses("elements/character");
        }

        [Test]
        public void AWorldJsonThatIsALink_IsNoWorldJson_AndTheRefusalSaysSo()
        {
            DeleteReal("world.json");
            LinkFile(At(_root, "world.json"), At(_outside, "world.json"));
            AssertNoWorldJson();
        }

        [Test]
        public void ALinkToAFolderNamedWorldJson_IsNoWorldJson_AndTheRefusalSaysSo()
        {
            DeleteReal("world.json");
            LinkFolder(At(_root, "world.json"), At(_outside, "character"));
            AssertNoWorldJson();
        }

        private void AssertNoWorldJson()
        {
            var e = Assert.Throws<OWFolderFormatException>(() => OWFolderReader.Read(_root));
            StringAssert.StartsWith($"No world.json in '{_root}'", e.Message);
            StringAssert.Contains("is a link", e.Message);
            AssertPackRefuses("world.json");
            Assert.AreEqual(OWWorldArchiveReason.Link,
                Assert.Throws<OWFolderFormatException>(() => OWWorldArchive.DefaultArchiveName(_root)).Reason);
        }

        // -- 2. What only the pack carries ----------------------------------------------------------------------

        [TestCase("records")]
        [TestCase("records/notes")]
        [TestCase("records/notes/deep")]
        [TestCase("records/.notes")]
        [TestCase("media")]
        [TestCase("media/m1")]
        public void AFolderThePackCarriesThatIsALink_IsRefused(string at)
        {
            LinkFolder(At(_root, at), At(_outside, "notes"));

            AssertPackRefuses(at);
            Assert.AreEqual(3, OWFolderReader.Read(_root).Elements.Count, "the folder reader reads neither, and reads the rest");
        }

        [TestCase("records/notes.md")]
        [TestCase("records/tool/notes.md")]
        [TestCase("records/tool/notes.md.meta")]
        [TestCase("media/m1/a.png")]
        [TestCase("elements/character/notes.txt")]
        public void AFileThePackCarriesThatIsALink_IsRefused(string at)
        {
            LinkFile(At(_root, at), At(_outside, "notes/secret.md"));
            AssertPackRefuses(at);
        }

        [Test]
        public void ARecordsManifestThatIsALink_IsRefused_NotReadForWhatIsPrivate()
        {
            File.WriteAllText(At(_outside, "notes/secret.md"), "not JSON");
            LinkFile(At(_root, "records/RECORDS.json"), At(_outside, "notes/secret.md"));
            AssertPackRefuses("records/RECORDS.json");
            AssertPackRefuses("records/RECORDS.json", new OWWorldArchivePackOptions { IncludePrivateRecords = true });
        }

        [Test]
        public void ALinkWithANameThePackLeavesOut_RefusesNothing()
        {
            LinkFolder(At(_root, "elements/.tool"), At(_outside, "character"));
            LinkFolder(At(_root, "elements/character/__MACOSX"), At(_outside, "character"));
            LinkFolder(At(_root, "records/__MACOSX"), At(_outside, "notes"));
            LinkFolder(At(_root, "records/diary"), At(_outside, "notes"));
            LinkFolder(At(_root, "backup"), At(_outside, "notes"));
            File.WriteAllText(At(_root, "records/RECORDS.json"), "[{\"producer\": \"Diary\", \"private\": true}]");

            var archive = Path.Combine(_base, "out.owworld");
            CollectionAssert.AreEqual(
                new[]
                {
                    "mimetype", "world/elements/character/a.json", "world/elements/character/b.json",
                    "world/elements/location/l.json", "world/records/RECORDS.json", "world/world.json",
                },
                OWWorldArchive.Pack(_root, archive));
            Assert.IsEmpty(OWFolderReader.Read(_root).Skipped, "a dot folder is a tool's, a link or not");

            File.Delete(archive);
            AssertPackRefuses("records/diary", new OWWorldArchivePackOptions { IncludePrivateRecords = true });
        }

        // -- 3. The path the caller gives -----------------------------------------------------------------------

        [Test]
        public void ThePathGivenMayBeALink_OrLieUnderOne()
        {
            LinkFolder(Path.Combine(_base, "to-world"), _root);
            LinkFolder(Path.Combine(_base, "up"), _base);

            foreach (var given in new[] { Path.Combine(_base, "to-world"), Path.Combine(_base, "up", "world") })
            {
                var read = OWFolderReader.Read(given);
                CollectionAssert.AreEqual(new[] { "A", "B", "L" }, Names(read), given);
                Assert.IsEmpty(read.Skipped, given);

                var archive = Path.Combine(_base, "out.owworld");
                Assert.AreEqual(5, OWWorldArchive.Pack(given, archive).Count, given);

                OWFolderWriter.WriteWorld(given, new JObject { ["id"] = "w", ["name"] = "W" });
                OWFolderWriter.WriteElement(given, Character("n", "New"));
                Assert.AreEqual(4, OWFolderReader.Read(_root).Elements.Count, given);
                Assert.IsTrue(OWFolderWriter.DeleteElement(given, "n"), given);
                Assert.AreEqual(3, OWFolderReader.Read(_root).Elements.Count, given);
            }
        }

        // -- 4. Removing and writing ----------------------------------------------------------------------------

        private static JObject Character(string id, string name)
            => new JObject { ["id"] = id, ["type"] = "character", ["name"] = name };

        private static void AssertLink(TestDelegate write, string named)
        {
            var e = Assert.Throws<OWFolderFormatException>(write);
            Assert.AreEqual(OWWorldArchiveReason.Link, e.Reason, e.Message);
            StringAssert.Contains(named, e.Message.Replace('\\', '/'));
            StringAssert.Contains("nothing was written", e.Message);
        }

        [Test]
        public void ThroughATypeFolderThatIsALink_NothingIsRemovedOrWritten()
        {
            DeleteReal("elements/character");
            LinkFolder(At(_root, "elements/character"), At(_outside, "character"));

            Assert.IsFalse(OWFolderWriter.DeleteElement(_root, "a"), "the file outside is not the world's to remove");
            Assert.IsTrue(OWFolderWriter.DeleteElement(_root, "l"), "one inside goes as before");
            AssertLink(() => OWFolderWriter.WriteElement(_root, Character("a", "A")), "elements/character");
            AssertLink(() => OWFolderWriter.WriteElement(_root, Character("n", "New")), "elements/character");
            AssertOutsideIsWhole();
        }

        [Test]
        public void ThroughElementsThatIsALink_NothingIsRemovedOrWritten()
        {
            DeleteReal("elements");
            LinkFolder(At(_root, "elements"), _outside);

            Assert.IsFalse(OWFolderWriter.DeleteElement(_root, "a"));
            AssertLink(() => OWFolderWriter.WriteElement(_root, Character("a", "A")), "elements");
            AssertOutsideIsWhole();
        }

        [Test]
        public void ThroughALegacyTypeFolderThatIsALink_NothingIsWritten()
        {
            LinkFolder(At(_root, "spatial/pin"), At(_outside, "pin"));

            var written = OWFolderWriter.WriteElement(_root, new JObject { ["id"] = "p", ["type"] = "pin", ["name"] = "" });
            Assert.AreEqual(At(_root, "elements/pin/p.json"), written, "the pin outside is not in this world, so this one is new");
            AssertOutsideIsWhole();
        }

        [Test]
        public void ABatchWithOneTypeFolderThatIsALink_WritesNothingAtAll()
        {
            DeleteReal("elements/character");
            LinkFolder(At(_root, "elements/character"), At(_outside, "character"));

            AssertLink(() => OWFolderWriter.Write(_root, new[]
            {
                new JObject { ["id"] = "e", ["type"] = "event", ["name"] = "" }, Character("n", "New"),
            }), "elements/character");
            Assert.IsFalse(Directory.Exists(At(_root, "elements/event")), "the event, first by id, is not written either");
            AssertOutsideIsWhole();
        }

        [Test]
        public void AnElementsFileThatIsALink_IsNotRemovedAndNotWrittenThrough()
        {
            DeleteReal("elements/character/a.json");
            var link = At(_root, "elements/character/a.json");
            LinkFile(link, At(_outside, "character/a.json"));

            Assert.IsFalse(OWFolderWriter.DeleteElement(_root, "a"));
            Assert.IsTrue(File.Exists(link), "the link stays too");
            AssertLink(() => OWFolderWriter.WriteElement(_root, Character("a", "")), "elements/character/a.json");
            AssertLink(() => OWFolderWriter.Write(_root, new[]
            {
                new JObject { ["id"] = "0", ["type"] = "event", ["name"] = "" }, Character("a", ""),
            }), "elements/character/a.json");
            Assert.IsFalse(Directory.Exists(At(_root, "elements/event")));
            AssertOutsideIsWhole();
        }

        [Test]
        public void ARenamesOldFileThatIsALink_IsNeitherWrittenNorRemoved()
        {
            // Another name of this element's id, and a link: not the world's file, so the write leaves it as it is.
            DeleteReal("elements/character/a.json");
            var link = At(_root, "elements/character/a.json");
            LinkFile(link, At(_outside, "character/a.json"));

            var written = OWFolderWriter.WriteElement(_root, Character("a", "Ada"));
            Assert.AreEqual(At(_root, "elements/character/ada--a.json"), written);
            Assert.IsTrue(File.Exists(link));
            AssertOutsideIsWhole();
        }

        [Test]
        public void ALinkToAFolderWhereTheFileWouldBe_IsRefused()
        {
            LinkFolder(At(_root, "elements/character/n.json"), At(_outside, "character"));

            AssertLink(() => OWFolderWriter.WriteElement(_root, Character("n", "")), "elements/character/n.json");
            AssertOutsideIsWhole();
        }

        [Test]
        public void AWorldJsonThatIsALink_IsNotWrittenThrough()
        {
            DeleteReal("world.json");
            LinkFile(At(_root, "world.json"), At(_outside, "world.json"));

            AssertLink(() => OWFolderWriter.WriteWorld(_root, new JObject { ["id"] = "w", ["name"] = "W" }), "world.json");
            AssertOutsideIsWhole();
        }

        // -- 5. What is no link ---------------------------------------------------------------------------------

        [TestCase(0xA000000Cu, true, TestName = "Tag_ASymbolicLink")]
        [TestCase(0xA0000003u, true, TestName = "Tag_AJunctionOrMountPoint")]
        [TestCase(0x9000001Au, false, TestName = "Tag_OneDrive")]
        [TestCase(0x9000601Au, false, TestName = "Tag_OneDrive_AnotherOfItsSixteen")]
        [TestCase(0x9000F01Au, false, TestName = "Tag_OneDrive_TheLastOfThem")]
        [TestCase(0x80000017u, false, TestName = "Tag_ACompressedFile")]
        [TestCase(0x80000013u, false, TestName = "Tag_ADeduplicatedFile")]
        [TestCase(0x8000001Bu, false, TestName = "Tag_AnAppAlias")]
        public void OnlyTwoOfWindowsTagsAreLinks(uint tag, bool link) => Assert.AreEqual(link, OWDiskLink.IsLinkTag(tag));

        [Test]
        public void AFileWithTheAttributeAndNoLink_IsNoLink()
        {
            if (!Windows) Assert.Ignore("Only Windows gives the attribute to what is no link.");
            var alias = AppAlias();
            if (alias == null) Assert.Ignore("Skipped: this machine has no app alias to look at.");

            Assert.IsFalse(OWDiskLink.Is(alias), alias);
        }

        /// <summary>An app alias of this machine (Windows' attribute with no link's tag), or null.</summary>
        private static string AppAlias()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps");
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.exe").FirstOrDefault(f => (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0)
                : null;
        }

#if UNITY_EDITOR_WIN
        /// <summary>A folder reached by a path past 260 characters, everything in it made and removed by a short one.</summary>
        private string FarWayTo(string folder)
        {
            var way = Path.Combine(_base, new string('n', 240 - _base.Length - 1));
            LinkFolder(way, folder);
            return way;
        }

        [Test]
        public void AFileWithTheAttributeAndNoLink_IsNoLink_PastThePathLimitToo()
        {
            // OneDrive keeps deep folders. An app alias stands in for one of its files: the attribute, and no link's tag.
            var alias = AppAlias();
            if (alias == null) Assert.Ignore("Skipped: this machine has no app alias to look at.");
            var apps = "apps-" + new string('a', 40);
            LinkFolder(Path.Combine(_base, "t", apps), Path.GetDirectoryName(alias));

            var far = Path.Combine(FarWayTo(Path.Combine(_base, "t")), apps, Path.GetFileName(alias));
            Assert.Greater(far.Length, 260);
            Assert.AreNotEqual((FileAttributes)0, File.GetAttributes(far) & FileAttributes.ReparsePoint, "the attribute is seen there");
            Assert.IsFalse(OWDiskLink.Is(far), far);
            Assert.IsFalse(OWDiskLink.In(Path.GetDirectoryName(far)).Contains(Path.GetFileName(far)));
            Assert.IsTrue(OWDiskLink.Is(Path.GetDirectoryName(far)), "and a link there is still one");
        }

        [TestCase(@"C:\w\a.json", @"\\?\C:\w\a.json")]
        [TestCase("C:/w/a.json", @"\\?\C:\w\a.json")]
        [TestCase(@"\\server\share\w\a.json", @"\\?\UNC\server\share\w\a.json")]
        [TestCase(@"\\?\C:\w\a.json", @"\\?\C:\w\a.json")]
        [TestCase(@"\\?\UNC\server\share\a.json", @"\\?\UNC\server\share\a.json")]
        public void ThePathWindowsIsAsked_HasNoLimit(string path, string asked) => Assert.AreEqual(asked, OWDiskLink.Unlimited(path));

        [Test]
        public void ATagIsRead_PastThePathLimitToo()
        {
            var folder = new string('f', 60);
            Put(Path.Combine(_base, "t"), folder + "/a.json", "a", "A");
            var far = Path.Combine(FarWayTo(Path.Combine(_base, "t")), folder, "a.json");

            Assert.Greater(far.Length, 260);
            Assert.IsTrue(OWDiskLink.TryReadTag(far, out var tag), far);
            Assert.AreEqual(0u, tag);
            Assert.IsFalse(OWDiskLink.TryReadTag(far + "x", out _), "nothing there gives no tag");
        }
#endif

        [Test]
        public void WhatIsThereAndWhatIsNot()
        {
            LinkFolder(Path.Combine(_base, "j"), _outside);

            Assert.IsTrue(OWDiskLink.Is(Path.Combine(_base, "j")));
            Assert.IsFalse(OWDiskLink.Is(Path.Combine(_base, "j", "world.json")), "a file behind a link is itself none");
            Assert.IsFalse(OWDiskLink.Is(_root));
            Assert.IsFalse(OWDiskLink.Is(At(_root, "world.json")));
            Assert.IsFalse(OWDiskLink.Is(At(_root, "no-such-file.json")));
            Assert.IsFalse(OWDiskLink.Is(At(_root, "no-such-folder/file.json")));
        }
    }
}
