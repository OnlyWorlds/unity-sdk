using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// A name that is not well-formed Unicode, one that holds half of a surrogate pair, is refused by the archive's name
    /// check (folder spec §4.7): no archive can carry it, and written out as UTF-8 it becomes another name. The folder
    /// writer's id check follows with no word of its own, since it asks the name check of <c>&lt;id&gt;.json</c>. The same
    /// words and cases as the TypeScript SDK's <c>test/lone-surrogate.test.mjs</c> (4.227.1) and the Python package's
    /// <c>tests/test_lone_surrogate.py</c>.
    /// </summary>
    /// <remarks>
    /// Every id here is built in C#. One that arrives as JSON (<c>"abc\ud800"</c>) is already U+FFFD when Newtonsoft
    /// hands it over, so on that path the check sees the replaced character and the id is written as <c>abc</c> and
    /// U+FFFD.
    /// </remarks>
    public class OWLoneSurrogateTests
    {
        private const string High = "\ud800";
        private const string Low = "\udc00";
        private const string Fffd = "�";
        private const string Why = "is not well-formed Unicode: it holds half of a surrogate pair";

        private string _parent;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-lone-surrogate-" + Guid.NewGuid().ToString("N"));
            _folder = Path.Combine(_parent, "world");
            Directory.CreateDirectory(_folder);
            OWFolderWriter.WriteWorld(_folder, new JObject { ["id"] = "w-1", ["name"] = "W" });
        }

        [TearDown]
        public void TearDown()
        {
            if (_parent != null && Directory.Exists(_parent)) Directory.Delete(_parent, recursive: true);
        }

        private static JObject Body(string id, string name = "")
            => new JObject { ["id"] = id, ["type"] = "character", ["name"] = name };

        private string[] ElementFiles()
        {
            var dir = Path.Combine(_folder, "elements", "character");
            return Directory.Exists(dir) ? Directory.GetFiles(dir).Select(Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).ToArray() : new string[0];
        }

        [Test]
        public void TheNameCheck_RefusesHalfOfASurrogatePair_EitherHalf_AnywhereInTheName()
        {
            foreach (var name in new[] { "abc" + High + ".json", "abc" + Low + ".json", Low + High + ".json", "a" + High + "b.json" })
                Assert.AreEqual(Why, OWWorldArchive.SegmentFault(name), string.Join(" ", name.Select(c => ((int)c).ToString("x4"))));
        }

        [Test]
        public void AWholePair_IsOneCharacter_AndPasses()
        {
            var pair = char.ConvertFromUtf32(0x1F600);
            Assert.IsNull(OWWorldArchive.SegmentFault("abc" + pair + ".json"));
            OWFolderWriter.WriteElement(_folder, Body("abc" + pair));
            CollectionAssert.AreEqual(new[] { "abc" + pair + ".json" }, ElementFiles());
        }

        [Test]
        public void TheIdCheck_FollowsTheNameCheck_AbcAndALoneHighHalfIsRefused_AbcAndFffdIsWritten()
        {
            const string want = "character element id \"abc\\ud800\" cannot be a file name: as \"abc\\ud800.json\" it " + Why + ".";
            Assert.AreEqual(want, OWFolderWriter.UnsafeIdFault("character", "abc" + High, out var reason));
            Assert.AreEqual(OWWorldArchiveReason.Name, reason);
            var e = Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_folder, Body("abc" + High)));
            Assert.AreEqual(want, e.Message);
            Assert.AreEqual(want, Assert.Throws<OWFolderFormatException>(
                () => OWFolderWriter.WriteElement(_folder, Body("abc" + High, "Probe Name"))).Message, "named, the same words");
            CollectionAssert.IsEmpty(ElementFiles(), "nothing written");

            Assert.IsNull(OWFolderWriter.UnsafeIdFault("character", "abc" + Fffd, out _));
            OWFolderWriter.WriteElement(_folder, Body("abc" + Fffd));
            CollectionAssert.AreEqual(new[] { "abc" + Fffd + ".json" }, ElementFiles());
        }

        [Test]
        public void ThePacker_RefusesAPathThatIsNotWellFormed_SoItNeverWritesThePairAsTwoEntriesOfOneName()
        {
            var names = new[]
            {
                "mimetype", "w/world.json", "w/elements/character/abc" + High + ".json", "w/elements/character/abc" + Fffd + ".json",
            };
            var fault = OWWorldArchive.EntryNamesFault(names, out var reason);
            Assert.AreEqual(OWWorldArchiveReason.Name, reason, fault);
            StringAssert.Contains(Why, fault);
        }

        [Test]
        public void AnIdHoldingALoneHalf_ThenTheSameIdWithFffd_TheFirstIsRefused_SoNoFileIsWrittenOver()
        {
            // Before the name check knew a lone half, the first was written under U+FFFD's name (a lone UTF-16 unit
            // becomes U+FFFD on its way to the disk), and the second id wrote over that file.
            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_folder, Body("abc" + High, "First")));
            OWFolderWriter.WriteElement(_folder, Body("abc" + Fffd, "Second"));
            var files = ElementFiles();
            Assert.AreEqual(1, files.Length, string.Join(", ", files));
            var written = JObject.Parse(File.ReadAllText(Path.Combine(_folder, "elements", "character", files[0])));
            Assert.AreEqual("abc" + Fffd, (string)written["id"]);
            Assert.AreEqual("Second", (string)written["name"]);
        }
    }
}
