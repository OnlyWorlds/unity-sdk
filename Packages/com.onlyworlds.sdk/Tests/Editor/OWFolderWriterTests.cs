using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The folder writer, measured in bytes rather than in parsed values.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Almost every assertion here compares BYTES. That is the point of the suite: the failure this
    /// writer exists to avoid is not a world that reads back wrong -- it is a world that reads back
    /// right and looks, to version control, like every file changed. A test that compares parsed
    /// JSON passes happily while the repository fills with noise.
    /// </para>
    /// <para>
    /// The fixture is eight real files from a real world (Sikelia), copied in unmodified, covering
    /// seven element types. Real files carry what invented ones do not: microsecond timestamps,
    /// empty-string names, explicit nulls, empty arrays beside populated ones, and a bare
    /// <c>map</c> link.
    /// </para>
    /// </remarks>
    public class OWFolderWriterTests
    {
        private string _temp;

        /// <summary>The committed fixture -- eight real files, byte-for-byte as the world holds them.</summary>
        /// <remarks>
        /// Found from the package's own resolved path first, so a host that references the package
        /// by <c>file:</c> from outside its project (Windrose does) still finds it; then by walking
        /// the host's <c>Packages/</c> and <c>Library/PackageCache/</c>. A hardcoded relative path
        /// works in exactly one layout.
        /// </remarks>
        private static string FixtureRoot
        {
            get
            {
                if (_fixtureRoot != null) return _fixtureRoot.Length == 0 ? null : _fixtureRoot;

                _fixtureRoot = string.Empty;

                var package = TestPackage.Root();
                if (package != null)
                {
                    var own = Path.Combine(package, "Tests", "Editor", "Fixtures", "folder-write");
                    if (File.Exists(Path.Combine(own, "world.json"))) return _fixtureRoot = own;
                }

                var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName;

                foreach (var root in new[] { "Packages", "Library/PackageCache" })
                {
                    if (projectRoot == null) break;

                    var search = Path.Combine(projectRoot, root.Replace('/', Path.DirectorySeparatorChar));
                    if (!Directory.Exists(search)) continue;

                    var hit = Directory
                        .GetDirectories(search, "folder-write", SearchOption.AllDirectories)
                        .FirstOrDefault(d => File.Exists(Path.Combine(d, "world.json")));

                    if (hit != null) { _fixtureRoot = hit; break; }
                }

                return _fixtureRoot.Length == 0 ? null : _fixtureRoot;
            }
        }

        private static string _fixtureRoot;

        private static bool FixtureAvailable =>
            FixtureRoot != null && File.Exists(Path.Combine(FixtureRoot, "world.json"));

        private static void RequireFixture()
        {
            if (FixtureAvailable) return;
            Assert.Ignore(
                $"Write fixture not present at {FixtureRoot}. These assertions did not run -- "
                + "treat them as unmeasured, not as passing.");
        }

        [SetUp]
        public void SetUp()
        {
            _temp = Path.Combine(Path.GetTempPath(), "ow-folder-writer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_temp);
            // The reader refuses a folder without world.json (id and name are its only required
            // keys), and several cases read the temp folder back through it.
            File.WriteAllText(Path.Combine(_temp, "world.json"),
                "{\n  \"id\": \"" + Guid.NewGuid() + "\",\n  \"name\": \"writer-temp\"\n}\n");
        }

        [TearDown]
        public void TearDown()
        {
            if (_temp != null && Directory.Exists(_temp)) Directory.Delete(_temp, recursive: true);
        }

        private static byte[] Bytes(string path) => File.ReadAllBytes(path);

        private static JObject Body(string id, string type, string name)
        {
            var body = new JObject { ["type"] = type, ["id"] = id };
            if (name != null) body["name"] = name;
            return body;
        }

        // -- The round trip, which is the whole contract ----------------------

        [Test]
        public void RoundTrip_IsByteIdentical_OnTheFixture()
        {
            RequireFixture();

            var read = OWFolderReader.Read(FixtureRoot, includeLegacySpatial: false);
            Assert.IsNotEmpty(read.Elements, "The fixture must contain elements, or this proves nothing.");

            foreach (var element in read.Elements)
            {
                // Re-read verbatim. The reader's JObject came from JObject.Parse, which coerces
                // timestamps -- see WriterParse_DoesNotRewriteTimestamps below for why that matters.
                var body = OWFolderWriter.ReadJsonFile(element.Path);
                var written = OWFolderWriter.WriteElement(_temp, body);

                CollectionAssert.AreEqual(Bytes(element.Path), Bytes(written),
                    $"{Path.GetFileName(element.Path)} did not survive a round trip byte-for-byte. "
                    + "A world folder lives in version control: bytes are the contract, not values.");

                Assert.AreEqual(Path.GetFileName(element.Path), Path.GetFileName(written),
                    "The writer must independently derive the filename the world already uses.");
            }
        }

        [Test]
        public void RoundTrip_WorldJson_IsByteIdentical()
        {
            RequireFixture();

            var source = Path.Combine(FixtureRoot, "world.json");
            var written = OWFolderWriter.WriteWorld(_temp, OWFolderWriter.ReadJsonFile(source));

            CollectionAssert.AreEqual(Bytes(source), Bytes(written),
                "world.json must round-trip byte-for-byte, including its full time_* block.");
        }

        [Test]
        public void RoundTrip_IsByteIdentical_OnTheRealWorld()
        {
            var world = RealWorldPath();
            if (world == null)
            {
                Assert.Ignore(
                    "The real Sikelia world folder is not on this machine. Set OW_WORLD_FOLDER to a "
                    + "world folder to run this -- these assertions did not run.");
            }

            var files = Directory
                .GetFiles(Path.Combine(world, "elements"), "*.json", SearchOption.AllDirectories)
                .OrderBy(f => f, StringComparer.Ordinal)
                .Take(50)
                .ToList();

            Assert.IsNotEmpty(files, "A world folder with no element files cannot measure anything.");

            foreach (var file in files)
            {
                var written = OWFolderWriter.WriteElement(_temp, OWFolderWriter.ReadJsonFile(file));

                CollectionAssert.AreEqual(Bytes(file), Bytes(written),
                    $"{Path.GetFileName(file)} from the live world did not round-trip byte-for-byte.");
            }
        }

        [Test]
        public void RoundTrip_OnTheRealWorld_ChangesNothingButIntegralFloatSpellings()
        {
            // Spec §5 (ruled 2026-09-28): numbers are written as JSON.stringify writes them, and "a
            // folder written before this takes one diff". This measures that diff on every file of
            // the live world: each file is either byte-identical, or differs only on lines where an
            // integral float such as `1.0` became `1`. Measured 2026-09-29 on 12,307 files: 196 of
            // the second kind (`x_land_state` on locations), none of any other.
            var world = RealWorldPath();
            if (world == null)
            {
                Assert.Ignore(
                    "The real Sikelia world folder is not on this machine. Set OW_WORLD_FOLDER to a "
                    + "world folder to run this -- these assertions did not run.");
            }

            var files = Directory
                .GetFiles(Path.Combine(world, "elements"), "*.json", SearchOption.AllDirectories)
                .Concat(new[] { Path.Combine(world, "world.json") })
                .ToList();

            var other = new System.Collections.Generic.List<string>();
            foreach (var file in files)
            {
                var source = File.ReadAllText(file, new UTF8Encoding(false));
                var written = OWFolderWriter.Serialize(OWFolderWriter.Parse(source));
                if (written == source) continue;

                var before = source.Split('\n');
                var after = written.Split('\n');
                var onlyNumbers = before.Length == after.Length
                    && Enumerable.Range(0, before.Length).All(i =>
                        before[i] == after[i]
                        || System.Text.RegularExpressions.Regex.Replace(before[i], @"(-?\d+)\.0(,?)$", "$1$2") == after[i]);

                if (!onlyNumbers) other.Add(Path.GetFileName(file));
            }

            CollectionAssert.IsEmpty(other,
                "A live file changed in a way other than an integral float losing its `.0`. The writer "
                + "must not drop, reorder or respell anything else.");
        }

        /// <summary>The real world folder from <c>OW_WORLD_FOLDER</c>, or null when it is unset or not a world folder.</summary>
        private static string RealWorldPath()
        {
            var path = Environment.GetEnvironmentVariable("OW_WORLD_FOLDER");
            return !string.IsNullOrEmpty(path) && Directory.Exists(Path.Combine(path, "elements")) ? path : null;
        }

        // -- The bytes themselves ---------------------------------------------

        [Test]
        public void Serialize_UsesLf_TwoSpaceIndent_AndOneTrailingNewline()
        {
            var text = OWFolderWriter.Serialize(new JObject
            {
                ["id"] = "x",
                ["tags"] = new JArray("a"),
            });

            StringAssert.DoesNotContain("\r", text,
                "CRLF would differ from every file another implementation wrote, on every line. "
                + "A TextWriter defaults to Environment.NewLine, so this is not free on Windows.");

            StringAssert.Contains("\n  \"id\": \"x\"", text, "Two-space indent.");

            Assert.IsTrue(text.EndsWith("}\n", StringComparison.Ordinal), "Exactly one trailing newline.");
            Assert.IsFalse(text.EndsWith("}\n\n", StringComparison.Ordinal), "Not two.");
        }

        [Test]
        public void Strings_AreEscapedAsJsonStringifyEscapesThem()
        {
            // One body holding every class: the three that Newtonsoft escapes and JSON.stringify does not
            // (U+2028, U+2029, U+0085, in a value and in a key), the short forms, other controls, DEL,
            // and a surrogate pair. Expected: the onlyworlds package's serialize() on the same wire text
            // (2026-10-16), and its UTF-8 bytes.
            const string wire = "{\"n\": \"a\\u2028b\\u2029c\\u0085d\", \"q\": \"\\\"\\\\\\t\\n\\r\\b\\f\\u0001\\u001f\\u007f\", "
                + "\"e\": \"\\u00e9\\ud83d\\ude42\", \"k\\u2028\": 1}";
            const string expected = "{\n  \"n\": \"a\u2028b\u2029c\u0085d\",\n  \"q\": \"\\\"\\\\\\t\\n\\r\\b\\f\\u0001\\u001f\u007f\",\n"
                + "  \"e\": \"\u00e9\ud83d\ude42\",\n  \"k\u2028\": 1\n}\n";
            const string utf8 =
                "7b0a2020226e223a202261e280a862e280a963c28564222c0a20202271223a20225c225c5c5c745c6e5c725c625c665c75303030315c75"
                + "303031667f222c0a20202265223a2022c3a9f09f9982222c0a2020226be280a8223a20310a7d0a";

            var text = OWFolderWriter.Serialize(OWFolderWriter.Parse(wire));

            Assert.AreEqual(expected, text);
            var bytes = new UTF8Encoding(false, true).GetBytes(text);
            Assert.AreEqual(utf8, string.Concat(bytes.Select(b => b.ToString("x2"))));

            // A lone surrogate is escaped, as ES2019's well-formed stringify and the package write it. Built,
            // not parsed: Newtonsoft's reader already turns an escaped lone surrogate into U+FFFD.
            Assert.AreEqual("{\n  \"s\": \"\\ud800x\"\n}\n", OWFolderWriter.Serialize(new JObject { ["s"] = "\ud800x" }));
        }

        [Test]
        public void WrittenFiles_HaveNoByteOrderMark()
        {
            OWFolderWriter.WriteElement(_temp, Body("11111111-2222-4333-8444-555555555501", "character", "Alice"));

            var file = Directory.GetFiles(Path.Combine(_temp, "elements", "character")).Single();
            var bytes = Bytes(file);

            Assert.IsTrue(bytes.Length >= 3, "The file must have content.");
            Assert.IsFalse(bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
                "Encoding.UTF8 writes a BOM. The format says none, and three stray bytes make diff "
                + "call the whole file changed.");
            Assert.AreEqual((byte)'{', bytes[0]);
        }

        [Test]
        public void KeyOrder_IsAsReceived_NeverSorted()
        {
            var body = new JObject
            {
                ["type"] = "character",
                ["id"] = "11111111-2222-4333-8444-555555555501",
                ["name"] = "Zoe",
                ["age"] = 30,
            };

            var text = OWFolderWriter.Serialize(body);
            var typeAt = text.IndexOf("\"type\"", StringComparison.Ordinal);
            var idAt = text.IndexOf("\"id\"", StringComparison.Ordinal);
            var nameAt = text.IndexOf("\"name\"", StringComparison.Ordinal);
            var ageAt = text.IndexOf("\"age\"", StringComparison.Ordinal);

            Assert.Less(typeAt, idAt, "Keys keep the order they arrived in.");
            Assert.Less(idAt, nameAt);
            Assert.Less(nameAt, ageAt,
                "Sorting would stabilise the diff and destroy the byte-fidelity of foreign "
                + "extension values, which is the worse trade.");
        }

        [Test]
        public void WriterParse_DoesNotRewriteTimestamps()
        {
            // Measured against the real world: JObject.Parse turned
            // "2026-09-04T20:36:14.605251+00:00" into "...T22:36:14.605251+02:00" -- the same
            // instant, in the writing machine's timezone. Valid JSON, identical semantics, and a
            // whole-repository diff whose content depends on where it was written.
            const string stamp = "2026-09-04T20:36:14.605251+00:00";
            var source = "{\n  \"id\": \"x\",\n  \"created_at\": \"" + stamp + "\"\n}\n";

            var verbatim = OWFolderWriter.Parse(source);

            Assert.AreEqual(JTokenType.String, verbatim["created_at"].Type,
                "The timestamp must stay a string. Parsed to DateTime, it re-serializes in the "
                + "local timezone and the bytes stop being the writer's choice.");
            Assert.AreEqual(stamp, verbatim["created_at"].ToString());
            Assert.AreEqual(source, OWFolderWriter.Serialize(verbatim));
        }

        [Test]
        public void ExtensionFields_AndExplicitNulls_SurviveVerbatim()
        {
            var source =
                "{\n"
                + "  \"type\": \"character\",\n"
                + "  \"id\": \"11111111-2222-4333-8444-555555555501\",\n"
                + "  \"name\": \"\",\n"
                + "  \"description\": null,\n"
                + "  \"traits\": [],\n"
                + "  \"x_probe\": {\n"
                + "    \"eras\": [\n"
                + "      {\n"
                + "        \"name\": \"Old Earth\",\n"
                + "        \"start\": null\n"
                + "      }\n"
                + "    ]\n"
                + "  }\n"
                + "}\n";

            Assert.AreEqual(source, OWFolderWriter.Serialize(OWFolderWriter.Parse(source)),
                "A foreign extension value must not be normalised, reordered or re-indented at any "
                + "depth -- and an explicit null is UNSET, never 0, \"\" or [].");
        }

        // -- Numbers, as JSON.stringify writes them (spec §5, ruled 2026-09-28) --

        private static string One(JToken value) => OWFolderWriter.Serialize(new JObject { ["n"] = value });

        private static string Expect(string literal) => "{\n  \"n\": " + literal + "\n}\n";

        [Test]
        public void Numbers_AnIntegralFloat_IsWrittenAsAnInteger()
        {
            Assert.AreEqual(Expect("1"), One(1.0),
                "The ruling: an integral float is 1, not 1.0. Newtonsoft's default appends .0.");
            Assert.AreEqual(Expect("-3"), One(-3.0));
            Assert.AreEqual(Expect("100000000000000000000"), One(1e20),
                "ECMAScript writes integers up to 1e21 in full; Newtonsoft writes 1E+20.");
            Assert.AreEqual(Expect("1e+21"), One(1e21), "At 1e21 ECMAScript switches to exponent form.");
            Assert.AreEqual(Expect("0"), One(-0.0), "Both zeros are written 0.");
        }

        [Test]
        public void Numbers_AParsedOneDotZero_ComesBackAsOne()
        {
            // The live case: Sikelia's `"x_land_state": 1.0`, written by a Python json.dumps. The
            // parser keeps it a double, and the writer now spells it the reference way.
            var source = "{\n  \"x_land_state\": 1.0\n}\n";

            Assert.AreEqual(JTokenType.Float, OWFolderWriter.Parse(source)["x_land_state"].Type);
            Assert.AreEqual("{\n  \"x_land_state\": 1\n}\n", OWFolderWriter.Serialize(OWFolderWriter.Parse(source)));
        }

        [Test]
        public void Numbers_NonIntegralFloats_KeepTheirShortestSpelling()
        {
            Assert.AreEqual(Expect("1.5"), One(1.5));
            Assert.AreEqual(Expect("0.1"), One(0.1));
            Assert.AreEqual(Expect("4.35"), One(4.35));
            Assert.AreEqual(Expect("0.30000000000000004"), One(0.1 + 0.2));
            Assert.AreEqual(Expect("0.3333333333333333"), One(1.0 / 3),
                "Sixteen digits round-trip, so ECMAScript writes sixteen. Mono's \"R\" writes seventeen.");
            Assert.AreEqual(Expect("0.000001"), One(0.000001), "Above 1e-7, ECMAScript writes positional.");
            Assert.AreEqual(Expect("1e-7"), One(1e-7), "Newtonsoft writes 1E-07.");
            Assert.AreEqual(Expect("1.5e-7"), One(1.5e-7));
            Assert.AreEqual(Expect("1.7976931348623157e+308"), One(double.MaxValue));
        }

        [Test]
        public void Numbers_AtExtremeExponents_MatchECMAScriptExactly()
        {
            // From a 45,024-value differential run against Python's shortest repr (2026-09-29):
            // Unity's Mono misrounded both formatting and parsing out here, 362 times. Built from
            // bits, because the Mono parser is itself one of the things that is wrong.
            Assert.AreEqual(Expect("-7.364551133699082e-269"), One(BitConverter.Int64BitsToDouble(-8627924879639660951)));
            Assert.AreEqual(Expect("3.5668811172242183e-272"), One(BitConverter.Int64BitsToDouble(545863264117066279)));
            Assert.AreEqual(Expect("9.164848815383977e+183"), One(BitConverter.Int64BitsToDouble(7359235075472980790)));
            Assert.AreEqual(Expect("5e-324"), One(double.Epsilon), "The smallest denormal is one digit.");
        }

        [Test]
        public void Numbers_SinglesAndDecimals_FollowTheSameRule()
        {
            Assert.AreEqual(Expect("0.1"), One(new JValue(0.1f)),
                "A float's own shortest digits, not the double it widens to (0.10000000149011612).");
            Assert.AreEqual(Expect("16777216"), One(new JValue(16777216f)));
            Assert.AreEqual(Expect("1"), One(new JValue(1.0m)));
            Assert.AreEqual(Expect("2.5"), One(new JValue(2.50m)));
        }

        [Test]
        public void Numbers_IntegersStringsAndTimestamps_AreUntouched()
        {
            var source =
                "{\n"
                + "  \"change_seq\": 1874,\n"
                + "  \"big\": 123456789012345678901234567890,\n"
                + "  \"negative\": -492,\n"
                + "  \"looks_like_a_float\": \"1.0\",\n"
                + "  \"created_at\": \"2026-09-04T20:36:14.605251+00:00\",\n"
                + "  \"ratio\": 0.25\n"
                + "}\n";

            Assert.AreEqual(source, OWFolderWriter.Serialize(OWFolderWriter.Parse(source)),
                "Only a float's spelling is the writer's business; an integer literal is written as read.");
        }

        [Test]
        public void Numbers_NaNAndInfinity_AreRefused()
        {
            // JSON.stringify writes null for these and Newtonsoft a quoted "NaN": both change the
            // value, and a writer must not invent data.
            Assert.Throws<OWFolderFormatException>(() => One(double.NaN));
            Assert.Throws<OWFolderFormatException>(() => One(double.PositiveInfinity));
            Assert.Throws<OWFolderFormatException>(() => One(new JValue(float.NegativeInfinity)));
        }

        [Test]
        public void Numbers_InsideArraysAndNestedObjects_KeepTheIndentation()
        {
            var body = new JObject
            {
                ["values"] = new JArray(1.0, 2.5, 3),
                ["x_probe"] = new JObject { ["weight"] = 4.0 },
            };

            Assert.AreEqual(
                "{\n  \"values\": [\n    1,\n    2.5,\n    3\n  ],\n  \"x_probe\": {\n    \"weight\": 4\n  }\n}\n",
                OWFolderWriter.Serialize(body),
                "A raw number write must still take the separator and indent a value would.");
        }

        // -- Identity is the id, not the filename -----------------------------

        [Test]
        public void Rename_RemovesTheOldFile()
        {
            const string id = "11111111-2222-4333-8444-555555555501";

            var first = OWFolderWriter.WriteElement(_temp, Body(id, "character", "Alice"));
            Assert.IsTrue(File.Exists(first));

            var second = OWFolderWriter.WriteElement(_temp, Body(id, "character", "Beatrice"));

            Assert.AreNotEqual(first, second, "A new name means a new path.");
            Assert.IsTrue(File.Exists(second), "The renamed file must exist...");
            Assert.IsFalse(File.Exists(first),
                "...and the old one must be gone. Leaving it forks one element into two, and the "
                + "reader -- keyed on id -- serves whichever it happens to see last.");

            Assert.AreEqual(1, Directory.GetFiles(Path.Combine(_temp, "elements", "character")).Length);
        }

        /// <summary>
        /// §4's writer note (clarified in v0.3.19): a rename writes the new body into the file it holds before it
        /// writes the new-named file, so an interrupted rename never leaves two different bodies for the reader's
        /// first-by-name to choose between. Here the second write fails (a directory stands at the new path),
        /// as a crash between the two writes would.
        /// </summary>
        [Test]
        public void Rename_InterruptedBeforeTheNewFile_LeavesTheEditInTheOldFile()
        {
            const string id = "11111111-2222-4333-8444-555555555509";

            var first = OWFolderWriter.WriteElement(_temp, Body(id, "character", "Finn"));
            var name = Path.GetFileName(first);
            StringAssert.StartsWith("finn--", name, "the short name this test builds on");
            var blocked = Path.Combine(Path.GetDirectoryName(first), "finnegan--" + name.Substring("finn--".Length));
            Directory.CreateDirectory(blocked);

            Assert.Catch(() => OWFolderWriter.WriteElement(_temp, Body(id, "character", "Finnegan")));

            StringAssert.Contains("Finnegan", File.ReadAllText(first),
                "the old file already holds the edit, so a reader serves it whichever name sorts first");
        }

        [Test]
        public void RewritingUnderTheSameName_IsNotTreatedAsACollision()
        {
            const string id = "11111111-2222-4333-8444-555555555501";

            var first = OWFolderWriter.WriteElement(_temp, Body(id, "character", "Alice"));
            var body = Body(id, "character", "Alice");
            body["description"] = "changed";
            var second = OWFolderWriter.WriteElement(_temp, body);

            Assert.AreEqual(first, second, "Rewriting an element in place keeps its path.");
            Assert.AreEqual(1, Directory.GetFiles(Path.Combine(_temp, "elements", "character")).Length);
            StringAssert.Contains("changed", File.ReadAllText(second));
        }

        [Test]
        public void SameNameSameTail_DifferentIds_DoNotDestroyEachOther()
        {
            // Two ids sharing their last 8 characters, with the same name: the short filename is
            // identical for both, and a writer that does not check destroys the first on the second
            // write -- silent element loss, which is the exact failure the format exists to prevent.
            const string a = "11111111-2222-4333-8444-5555deadbeef";
            const string b = "99999999-8888-4777-8666-5555deadbeef";

            var first = OWFolderWriter.WriteElement(_temp, Body(a, "character", "Twin"));
            var second = OWFolderWriter.WriteElement(_temp, Body(b, "character", "Twin"));

            Assert.AreNotEqual(first, second, "The second element must not land on the first's path.");
            Assert.IsTrue(File.Exists(first), "The first element must still be there.");
            Assert.IsTrue(File.Exists(second));

            StringAssert.Contains(b, Path.GetFileName(second),
                "The collision fallback puts the full id in the filename.");

            var read = OWFolderReader.Read(_temp, includeLegacySpatial: false);
            CollectionAssert.AreEquivalent(new[] { a, b }, read.Elements.Select(e => e.Id).ToList(),
                "Both elements must be readable back.");
        }

        /// <summary>What may hold a new element's short name and is no element the writer can read (folder spec §4.8).</summary>
        private static readonly (string what, byte[] bytes)[] Unreadable =
        {
            ("cut short", Encoding.UTF8.GetBytes("{\"id\": \"c-2\", \"hidden\": true, ")),
            ("not JSON", Encoding.UTF8.GetBytes("id: c-2\nhidden: true\n")),
            ("empty", new byte[0]),
            ("an array", Encoding.UTF8.GetBytes("[{\"id\": \"c-2\"}]\n")),
            ("no id", Encoding.UTF8.GetBytes("{\"hidden\": true}\n")),
            ("an empty id", Encoding.UTF8.GetBytes("{\"id\": \"\", \"name\": \"Ann\"}\n")),
            ("two values", Encoding.UTF8.GetBytes("{\"id\": \"c-3\"} {\"hidden\": true}\n")),
            ("a number past the largest double", Encoding.UTF8.GetBytes("{\"id\": \"c-4\", \"n\": 1e400}\n")),
            ("4,301 digits", Encoding.UTF8.GetBytes("{\"id\": \"c-5\", \"n\": " + new string('7', 4301) + "}\n")),
        };

        // Kills: a file the writer could not read taken as a free name and written over (the new element's bytes over a
        // person's cut file), in either door.
        [Test]
        public void ANewElement_WhoseNameIsAFileTheWriterCannotRead_TakesTheNextName_AndLeavesTheFileAsItIs()
        {
            const string id = "0195c3a1-7b2e-7c4d-9e5f-0000000000a1";
            var shortName = OWFolderWriter.ElementFilename(id, "Ann");
            var fullName = OWFolderWriter.ElementFilenameFullId(id, "Ann");
            var batch = false;
            foreach (var (what, bytes) in Unreadable.Concat(Unreadable))
            {
                var dir = Path.Combine(_temp, "w" + (batch ? "b" : "e") + Array.FindIndex(Unreadable, u => u.what == what));
                Directory.CreateDirectory(Path.Combine(dir, "elements", "character"));
                File.WriteAllText(Path.Combine(dir, "world.json"), "{\n  \"id\": \"w\",\n  \"name\": \"W\"\n}\n");
                var occupant = Path.Combine(dir, "elements", "character", shortName);
                File.WriteAllBytes(occupant, bytes);

                var written = batch
                    ? OWFolderWriter.Write(dir, new[] { Body(id, "character", "Ann") }).Single()
                    : OWFolderWriter.WriteElement(dir, Body(id, "character", "Ann"));

                Assert.AreEqual(fullName, Path.GetFileName(written), what + (batch ? ", Write" : ", WriteElement"));
                CollectionAssert.AreEqual(bytes, Bytes(occupant), what + ": the file the writer could not read keeps its bytes");
                Assert.AreEqual("Ann", (string)OWFolderReader.Read(dir).Elements.Single(e => e.Id == id).Body["name"], what);

                // The next write of the same element finds its own file and rewrites it there.
                var again = Body(id, "character", "Ann");
                again["description"] = "changed";
                Assert.AreEqual(written, OWFolderWriter.WriteElement(dir, again), what);
                CollectionAssert.AreEqual(bytes, Bytes(occupant), what);
                if (what == Unreadable[Unreadable.Length - 1].what) batch = true;
            }
        }

        // Kills: the next name written over when it too is a file the writer could not read, or a batch that writes some
        // bodies before it refuses.
        [Test]
        public void TheNextName_AlsoAFileTheWriterCannotRead_IsRefused_ByName_AndNothingIsWritten()
        {
            const string id = "0195c3a1-7b2e-7c4d-9e5f-0000000000a1";
            var dir = Path.Combine(_temp, "elements", "character");
            Directory.CreateDirectory(dir);
            var shortPath = Path.Combine(dir, OWFolderWriter.ElementFilename(id, "Ann"));
            var fullPath = Path.Combine(dir, OWFolderWriter.ElementFilenameFullId(id, "Ann"));
            File.WriteAllText(shortPath, "{\"id\": \"c-2\", ");
            File.WriteAllText(fullPath, "{\"hidden\": true}\n");

            var e = Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_temp, Body(id, "character", "Ann")));
            StringAssert.Contains(Path.GetFileName(fullPath), e.Message);
            StringAssert.Contains("could not read", e.Message);

            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.Write(_temp, new[]
            {
                Body("0195c3a1-7b2e-7c4d-9e5f-000000000001", "character", "Bea"),
                Body(id, "character", "Ann"),
            }));
            Assert.AreEqual("{\"id\": \"c-2\", ", File.ReadAllText(shortPath));
            Assert.AreEqual("{\"hidden\": true}\n", File.ReadAllText(fullPath));
            CollectionAssert.AreEquivalent(new[] { shortPath, fullPath }, Directory.GetFiles(dir), "a refused batch writes nothing");

            // A name with no slug has one form only: the id itself, refused the same.
            var bare = Path.Combine(dir, id + ".json");
            File.WriteAllText(bare, "");
            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_temp, Body(id, "character", "")));
            Assert.AreEqual(0, new FileInfo(bare).Length);
        }

        [Test]
        public void Write_SettlesACollisionIdAscending_CaseFolded_WhateverTheOrder()
        {
            // Arrival is the reverse of id order. Expected: the onlyworlds package's resolve_filenames
            // on the same five (2026-10-16): the lowest id keeps the short form, and the bucket is
            // case-folded, so ...ABCD collides with ...abcd although its own short name differs in case.
            var bodies = new[]
            {
                Body("44444444-0000-7000-8000-000000000002", "character", "!!!"),
                Body("33333333-0000-7000-8000-000000000001", "character", null),
                Body("22222222-0000-7000-8000-00000000ABCD", "character", "ann"),
                Body("11111111-0000-7000-8000-00000000abcd", "character", "Ann"),
                Body("00000000-0000-7000-8000-00000000abcd", "character", "Ann"),
            };

            OWFolderWriter.Write(_temp, bodies);

            var expected = new System.Collections.Generic.Dictionary<string, string>
            {
                { "00000000-0000-7000-8000-00000000abcd", "ann--0000abcd.json" },
                { "11111111-0000-7000-8000-00000000abcd", "ann--11111111-0000-7000-8000-00000000abcd.json" },
                { "22222222-0000-7000-8000-00000000ABCD", "ann--22222222-0000-7000-8000-00000000ABCD.json" },
                { "33333333-0000-7000-8000-000000000001", "33333333-0000-7000-8000-000000000001.json" },
                { "44444444-0000-7000-8000-000000000002", "44444444-0000-7000-8000-000000000002.json" },
            };
            var actual = Directory.GetFiles(Path.Combine(_temp, "elements", "character")).ToDictionary(
                f => (string)OWFolderWriter.ReadJsonFile(f)["id"], Path.GetFileName);
            CollectionAssert.AreEquivalent(expected, actual);
        }

        [Test]
        public void Write_ReturnsPathsInArrivalOrder()
        {
            const string high = "99999999-8888-4777-8666-5555deadbeef";
            const string low = "11111111-2222-4333-8444-5555deadbeef";

            var paths = OWFolderWriter.Write(_temp, new[] { Body(high, "character", "Twin"), Body(low, "character", "Twin") });

            Assert.AreEqual("twin--" + high + ".json", Path.GetFileName(paths[0]));
            Assert.AreEqual("twin--deadbeef.json", Path.GetFileName(paths[1]), "The lower id keeps the short form.");
        }

        [Test]
        public void Write_SettlesACollision_IdAscendingByCodePoint_AboveTheBasicPlane()
        {
            // U+1F600 is a surrogate pair (D83D DE00), which UTF-16 code-unit order puts below U+E000; by code point it is
            // above, so the private-use id is the lowest and keeps the short form, though it arrives second.
            const string astral = "\U0001F600-2222-4333-8444-5555deadbeef";
            const string privateUse = "-2222-4333-8444-5555deadbeef";

            var paths = OWFolderWriter.Write(_temp, new[] { Body(astral, "character", "Twin"), Body(privateUse, "character", "Twin") });

            Assert.AreEqual("twin--" + astral + ".json", Path.GetFileName(paths[0]));
            Assert.AreEqual("twin--deadbeef.json", Path.GetFileName(paths[1]), "The lower id by code point keeps the short form.");
        }

        [Test]
        public void Write_ARepeatedId_KeepsItsLastBody()
        {
            const string id = "11111111-2222-4333-8444-555555555501";

            var paths = OWFolderWriter.Write(_temp, new[]
            {
                Body(id, "character", "Old"),
                Body("11111111-2222-4333-8444-555555555502", "character", "Bea"),
                Body(id, "character", "New"),
            });

            Assert.AreEqual(3, paths.Count);
            CollectionAssert.AreEquivalent(new[] { "new--55555501.json", "bea--55555502.json" },
                Directory.GetFiles(Path.Combine(_temp, "elements", "character")).Select(Path.GetFileName));
        }

        [Test]
        public void Write_RefusesTheBatch_BeforeWritingAny()
        {
            // The refused body's id sorts after the good one's, so a check made while writing would come
            // too late: the good one would already be on disk.
            var bodies = new[]
            {
                Body("11111111-2222-4333-8444-555555555501", "character", "Alice"),
                new JObject { ["id"] = "99999999-2222-4333-8444-555555555501", ["name"] = "No type" },
            };

            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.Write(_temp, bodies));
            Assert.IsFalse(Directory.Exists(Path.Combine(_temp, "elements")), "Nothing of a refused batch is written.");
        }

        [Test]
        public void Write_ALowerIdArrivingLater_TakesTheFullId_AndLeavesTheHolderAlone()
        {
            // The holder is never renamed by another element's write (as Atlas's runtime writes): a
            // write changes one element's file. Only a whole batch is settled id-ascending.
            const string high = "99999999-8888-4777-8666-5555deadbeef";
            const string low = "11111111-2222-4333-8444-5555deadbeef";
            var holder = OWFolderWriter.WriteElement(_temp, Body(high, "character", "Twin"));
            var before = File.ReadAllBytes(holder);

            var later = OWFolderWriter.Write(_temp, new[] { Body(low, "character", "Twin") })[0];

            Assert.AreEqual("twin--deadbeef.json", Path.GetFileName(holder));
            Assert.AreEqual("twin--" + low + ".json", Path.GetFileName(later));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(holder));
        }

        [Test]
        public void Delete_RemovesTheFile_ByIdNotByName()
        {
            const string id = "11111111-2222-4333-8444-555555555501";
            var path = OWFolderWriter.WriteElement(_temp, Body(id, "character", "Alice"));

            Assert.IsTrue(OWFolderWriter.DeleteElement(_temp, id));
            Assert.IsFalse(File.Exists(path));

            Assert.IsFalse(OWFolderWriter.DeleteElement(_temp, id),
                "Deleting what is already gone reports false rather than throwing.");
        }

        [Test]
        public void Delete_FindsTheElement_EvenInADifferentTypeDirectory()
        {
            const string id = "11111111-2222-4333-8444-555555555501";
            OWFolderWriter.WriteElement(_temp, Body(id, "location", "Somewhere"));

            Assert.IsTrue(OWFolderWriter.DeleteElement(_temp, id),
                "An element's type may have changed since it was written. A delete that only looks "
                + "where it expects the file leaves an orphan the reader serves as live.");

            Assert.AreEqual(0, OWFolderReader.Read(_temp, includeLegacySpatial: false).Elements.Count);
        }

        // -- Refusals ---------------------------------------------------------

        [Test]
        public void ABodyWithNoId_Throws()
        {
            var body = new JObject { ["type"] = "character", ["name"] = "Nameless" };

            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_temp, body),
                "Identity lives in the body, and a writer must never mint one.");
        }

        [Test]
        public void ABodyWithANullId_Throws()
        {
            var body = new JObject { ["type"] = "character", ["id"] = JValue.CreateNull() };

            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_temp, body));
        }

        [Test]
        public void ABodyWithNoType_Throws()
        {
            var body = new JObject { ["id"] = "11111111-2222-4333-8444-555555555501", ["name"] = "Alice" };

            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_temp, body),
                "A reader may infer type from the directory; a writer cannot run that backwards.");
        }

        [Test]
        public void AWorldWithNoId_Throws()
        {
            Assert.Throws<OWFolderFormatException>(
                () => OWFolderWriter.WriteWorld(_temp, new JObject { ["name"] = "Nameless" }));
        }

        /// <summary>
        /// §4.1's <c>id</c> is a non-empty string, and a draft world (§3.4, v0.3.22) conforms as any other: the writer
        /// asks the question the folder read asks (<c>OWFolderReader.WorldIdOf</c>), so it never writes a
        /// <c>world.json</c> its own reader refuses.
        /// </summary>
        [TestCase("null")]
        [TestCase("\"\"")]
        [TestCase("\"   \"")]
        [TestCase("7")]
        [TestCase("true")]
        [TestCase("[\"w\"]")]
        public void AWorldWhoseIdIsNoNonEmptyString_Throws_AndNothingIsWritten(string id)
        {
            var world = JObject.Parse("{\"id\":" + id + ",\"name\":\"Draft\"}");
            var folder = Path.Combine(_temp, "draft");
            Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteWorld(folder, world), id);
            Assert.IsFalse(File.Exists(Path.Combine(folder, "world.json")), id + ": nothing written");
        }

        // -- Layout and filenames ---------------------------------------------

        [Test]
        public void TypeDirectory_ComesFromTheBodysType()
        {
            OWFolderWriter.WriteElement(_temp, Body("11111111-2222-4333-8444-555555555501", "location", "Syracuse"));

            var expected = Path.Combine(_temp, "elements", "location");
            Assert.IsTrue(Directory.Exists(expected),
                "The reader maps elements/<type>/ to a type; the writer must place them the same way.");
            Assert.AreEqual(1, Directory.GetFiles(expected, "*.json").Length);

            var read = OWFolderReader.Read(_temp, includeLegacySpatial: false);
            Assert.AreEqual("location", read.Elements.Single().Type);
        }

        [Test]
        public void Filename_IsSlugAndTheLastEightCharactersOfTheId()
        {
            // The TRAILING characters: uuid7 fronts are timestamps and look alike, so a leading
            // fragment would collide for everything minted in the same second.
            Assert.AreEqual("alice--55555501",
                Path.GetFileNameWithoutExtension(
                    OWFolderWriter.ElementFilename("11111111-2222-4333-8444-555555555501", "Alice")));
        }

        [Test]
        public void Slug_IsCappedAtForty_AndNeverEndsInAHyphen()
        {
            var slug = OWFolderWriter.Slugify("Hippocrates' campaigns against the Chalcidian cities");

            Assert.AreEqual("hippocrates-campaigns-against-the-chalci", slug);
            Assert.AreEqual(OWFolderWriter.SlugMaxLength, slug.Length);
            Assert.IsFalse(slug.EndsWith("-", StringComparison.Ordinal),
                "A trailing hyphen would make the -- separator ambiguous.");
        }

        [Test]
        public void Slug_DropsDiacritics_RatherThanSeparatingOnThem()
        {
            Assert.AreEqual("jose", OWFolderWriter.Slugify("Jos\u00e9"), "Precomposed.");
            Assert.AreEqual("jose", OWFolderWriter.Slugify("Jose\u0301"),
                "Decomposed. Stripping marks AFTER the alphanumeric pass would give 'jose-'.");
        }

        [Test]
        public void AnUnsluggableName_FallsBackToTheFullId()
        {
            const string id = "11111111-2222-4333-8444-555555555501";

            Assert.AreEqual(id + ".json", OWFolderWriter.ElementFilename(id, ""));
            Assert.AreEqual(id + ".json", OWFolderWriter.ElementFilename(id, null));
            Assert.AreEqual(id + ".json", OWFolderWriter.ElementFilename(id, "\u4e16\u754c"),
                "A name with no ASCII alphanumerics yields no slug.");

            var written = OWFolderWriter.WriteElement(_temp, Body(id, "character", ""));
            Assert.AreEqual(id + ".json", Path.GetFileName(written));

            var read = OWFolderReader.Read(_temp, includeLegacySpatial: false);
            Assert.AreEqual("", read.Elements.Single().Body["name"].ToString(),
                "An empty-string name is a legal name, and must not be replaced with a placeholder.");
        }

        // -- What the reader gets back ----------------------------------------

        [Test]
        public void AWrittenFolder_ReadsBackThroughTheReader()
        {
            OWFolderWriter.WriteWorld(_temp, new JObject
            {
                ["id"] = "49501a68-179b-4a3c-8eaf-7f46f73d5fd2",
                ["name"] = "Testland",
                ["time_current"] = -492,
            });

            OWFolderWriter.Write(_temp, new[]
            {
                Body("11111111-2222-4333-8444-555555555501", "character", "Alice"),
                Body("11111111-2222-4333-8444-555555555502", "location", "Syracuse"),
                Body("11111111-2222-4333-8444-555555555503", "pin", "A pin"),
            });

            var read = OWFolderReader.Read(_temp, includeLegacySpatial: false);

            Assert.AreEqual("49501a68-179b-4a3c-8eaf-7f46f73d5fd2", read.WorldId);
            Assert.AreEqual("Testland", read.WorldName);
            Assert.AreEqual(3, read.Elements.Count);
            Assert.IsEmpty(read.Skipped, "Nothing the writer produced may be unreadable.");
            CollectionAssert.AreEquivalent(
                new[] { "character", "location", "pin" },
                read.Elements.Select(e => e.Type).ToList());
        }

        [Test]
        public void WriteWorld_ChangingTimeCurrent_LeavesEveryOtherKeyAlone()
        {
            RequireFixture();

            var world = OWFolderWriter.ReadJsonFile(Path.Combine(FixtureRoot, "world.json"));
            var before = OWFolderWriter.Serialize(world);

            world["time_current"] = -491;
            var after = File.ReadAllText(OWFolderWriter.WriteWorld(_temp, world), new UTF8Encoding(false));

            Assert.AreEqual(
                before.Replace("\"time_current\": -492", "\"time_current\": -491"), after,
                "Advancing the world clock must change exactly one line. A writer must not drop "
                + "keys the source had, nor reorder what it did not touch.");
        }

        // -- A file that is not UTF-8 --------------------------------------------

        /// <summary>
        /// Two elements in section 5's form; the second's description holds one Latin-1 byte (0xE9) where UTF-8 would
        /// hold C3 A9. The reader decodes it leniently, so its body holds U+FFFD there.
        /// </summary>
        private (string plain, string latin, byte[] plainBytes, byte[] latinBytes) LatinWorld()
        {
            var dir = Path.Combine(_temp, "elements", "character");
            Directory.CreateDirectory(dir);
            var plain = Path.Combine(dir, OWFolderWriter.ElementFilename("c-1", "Plain"));
            var plainBytes = new UTF8Encoding(false).GetBytes(OWFolderWriter.Serialize(Body("c-1", "character", "Plain")));
            File.WriteAllBytes(plain, plainBytes);
            var latin = Path.Combine(dir, OWFolderWriter.ElementFilename("c-2", "Lat"));
            var latinBytes = Encoding.ASCII
                .GetBytes("{\n  \"type\": \"character\",\n  \"id\": \"c-2\",\n  \"name\": \"Lat\",\n  \"description\": \"caf")
                .Concat(new byte[] { 0xE9 }).Concat(Encoding.ASCII.GetBytes("\"\n}\n")).ToArray();
            File.WriteAllBytes(latin, latinBytes);
            return (plain, latin, plainBytes, latinBytes);
        }

        // Kills: a save that writes U+FFFD (EF BF BD) over a byte the person wrote, in a file nobody edited.
        [Test]
        public void Write_NeverRewritesAnUneditedFileThatIsNotUtf8()
        {
            var (_, latin, _, latinBytes) = LatinWorld();
            var read = OWFolderReader.Read(_temp);
            StringAssert.Contains("�", read.Elements.Single(e => e.Id == "c-2").Body["description"].ToString(),
                "the reader decodes leniently: the premise of the test");

            OWFolderWriter.Write(_temp, read.Elements.Select(e => e.Body));
            CollectionAssert.AreEqual(latinBytes, Bytes(latin), "a whole save");
            Assert.AreEqual(latin, OWFolderWriter.WriteElement(_temp, read.Elements.Single(e => e.Id == "c-2").Body),
                "the element's own path, unwritten");
            CollectionAssert.AreEqual(latinBytes, Bytes(latin), "one element's save");

            var c1 = read.Elements.Single(e => e.Id == "c-1").Body;
            c1["summary"] = "edited";
            OWFolderWriter.Write(_temp, read.Elements.Select(e => e.Body));
            CollectionAssert.AreEqual(latinBytes, Bytes(latin), "a save after another element's edit");
        }

        // Kills: an edited element whose file did not decode cleanly saved with U+FFFD in place of the byte, a refusal
        // that does not name the file, or a refused batch that wrote some of its elements first.
        [Test]
        public void Write_RefusesAnEditedElementWhoseFileIsNotUtf8_ByName_AndWritesNothing()
        {
            var (plain, latin, plainBytes, latinBytes) = LatinWorld();
            var read = OWFolderReader.Read(_temp);
            var c2 = read.Elements.Single(e => e.Id == "c-2").Body;
            c2["summary"] = "edited";

            var one = Assert.Throws<OWFolderFormatException>(() => OWFolderWriter.WriteElement(_temp, c2));
            StringAssert.Contains(Path.GetFileName(latin), one.Message);
            CollectionAssert.AreEqual(latinBytes, Bytes(latin));

            read.Elements.Single(e => e.Id == "c-1").Body["summary"] = "edited";
            var batch = Assert.Throws<OWFolderFormatException>(() =>
                OWFolderWriter.Write(_temp, read.Elements.Select(e => e.Body)));
            StringAssert.Contains(Path.GetFileName(latin), batch.Message);
            CollectionAssert.AreEqual(latinBytes, Bytes(latin));
            CollectionAssert.AreEqual(plainBytes, Bytes(plain), "a refused batch writes nothing");
        }

        // The tail counted in code points, the dash rule as ruled for serial 150 (folder spec section 3.2 draft): the
        // id's last eight code points, cut again from the id without its dashes when the cut starts with a dash or
        // holds two. An emoji is two UTF-16 units and one code point.
        [TestCase("a1234567\U0001F600", "bob--1234567\U0001F600.json")]
        [TestCase("a\U0001F6001234567", "bob--\U0001F6001234567.json")]
        [TestCase("ab-cd-ef-gh1", "bob--d-ef-gh1.json")]
        [TestCase("abcd-efghijk", "bob--defghijk.json")]
        [TestCase("abc--defghij", "bob--cdefghij.json")]
        [TestCase("a--b", "bob--a--b.json")]
        [TestCase("-a", "bob---a.json")]
        [TestCase("zzzza--bcdef", "bob--zzabcdef.json")]
        [TestCase("ab------cdef", "bob--abcdef.json")]
        public void ElementFilename_TakesTheIdsLastEightCodePoints(string id, string expected)
        {
            Assert.AreEqual(expected, OWFolderWriter.ElementFilename(id, "Bob"));
        }
    }
}
