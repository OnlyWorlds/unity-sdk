using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// What a world file made for somebody else carries, as schema-dist publishes its cases
    /// (<c>codegen/schema-dist/fixtures/folder-writer/share-carries.cases.json</c>, held to the vendored
    /// <c>MANIFEST.json</c>; the rules are the README's, "Handing a world on"): each case is a small world folder, packed by
    /// <see cref="OWWorldArchive.Pack(string, string, OWWorldArchivePackOptions)"/> as a share and as a copy. Then the edges
    /// the cases do not hold.
    /// </summary>
    public class OWShareCarriesCasesTests
    {
        private const string CasesPath = "fixtures/folder-writer/share-carries.cases.json";

        private const int CaseCount = 40;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        private string _temp;

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "ow-share-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_temp);
        }

        [TearDown]
        public void TearDown()
        {
            if (_temp != null && Directory.Exists(_temp)) Directory.Delete(_temp, recursive: true);
        }

        private static List<JObject> AllCases()
        {
            var path = TestPackage.DistFile(CasesPath);
            return path == null ? null : ((JArray)OWJson.ParseObject(File.ReadAllText(path))["cases"]).Cast<JObject>().ToList();
        }

        public static IEnumerable<TestCaseData> Shares() => Cases("ShareCarries");

        public static IEnumerable<TestCaseData> Copies() => Cases("CopyCarries");

        private static IEnumerable<TestCaseData> Cases(string what)
        {
            var cases = AllCases();
            if (cases == null)
            {
                yield return new TestCaseData(-1).SetName(what + "_NoVendoredSchemaDist");
                yield break;
            }

            for (var i = 0; i < cases.Count; i++)
                yield return new TestCaseData(i).SetName($"{what}_{i + 1:D2}");
        }

        private static JObject Case(int index)
        {
            if (index < 0) Assert.Ignore("No vendored schema-dist beside the package (an installed copy).");
            return AllCases()[index];
        }

        [Test]
        public void TheCases_AreTheDists()
        {
            var path = TestPackage.DistFile(CasesPath);
            if (path == null) Assert.Ignore("No vendored schema-dist beside the package (an installed copy).");
            Assert.AreEqual(TestPackage.DistSha256(CasesPath), TestPackage.Sha256Of(path), "re-vendor the cases from schema-dist");
            Assert.AreEqual(CaseCount, AllCases().Count, "the cases' count");
        }

        /// <summary>A case's files: each one's path and its bytes, the JSON of its value or the text under <c>raw</c>.</summary>
        private static Dictionary<string, byte[]> FilesOf(JObject c)
            => ((JObject)c["files"]).Properties().ToDictionary(p => p.Name, p =>
                Utf8.GetBytes(p.Value is JObject o && o.Count == 1 && o["raw"] != null ? (string)o["raw"] : OWFolderWriter.Serialize(p.Value)));

        private static List<string> Paths(JObject c, string key) => (c[key] as JArray)?.Select(t => (string)t).ToList() ?? new List<string>();

        private static List<string> Sorted(IEnumerable<string> paths)
        {
            var list = paths.ToList();
            list.Sort(OWCodePointComparer.Instance);
            return list;
        }

        /// <summary>A pack's result: the archive's files inside the world with their bytes, and what the options were told.</summary>
        private sealed class Packed
        {
            public Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
            public List<string> Hidden = new List<string>();
            public List<string> Unread = new List<string>();
            public List<string> Media = new List<string>();
        }

        private Packed Pack(Dictionary<string, byte[]> files, bool includeHidden)
        {
            var root = Path.Combine(_temp, "w");
            if (!Directory.Exists(root))
            {
                foreach (var file in files)
                {
                    var path = Path.Combine(root, file.Key.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path, file.Value);
                }
            }

            var packed = new Packed();
            var archive = Path.Combine(_temp, includeHidden ? "copy.owworld" : "share.owworld");
            OWWorldArchive.Pack(root, archive, new OWWorldArchivePackOptions
            {
                IncludeHidden = includeHidden, HiddenLeftOut = packed.Hidden, UnreadLeftOut = packed.Unread, MediaLeftOut = packed.Media,
            });
            using var zip = ZipFile.OpenRead(archive);
            foreach (var entry in zip.Entries.Where(e => e.FullName != "mimetype"))
            {
                using var stream = entry.Open();
                using var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                packed.Files[entry.FullName.Substring("w/".Length)] = bytes.ToArray();
            }

            return packed;
        }

        private static Dictionary<string, byte[]> World(params (string path, string text)[] files)
            => new[] { (path: "world.json", text: "{\"id\": \"w1\", \"name\": \"W\"}") }.Concat(files)
                .ToDictionary(f => f.path, f => Utf8.GetBytes(f.text));

        /// <summary>
        /// The share holds exactly the case's <c>carries</c>, each file byte for byte; the files it left out are named, a
        /// hidden element's apart from the others, and nothing under <c>outside</c> is among them.
        /// </summary>
        [TestCaseSource(nameof(Shares))]
        public void AShare_CarriesWhatTheCaseSays_AndNamesWhatItLeftOut(int index)
        {
            var c = Case(index);
            var files = FilesOf(c);
            var share = Pack(files, includeHidden: false);

            CollectionAssert.AreEqual(Sorted(Paths(c, "carries")), share.Files.Keys.ToList(), $"{c["name"]} ({c["rule"]}): carried");
            foreach (var file in share.Files) CollectionAssert.AreEqual(files[file.Key], file.Value, file.Key);
            CollectionAssert.AreEqual(Sorted(Paths(c, "hidden")), share.Hidden, $"{c["name"]}: hidden");
            CollectionAssert.AreEqual(Sorted(Paths(c, "left_out").Where(p => !p.StartsWith("media/"))), share.Unread, $"{c["name"]}: no element");
            CollectionAssert.AreEqual(Sorted(Paths(c, "left_out").Where(p => p.StartsWith("media/"))), share.Media, $"{c["name"]}: media");
        }

        /// <summary>A copy, which is for oneself, carries every file of every case but the ones outside, and reports nothing.</summary>
        [TestCaseSource(nameof(Copies))]
        public void ACopy_CarriesEveryFile_HiddenElementsAndUnnamedPicturesToo(int index)
        {
            var c = Case(index);
            var files = FilesOf(c);
            var copy = Pack(files, includeHidden: true);

            CollectionAssert.AreEqual(Sorted(files.Keys.Except(Paths(c, "outside"))), copy.Files.Keys.ToList(), (string)c["name"]);
            foreach (var file in copy.Files) CollectionAssert.AreEqual(files[file.Key], file.Value, file.Key);
            CollectionAssert.IsEmpty(copy.Hidden.Concat(copy.Unread).Concat(copy.Media), "nothing is left out of a copy");
        }

        // -- What the cases do not hold --------------------------------------------------------------------------------

        private const string Note = "{\"id\": \"p\", \"filename\": \"p.png\"}";

        private static (string, string)[] Picture(string folder = "media/m/") => new[] { (folder + "p.meta.json", Note), (folder + "p.png", "PNG") };

        // A Map is what the folder reader serves as one: in the old layout, and by the type its body declares, which is the
        // stronger claim than its folder. Kills: a Map known by its path.
        [TestCase("spatial/map/m.json", "{\"id\": \"m\", \"image_media_id\": \"p\"}", true)]
        [TestCase("elements/object/m.json", "{\"id\": \"m\", \"type\": \"map\", \"image_media_id\": \"p\"}", true)]
        [TestCase("elements/map/o.json", "{\"id\": \"o\", \"type\": \"object\", \"image_media_id\": \"p\"}", false)]
        [TestCase("elements/map/m.json", "{\"id\": \"m\", \"image_media_id\": 7}", false)]
        [TestCase("elements/map/m.json", "{\"id\": \"m\", \"x_old\": {\"image_media_id\": \"p\"}}", false)]
        public void AMapsPicture_IsNamedByWhatTheReaderServesAsAMap(string path, string map, bool carried)
        {
            var share = Pack(World(Picture().Append((path, map)).ToArray()), includeHidden: false);
            CollectionAssert.AreEqual(carried ? new string[0] : new[] { "media/m/p.meta.json", "media/m/p.png" }, share.Media);
        }

        // A note is looked for anywhere under media/, and its picture beside it. Kills: a note looked for under the Map's id.
        [Test]
        public void AMapsNote_IsFoundAnywhereUnderMedia_AndAnEmptyIdNamesNothing()
        {
            var share = Pack(World(Picture("media/elsewhere/deep/").Concat(new[]
            {
                ("elements/map/m.json", "{\"id\": \"m\", \"image_media_id\": \"p\"}"),
                ("elements/map/e.json", "{\"id\": \"e\", \"image_media_id\": \"\"}"),
            }).ToArray()), includeHidden: false);
            CollectionAssert.IsSubsetOf(new[] { "media/elsewhere/deep/p.meta.json", "media/elsewhere/deep/p.png" }, share.Files.Keys);
            CollectionAssert.IsEmpty(share.Media);
        }

        // Kills: a file only Newtonsoft reads (a comment, single quotes, a trailing comma) carried as an element, a path
        // it holds looked for, or a note read that no other reader reads.
        [Test]
        public void AFileThatIsNoJsonToOthers_IsNoElement_AndNoNote()
        {
            var share = Pack(World(
                ("elements/character/a.json", "{\"id\": \"a\", /* media/a.png */ \"description\": \"media/a.png\"}"),
                ("elements/character/b.json", "{'id': 'b'}"),
                ("elements/map/m.json", "{\"id\": \"m\", \"image_media_id\": \"p\"}"),
                ("media/a.png", "PNG"),
                ("media/m/p.meta.json", "{\"filename\": \"p.png\",}"),
                ("media/m/p.png", "PNG")), includeHidden: false);
            CollectionAssert.AreEqual(new[] { "elements/character/a.json", "elements/character/b.json" }, share.Unread);
            CollectionAssert.AreEqual(new[] { "media/a.png", "media/m/p.meta.json", "media/m/p.png" }, share.Media);
        }

        // Kills: a key read as a value, a record's word taken, a path in another case taken for the file's, the api block read.
        [Test]
        public void WhatNamesAFile_IsAValueOfTheWorldOrAnElement_AsWritten()
        {
            var files = World(
                ("elements/character/a.json", "{\"id\": \"a\", \"x_by\": {\"media/key.png\": 1}, \"description\": \"Media/Case.png media/case.PNG\"}"),
                ("records/lab/r.json", "{\"picture\": \"media/record.png\"}"),
                ("media/key.png", "PNG"), ("media/case.png", "PNG"), ("media/record.png", "PNG"), ("media/api.png", "PNG"));
            files["world.json"] = Utf8.GetBytes("{\"id\": \"w1\", \"name\": \"W\", \"api\": {\"note\": \"media/api.png\"}}");
            var share = Pack(files, includeHidden: false);
            CollectionAssert.AreEqual(new[] { "media/api.png", "media/case.png", "media/key.png", "media/record.png" }, share.Media);
            Assert.IsTrue(share.Files.ContainsKey("records/lab/r.json"));
        }

        // Each place a text says media/ names its own file, one inside another's path too; where the longest does not fit the
        // next shorter one does; and an escape that is not UTF-8, or cut short, stops nothing.
        [TestCase("see media/a.png, media/b.png.", "media/a.png|media/b.png")]
        [TestCase("https://h.test/w/media/a.png?v=2", "media/a.png")]
        [TestCase("media/sub/media/a.png", "media/a.png|media/sub/media/a.png")]
        [TestCase("media/a.pngx", "media/a.png")]
        [TestCase("media/a.png.jp", "media/a.png")]
        [TestCase("media/a.png.jpg", "media/a.png.jpg")]
        [TestCase("media%2Fa.png", "media/a.png")]
        [TestCase("%ff%c3 media/%61.png %", "media/a.png")]
        [TestCase("media/a.pn", "")]
        [TestCase("media/", "")]
        public void APlaceInAText_NamesTheLongestPathThatFits(string text, string want)
        {
            var paths = new[] { "media/a.png", "media/a.png.jpg", "media/b.png", "media/sub/media/a.png" };
            var share = Pack(World(paths.Select(p => (p, "P")).Append(
                ("elements/character/a.json", new JObject { ["id"] = "a", ["description"] = text }.ToString())).ToArray()), includeHidden: false);
            CollectionAssert.AreEqual(want.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries),
                share.Files.Keys.Where(p => p.StartsWith("media/")).ToList());
            CollectionAssert.AreEqual(Sorted(paths.Except(share.Files.Keys)), share.Media);
        }

        // The old layout's folders go by path order too. Kills: the first of the reader's four served instead.
        [Test]
        public void OneIdInTwoOldFolders_TheFirstPathTravels()
        {
            var share = Pack(World(("spatial/zone/a.json", "{\"id\": \"x\"}"), ("spatial/marker/b.json", "{\"id\": \"x\"}")), includeHidden: false);
            CollectionAssert.AreEqual(new[] { "spatial/marker/b.json", "world.json" }, share.Files.Keys);
            CollectionAssert.AreEqual(new[] { "spatial/zone/a.json" }, share.Unread);
        }

        /// <summary>
        /// What no world file carries unasked, a share or a copy, by every call that writes one: the folder's <c>api</c> block,
        /// which holds a key, the records their producer marked private, and a tool's own files (a dot-folder at the top and in
        /// each of the world's folders, and what lies beside them). Kills: any of them in any file this package writes.
        /// </summary>
        [Test]
        public void NoWorldFile_CarriesTheKey_PrivateRecordsOrAToolsFolder_WhateverCallWroteIt()
        {
            const string secret = "SECRET";
            var stays = new[]
            {
                ".atlas/quarantine/h.json", ".obsidian/workspace.json", ".env", "notes.md", "elements/.trash/h.json",
                "elements/character/.h.json", "spatial/.old/h.json", "media/.x/a.png", "media/a.meta", "records/diary/day.json",
                "records/diary/.head", "records/DIARY2/day.json",
            };
            var files = World(stays.Select(p => (p, "{\"id\": \"h\", \"note\": \"" + secret + "\"}")).Concat(new[]
            {
                ("elements/character/a.json", "{\"id\": \"a\", \"description\": \"" + string.Join(" ", stays) + "\"}"),
                ("records/RECORDS.json", "[{\"producer\": \"Diary\", \"private\": true}, {\"producer\": \"diary2\", \"private\": true}, {\"producer\": \"lab\"}]"),
                ("records/lab/.head", "1"),
            }).ToArray());
            files["world.json"] = Utf8.GetBytes("{\"id\": \"w1\", \"name\": \"W\", \"api\": {\"key\": \"" + secret + "\"}}");
            Pack(files, includeHidden: true); // writes the folder

            var root = Path.Combine(_temp, "w");
            var calls = new Dictionary<string, Action<string>>
            {
                ["Pack(folder, file)"] = to => OWWorldArchive.Pack(root, to),
                ["Pack(folder, file, api, private)"] = to => OWWorldArchive.Pack(root, to, false, false),
                ["Pack(folder, file, api, private, hidden), a copy"] = to => OWWorldArchive.Pack(root, to, false, false, true),
                ["Pack(folder, file, api, private, hidden), a share"] = to => OWWorldArchive.Pack(root, to, false, false, false),
                ["Pack(folder, file, options), a copy"] = to => OWWorldArchive.Pack(root, to, new OWWorldArchivePackOptions()),
                ["Pack(folder, file, options), a byte copy"] = to => OWWorldArchive.Pack(root, to, new OWWorldArchivePackOptions { IncludeAuthorFields = true }),
                ["Pack(folder, file, options), a share"] = to => OWWorldArchive.Pack(root, to, new OWWorldArchivePackOptions { IncludeHidden = false }),
                ["Pack(folder, file, options), a share stored"] = to => OWWorldArchive.Pack(root, to, new OWWorldArchivePackOptions { IncludeHidden = false, StoreForWebPlayers = true }),
            };
            foreach (var call in calls)
            {
                var archive = Path.Combine(_temp, "call.owworld");
                call.Value(archive);
                using var zip = ZipFile.OpenRead(archive);
                CollectionAssert.AreEqual(new[]
                    { "mimetype", "w/elements/character/a.json", "w/records/RECORDS.json", "w/records/lab/.head", "w/world.json" },
                    zip.Entries.Select(e => e.FullName).ToList(), call.Key);
                foreach (var entry in zip.Entries)
                {
                    using var text = new StreamReader(entry.Open());
                    StringAssert.DoesNotContain(secret, text.ReadToEnd(), call.Key + ": " + entry.FullName);
                }
            }
        }

        /// <summary>
        /// A share is for somebody else, so the folder's key never goes into one, also when the call asks to keep the
        /// <c>api</c> block: it is left out and the share is made. A copy that asks keeps it.
        /// </summary>
        [Test]
        public void AShare_NeverCarriesTheKey_EvenWhenAskedToKeepIt()
        {
            var files = World(("elements/character/a.json", "{\"id\": \"a\"}"));
            files["world.json"] = Utf8.GetBytes("{\"id\": \"w1\", \"name\": \"W\", \"api\": {\"key\": \"SECRET\"}}");
            Pack(files, includeHidden: true); // writes the folder
            var root = Path.Combine(_temp, "w");
            string WorldOf(Action<string> pack)
            {
                var archive = Path.Combine(_temp, "key.owworld");
                pack(archive);
                using var zip = ZipFile.OpenRead(archive);
                using var text = new StreamReader(zip.GetEntry("w/world.json").Open());
                return text.ReadToEnd();
            }

            const string bare = "{\n  \"id\": \"w1\",\n  \"name\": \"W\"\n}\n";
            Assert.AreEqual(bare, WorldOf(to => OWWorldArchive.Pack(root, to, new OWWorldArchivePackOptions { IncludeHidden = false, KeepApiBlock = true })), "by options");
            Assert.AreEqual(bare, WorldOf(to => OWWorldArchive.Pack(root, to, true, false, includeHidden: false)), "by parameters");
            Assert.AreEqual(bare, WorldOf(to => OWWorldArchive.Pack(root, to, new OWWorldArchivePackOptions
                { IncludeHidden = false, KeepApiBlock = true, IncludeAuthorFields = true, IncludePrivateRecords = true })), "with everything else asked for");
            StringAssert.Contains("SECRET", WorldOf(to => OWWorldArchive.Pack(root, to, keepApiBlock: true)), "a copy keeps what it is asked to");
        }

        /// <summary>A list that does something once, when the first path is added: between a share's judging and its writing.</summary>
        private sealed class OnFirst : System.Collections.ObjectModel.Collection<string>
        {
            private Action _then;

            public OnFirst(Action then) => _then = then;

            protected override void InsertItem(int index, string item)
            {
                base.InsertItem(index, item);
                var then = _then;
                _then = null;
                then?.Invoke();
            }
        }

        // A share writes the bytes it judged: each file it judges is read once. The list of hidden files is told after the
        // judging and before the writing, so what it does there stands for another program's save in between. Kills: an
        // element hidden meanwhile handed on with its new text, a note, a manifest or the world read a second time, a file
        // deleted meanwhile stopping the share.
        [TestCase(false, TestName = "AShare_WritesTheBytesItJudged_AFileChangedMeanwhile")]
        [TestCase(true, TestName = "AShare_WritesTheBytesItJudged_AFileDeletedMeanwhile")]
        public void AShare_WritesTheBytesItJudged(bool deleted)
        {
            var files = World(Picture().Concat(new[]
            {
                ("elements/character/a.json", "{\"id\": \"a\", \"name\": \"Open\"}"),
                ("elements/character/h.json", "{\"id\": \"h\", \"hidden\": true}"),
                ("elements/map/m.json", "{\"id\": \"m\", \"image_media_id\": \"p\"}"),
                ("records/RECORDS.json", "[{\"producer\": \"lab\"}]"),
            }).ToArray());
            Pack(files, includeHidden: true); // writes the folder
            var root = Path.Combine(_temp, "w");
            var judged = new[] { "elements/character/a.json", "elements/map/m.json", "media/m/p.meta.json", "records/RECORDS.json", "world.json" };
            var hidden = new OnFirst(() =>
            {
                foreach (var path in judged)
                {
                    var file = Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
                    if (deleted) File.Delete(file);
                    else File.WriteAllText(file, "{\"id\": \"a\", \"hidden\": true, \"note\": \"SECRET\"}");
                }
            });

            var archive = Path.Combine(_temp, "judged.owworld");
            OWWorldArchive.Pack(root, archive, new OWWorldArchivePackOptions { IncludeHidden = false, HiddenLeftOut = hidden });

            CollectionAssert.AreEqual(new[] { "elements/character/h.json" }, hidden);
            using var zip = ZipFile.OpenRead(archive);
            CollectionAssert.AreEqual(judged.Append("media/m/p.png").OrderBy(p => p, StringComparer.Ordinal).ToList(),
                zip.Entries.Skip(1).Select(e => e.FullName.Substring("w/".Length)).ToList());
            foreach (var path in judged)
            {
                using var text = new StreamReader(zip.GetEntry("w/" + path).Open());
                Assert.AreEqual(Utf8.GetString(files[path]), text.ReadToEnd(), path);
            }
        }

        // A dot-folder under records/ is its producer's and travels; no other goes in. Kills: a dot-folder's hidden copy handed on.
        [Test]
        public void ADotFolder_TravelsUnderRecordsAlone()
        {
            var share = Pack(World((".atlas/h.json", "{}"), ("media/.x/a.png", "P"), ("elements/.old/h.json", "{\"id\": \"h\"}"),
                ("spatial/.old/h.json", "{\"id\": \"h\"}"), ("records/lab/.head", "1")), includeHidden: false);
            CollectionAssert.AreEqual(new[] { "records/lab/.head", "world.json" }, share.Files.Keys);
        }
    }
}
