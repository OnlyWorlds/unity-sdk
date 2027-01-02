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
    /// The Open with menu's rows: <see cref="OWOpeners.For(IReadOnlyList{OWTool}, string, JObject, OWOpenerSurface)"/> on
    /// every case of the shared fixture (<c>Tests/Editor/Fixtures/openers/openers.fixture.json</c>, the same bytes as the
    /// TypeScript SDK's <c>test/fixtures/openers.fixture.json</c> and the Python package's
    /// <c>tests/fixtures/openers.fixture.json</c>), every expected row compared whole, every row left out compared by its
    /// id, its place and the words its reason must hold, each refusal by the address
    /// refusal's reason or by the key its message names and its kind (an unknown key, worded "unknown key 'k'", or a
    /// refused value). Then <see cref="OWTools.All"/>, the baked tools list, through
    /// the same function. When the fixture moves upstream, re-vendor it byte for byte and update the hash and the count.
    /// </summary>
    public class OWOpenersTests
    {
        /// <summary>The fixture's sha256, as both packages' suites hold it.</summary>
        private const string FixtureSha256 = "097c2aa3535cc283b97b6648d8fe7e0ec2b91f614999da7313c3881495cd740a";

        private const int CaseCount = 144;

        private const string World = "0199c3a1-7b2e-7c3d-8e4f-5a6b7c8d9e0f";
        private const string Element = "0199c3a1-7b2e-7c3d-8e4f-5a6b7c8d9e1a";

        private static JObject _fixture;

        private static string FixturePath
        {
            get
            {
                var root = TestPackage.Root();
                return root == null ? null : Path.Combine(root, "Tests", "Editor", "Fixtures", "openers", "openers.fixture.json");
            }
        }

        private static JObject Fixture
        {
            get
            {
                if (_fixture != null) return _fixture;
                var path = FixturePath;
                return path == null || !File.Exists(path) ? null : _fixture = OWJson.ParseObject(File.ReadAllText(path));
            }
        }

        /// <summary>One case per fixture case, named after it.</summary>
        public static IEnumerable<TestCaseData> Cases()
        {
            var fixture = Fixture;
            if (fixture == null)
            {
                yield return new TestCaseData(string.Empty).SetName("Openers_FixtureNotFound");
                yield break;
            }

            foreach (var c in fixture["cases"].Cast<JObject>())
            {
                var name = (string)c["name"];
                yield return new TestCaseData(name).SetName("Openers_" + name.Replace('-', '_'));
            }
        }

        [Test]
        public void TheFixture_IsTheSharedBytes()
        {
            var path = FixturePath;
            Assert.IsTrue(path != null && File.Exists(path), "the vendored openers fixture was not found: " + path);
            using var sha = SHA256.Create();
            var hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
            Assert.AreEqual(FixtureSha256, hash,
                "the vendored fixture is not the packages' bytes: re-vendor it (a checkout's line endings change the bytes)");
        }

        [Test]
        public void EveryCase_IsAnswered_AndNoneIsDropped()
        {
            Assert.IsNotNull(Fixture, "the vendored openers fixture was not found");
            var cases = Fixture["cases"].Cast<JObject>().ToList();
            Assert.AreEqual(CaseCount, cases.Count, $"the fixture holds {CaseCount} cases");
            Assert.AreEqual(CaseCount, cases.Select(c => (string)c["name"]).Distinct().Count(), "every case's name is its own");
            var wrong = new List<string>();
            var answered = 0;
            foreach (var c in cases)
            {
                var got = Answer(Fixture, c);
                var want = Want(c);
                if (!JToken.DeepEquals(want, got))
                    wrong.Add($"{c["name"]}: gave {got.ToString(Newtonsoft.Json.Formatting.None)}, want {want.ToString(Newtonsoft.Json.Formatting.None)}");
                answered++;
            }

            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.AreEqual(CaseCount, answered);
        }

        [TestCaseSource(nameof(Cases))]
        public void EveryCase_GivesTheFixturesRows(string name)
        {
            Assert.IsNotNull(Fixture, "the vendored openers fixture was not found");
            var c = Fixture["cases"].Cast<JObject>().Single(x => (string)x["name"] == name);
            Assert.IsNotNull(Fixture["lists"][(string)c["tools"]], $"{name}: no list {c["tools"]}");
            var got = Answer(Fixture, c);
            var want = Want(c);
            Assert.IsTrue(JToken.DeepEquals(want, got),
                $"{name}: gave {got.ToString(Newtonsoft.Json.Formatting.None)}, the fixture says {want.ToString(Newtonsoft.Json.Formatting.None)}");
        }

        /// <summary>A case's answer as the fixture writes it: <c>{ expect, skips }</c> (no <c>skips</c>: none) or <c>{ refuse }</c>.</summary>
        private static JObject Want(JObject c) => c["refuse"] != null
            ? new JObject { ["refuse"] = c["refuse"].DeepClone() }
            : new JObject { ["expect"] = c["expect"].DeepClone(), ["skips"] = c["skips"]?.DeepClone() ?? new JArray() };

        /// <summary>
        /// A skip in the fixture's shape: its reason as <c>names</c> when it holds the case's words for that row, else as
        /// given (so a miss shows the reason).
        /// </summary>
        private static JObject Skip(OWOpenerSkip s, JArray want)
        {
            var w = want?.Cast<JObject>().FirstOrDefault(x => (int)x["index"] == s.Index);
            var id = s.Id == null ? JValue.CreateNull() : new JValue(s.Id);
            return w != null && s.Reason.Contains((string)w["names"])
                ? new JObject { ["id"] = id, ["index"] = s.Index, ["names"] = w["names"].DeepClone() }
                : new JObject { ["id"] = id, ["index"] = s.Index, ["reason"] = s.Reason };
        }

        /// <summary>
        /// One case's answer in the fixture's own shape: <c>{ expect, skips }</c> or <c>{ refuse }</c>. Every skip is
        /// collected through <see cref="OWOpenersOptions.OnSkip"/>. A list that is not an array reaches the typed call as
        /// null, the one value a typed list holds that is not a list.
        /// </summary>
        private static JObject Answer(JObject fixture, JObject c)
        {
            var refuse = c["refuse"] as JObject;
            try
            {
                var tools = fixture["lists"][(string)c["tools"]] is JArray list ? OWTool.FromJson(list) : null;
                var surface = OWOpenerSurface.FromJson((JObject)c["surface"]);
                // The fixture's options, when present, are the fifth argument as written ({ element }); the handler rides beside.
                var options = c["options"] is JObject o ? OWOpenersOptions.FromJson(o) : new OWOpenersOptions();
                var skips = new List<OWOpenerSkip>();
                options.OnSkip = skips.Add;
                var rows = OWOpeners.For(tools, (string)c["kind"], (JObject)c["address"], surface, options);
                return new JObject
                {
                    ["expect"] = new JArray(rows.Select(Row)),
                    ["skips"] = new JArray(skips.Select(s => Skip(s, c["skips"] as JArray))),
                };
            }
            catch (OWAddressException e)
            {
                return new JObject { ["refuse"] = new JObject { ["error"] = "address", ["reason"] = e.Reason } };
            }
            catch (ArgumentException e) when (refuse != null && (string)refuse["error"] == "type")
            {
                // The fixture's TypeError: an ArgumentException whose message names the key, and its kind. This
                // package's own words for a key the object does not take; any other refusal is of a value.
                var names = (string)refuse["names"];
                var kind = e.Message.Contains($"unknown key '{names}'") ? "unknown_key" : "bad_value";
                return new JObject
                {
                    ["refuse"] = e.Message.Contains(names)
                        ? new JObject { ["error"] = "type", ["names"] = names, ["kind"] = kind }
                        : new JObject { ["error"] = "type", ["message"] = e.Message }
                };
            }
            catch (Exception e)
            {
                return new JObject { ["threw"] = e.GetType().Name + ": " + e.Message };
            }
        }

        private static JObject Row(OWOpener r) => new JObject
        {
            ["id"] = r.Id,
            ["name"] = r.Name,
            ["href"] = r.Href,
            ["state"] = r.State == null ? JValue.CreateNull() : new JValue(r.State),
        };

        // -- Beside the fixture -------------------------------------------------------------------

        [Test]
        public void AReadingFromParseLink_AndTheParts_GiveTheSameRowsAsTheJsonAddress()
        {
            var link = $"https://www.onlyworlds.com/w/{World}/character/{Element}@3?lens={Element}";
            var surface = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = false };
            var plain = new JObject { ["form"] = "text", ["world"] = World, ["type"] = "character", ["id"] = Element };
            var want = OWOpeners.For(OWTools.All, OWOpeners.Element, plain, surface).Select(Row).ToList();
            var read = OWOpeners.For(OWTools.All, OWOpeners.Element, OWAddress.ParseLink(link), surface).Select(Row).ToList();
            var parts = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, surface).Select(Row).ToList();
            Assert.IsTrue(JToken.DeepEquals(new JArray(want), new JArray(read)));
            Assert.IsTrue(JToken.DeepEquals(new JArray(want), new JArray(parts)));
        }

        [Test]
        public void AReadingBySlug_IsRefusedAsBadWorld()
        {
            var reading = OWAddress.ParseLink("https://www.onlyworlds.com/w/old-harbour");
            Assert.IsTrue(reading.WorldIsSlug);
            var e = Assert.Throws<OWAddressException>(() =>
                OWOpeners.For(OWTools.All, OWOpeners.World, reading, new OWOpenerSurface { Audience = OWOpenerSurface.Member }));
            Assert.AreEqual(OWAddressRefusal.BadWorld, e.Reason);
        }

        [Test]
        public void TheBakedList_GivesTheSitesRow_ThenEachListedToolWithADoor_InTheListsOrder()
        {
            Assert.GreaterOrEqual(OWTools.All.Count, 1);
            var member = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null,
                new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true });
            // A row whose open.worlds names worlds opens only on those (the list's optional key; Windrose's row since 626e166).
            var offered = OWTools.All.Where(t => t.Rung == OWTool.Listed && t.Open?.World != null && (t.Open.Worlds == null || t.Open.Worlds.Contains(World))).ToList();
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId }.Concat(offered.Select(t => t.Id)).ToList(), member.Select(r => r.Id).ToList());
            Assert.AreEqual($"https://www.onlyworlds.com/w/{World}", member[0].Href);
            foreach (var r in member.Skip(1))
                Assert.IsTrue(r.Href.StartsWith("https://", StringComparison.Ordinal) && r.Href.Contains(World) && !r.Href.Contains("{"), r.Href);
            var open = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, new OWOpenerSurface { Audience = OWOpenerSurface.Public });
            // The public: a tool that needs the device is not there; one that needs an account says so, unless it opens a
            // public world with none (Atlas at 9452529).
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId }.Concat(offered.Where(t => t.Open.Needs != OWToolOpen.Device).Select(t => t.Id)).ToList(),
                open.Select(r => r.Id).ToList());
            foreach (var r in open.Skip(1))
            {
                var o = offered.Single(t => t.Id == r.Id).Open;
                Assert.AreEqual(o.Needs == OWToolOpen.Account && !o.OpensPublic ? OWOpenerState.NeedsAnAccount : null, r.State, r.Id);
            }

            Assert.IsTrue(OWTools.All.Single(t => t.Id == "atlas").Open.OpensPublic, "Atlas opens a public world with no account");
            Assert.IsNull(open.Single(r => r.Id == "atlas").State, "so the public page offers it live");

            // On one of its own worlds, a row limited by open.worlds is offered.
            foreach (var t in OWTools.All.Where(t => t.Rung == OWTool.Listed && t.Open?.World != null && t.Open.Worlds != null))
            {
                var own = OWOpeners.For(OWTools.All, OWOpeners.World, t.Open.Worlds[0], null, null,
                    new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true });
                Assert.IsTrue(own.Any(r => r.Id == t.Id), t.Id + " is offered on its own world");
            }
        }

        [Test]
        public void TheBakedList_HasLittleLens_AndTheMenuOffersItToAnyoneForAWorldAndForAnElement()
        {
            var lens = OWTools.All.SingleOrDefault(t => t.Id == "little-lens");
            Assert.IsNotNull(lens, "Little Lens is a listed row of the baked list");
            Assert.AreEqual(OWTool.Listed, lens.Rung);
            Assert.IsNull(lens.Open.Needs, "it needs no account");
            var world = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, new OWOpenerSurface { Audience = OWOpenerSurface.Public });
            Assert.AreEqual($"https://little-lens.onlyworlds.com/#/open/{World}", world.Single(r => r.Id == "little-lens").Href);
            var element = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, new OWOpenerSurface { Audience = OWOpenerSurface.Public });
            Assert.AreEqual($"https://little-lens.onlyworlds.com/#/open/{World}/element/{Element}", element.Single(r => r.Id == "little-lens").Href);
        }

        [Test]
        public void TheBakedList_IsTheListAtThePinnedCommit()
        {
            Assert.AreEqual(40, OWTools.Commit.Length);
            Assert.AreEqual(64, OWTools.Sha256.Length);
            Assert.AreEqual("https://github.com/OnlyWorlds/tools", OWTools.Repository);
            CollectionAssert.AllItemsAreUnique(OWTools.All.Select(t => t.Id).ToList());
        }

        [Test]
        public void AGame_OutsideABrowser_SaysOpensInYourBrowser_OnAnAccountTool()
        {
            var tools = new[] { new OWTool("zephyr", "Zephyr", "https://zephyr.example", "zephyr", OWTool.Listed,
                new OWToolOpen("https://zephyr.example/{world}", null, OWToolOpen.Account)) };
            var rows = OWOpeners.For(tools, OWOpeners.Element, World, "character", Element,
                new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = false, Browser = false });
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(OWOpenerState.OpensInYourBrowser, rows[1].State);
            Assert.AreEqual($"https://zephyr.example/{World}", rows[1].Href);
        }

        [TestCase("\"no\"")]
        [TestCase("null")]
        [TestCase("0")]
        [TestCase("1")]
        [TestCase("\"false\"")]
        public void AnOnlineThatIsNotABoolean_IsRefusedByName(string value)
        {
            var e = Assert.Throws<ArgumentException>(() =>
                OWOpenerSurface.FromJson(JObject.Parse("{\"audience\": \"member\", \"online\": " + value + "}")));
            StringAssert.Contains("surface online is a boolean", e.Message);
        }

        /// <summary>
        /// The address profile's rule for the same id at the openers' check: the address's id is read in either case and
        /// taken in lowercase, the given element's own id is read as written. An element held in lowercase is the
        /// address's element whatever the address's case; one held in upper case is one no address can name, whatever the
        /// address's case, so its menu has no rows (no refusal: it is no caller's mistake).
        /// Kills: the element's id folded to meet the address's; the held-upper element refused as before.
        /// </summary>
        [TestCase(false, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, false, false)]
        [TestCase(true, true, false)]
        public void TheElementsOwnId_IsReadAsWritten_TheAddresssInEitherCase(bool elementUpper, bool addressUpper, bool same)
        {
            var element = new JObject
            {
                ["id"] = elementUpper ? Element.ToUpperInvariant() : Element,
                ["type"] = "character",
                ["name"] = "The element",
            };
            var surface = new OWOpenerSurface { Audience = OWOpenerSurface.Member };
            var options = new OWOpenersOptions { Element = element };
            var id = addressUpper ? Element.ToUpperInvariant() : Element;
            var rows = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", id, surface, options);
            if (same) Assert.IsNotEmpty(rows);
            else Assert.IsEmpty(rows, "held in upper case: no address names it, so no rows");
        }

        /// <summary>
        /// Only a difference of case gives no rows: an element whose id differs from the address's by more than case is
        /// another element, the caller's mistake, and still refused, whether held in lower or upper case.
        /// Kills: the comparison loosened to "no rows" for any id that differs.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void AnElementWhoseIdDiffersByMoreThanCase_IsStillRefused(bool elementUpper)
        {
            var other = Element.Substring(0, Element.Length - 2) + "1b";
            Assert.AreNotEqual(Element, other);
            var element = new JObject
            {
                ["id"] = elementUpper ? other.ToUpperInvariant() : other,
                ["type"] = "character",
                ["name"] = "Another element",
            };
            var e = Assert.Throws<ArgumentException>(() => OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element,
                new OWOpenerSurface { Audience = OWOpenerSurface.Member }, new OWOpenersOptions { Element = element }));
            StringAssert.Contains("its id differs", e.Message);
        }

        /// <summary>
        /// The held-upper element's empty answer comes after every row is read: a tools row that is not one is left out
        /// and handed to the caller for it as for any element, though it stands last in the list behind a good row (the
        /// rows are read in the loop that builds them, after the element's id is read).
        /// Kills: an early return of no rows where the element's id is read.
        /// </summary>
        [Test]
        public void AHeldUpperElement_GetsNoRowsOnlyAfterEveryOtherCheck()
        {
            var held = new JObject { ["id"] = Element.ToUpperInvariant(), ["type"] = "character", ["name"] = "Held upper" };
            var options = new OWOpenersOptions { Element = held };
            var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member };
            var good = new OWTool("wren", "Wren", "https://wren.example", null, OWTool.Listed,
                new OWToolOpen("https://wren.example/{world}", "https://wren.example/{world}/{id}", null, null));
            var bad = new OWTool("lark", "Lark", "https://lark.example", null, OWTool.Listed,
                new OWToolOpen("https://lark.example/{world}", "https://lark.example/{world}/{id}", "nope", null));

            // The control: with good rows only, no rows at all, the site's own included.
            Assert.IsEmpty(OWOpeners.For(new[] { good }, OWOpeners.Element, World, "character", Element, member, options));

            var skips = new List<OWOpenerSkip>();
            options.OnSkip = skips.Add;
            Assert.IsEmpty(OWOpeners.For(new[] { good, bad }, OWOpeners.Element, World, "character", Element, member, options));
            Assert.AreEqual(1, skips.Count);
            Assert.AreEqual("lark", skips[0].Id);
            Assert.AreEqual(1, skips[0].Index);
            Assert.AreEqual("tool lark: open.needs is 'account', 'device' or null; got \"nope\"", skips[0].Reason);
        }

        /// <summary>
        /// A row's <c>open.worlds</c> is read into <see cref="OWToolOpen.Worlds"/>, null when absent or null; a row built in
        /// code gives the same rows as the same row read from JSON; and a world id followed by a newline is no world id, its
        /// row left out
        /// (the TypeScript reader's pattern ends at the string's end, as <c>\z</c> does and <c>$</c> does not in .NET).
        /// Kills: a <c>$</c>-anchored pattern; a reader that drops the key.
        /// </summary>
        [Test]
        public void Worlds_IsReadFromJson_AndAnIdWithATrailingNewlineIsLeftOut()
        {
            const string other = "0199c3a1-7b2e-7c3d-8e4f-5a6b7c8d9e3c";
            var row = JObject.Parse($"{{\"id\": \"kite\", \"name\": \"Kite\", \"rung\": \"listed\", \"open\": {{\"world\": \"https://kite.example/{{world}}\", \"worlds\": [\"{World}\"]}}}}");
            var read = OWTool.FromJson(row);
            CollectionAssert.AreEqual(new[] { World }, read.Open.Worlds);
            ((JObject)row["open"]).Remove("worlds");
            Assert.IsNull(OWTool.FromJson(row).Open.Worlds);
            row["open"]["worlds"] = null;
            Assert.IsNull(OWTool.FromJson(row).Open.Worlds);

            var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member };
            var built = new OWTool("kite", "Kite", null, null, OWTool.Listed,
                new OWToolOpen("https://kite.example/{world}", null, null, null, null, false, new[] { World }));
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId, "kite" }, OWOpeners.For(new[] { built }, OWOpeners.World, World, null, null, member).Select(r => r.Id));
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId }, OWOpeners.For(new[] { built }, OWOpeners.World, other, null, null, member).Select(r => r.Id));

            var newline = new OWTool("kite", "Kite", null, null, OWTool.Listed,
                new OWToolOpen("https://kite.example/{world}", null, null, null, null, false, new[] { World + "\n" }));
            var skip = LeftOut(new[] { newline }, OWOpeners.World, null, member);
            StringAssert.Contains("tool kite: open.worlds", skip.Reason);
        }

        [Test]
        public void Offline_TheBakedList_KeepsEveryHref_AndOnlineIsTheDefault()
        {
            var on = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true };
            Assert.IsTrue(on.Online);
            var online = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, on).Select(Row).ToList();
            var offline = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null,
                new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true, Online = false });
            var fromJson = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null,
                OWOpenerSurface.FromJson(JObject.Parse("{\"audience\": \"member\", \"signed_in\": true, \"online\": true}")));
            Assert.IsTrue(JToken.DeepEquals(new JArray(online), new JArray(fromJson.Select(Row))));
            CollectionAssert.AreEqual(online.Select(r => (string)r["href"]).ToList(), offline.Select(r => r.Href).ToList());
            foreach (var r in offline)
            {
                var web = r.Href.StartsWith("http:", StringComparison.OrdinalIgnoreCase) || r.Href.StartsWith("https:", StringComparison.OrdinalIgnoreCase);
                Assert.AreEqual(web ? OWOpenerState.NeedsAConnection : null, r.State, r.Href);
            }
        }

        [Test]
        public void Offline_TheSchemeIsReadInAnyCase_AndAnAppLinkIsNotAWebAddress()
        {
            var tools = new[]
            {
                new OWTool("loud", "Loud", "https://loud.example", null, OWTool.Listed, new OWToolOpen("HTTPS://loud.example/{world}", null, null)),
                new OWTool("plain", "Plain", "https://plain.example", null, OWTool.Listed, new OWToolOpen("Http://plain.example/{world}", null, null)),
                new OWTool("app", "App", "https://app.example", null, OWTool.Listed, new OWToolOpen("app://open/{world}", null, null)),
            };
            var rows = OWOpeners.For(tools, OWOpeners.World, World, null, null,
                new OWOpenerSurface { Audience = OWOpenerSurface.Member, Online = false });
            CollectionAssert.AreEqual(
                new[] { OWOpenerState.NeedsAConnection, OWOpenerState.NeedsAConnection, OWOpenerState.NeedsAConnection, null },
                rows.Select(r => r.State).ToList());
        }

        [Test]
        public void ALinkWithNoScheme_IsLeftOut_ARowBuiltInCodeToo()
        {
            // The fixture's rows come through OWTool.FromJson; a row built in code is held to the same rule.
            var tools = new[] { new OWTool("bare", "Bare", "https://bare.example", null, OWTool.Listed, new OWToolOpen("//bare.example/{world}", null, null)) };
            var skip = LeftOut(tools, OWOpeners.World, null, new OWOpenerSurface { Audience = OWOpenerSurface.Member });
            Assert.AreEqual("tool bare: open.world begins with its scheme", skip.Reason);
        }

        // -- element_skips beside the fixture -----------------------------------------------------------

        [Test]
        public void TheBakedList_LittleLensSkipsRoomHiddenProposedAndMapSpace_AtlasAndLanternNone()
        {
            CollectionAssert.AreEqual(new[] { "room", "hidden", "proposed", "map_space" }, OWTools.All.Single(t => t.Id == "little-lens").Open.ElementSkips);
            Assert.IsEmpty(OWTools.All.Single(t => t.Id == "atlas").Open.ElementSkips);
            Assert.IsEmpty(OWTools.All.Single(t => t.Id == "lantern").Open.ElementSkips);
            var pin = new JObject { ["id"] = Element, ["type"] = "pin", ["name"] = "A pin" };
            var rows = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "pin", Element, new OWOpenerSurface { Audience = OWOpenerSurface.Member },
                new OWOpenersOptions { Element = pin });
            // The Parlor (56f7b5c) skips nothing, so a Pin offers it too, as its world's link.
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId, "atlas", "lantern", "parlor" }, rows.Select(r => r.Id).ToList());
        }

        [Test]
        public void ASkipOutsideTheWords_IsLeftOut_ARowBuiltInCodeToo_EvenWithoutAnElement()
        {
            var tools = new[] { new OWTool("thorn", "Thorn", "https://thorn.example", null, OWTool.Listed,
                new OWToolOpen("https://thorn.example/{world}", "https://thorn.example/{world}/{id}", null, new[] { "private" })) };
            var skip = LeftOut(tools, OWOpeners.World, null, new OWOpenerSurface { Audience = OWOpenerSurface.Member });
            StringAssert.Contains("tool thorn: open.element_skips", skip.Reason);
        }

        [TestCase("{\"world\": null, \"element\": null, \"needs\": null, \"element_skips\": \"hidden\"}")]
        [TestCase("{\"world\": null, \"element\": null, \"needs\": null, \"element_skips\": [7]}")]
        public void ASkipsListThatIsNotAListOfWords_IsRefusedByName(string open)
        {
            var row = JObject.Parse("{\"id\": \"x\", \"name\": \"X\", \"open\": " + open + "}");
            var e = Assert.Throws<ArgumentException>(() => OWTool.FromJson(row));
            StringAssert.Contains("open.element_skips", e.Message);
        }

        // -- element_types beside the fixture -----------------------------------------------------------

        [Test]
        public void ARowWithoutTheTypesKey_OpensEveryType_AsARowBuiltWithoutThem()
        {
            // A list older than the key has none: null, every type, both from JSON and from the four-argument constructor.
            var row = OWTool.FromJson(JObject.Parse("{\"id\": \"wren\", \"name\": \"Wren\", \"rung\": \"listed\", \"open\": {\"world\": null, \"element\": \"https://wren.example/{world}/{id}\", \"needs\": null}}"));
            Assert.IsNull(row.Open.ElementTypes);
            Assert.IsNull(new OWToolOpen(null, "https://wren.example/{world}/{id}", null, null).ElementTypes);
            var rows = OWOpeners.For(new[] { row }, OWOpeners.Element, World, "location", Element, new OWOpenerSurface { Audience = OWOpenerSurface.Member });
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId, "wren" }, rows.Select(r => r.Id).ToList());
        }

        [Test]
        public void TheBakedList_OffersTacticalTangle_OnAWorldAndACharacter_AndOnNoOtherKind()
        {
            var tangle = OWTools.All.Single(t => t.Id == "tangle");
            CollectionAssert.AreEqual(new[] { "character" }, tangle.Open.ElementTypes);
            CollectionAssert.AreEqual(new[] { "room", "hidden", "proposed" }, tangle.Open.ElementSkips);
            Assert.AreEqual(OWToolOpen.Account, tangle.Open.Needs);
            // Since the list at 0a7539c, Subs is the other row that names its types (its own test, below).
            foreach (var t in OWTools.All.Where(t => t.Id != "tangle" && t.Id != "subs")) Assert.IsNull(t.Open?.ElementTypes, t.Id);

            var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true };
            var world = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, member);
            Assert.AreEqual($"https://tangle.onlyworlds.com/#/open/{World}", world.Single(r => r.Id == "tangle").Href);
            var character = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, member);
            Assert.AreEqual($"https://tangle.onlyworlds.com/#/open/{World}/element/{Element}", character.Single(r => r.Id == "tangle").Href);
            Assert.IsNull(character.Single(r => r.Id == "tangle").State);
            // Another kind: no row, and no world fallback.
            foreach (var type in OWElementTypes.Slugs.Where(s => s != "character"))
                Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.Element, World, type, Element, member).Any(r => r.Id == "tangle"), type);
            var hidden = new JObject { ["id"] = Element, ["type"] = "character", ["name"] = "A hidden one", ["hidden"] = true };
            Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, member,
                new OWOpenersOptions { Element = hidden }).Any(r => r.Id == "tangle"));
            // Since the list at 417b8be Tangle opens a public world with nothing signed in, so the public sees it on a
            // Character as a plain row, not one that needs an account.
            Assert.IsTrue(tangle.Open.OpensPublic);
            var visitor = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, new OWOpenerSurface { Audience = OWOpenerSurface.Public });
            Assert.IsNull(visitor.Single(r => r.Id == "tangle").State);
        }

        [Test]
        public void TheBakedList_OffersSubs_OnAWorld_AndOfItsElementsOnACharacterOnly()
        {
            // The list at 0a7539c: Subs opens a world's Character as a captain. Since 602fc32 a public world's Character
            // needs no account, and since 635fa00 a world's own link opens it on that world's Characters.
            var subs = OWTools.All.Single(t => t.Id == "subs");
            CollectionAssert.AreEqual(new[] { "character" }, subs.Open.ElementTypes);
            CollectionAssert.AreEqual(new[] { "room", "hidden", "proposed" }, subs.Open.ElementSkips);
            Assert.AreEqual(OWToolOpen.Account, subs.Open.Needs);

            var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true };
            var world = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, member).Single(r => r.Id == "subs");
            Assert.AreEqual($"https://subs.onlyworlds.com/#/open/{World}", world.Href);
            Assert.IsNull(world.State);
            var character = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, member);
            Assert.AreEqual($"https://subs.onlyworlds.com/#/open/{World}/element/{Element}", character.Single(r => r.Id == "subs").Href);
            Assert.IsNull(character.Single(r => r.Id == "subs").State);
            foreach (var type in OWElementTypes.Slugs.Where(s => s != "character"))
                Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.Element, World, type, Element, member).Any(r => r.Id == "subs"), type);
            var visitor = OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, new OWOpenerSurface { Audience = OWOpenerSurface.Public });
            Assert.IsTrue(subs.Open.OpensPublic);
            Assert.IsNull(visitor.Single(r => r.Id == "subs").State);
        }

        [Test]
        public void TheBakedList_HoldsDrawAndBring_WhichOpenNoWorldAndStandOnNoMenu()
        {
            // The list at 635fa00: two pages a person starts from, with no link into a world.
            var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true };
            foreach (var id in new[] { "draw", "bring" })
            {
                Assert.IsNull(OWTools.All.Single(t => t.Id == id).Open, id);
                Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, member).Any(r => r.Id == id), id);
                Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.Element, World, "character", Element, member).Any(r => r.Id == id), id);
            }
        }

        [Test]
        public void TheBakedList_OffersWindrose_OnItsTwoWorldsOnly()
        {
            // The list at 626e166: Windrose, a map of the two worlds it carries, opens a world and an element of either,
            // needs nothing, skips rooms, hidden and proposed elements, and is on no other world's menu.
            var windrose = OWTools.All.Single(t => t.Id == "windrose");
            Assert.AreEqual("Windrose", windrose.Name);
            Assert.AreEqual("https://windrose.onlyworlds.com", windrose.Url);
            Assert.AreEqual("listed", windrose.Rung);
            Assert.AreEqual("windrose", windrose.Client);
            Assert.IsNull(windrose.Open.Needs);
            CollectionAssert.AreEqual(new[] { "room", "hidden", "proposed" }, windrose.Open.ElementSkips);
            CollectionAssert.AreEqual(new[] { "49501a68-179b-4a3c-8eaf-7f46f73d5fd2", "0695db52-5433-7332-8000-db7fe10da375" }, windrose.Open.Worlds);

            const string sikelia = "49501a68-179b-4a3c-8eaf-7f46f73d5fd2";
            var surfaces = new[]
            {
                new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true },
                new OWOpenerSurface { Audience = OWOpenerSurface.Public },
            };
            foreach (var surface in surfaces)
            {
                var world = OWOpeners.For(OWTools.All, OWOpeners.World, sikelia, null, null, surface).Single(r => r.Id == "windrose");
                Assert.AreEqual($"https://windrose.onlyworlds.com/?world={sikelia}", world.Href, surface.Audience);
                Assert.IsNull(world.State, surface.Audience + ": it needs nothing");
                var element = OWOpeners.For(OWTools.All, OWOpeners.Element, sikelia, "character", Element, surface).Single(r => r.Id == "windrose");
                Assert.AreEqual($"https://windrose.onlyworlds.com/?world={sikelia}&element={Element}", element.Href, surface.Audience);

                Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, surface).Any(r => r.Id == "windrose"),
                    surface.Audience + ": another world's menu");
                foreach (var type in OWElementTypes.Slugs)
                    Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.Element, World, type, Element, surface).Any(r => r.Id == "windrose"),
                        surface.Audience + ": " + type + " of another world");
            }

            var here = OWOpeners.For(OWTools.All, OWOpeners.World, sikelia, null, null,
                new OWOpenerSurface { Tool = "windrose", Audience = OWOpenerSurface.Public }).Single(r => r.Id == "windrose");
            Assert.AreEqual(OWOpenerState.YouAreHere, here.State, "Windrose's own menu");
        }

        [Test]
        public void TheBakedList_OffersTheMapper_OnAWorldAndOnEveryElementType_AndLiveToThePublic()
        {
            // The list at aa00969: the OnlyWorlds mapper, a world's maps in the browser, read only. Its element_types is
            // null, so its element door opens every type; it skips only a map's own space (a Map, a Pin, a Marker).
            var mapper = OWTools.All.Single(t => t.Id == "mapper");
            Assert.AreEqual("OnlyWorlds mapper", mapper.Name);
            Assert.AreEqual("https://maps.onlyworlds.com", mapper.Url);
            Assert.AreEqual("mapper", mapper.Client);
            Assert.AreEqual(OWTool.Listed, mapper.Rung);
            Assert.IsNull(mapper.Open.ElementTypes, "element_types null: every type");
            CollectionAssert.AreEqual(new[] { "map_space" }, mapper.Open.ElementSkips);
            Assert.AreEqual(OWToolOpen.Account, mapper.Open.Needs);
            Assert.IsTrue(mapper.Open.OpensPublic, "its links open a public world with no account");

            var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true };
            var visitor = new OWOpenerSurface { Audience = OWOpenerSurface.Public };
            foreach (var surface in new[] { member, visitor })
            {
                var world = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, surface).Single(r => r.Id == "mapper");
                Assert.AreEqual($"https://maps.onlyworlds.com/?world={World}", world.Href, surface.Audience);
                Assert.IsNull(world.State, surface.Audience + ": a world's menu");
                foreach (var type in OWElementTypes.Slugs)
                {
                    var row = OWOpeners.For(OWTools.All, OWOpeners.Element, World, type, Element, surface).Single(r => r.Id == "mapper");
                    Assert.AreEqual($"https://maps.onlyworlds.com/?world={World}&type={type}&element={Element}", row.Href, surface.Audience + ": " + type);
                    Assert.IsNull(row.State, surface.Audience + ": " + type);
                }
            }

            // A map's own space is the one thing its element door leaves out: a Pin given as the element is not offered.
            var pin = new JObject { ["id"] = Element, ["type"] = "pin", ["name"] = "A pin" };
            Assert.IsFalse(OWOpeners.For(OWTools.All, OWOpeners.Element, World, "pin", Element, member,
                new OWOpenersOptions { Element = pin }).Any(r => r.Id == "mapper"));
            var location = new JObject { ["id"] = Element, ["type"] = "location", ["name"] = "A harbour" };
            Assert.IsTrue(OWOpeners.For(OWTools.All, OWOpeners.Element, World, "location", Element, member,
                new OWOpenersOptions { Element = location }).Any(r => r.Id == "mapper"));
        }

        [Test]
        public void TheBakedList_OffersTheParlor_OnAWorldWithAnAccount_AndOnAnElementAsTheWorld()
        {
            // The list at 56f7b5c: OnlyWorlds Parlor, a chat room inside a world. It has a world link and no element link,
            // needs an account and opens no public world, so a public page names its need; on an element it is offered as
            // its world's link that says so.
            var parlor = OWTools.All.Single(t => t.Id == "parlor");
            Assert.AreEqual("OnlyWorlds Parlor", parlor.Name);
            Assert.AreEqual("https://parlor.onlyworlds.com", parlor.Url);
            Assert.AreEqual("parlor", parlor.Client);
            Assert.AreEqual(OWTool.Listed, parlor.Rung);
            Assert.AreEqual("https://parlor.onlyworlds.com/#/w/{world}", parlor.Open.World);
            Assert.IsNull(parlor.Open.Element, "no element link");
            Assert.AreEqual(OWToolOpen.Account, parlor.Open.Needs);
            CollectionAssert.IsEmpty(parlor.Open.ElementSkips);
            Assert.IsNull(parlor.Open.ElementTypes);
            Assert.IsFalse(parlor.Open.OpensPublic, "a public world still needs an account");

            var worldHref = $"https://parlor.onlyworlds.com/#/w/{World}";
            var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true };
            var visitor = new OWOpenerSurface { Audience = OWOpenerSurface.Public };
            var mine = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, member).Single(r => r.Id == "parlor");
            Assert.AreEqual(worldHref, mine.Href);
            Assert.IsNull(mine.State, "a member's world menu offers it live");
            var theirs = OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, visitor).Single(r => r.Id == "parlor");
            Assert.AreEqual(OWOpenerState.NeedsAnAccount, theirs.State, "the public's world menu names its need");
            foreach (var type in OWElementTypes.Slugs)
            {
                var row = OWOpeners.For(OWTools.All, OWOpeners.Element, World, type, Element, member).Single(r => r.Id == "parlor");
                Assert.AreEqual(worldHref, row.Href, type + ": the world's link");
                Assert.AreEqual(OWOpenerState.OpensTheWorld, row.State, type);
                var open = OWOpeners.For(OWTools.All, OWOpeners.Element, World, type, Element, visitor).Single(r => r.Id == "parlor");
                Assert.AreEqual(OWOpenerState.NeedsAnAccount, open.State, "public: " + type);
            }
        }

        [TestCase("[\"character\", \"character\"]")]
        [TestCase("[\"Character\"]")]
        public void ARepeatOrAWordInAnotherCase_IsLeftOutByName_EvenOnAWorldsMenu(string types)
        {
            var row = OWTool.FromJson(JObject.Parse("{\"id\": \"lark\", \"name\": \"Lark\", \"rung\": \"listed\", \"open\": {\"world\": null, \"element\": \"https://lark.example/{world}/{id}\", \"needs\": null, \"element_types\": " + types + "}}"));
            var skip = LeftOut(new[] { row }, OWOpeners.World, null, new OWOpenerSurface { Audience = OWOpenerSurface.Member });
            StringAssert.Contains("tool lark: open.element_types", skip.Reason);
        }

        [Test]
        public void ATypesListBuiltInCodeWithANull_IsLeftOut()
        {
            var tools = new[] { new OWTool("lark", "Lark", "https://lark.example", null, OWTool.Listed,
                new OWToolOpen(null, "https://lark.example/{world}/{id}", null, null, new string[] { null })) };
            var skip = LeftOut(tools, OWOpeners.Element, "character", new OWOpenerSurface { Audience = OWOpenerSurface.Member });
            StringAssert.Contains("tool lark: open.element_types", skip.Reason);
        }

        [TestCase("\"character\"")]
        [TestCase("[7]")]
        [TestCase("{}")]
        public void ATypesValueThatIsNotAListOfWords_IsRefusedByName(string types)
        {
            var row = JObject.Parse("{\"id\": \"x\", \"name\": \"X\", \"open\": {\"world\": null, \"element\": \"https://x.example/{id}\", \"needs\": null, \"element_types\": " + types + "}}");
            var e = Assert.Throws<ArgumentException>(() => OWTool.FromJson(row));
            StringAssert.Contains("open.element_types", e.Message);
            StringAssert.DoesNotContain("unknown key", e.Message);
        }

        /// <summary>
        /// The menu reads an element's marks as <see cref="OWGraph.Read"/> does: on every element of the lens fixture's
        /// worlds (<c>Fixtures/lens/lens.fixture.json</c>), a door that skips one word is left out exactly when the graph
        /// reader, asked about that element alone, says it carries that mark: room, hidden and proposed from a node's marks
        /// with every flag on, map space from the cut with that one flag off, a reading aid from the one kind no flag brings
        /// back. An element under the world's hidden list carries <c>hidden: true</c>, as the owner is served it. The
        /// TypeScript SDK's <c>openers-marks.test.mjs</c>, ported.
        /// </summary>
        [Test]
        public void EverySkipWord_LeavesADoorOut_ExactlyWhenTheGraphReadsThatMark()
        {
            var root = TestPackage.Root();
            var path = root == null ? null : Path.Combine(root, "Tests", "Editor", "Fixtures", "lens", "lens.fixture.json");
            Assert.IsTrue(path != null && File.Exists(path), "the vendored lens fixture was not found: " + path);
            var lens = OWJson.ParseObject(File.ReadAllText(path));
            // A node's family and icon are the presentation sidecar's; outside the Editor Resources loads nothing, so the
            // package's own sidecar is read from its text and put back after, as OWGraphTests does.
            string family = null;
            try
            {
                family = OWPresentation.GroupOf("character");
            }
            catch (Exception)
            {
                // No engine behind Resources; read the text below.
            }

            var fromText = family == null;
            if (fromText)
            {
                try
                {
                    OWPresentation.LoadText(File.ReadAllText(Path.Combine(root, "Runtime", "Resources", "ow-presentation.json")));
                }
                catch (Exception)
                {
                    // The colours need the engine's parser; the type table is read before them.
                }
            }

            try
            {
                MarksAgreeWithTheGraph(lens);
            }
            finally
            {
                if (fromText) OWPresentation.Reload();
            }
        }

        private static void MarksAgreeWithTheGraph(JObject lens)
        {
            string DoorId(string word) => "skip-" + word.Replace('_', '-');
            var tools = OWOpeners.ElementMarks.Select(w => new OWTool(DoorId(w), w, "https://x.example", null, OWTool.Listed,
                new OWToolOpen("https://x.example/#/w/{world}", "https://x.example/#/w/{world}/e/{id}", null, new[] { w }))).ToList();
            var all = new OWGraphOptions { Rooms = true, Hidden = true, Proposed = true, MapSpace = true };
            var noMap = new OWGraphOptions { Rooms = true, Hidden = true, Proposed = true, MapSpace = false };

            var n = 0;
            var seen = new HashSet<string>();
            var wrong = new List<string>();
            foreach (var w in ((JObject)lens["worlds"]).Properties().Select(p => (JObject)p.Value))
            {
                var hidden = new HashSet<string>((w["hidden"] as JArray ?? new JArray()).Select(t => (string)t));
                foreach (var raw in ((JArray)w["elements"]).Cast<JObject>())
                {
                    var el = (JObject)raw.DeepClone();
                    if (hidden.Contains((string)el["id"])) el["hidden"] = true;
                    var one = new JArray(el);
                    var full = OWGraph.Read(one, OWLensReader.Owner(), all);
                    var want = new HashSet<string>(full.Nodes.Count == 1 ? full.Nodes[0].Marks : Array.Empty<string>());
                    var lessMap = OWGraph.Read(one, OWLensReader.Owner(), noMap);
                    if (full.Nodes.Count == 1 && lessMap.Nodes.Count == 0 && lessMap.Cut.TryGetValue(OWGraphCut.MapSpace, out var m) && m == 1)
                        want.Add(OWGraphCut.MapSpace);
                    if (full.Nodes.Count == 0 && full.Cut.TryGetValue(OWGraphCut.ReadingAid, out var a) && a == 1)
                        want.Add(OWGraphCut.ReadingAid);
                    seen.UnionWith(want);

                    var address = new JObject { ["form"] = "human", ["world"] = (string)w["id"], ["type"] = ((string)el["type"]).ToLowerInvariant(), ["id"] = (string)el["id"] };
                    var rows = OWOpeners.For(tools, OWOpeners.Element, address, new OWOpenerSurface { Audience = OWOpenerSurface.Member },
                        new OWOpenersOptions { Element = el });
                    foreach (var word in OWOpeners.ElementMarks)
                    {
                        var gone = rows.All(r => r.Id != DoorId(word));
                        if (gone != want.Contains(word))
                            wrong.Add($"{w["name"]} {el["type"]} {el["name"] ?? el["id"]}: {word} {(gone ? "skipped" : "kept")}, the graph {(want.Contains(word) ? "marks it" : "does not")}");
                    }

                    n++;
                }
            }

            Assert.IsEmpty(wrong, string.Join("\n", wrong));
            Assert.GreaterOrEqual(n, 100, $"read {n} elements");
            // Every word met at least once, so no check passes for want of a case.
            CollectionAssert.AreEquivalent(OWOpeners.ElementMarks, seen);
        }

        // -- a row left out, beside the fixture -------------------------------------------------------

        /// <summary>The one row a call leaves out, heard through the handler; the menu holds the site's row alone.</summary>
        private static OWOpenerSkip LeftOut(IReadOnlyList<OWTool> tools, string kind, string type, OWOpenerSurface surface)
        {
            var skips = new List<OWOpenerSkip>();
            var rows = OWOpeners.For(tools, kind, World, type, type == null ? null : Element, surface, new OWOpenersOptions { OnSkip = skips.Add });
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId }, rows.Select(r => r.Id).ToList());
            Assert.AreEqual(1, skips.Count, "one row left out");
            return skips[0];
        }

        private static OWTool Heron() => new OWTool("heron", "Heron", "https://heron.example", null, OWTool.Listed,
            new OWToolOpen("https://heron.example/{world}", null, null));

        /// <summary>
        /// With no handler, a call that leaves rows out says it once, one line naming each (its id, or <c>#index</c>) and
        /// why; a call that leaves nothing out says nothing; with a handler the console hears nothing and the handler
        /// hears each row once, in the list's order, before the call returns.
        /// Kills: a line per row; a line on a clean call; a line beside the handler; a handler heard out of order.
        /// </summary>
        [Test]
        public void ABadRowWithNoHandler_IsOneWarningPerCall_NamingEveryRowLeftOut()
        {
            var lines = new List<string>();
            var before = OWOpeners.Warning;
            OWOpeners.Warning = lines.Add;
            try
            {
                var tools = OWTool.FromJson(JArray.Parse(
                    "[null, {\"id\": \"heron\", \"name\": \"Heron\", \"rung\": \"listed\", \"open\": {\"world\": \"https://heron.example/{world}\", \"element\": null, \"needs\": null}},"
                    + " {\"id\": \"skiff\", \"name\": \"Skiff\", \"rung\": \"listed\", \"open\": {\"world\": \"javascript:x//{world}\", \"element\": null, \"needs\": null}}]"));
                var member = new OWOpenerSurface { Audience = OWOpenerSurface.Member };
                var rows = OWOpeners.For(tools, OWOpeners.World, World, null, null, member);
                CollectionAssert.AreEqual(new[] { OWOpeners.SiteId, "heron" }, rows.Select(r => r.Id).ToList());
                CollectionAssert.AreEqual(new[]
                {
                    "OWOpeners.For: left out tools rows (OWOpenersOptions.OnSkip takes them): "
                    + "#0 (each tools row is an object with an id and a name); skiff (tool skiff: open.world is a javascript: link, which opens no app)",
                }, lines);

                OWOpeners.For(tools, OWOpeners.World, World, null, null, member);
                Assert.AreEqual(2, lines.Count, "one line per call");
                OWOpeners.For(new[] { Heron() }, OWOpeners.World, World, null, null, member);
                Assert.AreEqual(2, lines.Count, "no line for a call that leaves nothing out");

                var heard = new List<OWOpenerSkip>();
                var withHandler = OWOpeners.For(tools, OWOpeners.World, World, null, null, member, new OWOpenersOptions { OnSkip = heard.Add });
                Assert.AreEqual(2, lines.Count, "the console hears nothing beside a handler");
                CollectionAssert.AreEqual(new[] { OWOpeners.SiteId, "heron" }, withHandler.Select(r => r.Id).ToList());
                CollectionAssert.AreEqual(new[] { "#0", "skiff@2" }, heard.Select(s => s.Id == null ? "#" + s.Index : s.Id + "@" + s.Index).ToList());
            }
            finally
            {
                OWOpeners.Warning = before;
            }
        }

        /// <summary>
        /// A served list's row that cannot be read keeps its place, as a row whose <see cref="OWTool.Fault"/> says why
        /// (its id kept when it has a string one); a row read whole has none. A single row read alone is still refused.
        /// A null in a typed list is a row that is not one, left out at its place.
        /// Kills: a reader that drops the row (every later index moves); a reader that throws on it.
        /// </summary>
        [Test]
        public void AServedRowThatCannotBeRead_KeepsItsPlace_AndIsLeftOutAtIt()
        {
            var list = JArray.Parse(
                "[7, {\"id\": \"flint\", \"name\": \"Flint\", \"rung\": \"listed\", \"open\": {\"world\": 7}},"
                + " {\"id\": \"heron\", \"name\": \"Heron\", \"rung\": \"listed\", \"open\": {\"world\": \"https://heron.example/{world}\"}}]");
            var tools = OWTool.FromJson(list);
            Assert.AreEqual(3, tools.Count);
            Assert.IsNull(tools[0].Id);
            Assert.AreEqual("each tools row is an object with an id and a name", tools[0].Fault);
            Assert.AreEqual("flint", tools[1].Id);
            Assert.AreEqual("tool flint: open.world is a link template or null", tools[1].Fault);
            Assert.IsNull(tools[2].Fault);
            var e = Assert.Throws<ArgumentException>(() => OWTool.FromJson((JObject)list[1]));
            StringAssert.Contains("tool flint: open.world is a link template or null", e.Message);

            var skips = new List<OWOpenerSkip>();
            var rows = OWOpeners.For(new[] { tools[0], tools[1], null, tools[2] }, OWOpeners.World, World, null, null,
                new OWOpenerSurface { Audience = OWOpenerSurface.Member }, new OWOpenersOptions { OnSkip = skips.Add });
            CollectionAssert.AreEqual(new[] { OWOpeners.SiteId, "heron" }, rows.Select(r => r.Id).ToList());
            CollectionAssert.AreEqual(new[] { "-@0", "flint@1", "-@2" }, skips.Select(s => (s.Id ?? "-") + "@" + s.Index).ToList());
            Assert.AreEqual("each tools row is an object with an id and a name", skips[2].Reason);
        }

        /// <summary>A null tools list is still the caller's mistake, refused by name: no menu, no skip.</summary>
        [Test]
        public void ANullToolsList_IsStillRefused()
        {
            var e = Assert.Throws<ArgumentNullException>(() => OWOpeners.For(null, OWOpeners.World, World, null, null,
                new OWOpenerSurface { Audience = OWOpenerSurface.Member }, new OWOpenersOptions { OnSkip = _ => Assert.Fail("no skip") }));
            StringAssert.Contains("tools is the tools list's rows", e.Message);
        }

        /// <summary>The baked list leaves out no row: on a world, its public page and an element of three kinds, with and without a handler.</summary>
        [Test]
        public void TheBakedList_LeavesOutNoRow()
        {
            var lines = new List<string>();
            var before = OWOpeners.Warning;
            OWOpeners.Warning = lines.Add;
            try
            {
                var skips = new List<OWOpenerSkip>();
                var options = new OWOpenersOptions { OnSkip = skips.Add };
                OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = true }, options);
                OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, new OWOpenerSurface { Audience = OWOpenerSurface.Public }, options);
                foreach (var type in new[] { "character", "location", "map" })
                    OWOpeners.For(OWTools.All, OWOpeners.Element, World, type, Element, new OWOpenerSurface { Audience = OWOpenerSurface.Member }, options);
                OWOpeners.For(OWTools.All, OWOpeners.World, World, null, null, new OWOpenerSurface { Audience = OWOpenerSurface.Member });
                Assert.IsEmpty(skips.Select(s => s.Reason));
                Assert.IsEmpty(lines);
            }
            finally
            {
                OWOpeners.Warning = before;
            }
        }
    }
}
