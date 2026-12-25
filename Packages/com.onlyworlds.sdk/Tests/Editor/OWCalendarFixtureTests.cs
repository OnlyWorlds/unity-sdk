using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The <c>atlas_calendar</c> profile's conformance fixture (schema-dist <c>profiles/calendar.fixture.json</c>, tag
    /// <c>v0.34.1-dist.165</c>, the profile's version 2: 221 cases, 96 of them refusals; serial 89 added 11 written from its
    /// rulings and turned <c>intercalary-after-month-out-of-range</c> into a refusal, serial 90 one refusal, an intercalary entry on a calendar with no months, serial 109 one, a <c>year_base</c> other than 0 or 1, serial 131 one calendar, <c>except</c> on a leap day that is not the year's last, and serial 146 one calendar, serial 149 a hundred for the size bounds, the year's length and dates past the exact range, serial 164 seventeen calendars holding an era's <c>abbrev</c>, <c>direction</c> or <c>restart</c> or a <c>step_name</c> of the wrong kind, serial 165 thirteen for a line closing up around an empty token, an open era's end in order of <c>start</c> and the step on an era's <c>end</c>), vendored byte for byte. It is
    /// generated from the TypeScript SDK's kernel (4.76.0) against the profile page: every reader refuses the same values and reads the same words, or one tool
    /// shows a calendar where another shows numbers. When the dist moves it, re-vendor and update the hash below.
    /// </summary>
    public class OWCalendarFixtureTests
    {
        /// <summary>The fixture's sha256 as dist.174's MANIFEST.json records it.</summary>
        private const string DistSha256 = "6a66b0db6b19234836c657a81e242b2eb27254a5c096e3381904d325bb55f825";

        private static string FixturePath
        {
            get
            {
                var root = TestPackage.Root();
                Assert.IsNotNull(root, "the package's own path is how the fixture is found");
                var path = Path.Combine(root, "Tests", "Editor", "Fixtures", "calendar", "calendar.fixture.json");
                Assert.IsTrue(File.Exists(path), path);
                return path;
            }
        }

        [Test]
        public void TheFixture_IsTheDistsBytes()
        {
            using var sha = SHA256.Create();
            var hash = System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(FixturePath))).Replace("-", "").ToLowerInvariant();
            Assert.AreEqual(DistSha256, hash,
                "the vendored fixture is not dist.174's: re-vendor it from schema-dist (a checkout's line endings change the bytes)");
        }

        [Test]
        public void EveryCase_ReadsAsTheProfileSays()
        {
            var fixture = JObject.Parse(File.ReadAllText(FixturePath));
            var misses = new List<string>();
            int refusals = 0, calendars = 0, steps = 0, founds = 0, speaking = 0;
            foreach (JObject c in fixture["cases"])
            {
                var name = (string)c["name"];
                CalendarConfig cfg;
                try { cfg = OWCalendarLens.ReadCalendarValue(c["value"]); }
                catch (System.Exception e) { misses.Add($"{name}: threw {e.GetType().Name} (a reader refuses, never throws)"); continue; }

                if (!(bool)c["valid"])
                {
                    refusals++;
                    if (cfg != null) misses.Add($"{name}: read as a calendar, the profile refuses it ({c["why"]})");
                    continue;
                }
                calendars++;
                if (cfg == null) { misses.Add($"{name}: refused, the profile reads it ({c["why"]})"); continue; }

                foreach (JObject s in c["steps"])
                {
                    steps++;
                    var step = (long)s["step"];
                    var words = OWCalendar.FormatStep(cfg, step);
                    if (words != (string)s["words"]) misses.Add($"{name} @{step}: '{words}', the profile reads '{s["words"]}'");

                    var b = OWCalendar.BreakdownStep(cfg, step);
                    var want = (JObject)s["breakdown"];
                    void Field(string key, object got)
                    {
                        var w = want[key] == null || want[key].Type == JTokenType.Null ? null : want[key].ToString();
                        if (w != got?.ToString()) misses.Add($"{name} @{step}: {key} {got ?? "null"}, the profile reads {w ?? "null"}");
                    }
                    Field("absYear", b.AbsYear);
                    Field("year", b.Year);
                    Field("era", b.Era?.Name);
                    Field("month", b.Month);
                    Field("monthName", b.MonthName);
                    Field("day", b.Day);
                    Field("intercalary", b.Intercalary);
                    Field("weekday", b.Weekday);
                }

                // A case that carries a world: the calendars are found by the field being present, never by type.
                if (c["elements"] is JArray elements)
                {
                    founds++;
                    var found = string.Join(", ", OWCalendarLens.WorldCalendars(elements.Cast<JObject>()).Select(w => w.Id));
                    var wantFound = string.Join(", ", c["found"].Select(t => (string)t));
                    if (found != wantFound) misses.Add($"{name}: found [{found}], the profile finds [{wantFound}]");

                    // A case that carries the World's keys: which calendar speaks (null: none does).
                    if (c["world"] is JObject world)
                    {
                        speaking++;
                        var spoken = OWCalendarLens.SpeakingCalendar(world, elements.Cast<JObject>())?.Id ?? "none";
                        var wantSpeaks = c["speaks"]?.Type == JTokenType.String ? (string)c["speaks"] : "none";
                        if (spoken != wantSpeaks) misses.Add($"{name}: {spoken} speaks, the profile's {wantSpeaks}");
                    }
                }
            }

            // The cases' answers first, so a fixture that moved still shows which case parts.
            Assert.IsEmpty(misses, $"{refusals} refusals, {calendars} calendars, {steps} steps, {speaking} worlds:\n" + string.Join("\n", misses));
            Assert.AreEqual(221, refusals + calendars, "the dist.165 fixture holds 221 cases");
            Assert.AreEqual(96, refusals, "the dist.165 fixture holds 96 refusals");
            // The steps counted too, as the TypeScript SDK's fixture test does since 4.76.1: a dropped step reads green
            // under a case count alone.
            Assert.AreEqual(464, steps, "the dist.165 fixture's calendars read 464 steps");
            Assert.AreEqual(13, founds, "the dist.165 fixture holds 13 cases with a world's elements");
            Assert.AreEqual(12, speaking, "the dist.165 fixture holds 12 cases with the World's keys");
        }

        [Test]
        public void EveryWorldNowCase_ReadsAsTheProfileSays()
        {
            var cases = (JArray)JObject.Parse(File.ReadAllText(FixturePath))["world_now_cases"];
            var misses = new List<string>();
            foreach (JObject c in cases)
            {
                var want = c["now"].Type == JTokenType.Null ? (long?)null : (long)c["now"];
                var got = OWCalendarLens.WorldNow((JObject)c["world"]);
                if (got != want) misses.Add($"{c["name"]}: {got?.ToString() ?? "no now"}, the profile's {want?.ToString() ?? "no now"}");
            }
            Assert.IsEmpty(misses, string.Join("\n", misses));
            Assert.AreEqual(16, cases.Count, "the dist.174 fixture holds 16 cases of a world's now");
            Assert.IsNull(OWCalendarLens.WorldNow(null), "no world says no now");
        }
    }
}
