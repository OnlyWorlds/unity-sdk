using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// <see cref="OWCalendar"/> and <see cref="OWCalendarLens"/> against the TypeScript SDK's own answers:
    /// <c>Fixtures/calendar/calendar_parity.json</c>, vendored byte for byte from the Godot SDK (commit <c>6eb0d08</c>,
    /// <c>tests/data/calendar_parity.json</c>), which made it with <c>codegen/generate_calendar_parity.mjs</c> from the built
    /// code of <c>@onlyworlds/sdk</c> 4.281.0 at commit <c>202b941</c>. It holds, for every calendar the profile fixture
    /// reads as one (named by case, so its value is read from <c>calendar.fixture.json</c> beside it) and for sixteen
    /// calendars written for the traps: year and mid labels, month starts, the year length, durations (a fraction carries
    /// its IEEE 754 bits), era years and about 45,000 parses; then 292 validations and 784 resolutions.
    /// </summary>
    /// <remarks>
    /// Every record is replayed. Where Unity answers otherwise on purpose, a <see cref="Known"/> entry names the
    /// difference and why, selects its records by their input, and records how many it selects; the replay asserts each
    /// of them still differs. The day Unity is changed to agree, that entry goes red and comes out. A record no Unity
    /// call can take (an options object, a number for an id) is a <see cref="Known"/> entry too, marked
    /// <see cref="Known.NoCall"/>, counted and never silently skipped. What the vectors cannot carry (npm has no answer
    /// to record) is pinned by hand at the end.
    /// </remarks>
    public class OWCalendarParityTests
    {
        /// <summary>The vectors' sha256 at godot-sdk 6eb0d08.</summary>
        private const string VectorsSha256 = "bb9a2fb8a5f8149e5936117674a34c6daacf00c4f344aad9d1b42ffcd3d46edd";

        /// <summary>
        /// The profile fixture the vectors were made from: the calendar.fixture.json vendored beside them (dist.174's, 125
        /// calendars). When the fixture moves, the vectors are made again.
        /// </summary>
        private const string FixtureSha256 = "6a66b0db6b19234836c657a81e242b2eb27254a5c096e3381904d325bb55f825";

        // ---- the documents ----

        private static JObject _vectors;
        private static Dictionary<string, JToken> _cases;

        private static string PathOf(string file)
        {
            var root = TestPackage.Root();
            Assert.IsNotNull(root, "the package's own path is how the vectors are found");
            var path = Path.Combine(root, "Tests", "Editor", "Fixtures", "calendar", file);
            Assert.IsTrue(File.Exists(path), path);
            return path;
        }

        private static JToken ReadJson(string text)
        {
            using (var reader = OWJson.Reader(text))
            {
                reader.DateParseHandling = DateParseHandling.None;
                return JToken.ReadFrom(reader);
            }
        }

        private static JObject Vectors => _vectors ?? (_vectors = (JObject)ReadJson(File.ReadAllText(PathOf("calendar_parity.json"))));

        /// <summary>The profile fixture's values, by case name.</summary>
        private static Dictionary<string, JToken> Cases
        {
            get
            {
                if (_cases != null) return _cases;
                var fixture = (JObject)ReadJson(File.ReadAllText(PathOf("calendar.fixture.json")));
                return _cases = fixture["cases"].Cast<JObject>().ToDictionary(c => (string)c["name"], c => c["value"]);
            }
        }

        private static string NameOf(JObject record) => (string)(record["case"] ?? record["name"]);

        private static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }

        // ---- the replay ----

        /// <summary>One answer npm gave, and the Unity call that should give it.</summary>
        private sealed class Record
        {
            public string Calendar;
            public string Call;
            public JToken Want;
            public Func<JToken> Unity;
            /// <summary>The record's own input, for a <see cref="Known"/> to select on.</summary>
            public JToken Input;
        }

        /// <summary>A difference kept on purpose, or a record no Unity call takes.</summary>
        private sealed class Known
        {
            public string Name;
            public string Why;
            public int Count;
            public bool NoCall;
            public Func<Record, bool> Selects;
            /// <summary>Unity's answer where npm's is rounded, worked exactly: checked on every record it selects.</summary>
            public Func<Record, JToken> Exact;
        }

        private static JToken Answer(Func<JToken> unity)
        {
            try { return unity(); }
            catch (Exception e) { return new JObject { ["unity threw"] = e.GetType().Name + ": " + e.Message }; }
        }

        private static bool Threw(JToken t) => t is JObject o && o["unity threw"] != null;

        private static string Show(JToken t) => t == null ? "undefined" : t.ToString(Formatting.None);

        private static void Replay(string what, IEnumerable<Record> records, int total, params Known[] known)
        {
            var problems = new List<string>();
            var hits = known.ToDictionary(k => k.Name, k => 0);
            int n = 0;
            foreach (var r in records)
            {
                n++;
                var k = known.FirstOrDefault(x => x.Selects(r));
                if (k != null) hits[k.Name]++;
                if (k != null && k.NoCall) continue;
                var got = Answer(r.Unity);
                var where = r.Calendar + ": " + r.Call;
                if (Threw(got)) problems.Add(where + " threw (" + got["unity threw"] + "); npm " + Show(r.Want));
                else if (k == null && !JToken.DeepEquals(got, r.Want))
                    problems.Add(where + ": npm " + Show(r.Want) + ", Unity " + Show(got));
                else if (k != null && JToken.DeepEquals(got, r.Want))
                    problems.Add(where + ": the known difference '" + k.Name + "' no longer differs (both " + Show(got) + "); drop it");
                else if (k?.Exact != null && !JToken.DeepEquals(got, k.Exact(r)))
                    problems.Add(where + ": '" + k.Name + "' wants the exact " + Show(k.Exact(r)) + ", Unity " + Show(got));
            }
            foreach (var k in known)
            {
                if (hits[k.Name] != k.Count)
                    problems.Add("the known difference '" + k.Name + "' selects " + hits[k.Name] + " records, recorded " + k.Count
                        + " (" + k.Why + ")");
            }
            Assert.AreEqual(total, n, what + ": the records in the vectors");
            if (problems.Count > 0)
                Assert.Fail(what + ": " + problems.Count + " problems\n" + string.Join("\n", problems.Take(60)));
        }

        /// <summary>Every calendar record of one kind, with the calendar read through Unity's own reader.</summary>
        private static IEnumerable<(string Name, CalendarConfig Cfg, JArray Row)> Rows(string key)
        {
            foreach (JObject c in Vectors["calendars"])
            {
                var name = NameOf(c);
                var cfg = OWCalendarLens.ReadCalendarValue(c["value"] ?? Cases[name]);
                Assert.IsNotNull(cfg, name + ": npm reads a calendar here, and so must Unity");
                foreach (JArray row in c[key]) yield return (name, cfg, row);
            }
        }

        private static bool On(Record r, params string[] calendars) => calendars.Contains(r.Calendar);

        // ---- the file ----

        [Test]
        public void TheVectors_AreTheGodotSdksBytes_MadeFromTheVendoredFixture()
        {
            Assert.AreEqual(VectorsSha256, Sha256(PathOf("calendar_parity.json")),
                "the vendored vectors are not godot-sdk 6eb0d08's: re-vendor them byte for byte (a checkout's line endings change the bytes)");
            Assert.AreEqual("@onlyworlds/sdk", (string)Vectors["npm"]["package"]);
            Assert.AreEqual("4.281.0", (string)Vectors["npm"]["version"]);
            Assert.AreEqual("202b941", (string)Vectors["npm"]["commit"]);
            Assert.AreEqual(FixtureSha256, (string)Vectors["fixture_sha256"], "the vectors were made from another profile fixture");
            Assert.AreEqual(FixtureSha256, Sha256(PathOf("calendar.fixture.json")), "the vendored fixture is not the one the vectors were made from");
            Assert.AreEqual(125, Vectors["calendars"].Count(c => c["case"] != null), "every calendar of the fixture");
            Assert.AreEqual(141, Vectors["calendars"].Count());
        }

        [Test]
        public void TheVectors_NameOnlyCasesTheVendoredFixtureHolds()
        {
            // A case the vectors name and the fixture lacks would fail as a missing key in one replay, or not at all.
            var missing = Vectors["calendars"].Concat(Vectors["validate"]).Cast<JObject>()
                .Where(r => r["case"] != null && !Cases.ContainsKey((string)r["case"]))
                .Select(r => (string)r["case"]).ToList();
            CollectionAssert.IsEmpty(missing, "the vectors' case names, each in the vendored fixture");
        }

        // ---- labels, month starts, year length, era years ----

        private static IEnumerable<Record> LabelRecords(int column, string call, Func<CalendarConfig, long, string> unity) =>
            Rows("labels").Select(x => new Record
            {
                Calendar = x.Name, Call = call + "(" + x.Row[0] + ")", Want = x.Row[column], Input = x.Row[0],
                Unity = () => unity(x.Cfg, (long)x.Row[0]),
            });

        [Test]
        public void FormatYearLabel_AnswersAsNpm()
        {
            Replay("formatYearLabel", LabelRecords(1, "FormatYearLabel", OWCalendar.FormatYearLabel), 12973);
        }

        [Test]
        public void FormatMidLabel_AnswersAsNpm()
        {
            Replay("formatMidLabel", LabelRecords(2, "FormatMidLabel", OWCalendar.FormatMidLabel), 12973);
        }

        // ---- the known differences past 2^53 (gaming decision 139) ----
        // npm counts in doubles, so past ±(2^53 - 1) its number is rounded where Unity's is exact (the vectors' row 2),
        // and past ±(2^63 - 1) Unity has no answer (an empty month list, a parse error) where npm still rounds one
        // (row 3). Each is named by calendar and record kind, and each record is checked against its exact answer,
        // worked here, so nothing else hides behind them.

        private const long B = 9007199254740991L;      // 2^53 - 1: the year of year-length-at-the-safe-integers-line
        private const long BOpens = 4503599627370497L; // where month B opens in that year: A's 2^52 days, then Yule
        private const string Wide = "year-length-at-the-safe-integers-line";
        private const string LongEra = "era-starting-at-the-line-a-date-whose-year-in-the-era-is-past-it-is-a-plain-number";

        /// <summary>The year-length calendar's parse inputs npm answers rounded, each with its exact step. ("Yule 4" is
        /// 40532396646334460, whose shortest decimal npm writes exactly, so it agrees.)</summary>
        private static readonly Dictionary<string, long> WideParses = new Dictionary<string, long>
        {
            ["Year 5"] = 5 * B, ["YEAR 5"] = 5 * B,
            ["A 3 7"] = 7 * B + 2, ["3 A 7"] = 7 * B + 2, ["A 99 7"] = 7 * B + 98,
            ["  a   2 ,  5 "] = 5 * B + 1, ["A, 12, 5"] = 5 * B + 11,
            ["B 3 7"] = 7 * B + BOpens + 2, ["3 B 7"] = 7 * B + BOpens + 2, ["B 99 7"] = 7 * B + BOpens + 98,
            ["  b   2 ,  5 "] = 5 * B + BOpens + 1, ["B, 12, 5"] = 5 * B + BOpens + 11,
            ["Yule 1"] = B + BOpens - 1, ["YULE 8"] = 8 * B + BOpens - 1,
        };

        [Test]
        public void MonthStartSteps_AnswerAsNpm()
        {
            Replay("monthStartSteps", Rows("month_starts").Select(x => new Record
            {
                Calendar = x.Name, Call = "MonthStartSteps(" + x.Row[0] + ")", Input = x.Row[0], Want = x.Row[1],
                Unity = () => new JArray(OWCalendar.MonthStartSteps(x.Cfg, (long)x.Row[0]).Select(m => new JArray(m.Month, m.Name, m.Step))),
            }), 2820, new Known
            {
                Name = "month-starts-past-2^53", Count = 17,
                Why = "npm's month starts on the year of 2^53 - 1 steps are rounded doubles; Unity's are exact, and none for a year "
                    + "a month of which opens past a long (1372, 2000)",
                Selects = r => r.Calendar == Wide && Math.Abs((long)r.Input) >= 2,
                Exact = r =>
                {
                    long y = (long)r.Input;
                    if (y > 1023 || y < -1024) return new JArray();
                    return new JArray(new JArray(1, "A", y * B), new JArray(2, "B", y * B + BOpens));
                },
            });
        }

        [Test]
        public void ApproxYearLength_AnswersAsNpm()
        {
            var records = Vectors["calendars"].Cast<JObject>().Select(c =>
            {
                var cfg = OWCalendarLens.ReadCalendarValue(c["value"] ?? Cases[NameOf(c)]);
                return new Record
                {
                    Calendar = NameOf(c), Call = "ApproxYearLength()", Want = c["approx_year_length"],
                    Unity = () => OWCalendar.ApproxYearLength(cfg) is long l ? new JValue(l) : JValue.CreateNull(),
                };
            });
            Replay("approxYearLength", records, 141);
        }

        [Test]
        public void AbsYearForEraYear_AnswersAsNpm()
        {
            Replay("absYearForEraYear", Rows("era_years").Select(x => new Record
            {
                Calendar = x.Name, Call = "AbsYearForEraYear(era " + x.Row[0] + ", " + x.Row[1] + ")", Input = x.Row, Want = x.Row[2],
                Unity = () => OWCalendar.AbsYearForEraYear(x.Cfg, x.Cfg.Eras[(int)x.Row[0]], (long)x.Row[1]),
            }), 3020, new Known
            {
                Name = "era-years-past-2^53", Count = 1,
                Why = "Long starts at year -(2^53 - 1); its year -1 is -(2^53 + 1), which npm rounds to -2^53",
                Selects = r => r.Calendar == LongEra && (long)r.Input[1] < 0,
                Exact = r => -B + (long)r.Input[1] - 1,
            });
        }

        // ---- durations ----

        /// <summary>The span a duration row was read at: its exact bits for a fraction.</summary>
        private static double SpanOf(JArray row) =>
            row.Count > 2 ? BitConverter.Int64BitsToDouble(Convert.ToInt64((string)row[2], 16)) : (double)row[0];

        [Test]
        public void FormatDuration_AnswersAsNpm()
        {
            Replay("formatDuration", Rows("durations").Select(x => new Record
            {
                Calendar = x.Name, Call = "FormatDuration(" + OWJsNumber.Format(SpanOf(x.Row)) + ")", Input = x.Row, Want = x.Row[1],
                Unity = () => OWCalendar.FormatDuration(x.Cfg, SpanOf(x.Row)),
            }), 6574);
        }

        [Test]
        public void FormatDuration_OfAWholeSpan_AnswersAsNpmThroughTheLongOverloadToo()
        {
            var whole = Rows("durations").Where(x => x.Row.Count == 2).ToList();
            Replay("formatDuration(long)", whole.Select(x => new Record
            {
                Calendar = x.Name, Call = "FormatDuration((long)" + x.Row[0] + ")", Input = x.Row, Want = x.Row[1],
                Unity = () => OWCalendar.FormatDuration(x.Cfg, (long)x.Row[0]),
            }), whole.Count);
            Assert.AreEqual(4532, whole.Count, "the whole spans (the other 2042 are fractions)");
        }

        // ---- parse ----

        [Test]
        public void ParseDate_AnswersAsNpm()
        {
            Replay("parseDate", Rows("parse").Select(x => new Record
            {
                Calendar = x.Name,
                Call = "ParseDate(" + JsonConvert.ToString((string)x.Row[0]) + ", now " + Show(x.Row[1]) + ")",
                Input = x.Row, Want = x.Row[2],
                Unity = () =>
                {
                    var r = OWCalendar.ParseDate(x.Cfg, (string)x.Row[0], x.Row[1].Type == JTokenType.Null ? (long?)null : (long)x.Row[1]);
                    return r.IsError ? new JObject { ["error"] = r.Error } : new JObject { ["step"] = r.Step };
                },
            }), 44784, new Known
            {
                Name = "parses-past-2^53", Count = 42,
                Why = "npm's steps on the year of 2^53 - 1 steps are rounded doubles; Unity's are exact",
                Selects = r => r.Calendar == Wide && WideParses.ContainsKey((string)r.Input[0]),
                Exact = r => new JObject { ["step"] = WideParses[(string)r.Input[0]] },
            });
        }

        // ---- validate ----

        /// <summary>
        /// Unity's answer where npm's <c>validateCalendarConfig</c> throws (a TypeError: a list it loops over is not
        /// iterable, or a key read on null). The Godot SDK answers the same.
        /// </summary>
        private static readonly Dictionary<string, string[]> ValidateWhereNpmThrows = new Dictionary<string, string[]>
        {
            ["refuse-eras-not-list"] = new[] { "eras must be a list" },
            ["refuse-eras-falsy"] = new[] { "eras must be a list" },
            ["refuse-eras-false"] = new[] { "eras must be a list" },
            ["refuse-intercalary-not-list"] = new[] { "intercalary must be a list" },
            ["null"] = new[] { "Unsupported calendar version: undefined", "Grain is required" },
            ["eras-an-object"] = new[] { "eras must be a list" },
            ["eras-a-number"] = new[] { "eras must be a list" },
            ["eras-true"] = new[] { "eras must be a list" },
            ["eras-entry-null"] = new[] { "Every era needs a name", "Era \"undefined\": start must be a number" },
            ["festival-an-object"] = new[] { "intercalary must be a list" },
            ["festival-entry-null"] = new[] { "Festival day \"undefined\": pick the month it follows" },
            ["festival-a-number"] = new[] { "intercalary must be a list" },
        };

        /// <summary>A validate row's value as npm read it: a fixture case's string value JSON-parsed first, as the
        /// generator did (a text JSON.parse refuses has no row).</summary>
        private static JToken ValueOf(JObject row)
        {
            if (row["name"] != null) return row["value"];
            var value = Cases[(string)row["case"]];
            return value.Type == JTokenType.String ? ReadJson((string)value) : value;
        }

        private static IEnumerable<Record> ValidateRecords(Func<JToken, Func<JToken>> unity) =>
            Vectors["validate"].Cast<JObject>().Select(row =>
            {
                var name = NameOf(row);
                var want = row["answer"];
                if (want is JObject thrown)
                {
                    Assert.IsTrue(ValidateWhereNpmThrows.ContainsKey(name), name + ": npm throws (" + thrown["throws"] + "); Unity's answer is not listed");
                    want = new JArray(ValidateWhereNpmThrows[name]);
                }
                var value = ValueOf(row);
                return new Record { Calendar = name, Call = "validate", Input = value, Want = want, Unity = unity(value) };
            });

        [Test]
        public void ValidateValue_AnswersAsNpm()
        {
            Assert.AreEqual(ValidateWhereNpmThrows.Count, Vectors["validate"].Count(r => r["answer"] is JObject), "every listed answer is a row where npm throws");
            Replay("ValidateValue", ValidateRecords(value => () => new JArray(OWCalendar.ValidateValue(value))), 292);
        }

        [Test]
        public void Validate_OfWhatTheReaderTakes_AnswersAsNpm()
        {
            // The typed Validate sees only what ReadConfig reads, so its rows are the values the reader takes.
            var taken = ValidateRecords(value => () => new JArray(OWCalendar.Validate(OWCalendar.ReadConfig(value))))
                .Where(r => OWCalendar.ReadConfig(r.Input) != null).ToList();
            Replay("Validate(CalendarConfig)", taken, 141, new Known
            {
                Name = "version-1-leap-keys",
                Why = "version 1 reads except and offset as unknown keys (the profile), so the typed reader drops them and the "
                    + "typed Validate cannot name them; ValidateValue reads the value itself and does",
                Count = 5,
                Selects = r => (long?)OWCalendarJs.Get(r.Input, "version") is long v && v == 1
                    && OWCalendarJs.Items(OWCalendarJs.Get(r.Input, "intercalary"))?.Any(ic =>
                        !OWCalendarJs.Nullish(OWCalendarJs.Get(ic, "except")) || !OWCalendarJs.Nullish(OWCalendarJs.Get(ic, "offset"))) == true,
            });
        }

        // ---- resolve ----

        /// <summary>JavaScript's truthiness of an option's value.</summary>
        private static bool Truthy(JToken t) => OWCalendarJs.Truthy(t);

        [Test]
        public void ResolveLens_AnswersAsNpm()
        {
            var sets = (JObject)Vectors["element_sets"];
            var records = Vectors["resolve"].Cast<JObject>().Select(row =>
            {
                var elements = ((JArray)sets[(string)row["set"]]).Cast<JObject>().ToList();
                var active = row["active"];
                var options = row["options"] as JObject;
                bool fallback = Truthy(options?["fallbackToOnly"]);
                return new Record
                {
                    Calendar = (string)row["set"],
                    Call = "resolve(active " + Show(active) + ", options " + Show(options) + ")",
                    Input = row, Want = row["answer"],
                    Unity = () =>
                    {
                        // npm 5.0's names, replayed; the old names (deprecated since 0.58.0) must answer the same.
                        var c = active == null ? OWCalendarLens.ResolveCalendarNeverChosen(elements, fallback) : OWCalendarLens.ResolveCalendar(elements, (string)active);
#pragma warning disable CS0618
                        var old = active == null ? OWCalendarLens.ResolveLensNeverChosen(elements, fallback) : OWCalendarLens.ResolveLens(elements, (string)active);
#pragma warning restore CS0618
                        if (old?.Id != c?.Id || old?.Name != c?.Name) return new JValue("the old names answer otherwise: " + (old?.Id ?? "null"));
                        return c == null ? JValue.CreateNull() : new JObject { ["id"] = c.Id, ["name"] = c.Name };
                    },
                };
            });
            Replay("resolveCalendar", records, 784,
                new Known
                {
                    Name = "no-options-object", NoCall = true, Count = 196,
                    Why = "Unity takes fallbackToOnly as a bool parameter, so a misspelt option is a compile error, never a runtime "
                        + "refusal; npm's TypeError on an unknown key has no Unity call to replay",
                    Selects = r => r.Input["options"] is JObject o && o.Properties().Any(p => p.Name != "fallbackToOnly"),
                },
                new Known
                {
                    Name = "a-number-for-an-id", NoCall = true, Count = 84,
                    Why = "ResolveLens takes the chosen id as a string; npm's number id (5, 0) has no Unity call to replay",
                    Selects = r => r.Input["active"] is JValue v && v.Type == JTokenType.Integer,
                },
                new Known
                {
                    Name = "an-id-is-text", Count = 2,
                    Why = "WorldCalendar.Id is a string, so an element whose id is the number 5 reads as \"5\" where npm hands the "
                        + "number back",
                    Selects = r => r.Want is JObject o && o["id"]?.Type == JTokenType.Integer,
                });
        }

        // ---- what the vectors cannot carry ----

        [Test]
        public void YearBase_IsZeroOrOne_AsNpmReadsIt()
        {
            // year_base is 0 or 1 (the profile, schema-dist v0.34.0-dist.109, with its fixture case refuse-year-base-five).
            // npm and the Godot SDK refuse any other whole number, so npm has no vector to record; this pins the same
            // reading by hand, beside the fixture's own case.
            string Era(string yb) => "{\"version\":1,\"grain\":\"year\",\"eras\":[{\"name\":\"Age\",\"start\":0,\"year_base\":" + yb + "}]}";
            Assert.IsNull(OWCalendarLens.ReadCalendarValue(JObject.Parse(Era("5"))), "year_base 5 is no calendar: bare numbers");
            Assert.IsNull(OWCalendarLens.ReadCalendarValue(JObject.Parse(Era("-1"))), "year_base -1 is no calendar");
            Assert.IsNull(OWCalendarLens.ReadCalendarValue(JObject.Parse(Era("2"))), "year_base 2 is no calendar");
            Assert.AreEqual("0 Age", OWCalendar.FormatYearLabel(OWCalendarLens.ReadCalendarValue(JObject.Parse(Era("0"))), 0));
            Assert.AreEqual("1 Age", OWCalendar.FormatYearLabel(OWCalendarLens.ReadCalendarValue(JObject.Parse(Era("1"))), 0));
        }

        [Test]
        public void KnownDifference_ParseDate_ABareNumberPastJavaScriptsIsExact()
        {
            // npm's parseInt reads into a double: "9007199254740993" is step 9007199254740992 there. A step is a long here.
            var cfg = OWCalendarLens.ReadCalendarValue(JObject.Parse("{\"version\":1,\"grain\":\"day\"}"));
            Assert.AreEqual(9007199254740993L, OWCalendar.ParseDate(cfg, "9007199254740993").Step);
            Assert.AreEqual("unrecognized: \"9223372036854775808\"", OWCalendar.ParseDate(cfg, "9223372036854775808").Error,
                "past a long there is no step (npm: 9223372036854775808 as a double)");
        }

        [Test]
        public void KnownDifference_ParseDate_FinalSigma()
        {
            // JavaScript lowers a final capital sigma to final sigma (it reads the next character); ToLowerInvariant lowers
            // every capital sigma to σ. npm answers "σασ 5" unrecognized and "5 σας" step 4 (Node 22, sdk 3cd810b).
            var cfg = OWCalendarLens.ReadCalendarValue(JObject.Parse("{\"version\":1,\"grain\":\"year\",\"eras\":[{\"name\":\"ΣΑΣ\",\"start\":0}]}"));
            Assert.AreEqual(4, OWCalendar.ParseDate(cfg, "σασ 5").Step);
            Assert.AreEqual("unrecognized: \"σας\"", OWCalendar.ParseDate(cfg, "5 σας").Error);
            Assert.AreEqual(4, OWCalendar.ParseDate(cfg, "ΣΑΣ 5").Step, "the name as written reads in both");
        }

        [Test]
        public void FormatDuration_AStepNameNotAString_ReadsAsAbsent_AndAWholeCountIsExact()
        {
            // npm 4.212.1's vectors (sdk 0ac4694): a step_name of the wrong kind reads as absent, the duration worded in
            // the grain, and a whole count is shown as it is (n * 100 is not exact past 2^53 / 100).
            CalendarConfig Day(string stepName) =>
                OWCalendarLens.ReadCalendarValue(JObject.Parse("{\"version\":2,\"grain\":\"day\"" + stepName + "}"));
            Assert.AreEqual("3 days", OWCalendar.FormatDuration(Day(",\"step_name\":5"), 3L));
            Assert.AreEqual("3 days", OWCalendar.FormatDuration(Day(",\"step_name\":5"), 3.0));
            Assert.AreEqual("1 day", OWCalendar.FormatDuration(Day(",\"step_name\":null"), 1.0));
            Assert.AreEqual("2 days", OWCalendar.FormatDuration(Day(",\"step_name\":[\"sol\"]"), 2.0));
            Assert.AreEqual("9007199254740990 days", OWCalendar.FormatDuration(Day(""), 9007199254740990.0));
            Assert.AreEqual("9007199254740991 days", OWCalendar.FormatDuration(Day(""), 9007199254740991.0));
            Assert.AreEqual("9007199254740990 days", OWCalendar.FormatDuration(Day(""), 9007199254740990L));
            Assert.AreEqual("0.33 days", OWCalendar.FormatDuration(Day(""), 0.333));
            Assert.AreEqual("2.5 days", OWCalendar.FormatDuration(Day(",\"step_name\":5"), 2.5));
        }

        [Test]
        public void KnownDifference_Validate_OfNoConfig()
        {
            // npm throws on null; the typed Validate answers as it always has, ValidateValue as the Godot SDK does.
            CollectionAssert.AreEqual(new[] { "Grain is required" }, OWCalendar.Validate((CalendarConfig)null));
            CollectionAssert.AreEqual(new[] { "Unsupported calendar version: undefined", "Grain is required" },
                OWCalendar.ValidateValue(JValue.CreateNull()));
        }

        // ---- the fixes, by hand ----

        [Test]
        public void FormatDuration_ManyYears_PrintsTheNumberAsJavaScriptDoes()
        {
            // 4.5e15 years printed as "4.5E+15" before; JavaScript writes whole numbers below 1e21 in full.
            var cfg = OWCalendarLens.ReadCalendarValue(JObject.Parse("{\"version\":1,\"grain\":\"season\",\"bundles\":{\"year\":{\"steps\":2}}}"));
            Assert.AreEqual("4500000000000000 years", OWCalendar.FormatDuration(cfg, 9000000000000000L));
            Assert.AreEqual("1e+21 years", OWCalendar.FormatDuration(cfg, 2e21));
        }

        [Test]
        public void Validate_GrainOfWhiteSpaceAlone_IsNoGrain()
        {
            // The profile's grain: a string with something left after the White_Space trim. A hand-built config could pass "   ".
            var cfg = new CalendarConfig { Version = 1, Grain = "   " };
            CollectionAssert.AreEqual(new[] { "Grain is required" }, OWCalendar.Validate(cfg));
            CollectionAssert.AreEqual(OWCalendar.ValidateValue(JObject.Parse("{\"version\":1,\"grain\":\"   \"}")), OWCalendar.Validate(cfg));
        }

        [Test]
        public void Validate_ADirectionNeitherUpNorDown_IsCheckedAsUp()
        {
            // npm 4.256.4 checks an era's end as up for every direction but "down"; "Up" is up there, as in the reading.
            var cfg = new CalendarConfig { Version = 1, Grain = "year" };
            cfg.Eras.Add(new CalendarEra { Name = "S", Start = 10, End = 5, Direction = "Up" });
            CollectionAssert.AreEqual(new[] { "Era \"S\": end must be after start" }, OWCalendar.Validate(cfg));
        }
    }
}
