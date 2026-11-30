using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// An element id that cannot be one file name inside its type folder is refused by every writer that names a file
    /// from it, before anything is written (folder spec §3.2): the id is one non-empty segment (no <c>/</c>, no
    /// <c>\</c>, not <c>.</c> or <c>..</c>) and <c>&lt;id&gt;.json</c> passes the archive's own name check (§4.7, OW-22),
    /// whatever the element's name, so a device name is refused named too; then the resolved path lies inside the type
    /// folder.
    /// </summary>
    /// <remarks>
    /// Each test writes into <c>box/world</c> two levels inside its own temporary folder, so a write that left the world
    /// folder would still land where the test looks: every refusal asserts the whole temporary folder holds no file.
    /// </remarks>
    public class OWUnsafeIdTests
    {
        private const string Uuid = "0191f3a2-7c4e-7b1a-9d2e-3f4a5b6c7d8e";

        private string _parent;
        private string _folder;

        [SetUp]
        public void SetUp()
        {
            _parent = Path.Combine(Path.GetTempPath(), "ow-unsafe-id-" + Guid.NewGuid().ToString("N"));
            _folder = Path.Combine(_parent, "box", "world");
            Directory.CreateDirectory(Path.Combine(_parent, "box"));
        }

        [TearDown]
        public void TearDown()
        {
            if (_parent != null && Directory.Exists(_parent)) Directory.Delete(_parent, recursive: true);
        }

        /// <summary>Ids that would leave the folder, or name no file there, relative to the world folder.</summary>
        private static readonly string[] Relative =
        {
            "../x", "../../../escaped", "a/b", "a\\b", "..", ".", "ctl\u0001id", "urn:uuid:" + Uuid, "a<b", "a|b",
            "a?b", "a*b", "a\"b", "x\u0080", "x\u0085", "x\u009f", "con", "Con.txt", "lpt9",
        };

        /// <summary>Ids that name a drive or a root: on Windows the file would go outside the temporary folder too.</summary>
        private static readonly string[] Rooted = { "C:evil", "C:\\evil", "C:\\x", "\\x", "/x" };

        private static IEnumerable<TestCaseData> Cases(string[] ids, string label)
        {
            foreach (var id in ids)
            foreach (var name in new[] { "", "Probe Name" })
                yield return new TestCaseData(id, name).SetName("{m}" + $"_{label}({JsonConvert.ToString(id)}, \"{name}\")");
        }

        private static IEnumerable<TestCaseData> RelativeCases() => Cases(Relative, "Relative");
        private static IEnumerable<TestCaseData> RootedCases() => Cases(Rooted, "Rooted");

        private static JObject Body(string id, string name)
            => new JObject { ["id"] = id, ["type"] = "character", ["name"] = name };

        private void AssertNothingWritten()
        {
            var files = Directory.Exists(_parent) ? Directory.GetFiles(_parent, "*", SearchOption.AllDirectories) : new string[0];
            CollectionAssert.IsEmpty(files.Select(f => f.Substring(_parent.Length)), "a refused id writes nothing, anywhere");
        }

        private void AssertRefusal(OWFolderFormatException e, string id)
        {
            StringAssert.StartsWith($"character element id {JsonConvert.ToString(id)} ", e.Message);
            AssertNothingWritten();
        }

        // -- The folder writer --------------------------------------------------------------------------------------

        [TestCaseSource(nameof(RelativeCases))]
        [TestCaseSource(nameof(RootedCases))]
        public void WriteElement_RefusesTheId_AndWritesNothing(string id, string name)
        {
            var e = Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_folder, Body(id, name)));
            AssertRefusal(e, id);
        }

        [TestCaseSource(nameof(RelativeCases))]
        [TestCaseSource(nameof(RootedCases))]
        public void Write_RefusesTheWholeBatch_AndWritesNothing(string id, string name)
        {
            var batch = new[] { Body(Uuid, "Kept"), Body(id, name), Body("c-1", "") };
            var e = Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.Write(_folder, batch));
            AssertRefusal(e, id);
        }

        [Test]
        public void TheRefusal_NamesTheRule_InTheWordsTheOtherPackagesUse()
        {
            string Message(string id, string name = "")
                => Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_folder, Body(id, name))).Message;

            Assert.AreEqual("character element id \"../x\" cannot be a file name: it holds a path separator, / or \\.", Message("../x"));
            Assert.AreEqual("character element id \"a\\\\b\" cannot be a file name: it holds a path separator, / or \\.", Message("a\\b", "Named"));
            Assert.AreEqual("character element id \"..\" cannot be a file name: it is . or ...", Message(".."));
            Assert.AreEqual("character element id \"C:evil\" cannot be a file name: it holds a colon.", Message("C:evil"));
            Assert.AreEqual("character element id \"urn:uuid:" + Uuid + "\" cannot be a file name: it holds a colon.",
                Message("urn:uuid:" + Uuid, "Probe Name"), "the id is asked, though the short name is plain");
            Assert.AreEqual("character element id \"ctl\\u0001id\" cannot be a file name: it holds a control character.",
                Message("ctl\u0001id"));
            // Behind those rules, the archive's name check on <id>.json, whatever the name, in the TypeScript SDK's words.
            Assert.AreEqual("character element id \"x\u007f\" cannot be a file name: as \"x\u007f.json\" it holds a reserved or control character.",
                Message("x\u007f"));
            Assert.AreEqual("character element id \"a|b\" cannot be a file name: as \"a|b.json\" it holds a reserved or control character.",
                Message("a|b", "Probe Name"), "a character Windows refuses, named");
            Assert.AreEqual("character element id \"con\" cannot be a file name: as \"con.json\" it is a Windows device name.",
                Message("con", "Bob"), "a device name, named: its file would be bob--con.json");
            Assert.AreEqual("character element id \"NUL.x\" cannot be a file name: as \"NUL.x.json\" it is a Windows device name.",
                Message("NUL.x"), "a device name before the first dot, any case");
            AssertNothingWritten();
        }

        [Test]
        public void TheRefusal_IsUnsafePath_ForTheSegment_AndName_ForACharacterNoNameHolds()
        {
            string Reason(string id) => Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_folder, Body(id, ""))).Reason;

            Assert.AreEqual(OWWorldArchiveReason.UnsafePath, Reason("a/b"));
            Assert.AreEqual(OWWorldArchiveReason.UnsafePath, Reason(".."));
            Assert.AreEqual(OWWorldArchiveReason.Name, Reason("ab:c"));
            Assert.AreEqual(OWWorldArchiveReason.Name, Reason("a:b"), "a colon, though a:b.json would name a drive");
            Assert.AreEqual(OWWorldArchiveReason.Name, Reason("ctl\u0001id"));
            Assert.AreEqual(OWWorldArchiveReason.Name, Reason("x\u007f"), "the archive's own name check");
            Assert.AreEqual(OWWorldArchiveReason.Name, Reason("con"), "a device name, the archive's own name check");
        }

        [TestCase(Uuid, "")]
        [TestCase(Uuid, "Probe Name")]
        [TestCase("c-1", "")]
        [TestCase("c-1", "Probe Name")]
        [TestCase("x ", "")]
        [TestCase("x.", "Probe Name")]
        [TestCase("console", "Probe Name")]
        public void AnIdThatIsOneFileName_IsWritten_InItsTypeFolder(string id, string name)
        {
            var path = OWFolderWriter.WriteElement(_folder, Body(id, name));

            Assert.AreEqual(Path.GetFullPath(Path.Combine(_folder, "elements", "character")), Path.GetDirectoryName(Path.GetFullPath(path)));
            Assert.AreEqual(id, (string)OWFolderWriter.ReadJsonFile(path)["id"]);
            Assert.AreEqual(1, Directory.GetFiles(_parent, "*", SearchOption.AllDirectories).Length);
        }

        // -- The second guard ---------------------------------------------------------------------------------------

        [Test]
        public void TheSecondGuard_RefusesAFileNameWhosePathLeavesTheTypeFolder_WhateverMadeIt()
        {
            var type = Path.Combine(_folder, "elements", "character");
            Assert.IsNull(OWFolderWriter.OutsideFault("character", "c-1", type, "c-1.json"));
            Assert.AreEqual(
                "character element id \"x\" gives the file name \"../x.json\", which does not lie inside its type folder.",
                OWFolderWriter.OutsideFault("character", "x", type, "../x.json"));
            Assert.IsNotNull(OWFolderWriter.OutsideFault("character", "x", type, "a/x.json"), "below the type folder is not in it");
            Assert.IsNotNull(OWFolderWriter.OutsideFault("character", "x", type, Path.Combine(_parent, "x.json")), "a rooted name");
        }

        // -- Someone else's file: the envelope reader, then the folder writer; the file export -----------------------

        private string Download(string id, string name)
        {
            var path = Path.Combine(_parent, "download.json");
            var doc = new JObject
            {
                ["format"] = "onlyworlds-world-export",
                ["world"] = new JObject { ["id"] = Uuid, ["name"] = "W" },
                ["elements"] = new JObject { ["character"] = new JArray(Body(id, name)) },
            };
            File.WriteAllText(path, doc.ToString(), new UTF8Encoding(false));
            return path;
        }

        [TestCaseSource(nameof(RelativeCases))]
        [TestCaseSource(nameof(RootedCases))]
        public void ACraftedDownload_ReadThenWritten_IsRefused_AndWritesNothing(string id, string name)
        {
            var file = Download(id, name);
            var read = OWEnvelopeReader.Read(file);
            Assert.AreEqual(1, read.Elements.Count, "the reader serves the element: the writer is what refuses");
            File.Delete(file);

            var e = Assert.Throws<OWFolderFormatException>(
                () => OWFolderWriter.Write(_folder, read.Elements.Select(el => el.Body)));
            AssertRefusal(e, id);
        }

        [TestCaseSource(nameof(RelativeCases))]
        [TestCaseSource(nameof(RootedCases))]
        public void ACraftedDownload_ExportedToAFolder_IsRefused_AndWritesNothing(string id, string name)
        {
            var file = Download(id, name);
            var e = Assert.ThrowsAsync<OWFolderFormatException>(
                async () => await OWFolderExport.ExportFileAsync(file, _folder, new OWFolderExportOptions { IncludeMedia = false }));
            File.Delete(file);
            AssertRefusal(e, id);
        }

        [Test]
        public async Task ACraftedDownload_OfAPlainUuidAndAHandId_IsWritten()
        {
            var file = Path.Combine(_parent, "download.json");
            File.WriteAllText(file, new JObject
            {
                ["format"] = "onlyworlds-world-export",
                ["world"] = new JObject { ["id"] = Uuid, ["name"] = "W" },
                ["elements"] = new JObject { ["character"] = new JArray(Body(Uuid, ""), Body("c-1", "Probe Name")) },
            }.ToString(), new UTF8Encoding(false));

            await OWFolderExport.ExportFileAsync(file, _folder, new OWFolderExportOptions { IncludeMedia = false });

            var names = Directory.GetFiles(Path.Combine(_folder, "elements", "character")).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal);
            CollectionAssert.AreEqual(new[] { Uuid + ".json", "probe-name--c-1.json" }, names);
        }
    }
}
