using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The views table and its fixture (schema-dist <c>views.json</c> and <c>views.fixture.json</c>, at the dist's root
    /// since serial 113, vendored byte for byte in <c>Tests/Editor/Fixtures/views/</c>; version 3 since serial 115): the
    /// baked table is the file, every case gives its row, its sentence, its banners and, where it names one, its order
    /// through <see cref="OWViews.ViewOf"/> (a case that names a table of the fixture's own reads against that table),
    /// and the fixture's cites name fields their rows name and their types have. The cites' quotes are checked at their
    /// lines by <c>codegen/generate_views.py</c>, which has the profile pages; the package does not carry them. The
    /// tests beside the fixture are the TypeScript SDK's (test/views.test.mjs, 4.151.0), then this SDK's own vectors
    /// for the readings version 2 states.
    /// </summary>
    public class OWViewsTests
    {
        /// <summary>The fixture's sha256 as dist.151's MANIFEST.json records it (cites' quotes follow the charter page's wording of dist.145 and the message page's line 16 of dist.151; the cases are dist.127's).</summary>
        private const string FixtureSha256 = "53600e1c53b3785d48196f3c01136fdf458ffdbdc49eca6c0247c4af3811207d";

        private const string World = "0199c3a1-7b2e-7c3d-8e4f-5a6b7c8d9e0f";

        private static JObject _fixture;
        private static JObject _file;

        private static string Dir
        {
            get
            {
                var root = TestPackage.Root();
                return root == null ? null : Path.Combine(root, "Tests", "Editor", "Fixtures", "views");
            }
        }

        private static JObject Load(string name)
        {
            var dir = Dir;
            var path = dir == null ? null : Path.Combine(dir, name);
            return path == null || !File.Exists(path) ? null : OWJson.ParseObject(File.ReadAllText(path));
        }

        private static JObject Fixture => _fixture ??= Load("views.fixture.json");

        private static JObject TheFile => _file ??= Load("views.json");

        private static string Sha(string name)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Path.Combine(Dir, name)))).Replace("-", "")
                .ToLowerInvariant();
        }

        /// <summary>One case per fixture case, named after it.</summary>
        public static IEnumerable<TestCaseData> Cases()
        {
            var fixture = Fixture;
            if (fixture == null)
            {
                yield return new TestCaseData(string.Empty).SetName("Views_FixtureNotFound");
                yield break;
            }

            foreach (var c in fixture["cases"].Cast<JObject>())
            {
                var name = (string)c["name"];
                yield return new TestCaseData(name).SetName("Views_" + name.Replace('-', '_'));
            }
        }

        /// <summary>The answer as a case writes it: <c>order</c> only where the case gives one (the fixture's first note).</summary>
        private static JObject Answer(OWView v, bool withOrder)
        {
            var answer = new JObject
            {
                ["row"] = v.Row == null ? JValue.CreateNull() : new JValue(v.Row.Id),
                ["sentence"] = v.Sentence == null ? JValue.CreateNull() : new JValue(v.Sentence),
                ["banners"] = new JArray(v.Banners),
            };
            if (withOrder) answer["order"] = new JArray(v.Order);
            return answer;
        }

        /// <summary>
        /// A table of the fixture's own (its <c>tables</c>), built past the codegen's checks: <c>two-rows-one-kind</c>
        /// is at fault on purpose. Only the keys its rows carry are read; a pair row is a profile and its pair.
        /// </summary>
        private static (IReadOnlyList<OWViewBanner> Banners, IReadOnlyList<OWViewRow> Rows) TableOf(string name)
        {
            var t = (JObject)Fixture["tables"][name];
            Assert.IsNotNull(t, "the fixture holds no table " + name);
            var banners = t["banners"].Select(b => new OWViewBanner((string)b["mark"], (string)b["defined_by"])).ToList();
            var rows = t["rows"].Cast<JObject>().Select(r =>
            {
                var kind = (JObject)r["kind"];
                var k = kind["profile"] != null
                    ? OWViewKind.OfProfile((string)kind["profile"], (string)kind["pair"])
                    : OWViewKind.OfType((string)kind["type"], (string)kind["supertype"]);
                var folds = (r["fold"] ?? new JArray()).Select(f => new OWViewFold((string)f["field"], (string)f["label"])).ToArray();
                return new OWViewRow((string)r["id"], k, (string)r["from"] ?? "the fixture's table",
                    Strings(r["sentence"]).ToArray(), Strings(r["lead"]).ToArray(), folds,
                    new OWViewLayout((string)r["layout"]["name"], (string)r["layout"]["by"]), Strings(r["banner"]).ToArray());
            }).ToList();
            return (banners, rows);
        }

        private static List<string> Strings(JToken token) =>
            token == null ? new List<string>() : token.Select(t => (string)t).ToList();

        [Test]
        public void TheFiles_AreTheDistsBytes()
        {
            Assert.IsNotNull(Fixture, "the vendored views fixture was not found");
            Assert.IsNotNull(TheFile, "the vendored views.json was not found");
            Assert.AreEqual(FixtureSha256, Sha("views.fixture.json"),
                "the vendored fixture is not dist.151's: re-vendor it from schema-dist (a checkout's line endings change the bytes)");
            Assert.AreEqual(OWViews.Sha256, Sha("views.json"),
                "the vendored views.json is not the one OWViews.Table.cs was baked from: regenerate with codegen/generate_views.py");
        }

        [Test]
        public void TheTable_IsTheFile_TheBannersTheLayoutsAndEveryRow()
        {
            var file = TheFile;
            Assert.IsNotNull(file, "the vendored views.json was not found");
            Assert.AreEqual(3, (int)file["_meta"]["version"]);
            Assert.AreEqual(3, OWViews.Version);

            CollectionAssert.AreEqual(file["banners"].Select(b => ((string)b["mark"], (string)b["defined_by"])).ToList(),
                OWViews.Banners.Select(b => (b.Mark, b.DefinedBy)).ToList());
            CollectionAssert.AreEquivalent(((JObject)file["layouts"]).Properties().ToDictionary(p => p.Name, p => (string)p.Value),
                OWViews.Layouts);

            var rows = (JArray)file["rows"];
            Assert.Greater(OWViews.Rows.Count, 0, "a table with no rows would pass every case that wants no row");
            Assert.AreEqual(rows.Count, OWViews.Rows.Count);
            for (var i = 0; i < rows.Count; i++)
            {
                var want = (JObject)rows[i];
                var got = OWViews.Rows[i];
                var id = (string)want["id"];
                Assert.AreEqual(id, got.Id);
                var kind = (JObject)want["kind"];
                Assert.AreEqual((string)kind["profile"], got.Kind.Profile, id);
                Assert.AreEqual((string)kind["pair"], got.Kind.Pair, id);
                if (kind["profile"] == null)
                {
                    Assert.AreEqual((string)kind["type"], got.Kind.Type, id);
                    Assert.AreEqual((string)kind["supertype"], got.Kind.Supertype, id);
                }
                else
                {
                    Assert.AreEqual((string)kind["pair"], got.Kind.Type + "/" + got.Kind.Supertype, id);
                }

                Assert.AreEqual((string)want["from"], got.From, id);
                CollectionAssert.AreEqual(Strings(want["sentence"]), got.Sentence, id);
                CollectionAssert.AreEqual(Strings(want["lead"]), got.Lead, id);
                CollectionAssert.AreEqual(
                    (want["fold"] ?? new JArray()).Select(f => ((string)f["field"], (string)f["label"])).ToList(),
                    got.Fold.Select(f => (f.Field, f.Label)).ToList(), id);
                Assert.AreEqual((string)want["layout"]["name"], got.Layout.Name, id);
                Assert.AreEqual((string)want["layout"]["by"], got.Layout.By, id);
                CollectionAssert.AreEqual(Strings(want["banner"]), got.Banner, id);
                var keys = new[] { "id", "kind", "from", "sentence", "lead", "fold", "layout", "banner" };
                CollectionAssert.IsSubsetOf(want.Properties().Select(p => p.Name).ToList(), keys,
                    $"row {id} carries a column OWViews does not read");
            }
        }

        [Test]
        public void TheFixture_HoldsDist127sCases_AndEveryRowIsReached()
        {
            Assert.IsNotNull(Fixture, "the vendored views fixture was not found");
            Assert.AreEqual("views.json", (string)Fixture["views"]);
            var cases = Fixture["cases"].Cast<JObject>().ToList();
            Assert.AreEqual(56, cases.Count, "dist.127's fixture holds 56 cases");
            Assert.AreEqual(56, Cases().Count(), "every case runs here, one test each");
            Assert.IsTrue(cases.Any(c => (string)c["name"] == "document-a-generic-link-with-one-key-white-space-alone-holds-nothing"),
                "dist.117's case: a generic link with one key holding and the other White_Space alone holds nothing");
            Assert.AreEqual(10, cases.Count(c => (string)c["table"] == "own-banner-by-presence"),
                "dist.127's ten cases of a row's own banner, read by presence, on a table of the fixture's own");
            var own = cases.Where(c => c["table"] == null).ToList();
            Assert.GreaterOrEqual(own.Count(c => c["expect"]["order"] != null), 2, "a case per layout names the order drawn");
            Assert.Greater(cases.Count - own.Count, 0, "the fixture holds a case with a table of its own");
            var seen = new HashSet<string>(own.Select(c => OWViews.ViewOf(c["element"]).Row?.Id).Where(id => id != null));
            foreach (var r in OWViews.Rows) Assert.IsTrue(seen.Contains(r.Id), "no case reaches the row " + r.Id);
        }

        [TestCaseSource(nameof(Cases))]
        public void EveryCase_GivesItsRowItsSentenceItsBannersAndItsOrder(string name)
        {
            Assert.IsNotNull(Fixture, "the vendored views fixture was not found");
            var c = Fixture["cases"].Cast<JObject>().Single(x => (string)x["name"] == name);
            var want = (JObject)c["expect"];
            var withOrder = want["order"] != null;
            if (c["table"] != null)
            {
                var (banners, rows) = TableOf((string)c["table"]);
                var fromTable = OWViews.ViewOf(c["element"], banners, rows);
                Assert.IsTrue(JToken.DeepEquals(want, Answer(fromTable, withOrder)),
                    $"case {name}: want {want}, got {Answer(fromTable, withOrder)}");
                return;
            }

            var got = OWViews.ViewOf(c["element"]);
            Assert.IsTrue(JToken.DeepEquals(want, Answer(got, withOrder)), $"case {name}: want {want}, got {Answer(got, withOrder)}");
            if (got.Row != null)
                Assert.AreSame(OWViews.Rows.Single(r => r.Id == got.Row.Id), got.Row, "the row is the table's own row");
        }

        /// <summary>
        /// The fixture's third note: each cite names a field its row names, each field a row names has a cite, and each
        /// is a field of the row's type in the standard (a base field included). The quotes are checked at their lines
        /// by the codegen.
        /// </summary>
        [Test]
        public void TheCites_NameFieldsTheirRowsNameAndTheirTypesHave()
        {
            Assert.IsNotNull(Fixture, "the vendored views fixture was not found");
            var cites = Fixture["cites"].Cast<JObject>().ToList();
            Assert.AreEqual(10, cites.Count, "dist.113's fixture holds 10 cites");
            var named = new HashSet<(string, string)>();
            foreach (var r in OWViews.Rows)
            {
                foreach (var f in r.Sentence.Concat(r.Lead).Concat(r.Fold.Select(x => x.Field))) named.Add((r.Id, f));
                if (r.Layout.By != null) named.Add((r.Id, r.Layout.By));
            }

            var cited = new HashSet<(string, string)>();
            foreach (var c in cites)
            {
                var key = ((string)c["row"], (string)c["field"]);
                Assert.IsTrue(named.Contains(key), $"the cite of {key} names a field its row does not name");
                var row = OWViews.Rows.Single(r => r.Id == key.Item1);
                var fields = OWElementTypes.FieldNames[row.Kind.Type].Concat(OWElementTypes.BaseFieldNames);
                CollectionAssert.Contains(fields.ToList(), key.Item2, $"{key}: not a field of {row.Kind.Type}");
                Assert.IsTrue(((string)c["page"]).Length > 0 && (int)c["line"] > 0 && ((string)c["quote"]).Length > 0);
                cited.Add(key);
            }

            CollectionAssert.IsEmpty(named.Except(cited).ToList(), "fields a row names with no cite");
        }

        // -- Beside the fixture (the TypeScript SDK's own tests) -------------------

        [Test]
        public void AnythingThatIsNotAnElement_HasNoRowNoSentenceAndNoBanners()
        {
            foreach (var bad in new JToken[] { null, JValue.CreateNull(), new JValue(1), new JValue("narrative"), new JArray(), new JValue(true), new JObject() })
            {
                var v = OWViews.ViewOf(bad);
                Assert.IsNull(v.Row, bad?.ToString() ?? "null");
                Assert.IsNull(v.Sentence);
                CollectionAssert.IsEmpty(v.Banners);
                CollectionAssert.IsEmpty(v.Order);
            }
        }

        /// <summary>
        /// The fixture's carriage-return case is CRLF, which a cut at the line feed alone also passes (the trim takes the
        /// CR left behind); a lone CR tells the two apart.
        /// </summary>
        [Test]
        public void TheSentence_IsCutAtALoneCarriageReturnAsAtALineFeed()
        {
            string Msg(string story) => OWViews.ViewOf(new JObject
            {
                ["type"] = "narrative", ["supertype"] = "Message", ["story"] = story,
            }).Sentence;

            Assert.AreEqual("One.", Msg("One.\rTwo."));
            Assert.AreEqual("One.", Msg("One.\nTwo."));
            Assert.AreEqual("One.", Msg("  \r\n One. \rTwo."));
        }

        [Test]
        public void EachAnswer_IsItsOwn_AndCannotBeChanged()
        {
            var el = new JObject { ["type"] = "narrative", ["supertype"] = "Message", ["story"] = "Hello.", ["hidden"] = true };
            var first = OWViews.ViewOf(el);
            CollectionAssert.AreEqual(new[] { "hidden" }, first.Banners);
            Assert.IsFalse(first.Banners is string[], "the banners are a read-only list, not an array a caller could write");
            Assert.Throws<NotSupportedException>(() => ((IList<string>)first.Banners).Add("changed"));
            Assert.AreNotSame(first.Banners, OWViews.ViewOf(el).Banners);
        }

        // -- This SDK's vectors for what version 2 states ---------------------------

        private static OWViewRow Row(string id, OWViewKind kind, params string[] banner) =>
            new OWViewRow(id, kind, "a test", new[] { "story" }, Array.Empty<string>(), Array.Empty<OWViewFold>(),
                new OWViewLayout("document", null), banner);

        /// <summary>
        /// The file's words (version 2's <c>banners</c> sentence): a row's own <c>banner</c> marks are "each read by
        /// presence as the room profile reads a mark: not null, a string only when something is left after trimming,
        /// any other value counts". Version 1 left it open; the TypeScript SDK read it so from 4.147.0. Serial 126 moved
        /// the room profile's reading under it (an empty list or object is no mark) and left the file's words as they
        /// were: the mark is read as the room profile reads one, as the TypeScript SDK's <c>carries</c> reads it through
        /// <c>hasMark</c>, so an empty object is no banner.
        /// </summary>
        [TestCase("\"" + World + "\"", true)]
        [TestCase("\"  \"", false)]
        [TestCase("\"\"", false)]
        [TestCase("7", true)]
        [TestCase("false", true)]
        [TestCase("{}", false)]
        [TestCase("[]", false)]
        [TestCase("{\"by\":\"x\"}", true)]
        [TestCase("null", false)]
        public void ARowsOwnBannerMark_IsReadByPresence_TheFilesWords(string json, bool shown)
        {
            var rows = new[] { Row("noted", OWViewKind.OfType("character", null), "x_note") };
            var el = new JObject { ["type"] = "character", ["x_note"] = JToken.Parse(json) };
            var v = OWViews.ViewOf(el, OWViews.Banners, rows);
            Assert.AreEqual("noted", v.Row?.Id);
            CollectionAssert.AreEqual(shown ? new[] { "x_note" } : Array.Empty<string>(), v.Banners, json);
            Assert.AreEqual(OWViews.ViewOf(new JObject { ["type"] = "character" }, OWViews.Banners, rows).Banners.Count, 0,
                "an absent mark is no banner");
        }

        /// <summary>
        /// The file's words (version 2's <c>match</c> sentence): two rows on one kind are a fault "refused where it is
        /// built", and "a reader drawing a page never refuses over the table: where two rows match on one rung, the
        /// first in the file wins". Under the file's own rows no element can match two, so the tie is built here past
        /// the codegen's check; the fixture's <c>faulty-table-first-row-wins</c> holds the same with its own table.
        /// </summary>
        [Test]
        public void ATieOnOneRung_TheFirstRowWins_TheFilesWords()
        {
            var el = new JObject { ["type"] = "narrative", ["supertype"] = "Message", ["story"] = "Hi." };
            var a = Row("first", OWViewKind.OfType("narrative", "Message"));
            var b = Row("second", OWViewKind.OfType("Narrative", " message "));
            Assert.AreEqual("first", OWViews.ViewOf(el, OWViews.Banners, new[] { a, b }).Row.Id);
            Assert.AreEqual("second", OWViews.ViewOf(el, OWViews.Banners, new[] { b, a }).Row.Id);

            var plain = Row("plain", OWViewKind.OfType("narrative", null));
            Assert.AreEqual("first", OWViews.ViewOf(el, OWViews.Banners, new[] { plain, a }).Row.Id,
                "a higher rung still wins from later in the table");
        }

        /// <summary>
        /// The file's words (version 2's <c>banners</c> sentence): <c>x_served_trimmed</c> shows "only when it names a
        /// field (its list holds at least one string with something left after trimming: a list of blanks shows no
        /// banner)". The TypeScript SDK reads the same from 4.151.0.
        /// </summary>
        [TestCase("[\"characters\"]", true)]
        [TestCase("[\"narrator\", \"characters\"]", true)]
        [TestCase("[\" \", \"characters\"]", true)]
        [TestCase("[]", false)]
        [TestCase("[\"\"]", false)]
        [TestCase("[\" \\t\", \"\\u3000\"]", false)]
        [TestCase("[42]", false)]
        [TestCase("[null]", false)]
        [TestCase("\"characters\"", false)]
        public void ServedTrimmed_IsABannerOnlyWhenItNamesAField_TheFilesWords(string json, bool shown)
        {
            var el = new JObject { ["type"] = "narrative", ["supertype"] = "Message", ["story"] = "Hi.", ["x_served_trimmed"] = JToken.Parse(json) };
            CollectionAssert.AreEqual(shown ? new[] { "x_served_trimmed" } : Array.Empty<string>(), OWViews.ViewOf(el).Banners, json);
        }

        /// <summary>
        /// The order's section fields are the walk's: for every type they are <see cref="OWElementTypes.FieldNames"/>
        /// (the models' generation, the same walk) in the same order, but for the Pin, whose generic link the schema
        /// lists once as <c>element</c> and a body carries as <c>element_type</c> and <c>element_id</c>.
        /// </summary>
        [Test]
        public void TheSectionFields_AreTheWalksInItsOrder_ThePinsGenericLinkAsTheSchemaListsIt()
        {
            CollectionAssert.AreEquivalent(OWElementTypes.Slugs, OWViews.SectionFields.Keys);
            foreach (var slug in OWElementTypes.Slugs)
            {
                var models = OWElementTypes.FieldNames[slug];
                var want = slug == "pin"
                    ? models.Where(f => f != "element_id").Select(f => f == "element_type" ? "element" : f).ToArray()
                    : models;
                CollectionAssert.AreEqual(want, OWViews.SectionFields[slug], slug);
            }
        }

        /// <summary>
        /// Version 3's document layout: a generic link (a Pin's <c>element</c>) is one field of the order, under its
        /// schema name and at its place, read as the two keys the walk gives it, never as two entries. It holds
        /// something only when both are strings with something left after trimming White_Space (U+3000 too). A body's
        /// own <c>element</c> key is not one of the two and is never read; a non-string key holds nothing. (At serial
        /// 114 this test pinned the opposite: no served body holds <c>element</c>, so a Pin's page drew none.)
        /// </summary>
        [Test]
        public void APinsGenericLink_IsOneFieldAtItsPlace_ReadByItsTwoKeys()
        {
            JObject Pin(JToken type, JToken id) => new JObject
            {
                ["type"] = "pin", ["name"] = "The ferry", ["map"] = "m1", ["element_type"] = type, ["element_id"] = id,
                ["x"] = 0, ["y"] = 12, ["z"] = 3,
            };
            CollectionAssert.AreEqual(new[] { "map", "element", "x", "y", "z" }, OWViews.ViewOf(Pin("location", "l1")).Order);
            CollectionAssert.AreEqual(new[] { "map", "element", "x", "y", "z" }, OWViews.ViewOf(Pin(" location ", " l1")).Order,
                "a key with White_Space around something holds it");
            CollectionAssert.AreEqual(new[] { "map", "x", "y", "z" }, OWViews.ViewOf(Pin("location", "　")).Order);
            CollectionAssert.AreEqual(new[] { "map", "x", "y", "z" }, OWViews.ViewOf(Pin(JValue.CreateNull(), "l1")).Order);
            CollectionAssert.AreEqual(new[] { "map", "x", "y", "z" }, OWViews.ViewOf(Pin("location", 7)).Order);

            var keyless = new JObject { ["type"] = "Pin", ["map"] = "m1", ["element"] = "l1", ["x"] = 0 };
            CollectionAssert.AreEqual(new[] { "map", "x" }, OWViews.ViewOf(keyless).Order,
                "a body's own element key is not one of the two keys, and the type is folded");
        }

        /// <summary>The generic links baked from the walk's schema.json: a Pin's <c>element</c> alone, read by its two keys.</summary>
        [Test]
        public void TheGenericLinks_AreTheWalks()
        {
            Assert.AreEqual(1, OWViews.GenericLinks.Count);
            Assert.AreEqual(("element_type", "element_id"), OWViews.GenericLinks["pin"]["element"]);
            Assert.AreEqual(1, OWViews.GenericLinks["pin"].Count);
        }

        /// <summary>
        /// What holds something, field by field, beside the fixture's cases: a number (zero too) and a boolean (false
        /// too) hold it; a list of blank strings holds something here, whatever a banner reads of one; White_Space alone
        /// (U+3000 too) and an object with no keys hold nothing. The type is folded as the room profile folds it.
        /// </summary>
        [Test]
        public void AFieldHoldsSomething_ByTheFilesTest()
        {
            var el = new JObject
            {
                ["type"] = " Character ", ["physicality"] = "　 ", ["mentality"] = new JArray(" "), ["height"] = 0,
                ["weight"] = false, ["species"] = new JArray(), ["background"] = new JObject(), ["motivations"] = new JObject { ["a"] = 1 },
                ["birthplace"] = JValue.CreateNull(), ["x_note"] = "an extension key is in no order", ["name"] = "Sol",
                ["description"] = "a base field is the page's head",
            };
            CollectionAssert.AreEqual(new[] { "mentality", "height", "weight", "motivations" }, OWViews.ViewOf(el).Order);
        }
    }
}
