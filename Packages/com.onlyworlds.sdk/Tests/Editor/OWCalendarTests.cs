using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The calendar kernel's contract tests, ported one for one from @onlyworlds/sdk 4.23.0
    /// test/calendar-kernel.test.mjs (48 tests, same inputs, same expected outputs), plus a real world's calendar
    /// (Moppetopia's Treaty Reckoning).
    /// Fixtures: Kirrowmoss (irregular months, 3 eras incl. closed, free 6-day week), Vessach (year-grain, era
    /// gap), Dune B.G./A.G. (down-era astride 0), Harptos (intercalary festivals + Shieldmeet leap + nested
    /// tendays), Shire (the weekday lock via per-day in_week).
    /// </summary>
    public class OWCalendarTests
    {
        // ---- Fixtures (JSON, read through the defensive reader as a consumer would) ----

        const string KirrowmossJson = @"{
            version: 1, grain: 'day',
            eras: [
                { name: 'Kingsreckoning', abbrev: 'KR', start: -131400, end: -3600, restart: true, closed: true },
                { name: 'Occupation Count', abbrev: 'OC', start: -3600, restart: true, closed: true },
                { name: 'Freehold Tally', abbrev: 'FT', start: 0, restart: true }
            ],
            bundles: {
                months: {
                    names: ['Sowmarch', 'Thistlewane', 'Greening', 'Suncrest', 'Longhay', 'Ashfall',
                            'Rootdeep', 'Frostwake', 'Bellmoot', 'Hearthtide', 'Graytide', 'Coldmark'],
                    lengths: [30, 28, 32, 30, 31, 29, 30, 28, 32, 30, 29, 31]
                },
                week: { length: 6, names: ['Ondel', 'Tresk', 'Mireth', 'Aldun', 'Volk', 'Hearth'], mode: 'free' }
            },
            format: '{day} {month}, Year {year} {era}'
        }";

        const string VessachJson = @"{
            version: 1, grain: 'year',
            eras: [
                { name: 'First Age', abbrev: 'FA', start: -20000, end: -10000, restart: true, year_base: 0 },
                { name: 'Third Age', abbrev: 'TA', start: 0, restart: true, year_base: 0 }
            ],
            format: '{year} {era}'
        }";

        const string DuneJson = @"{
            version: 1, grain: 'year',
            eras: [
                { name: 'Before Guild', abbrev: 'B.G.', start: 0, direction: 'down', restart: true },
                { name: 'After Guild', abbrev: 'A.G.', start: 0, restart: true, year_base: 0 }
            ],
            format: '{year} {era}'
        }";

        const string HarptosJson = @"{
            version: 1, grain: 'day',
            eras: [{ name: 'Dalereckoning', abbrev: 'DR', start: 0, restart: true, year_base: 0 }],
            bundles: {
                months: {
                    names: ['Hammer', 'Alturiak', 'Ches', 'Tarsakh', 'Mirtul', 'Kythorn',
                            'Flamerule', 'Eleasis', 'Eleint', 'Marpenoth', 'Uktar', 'Nightal'],
                    lengths: [30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30]
                },
                week: { length: 10, names: ['1st', '2nd', '3rd', '4th', '5th', '6th', '7th', '8th', '9th', '10th'], mode: 'nested' }
            },
            intercalary: [
                { name: 'Midwinter', after_month: 1 },
                { name: 'Greengrass', after_month: 3 },
                { name: 'Midsummer', after_month: 7 },
                { name: 'Shieldmeet', after_month: 7, every_years: 4 },
                { name: 'Highharvestide', after_month: 9 },
                { name: 'Feast of the Moon', after_month: 11 }
            ],
            format: '{day} {month}, {year} {era}',
            format_intercalary: '{intercalary}, {year} {era}'
        }";

        const string ShireJson = @"{
            version: 1, grain: 'day',
            eras: [{ name: 'Shire Reckoning', abbrev: 'S.R.', start: 0, restart: true }],
            bundles: {
                months: {
                    names: ['Afteryule', 'Solmath', 'Rethe', 'Astron', 'Thrimidge', 'Forelithe',
                            'Afterlithe', 'Wedmath', 'Halimath', 'Winterfilth', 'Blotmath', 'Foreyule'],
                    lengths: [30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30]
                },
                week: { length: 7, names: ['Sterday', 'Sunday', 'Monday', 'Trewsday', 'Hevensday', 'Mersday', 'Highday'], mode: 'free' }
            },
            intercalary: [
                { name: '2 Yule', after_month: 0 },
                { name: '1 Lithe', after_month: 6 },
                { name: ""Mid-year's Day"", after_month: 6, in_week: false },
                { name: 'Overlithe', after_month: 6, every_years: 4, in_week: false },
                { name: '2 Lithe', after_month: 6 },
                { name: '1 Yule', after_month: 12 }
            ],
            format: '{day} {month}, S.R. {year}',
            format_intercalary: '{intercalary}, S.R. {year}'
        }";

        // Minimal: eras + format on a year-grain world must feel complete.
        const string MinimalJson = @"{
            version: 1, grain: 'year',
            eras: [{ name: 'Third Age', abbrev: 'TA', start: 0, restart: true, year_base: 0 }],
            format: '{year} {era}'
        }";

        // Moppetopia's Treaty Reckoning, its atlas_calendar copied verbatim (a real world, written by Atlas).
        const string TreatyReckoningJson = @"{
            ""eras"": [
                { ""name"": ""Before the Treaty"", ""start"": 250, ""abbrev"": ""BT"", ""direction"": ""down"" },
                { ""name"": ""Years since Soft Landings"", ""start"": 250, ""abbrev"": ""YSL"", ""year_base"": 0 }
            ],
            ""grain"": ""Year"",
            ""format"": ""Year {year} {era}"",
            ""version"": 1
        }";

        static CalendarConfig Read(string json)
        {
            var cfg = OWCalendar.ReadConfig(JObject.Parse(json));
            Assert.IsNotNull(cfg, "fixture failed the defensive read");
            return cfg;
        }

        /// <summary>The JS spread { ...base, key: value }.</summary>
        static CalendarConfig With(string json, string key, JToken value)
        {
            var o = JObject.Parse(json);
            o[key] = value;
            return Read(o.ToString());
        }

        static CalendarConfig KIRROWMOSS => Read(KirrowmossJson);
        static CalendarConfig VESSACH => Read(VessachJson);
        static CalendarConfig DUNE => Read(DuneJson);
        static CalendarConfig HARPTOS => Read(HarptosJson);
        static CalendarConfig SHIRE => Read(ShireJson);
        static CalendarConfig MINIMAL => Read(MinimalJson);

        static string[] AllFixtureJson => new[] { KirrowmossJson, VessachJson, DuneJson, HarptosJson, ShireJson, MinimalJson };

        static long Step(ParseResult r)
        {
            Assert.IsFalse(OWCalendar.IsParseError(r), "parse failed: " + r);
            return r.Step;
        }

        // ---- Euclidean division (contract rule 1: floor, never truncation) ----

        [Test]
        public void FloorDivision_FloorsTowardNegativeInfinity()
        {
            Assert.AreEqual(-2, OWCalendar.FloorDiv(-400, 360));
            Assert.AreEqual(1, OWCalendar.FloorDiv(400, 360));
            Assert.AreEqual(-1, OWCalendar.FloorDiv(-360, 360));
        }

        [Test]
        public void FloorDivision_FloorModStaysPeriodicForNegatives()
        {
            Assert.AreEqual(3, OWCalendar.FloorMod(-1, 4));
            Assert.AreEqual(0, OWCalendar.FloorMod(-4, 4));
            Assert.AreEqual(0, OWCalendar.FloorMod(-8, 4));
        }

        // ---- Absolute year index (rule 1: zero-based, step 0 opens year 0) ----

        [Test]
        public void AbsoluteYear_IsZeroBasedWithEuclideanFloor()
        {
            var k = KIRROWMOSS;
            Assert.AreEqual(0, OWCalendar.AbsoluteYear(k, 0));
            Assert.AreEqual(0, OWCalendar.AbsoluteYear(k, 359));
            Assert.AreEqual(1, OWCalendar.AbsoluteYear(k, 360));
            Assert.AreEqual(-1, OWCalendar.AbsoluteYear(k, -1));
            Assert.AreEqual(-1, OWCalendar.AbsoluteYear(k, -360));
            Assert.AreEqual(-2, OWCalendar.AbsoluteYear(k, -361));
        }

        [Test]
        public void AbsoluteYear_YearGrainTheStepIsTheYear()
        {
            Assert.AreEqual(10191, OWCalendar.AbsoluteYear(DUNE, 10191));
            Assert.AreEqual(-108, OWCalendar.AbsoluteYear(DUNE, -108));
        }

        // ---- Leap arithmetic (rule 6 + astride year 0) ----

        [Test]
        public void LeapYears_FireOnFloorModZero_IncludingNegativesAndYearZero()
        {
            Assert.IsTrue(OWCalendar.IsLeapYear(0, 4));
            Assert.IsTrue(OWCalendar.IsLeapYear(4, 4));
            Assert.IsTrue(OWCalendar.IsLeapYear(-4, 4));
            Assert.IsFalse(OWCalendar.IsLeapYear(-1, 4));
            Assert.IsFalse(OWCalendar.IsLeapYear(3, 4));
        }

        [Test]
        public void LeapYears_YearLengthsAndStartsAccountForLeapDaysAstrideYearZero()
        {
            var h = HARPTOS;
            // Harptos: 360 month days + 5 fixed festivals = 365; Shieldmeet years 366.
            Assert.AreEqual(366, OWCalendar.YearLength(h, 0));
            Assert.AreEqual(365, OWCalendar.YearLength(h, 1));
            Assert.AreEqual(366, OWCalendar.YearLength(h, 4));
            Assert.AreEqual(366, OWCalendar.YearLength(h, -4));
            // yearStart(0) is 0 by construction; year 1 starts after leap year 0.
            Assert.AreEqual(0, OWCalendar.YearStartStep(h, 0));
            Assert.AreEqual(366, OWCalendar.YearStartStep(h, 1));
            Assert.AreEqual(731, OWCalendar.YearStartStep(h, 2));
            // Negative side: year -1 (365) and year -4 (leap, 366).
            Assert.AreEqual(-365, OWCalendar.YearStartStep(h, -1));
            Assert.AreEqual(-365 * 3 - 366, OWCalendar.YearStartStep(h, -4));
            // Consistency: AbsoluteYear inverts YearStartStep everywhere.
            foreach (long y in new long[] { -5, -4, -1, 0, 1, 3, 4, 100 })
            {
                Assert.AreEqual(y, OWCalendar.AbsoluteYear(h, OWCalendar.YearStartStep(h, y)));
                Assert.AreEqual(y, OWCalendar.AbsoluteYear(h, OWCalendar.YearStartStep(h, y + 1) - 1));
            }
        }

        // ---- Era domains, gaps, down-eras (rules 3 + 4) ----

        [Test]
        public void Eras_SelectByDomain_StartToEndOrNextStart()
        {
            var k = KIRROWMOSS;
            Assert.AreEqual("FT", OWCalendar.EraForStep(k, 0)?.Abbrev); // boundary: latest start wins
            Assert.AreEqual("OC", OWCalendar.EraForStep(k, -1)?.Abbrev);
            Assert.AreEqual("OC", OWCalendar.EraForStep(k, -3600)?.Abbrev);
            Assert.AreEqual("KR", OWCalendar.EraForStep(k, -3601)?.Abbrev);
        }

        [Test]
        public void Eras_AnExplicitEndCreatesARealInteriorGap()
        {
            var v = VESSACH;
            Assert.AreEqual("FA", OWCalendar.EraForStep(v, -20000)?.Abbrev);
            Assert.AreEqual("FA", OWCalendar.EraForStep(v, -10001)?.Abbrev);
            Assert.IsNull(OWCalendar.EraForStep(v, -10000)); // the gap
            Assert.IsNull(OWCalendar.EraForStep(v, -5000));
            Assert.AreEqual("TA", OWCalendar.EraForStep(v, 0)?.Abbrev);
        }

        [Test]
        public void Eras_GapAndPreEraFormatting_EraEmptyYearAbsolute()
        {
            Assert.AreEqual("-5000", OWCalendar.FormatStep(VESSACH, -5000));
            Assert.AreEqual("-30000", OWCalendar.FormatStep(VESSACH, -30000)); // before the first era
        }

        [Test]
        public void Eras_DownEraStartIsThePivot_TheUpEraOwnsTheSharedStep()
        {
            Assert.AreEqual("A.G.", OWCalendar.EraForStep(DUNE, 0)?.Abbrev);
            Assert.AreEqual("B.G.", OWCalendar.EraForStep(DUNE, -1)?.Abbrev);
        }

        [Test]
        public void Eras_DownEraYearFormula_NoYearZeroOnTheDownSide()
        {
            var d = DUNE;
            Assert.AreEqual("1 B.G.", OWCalendar.FormatStep(d, -1));
            Assert.AreEqual("108 B.G.", OWCalendar.FormatStep(d, -108));
            Assert.AreEqual("0 A.G.", OWCalendar.FormatStep(d, 0));
            Assert.AreEqual("10191 A.G.", OWCalendar.FormatStep(d, 10191));
        }

        [Test]
        public void Eras_YearBasePicksZeroOrOneBasedNumberingPerEra()
        {
            // Kirrowmoss: 1-based (default). Step 0 = Year 1 FT.
            Assert.AreEqual("1 Sowmarch, Year 1 FT", OWCalendar.FormatStep(KIRROWMOSS, 0));
            // Vessach: 0-based. Step 0 = 0 TA; step 1204 = 1204 TA; step -19912 = 88 FA.
            var v = VESSACH;
            Assert.AreEqual("0 TA", OWCalendar.FormatStep(v, 0));
            Assert.AreEqual("1204 TA", OWCalendar.FormatStep(v, 1204));
            Assert.AreEqual("88 FA", OWCalendar.FormatStep(v, -19912));
        }

        [Test]
        public void Eras_RestartFalseShowsTheAbsoluteYearIndexUnderTheEraLabel()
        {
            var cfg = Read(@"{ version: 1, grain: 'year',
                eras: [{ name: 'Common Era', abbrev: 'CE', start: -500, restart: false }],
                format: '{year} {era}' }");
            Assert.AreEqual("454 CE", OWCalendar.FormatStep(cfg, 454));
            Assert.AreEqual("-100 CE", OWCalendar.FormatStep(cfg, -100));
        }

        // ---- The gate-verified Kirrowmoss vector + round trips ----

        [Test]
        public void Kirrowmoss_TheGateVerifiedVector_Step7603()
        {
            // 21 complete years x 360 + Sowmarch 30 + day-offset 13.
            Assert.AreEqual("14 Thistlewane, Year 22 FT", OWCalendar.FormatStep(KIRROWMOSS, 7603));
            var r = OWCalendar.ParseDate(KIRROWMOSS, "14 Thistlewane, Year 22 FT");
            Assert.IsFalse(OWCalendar.IsParseError(r));
            Assert.AreEqual(7603, r.Step);
        }

        [Test]
        public void Kirrowmoss_IrregularMonthBoundariesLandCorrectly()
        {
            var b = OWCalendar.BreakdownStep(KIRROWMOSS, 30); // day after 30-day Sowmarch
            Assert.AreEqual("Thistlewane", b.MonthName);
            Assert.AreEqual(1, b.Day);
            var c = OWCalendar.BreakdownStep(KIRROWMOSS, 30 + 28); // Thistlewane has 28
            Assert.AreEqual("Greening", c.MonthName);
            Assert.AreEqual(1, c.Day);
        }

        [Test]
        public void Kirrowmoss_FreeWeekAnchorsAtStepZeroAndRunsAcrossMonthBoundaries()
        {
            var k = KIRROWMOSS;
            Assert.AreEqual("Ondel", OWCalendar.WeekdayForStep(k, 0));
            Assert.AreEqual("Hearth", OWCalendar.WeekdayForStep(k, 5));
            Assert.AreEqual("Ondel", OWCalendar.WeekdayForStep(k, 6));
            Assert.AreEqual("Ondel", OWCalendar.WeekdayForStep(k, 30)); // 30 mod 6 = 0: crosses months without reset
            Assert.AreEqual("Hearth", OWCalendar.WeekdayForStep(k, -1)); // negative steps stay periodic
        }

        // ---- Intercalary days (rule 8) ----

        [Test]
        public void Harptos_FestivalDaysRenderThroughFormatIntercalaryByName()
        {
            // Year 0 (leap): Hammer 30 days, then Midwinter at offset 30.
            Assert.AreEqual("Midwinter, 0 DR", OWCalendar.FormatStep(HARPTOS, 30));
            var b = OWCalendar.BreakdownStep(HARPTOS, 30);
            Assert.AreEqual("Midwinter", b.Intercalary);
            Assert.IsNull(b.Month);
            Assert.IsNull(b.Day);
        }

        [Test]
        public void Harptos_ShieldmeetExistsOnlyInLeapYears_RightAfterMidsummer()
        {
            var h = HARPTOS;
            // Offset of Midsummer in any year: 7 months x 30 + Midwinter + Greengrass = 212.
            long y1372 = OWCalendar.YearStartStep(h, 1372); // 1372 mod 4 = 0: leap
            Assert.AreEqual("Midsummer, 1372 DR", OWCalendar.FormatStep(h, y1372 + 212));
            Assert.AreEqual("Shieldmeet, 1372 DR", OWCalendar.FormatStep(h, y1372 + 213));
            long y1373 = OWCalendar.YearStartStep(h, 1373); // not leap: no Shieldmeet
            Assert.AreEqual("1 Eleasis, 1373 DR", OWCalendar.FormatStep(h, y1373 + 213));
        }

        [Test]
        public void Harptos_ParsesAnIntercalaryDate_AndRejectsItInANonLeapYear()
        {
            var h = HARPTOS;
            var ok = OWCalendar.ParseDate(h, "Shieldmeet 1372");
            Assert.IsFalse(OWCalendar.IsParseError(ok));
            Assert.AreEqual("Shieldmeet, 1372 DR", OWCalendar.FormatStep(h, ok.Step));
            var bad = OWCalendar.ParseDate(h, "Shieldmeet 1373");
            Assert.IsTrue(OWCalendar.IsParseError(bad));
        }

        [Test]
        public void Harptos_NestedTendays_WeekdayFromDayOfMonth_IntercalaryDaysHaveNone()
        {
            var h = HARPTOS;
            Assert.AreEqual("1st", OWCalendar.WeekdayForStep(h, 0)); // 1 Hammer
            Assert.AreEqual("10th", OWCalendar.WeekdayForStep(h, 9));
            Assert.AreEqual("1st", OWCalendar.WeekdayForStep(h, 10)); // tenday resets
            Assert.IsNull(OWCalendar.WeekdayForStep(h, 30)); // Midwinter: no tenday slot
        }

        // ---- The Shire weekday lock (rule 7: per-day in_week) ----

        [Test]
        public void Shire_Counts364WeekDaysPerYear_EveryDateKeepsItsWeekdayAcrossYears()
        {
            // 360 month days + 2 Yule + 1&2 Lithe (in week) = 364 = 52 x 7; Mid-year's Day + Overlithe are out.
            var shire = SHIRE;
            string DateWeekday(long year, string month, long day)
            {
                var r = OWCalendar.ParseDate(shire, day + " " + month + " " + year);
                if (OWCalendar.IsParseError(r)) Assert.Fail(r.Error);
                return OWCalendar.WeekdayForStep(shire, r.Step);
            }
            string w1 = DateWeekday(1, "Afteryule", 1);
            foreach (long y in new long[] { 2, 3, 4, 5, 9, 100, 1401 }) // 4, 100: leap years included
                Assert.AreEqual(w1, DateWeekday(y, "Afteryule", 1));
            string mid = DateWeekday(1, "Halimath", 22); // Bilbo's birthday
            foreach (long y in new long[] { 2, 4, 5, 1401 })
                Assert.AreEqual(mid, DateWeekday(y, "Halimath", 22));
        }

        [Test]
        public void Shire_TheOutOfWeekDaysThemselvesCarryNoWeekday()
        {
            var r = OWCalendar.ParseDate(SHIRE, "Mid-year's Day 1401");
            Assert.IsFalse(OWCalendar.IsParseError(r));
            Assert.IsNull(OWCalendar.WeekdayForStep(SHIRE, r.Step));
        }

        [Test]
        public void Shire_InWeekIntercalaryDaysDoCarryWeekdays()
        {
            var r = OWCalendar.ParseDate(SHIRE, "2 Yule 1401");
            Assert.IsFalse(OWCalendar.IsParseError(r));
            Assert.IsNotNull(OWCalendar.WeekdayForStep(SHIRE, r.Step));
        }

        // ---- Format token rules (rule 8) ----

        [Test]
        public void FormatTokens_UnknownRenderLiterally_KnownInapplicableRenderEmptyWithCollapse()
        {
            var cfg = With(MinimalJson, "format", "{day} {month}, {year} {era} {frob}");
            Assert.AreEqual("454 TA {frob}", OWCalendar.FormatStep(cfg, 454));
        }

        [Test]
        public void FormatTokens_AMonthlessCalendarWithAMonthfulFormatCollapsesCleanly()
        {
            var cfg = With(MinimalJson, "format", "{day} {month}, {year} {era}");
            Assert.AreEqual("454 TA", OWCalendar.FormatStep(cfg, 454));
        }

        [Test]
        public void FormatTokens_StepAlwaysExposesTheRawInteger()
        {
            var cfg = With(MinimalJson, "format", "{year} {era} (step {step})");
            Assert.AreEqual("454 TA (step 454)", OWCalendar.FormatStep(cfg, 454));
        }

        [Test]
        public void FormatTokens_DefaultsExistWhenFormatIsAbsent()
        {
            var o = JObject.Parse(MinimalJson);
            var noFmt = new JObject { ["version"] = 1, ["grain"] = "year", ["eras"] = o["eras"].DeepClone() };
            Assert.AreEqual("454 TA", OWCalendar.FormatStep(Read(noFmt.ToString()), 454));
        }

        // ---- Parser rules (rule 9) ----

        [Test]
        public void Parser_BareNumbersAreAlwaysTheRawStoredStep()
        {
            var r = OWCalendar.ParseDate(KIRROWMOSS, "454");
            Assert.IsTrue(!OWCalendar.IsParseError(r) && r.Step == 454);
            var n = OWCalendar.ParseDate(KIRROWMOSS, "-480");
            Assert.IsTrue(!OWCalendar.IsParseError(n) && n.Step == -480);
        }

        [Test]
        public void Parser_MatchesCalendarWordsCaseInsensitively()
        {
            var r = OWCalendar.ParseDate(KIRROWMOSS, "14 thistlewane, year 22 ft");
            Assert.IsTrue(!OWCalendar.IsParseError(r) && r.Step == 7603);
        }

        [Test]
        public void Parser_PartialDatesSnapToThePeriodStart()
        {
            var k = KIRROWMOSS;
            var yearOnly = OWCalendar.ParseDate(k, "Year 22 FT");
            Assert.IsTrue(!OWCalendar.IsParseError(yearOnly) && yearOnly.Step == 21 * 360);
            var monthOnly = OWCalendar.ParseDate(k, "Thistlewane 22"); // 22 fits as a day -> needs now
            Assert.IsTrue(OWCalendar.IsParseError(monthOnly)); // no now set: never guess
            var monthYear = OWCalendar.ParseDate(k, "Thistlewane 400"); // 400 can't be a day -> year 400
            Assert.IsTrue(!OWCalendar.IsParseError(monthYear) && OWCalendar.FormatStep(k, monthYear.Step) == "1 Thistlewane, Year 400 FT");
        }

        [Test]
        public void Parser_AMonthDayWithNoYearResolvesAgainstTheYearContainingTheNow()
        {
            var r = OWCalendar.ParseDate(KIRROWMOSS, "Thistlewane 14", now: 7900); // now inside year 22 FT
            Assert.IsTrue(!OWCalendar.IsParseError(r) && r.Step == 7603);
        }

        [Test]
        public void Parser_EraLessYearsPreferTheEraContainingTheNow_ElseTheLatestOpenEra()
        {
            // Both KR and OC are closed; FT is the only open era.
            var r = OWCalendar.ParseDate(KIRROWMOSS, "Year 12");
            Assert.IsTrue(!OWCalendar.IsParseError(r) && r.Step == 11 * 360);
            // With a now inside OC, the OC reading wins.
            var oc = OWCalendar.ParseDate(KIRROWMOSS, "Year 2", now: -3000);
            Assert.IsTrue(!OWCalendar.IsParseError(oc) && oc.Step == -3600 + 360);
        }

        [Test]
        public void Parser_DownEraYearsParseBackAcrossThePivot()
        {
            var r = OWCalendar.ParseDate(DUNE, "108 B.G.");
            Assert.IsTrue(!OWCalendar.IsParseError(r) && r.Step == -108);
        }

        // ---- A weekday in a written date (the TypeScript SDK's 4.220.1 vectors) ----

        static string Said(ParseResult r) => r == null ? "null" : r.ToString();

        [Test]
        public void Parser_AWeekdayBesideAWholeDateIsRead_AndOneThatIsNotTheDatesOwnIsRefusedNamingBoth()
        {
            var k = KIRROWMOSS;
            var own = OWCalendar.WeekdayForStep(k, 7603);
            Assert.AreEqual("Tresk", own);
            foreach (var s in new[] { own + ", 14 Thistlewane, Year 22 FT", own + " 14 Thistlewane Year 22 FT", "14 Thistlewane, " + own.ToUpperInvariant() + ". Year 22 FT" })
            {
                Assert.AreEqual("step 7603", Said(OWCalendar.ParseDate(k, s)), s);
            }

            Assert.AreEqual("error: that date falls on Tresk, not Ondel", Said(OWCalendar.ParseDate(k, "Ondel, 14 Thistlewane, Year 22 FT")));
            // With no year the date reads in the now's year, and is checked there.
            Assert.AreEqual("step 7603", Said(OWCalendar.ParseDate(k, own + ", Thistlewane 14", now: 7900)));
            Assert.AreEqual("error: that date falls on Tresk, not Volk", Said(OWCalendar.ParseDate(k, "Volk, Thistlewane 14", now: 7900)));
            // A refusal the date already had comes first.
            Assert.AreEqual("error: add a year (the world clock has no now set)", Said(OWCalendar.ParseDate(k, own + ", Thistlewane 14")));
        }

        [Test]
        public void Parser_AWeekdayNamesNoDateAlone_AndADayOutsideTheWeekHasNoneToMatch()
        {
            Assert.IsTrue(OWCalendar.IsParseError(OWCalendar.ParseDate(KIRROWMOSS, "Tresk")));
            Assert.IsTrue(OWCalendar.IsParseError(OWCalendar.ParseDate(KIRROWMOSS, "Tresk FT")));
            // Harptos' week is nested in the months: Shieldmeet, between them, has no weekday.
            var h = HARPTOS;
            Assert.IsFalse(OWCalendar.IsParseError(OWCalendar.ParseDate(h, "Shieldmeet 1372")));
            Assert.AreEqual("error: that date has no weekday, not 1st", Said(OWCalendar.ParseDate(h, "1st, Shieldmeet 1372")));
            Assert.AreEqual(Said(OWCalendar.ParseDate(h, "3 Hammer 1372")), Said(OWCalendar.ParseDate(h, "3rd, 3 Hammer 1372")));
            Assert.AreEqual("error: that date falls on 1st, not 3rd", Said(OWCalendar.ParseDate(h, "3rd Hammer 1372")));
        }

        [Test]
        public void Parser_WeekdayNamesAreTriedLast_NeverWhenTheyReadAsNumbers_AndOnlyFromACalendarThatPrintsOne()
        {
            CalendarConfig Cfg(string names) => Read(
                @"{""version"": 1, ""grain"": ""day"", ""bundles"": {""months"": {""names"": [""Frost"", ""Thaw""], ""lengths"": [10, 10]}, "
                + @"""week"": {""length"": 2, ""names"": " + names + "}}}");
            // A word that is a month's and a weekday's reads as the month.
            Assert.AreEqual("step 82", Said(OWCalendar.ParseDate(Cfg(@"[""Frost"", ""Sunday""]"), "3 Frost 4")));
            // A name that reads as a number is never tried: "1 Frost 4" stays day 1.
            Assert.AreEqual("step 80", Said(OWCalendar.ParseDate(Cfg(@"[""1"", ""2""]"), "1 Frost 4")));
            // Fewer or more names than the week's length print no weekday, and read none.
            foreach (var names in new[] { @"[""Moonday""]", @"[""Moonday"", ""Sunday"", ""Starday""]" })
            {
                Assert.AreEqual("error: unrecognized: \"moonday\"", Said(OWCalendar.ParseDate(Cfg(names), "Moonday, 1 Frost 4")), names);
            }
        }

        [Test]
        public void Parser_ATemplateWithTheWeekdayParsesBack_EveryStepOfThreeYears()
        {
            foreach (var format in new[] { "{weekday}, {day} {month}, Year {year} {era}", "{weekday} {day} {month} {year} {era}", "{day} {month} {year} {era}, {weekday}" })
            {
                var cfg = With(KirrowmossJson, "format", format);
                for (long n = 7200; n < 7200 + 3 * 360; n++)
                {
                    var p = OWCalendar.ParseDate(cfg, OWCalendar.FormatStep(cfg, n));
                    if (OWCalendar.IsParseError(p) || p.Step != n) Assert.Fail($"{format} at {n}: {Said(p)}");
                }
            }
        }

        /// <summary>
        /// The TypeScript SDK's answers over 400 random calendars with a week (Fixtures/calendar/weekday-parse.json, made
        /// from a seeded generator and npm 4.220.1's own formatStep and parseDate): each formatted step, its parse, and
        /// the parse of texts with a random weekday name.
        /// </summary>
        [Test]
        public void Parser_RandomCalendarsWithAWeek_AnswerAsTheTypeScriptSdk()
        {
            var root = TestPackage.Root();
            var path = root == null ? null : System.IO.Path.Combine(root, "Tests", "Editor", "Fixtures", "calendar", "weekday-parse.json");
            if (path == null || !System.IO.File.Exists(path)) Assert.Ignore("No fixture beside the package.");
            var file = JObject.Parse(System.IO.File.ReadAllText(path));
            Assert.AreEqual("7e754d6", (string)file["npm"]["commit"]);
            string Answer(ParseResult r) => r.IsError
                ? new JObject { ["error"] = r.Error }.ToString(Newtonsoft.Json.Formatting.None)
                : new JObject { ["step"] = r.Step }.ToString(Newtonsoft.Json.Formatting.None);
            int slots = 0, refusals = 0;
            var differences = new List<string>();
            foreach (JObject c in (JArray)file["cases"])
            {
                var cfg = OWCalendar.ReadConfig(c["cfg"]);
                Assert.IsNotNull(cfg, c["cfg"].ToString(Newtonsoft.Json.Formatting.None));
                var want = (JArray)c["npm"];
                var got = new List<string>();
                foreach (var s in (JArray)c["steps"])
                {
                    var text = OWCalendar.FormatStep(cfg, (long)s);
                    got.Add(new JValue(text).ToString(Newtonsoft.Json.Formatting.None));
                    got.Add(Answer(OWCalendar.ParseDate(cfg, text)));
                }

                foreach (var t in (JArray)c["inputs"]) got.Add(Answer(OWCalendar.ParseDate(cfg, (string)t)));
                Assert.AreEqual(want.Count, got.Count);
                for (int i = 0; i < want.Count; i++)
                {
                    slots++;
                    var w = want[i].ToString(Newtonsoft.Json.Formatting.None);
                    if (w.Contains("that date ")) refusals++;
                    if (w != got[i]) differences.Add($"{c["cfg"].ToString(Newtonsoft.Json.Formatting.None)} [{i}]: npm {w}, here {got[i]}");
                }
            }

            Assert.AreEqual(4000, slots, "every answer compared");
            Assert.Greater(refusals, 0, "the sample holds weekday refusals");
            Assert.IsEmpty(differences, differences.Count + " differ; first: " + differences.FirstOrDefault());
        }

        [Test]
        public void Parser_TheStabilityProperty_FormatParseFormatEqualsFormat()
        {
            foreach (var json in new[] { KirrowmossJson, HarptosJson, ShireJson, DuneJson, VessachJson })
            {
                var cfg = Read(json);
                foreach (long n in new long[] { -3601, -108, -1, 0, 30, 213, 7603, 500596 })
                {
                    string f = OWCalendar.FormatStep(cfg, n);
                    var p = OWCalendar.ParseDate(cfg, f, now: 0);
                    if (OWCalendar.IsParseError(p))
                        Assert.Fail("parse failed on \"" + f + "\" (" + cfg.Eras.FirstOrDefault()?.Name + "): " + p.Error);
                    Assert.AreEqual(f, OWCalendar.FormatStep(cfg, p.Step));
                }
            }
        }

        [Test]
        public void Parser_AMidYearDownPivotRoundTrips_EveryStep()
        {
            // npm 4.42.3's parity vector (sdk 67df160): formatStep then parseDate gives the step back on both
            // sides of a down era's pivot, at the year's start and mid-year, for every step from -55 to 65.
            foreach (var pivot in new[] { 0, 5 })
            {
                var cfg = Read(@"{ version: 1, grain: 'day', bundles: { months: { names: ['Frost', 'Thaw'], lengths: [10, 10] } },
                    eras: [ { name: 'Before', abbrev: 'BG', start: " + pivot + @", direction: 'down' },
                            { name: 'After', abbrev: 'AG', start: " + pivot + " } ] }");
                for (long step = -55; step <= 65; step++)
                {
                    string f = OWCalendar.FormatStep(cfg, step);
                    var r = OWCalendar.ParseDate(cfg, f);
                    Assert.IsFalse(OWCalendar.IsParseError(r), "pivot " + pivot + ", step " + step + ": \"" + f + "\" did not parse");
                    Assert.AreEqual(step, r.Step, "pivot " + pivot + ": \"" + f + "\"");
                }
            }
        }

        [Test]
        public void Parser_ADateTheTypedEraDoesNotHold_IsRefused()
        {
            // npm 4.42.4's vector (sdk a119342, from Temper's case): a typed era names the date's era.
            var cfg = Read(@"{ version: 1, grain: 'day', bundles: { months: { names: ['Frost', 'Thaw'], lengths: [10, 10] } },
                eras: [ { name: 'Before Gate', abbrev: 'BG', start: 5, direction: 'down' }, { name: 'After Gate', abbrev: 'AG', start: 5 } ] }");
            // year 1 BG holds 1 to 5 Frost only; the absolute reading landed in AG (step 39) before
            Assert.IsTrue(OWCalendar.IsParseError(OWCalendar.ParseDate(cfg, "10 Thaw, 1 BG")));
            // there is no year 0 BG; the absolute reading landed on 3 Frost, 1 BG (step 2) before
            Assert.IsTrue(OWCalendar.IsParseError(OWCalendar.ParseDate(cfg, "3 Frost, 0 BG")));
            Assert.AreEqual(2, OWCalendar.ParseDate(cfg, "3 Frost, 1 BG").Step);
            Assert.AreEqual(19, OWCalendar.ParseDate(cfg, "10 Thaw, 1 AG").Step);
        }

        [Test]
        public void Parser_RejectsGarbageWithAReason_NeverAGuess()
        {
            Assert.IsTrue(OWCalendar.IsParseError(OWCalendar.ParseDate(KIRROWMOSS, "the fifth of never")));
            Assert.IsTrue(OWCalendar.IsParseError(OWCalendar.ParseDate(KIRROWMOSS, "")));
        }

        // ---- Validation + defensive read ----

        [Test]
        public void Validation_RejectsYearStepsAlongsideMonths()
        {
            var o = JObject.Parse(KirrowmossJson);
            o["bundles"]["year"] = new JObject { ["steps"] = 360 };
            var bad = Read(o.ToString());
            Assert.IsTrue(OWCalendar.Validate(bad).Any(e => e.Contains("year.steps")));
        }

        [Test]
        public void Validation_RejectsOverlappingEraDomainsLoudly()
        {
            var bad = Read(@"{ version: 1, grain: 'year',
                eras: [ { name: 'A', start: 0, end: 100 }, { name: 'B', start: 50 } ] }");
            Assert.IsTrue(OWCalendar.Validate(bad).Any(e => e.Contains("overlap")));
        }

        [Test]
        public void Validation_AnOpenEraEndsAtTheNextEraThatIsNotDown()
        {
            // Serial 164 (calendar.md): a direction is down only when it is the string "down"; any other value reads as
            // absent, so the era counts up and ends an open era before it. The fixture's
            // era-direction-{sideways,a-number,an-object}-ends-an-open-era-before-it, through both validators.
            foreach (var dir in new[] { @"""sideways""", "1", "{}" })
            {
                var json = @"{""version"": 1, ""grain"": ""day"",
                    ""bundles"": { ""months"": { ""names"": [""Frost"", ""Thaw""], ""lengths"": [10, 10] } },
                    ""eras"": [ { ""name"": ""Old"", ""start"": 0 },
                                { ""name"": ""New"", ""start"": 100, ""end"": 200, ""direction"": " + dir + " } ] }";
                CollectionAssert.IsEmpty(OWCalendar.ValidateValue(JObject.Parse(json)), "ValidateValue, direction " + dir);
                CollectionAssert.IsEmpty(OWCalendar.Validate(Read(json)), "Validate, direction " + dir);
            }

            // Down eras are still skipped: Old runs past Ebb and Undertow to New, so it overlaps both down eras. An open
            // end at the next era of any direction would stop at Ebb and miss Undertow; the next exactly-"up" era would
            // miss New and add Old with New.
            var skip = @"{""version"": 1, ""grain"": ""day"",
                ""bundles"": { ""months"": { ""names"": [""Frost"", ""Thaw""], ""lengths"": [10, 10] } },
                ""eras"": [ { ""name"": ""Old"", ""start"": 0 },
                            { ""name"": ""Ebb"", ""start"": 60, ""end"": 50, ""direction"": ""down"" },
                            { ""name"": ""Undertow"", ""start"": 80, ""end"": 70, ""direction"": ""down"" },
                            { ""name"": ""New"", ""start"": 100, ""end"": 200, ""direction"": ""sideways"" } ] }";
            var want = new List<string> { "Eras \"Old\" and \"Ebb\" overlap", "Eras \"Old\" and \"Undertow\" overlap" };
            CollectionAssert.AreEqual(want, OWCalendar.ValidateValue(JObject.Parse(skip)), "ValidateValue, down eras between");
            CollectionAssert.AreEqual(want, OWCalendar.Validate(Read(skip)), "Validate, down eras between");
        }

        [Test]
        public void Validation_AnEraWhoseDirectionIsNotDown_IsCheckedAsUp()
        {
            // npm 4.256.4: the end-after-start check is for every era whose direction is not the string "down" (absent,
            // "up", or any other value), as the reading counts such an era up; the down check stays for "down" alone. A
            // number and an object reach ValidateValue as they are; "Up" is the one the typed reader keeps.
            foreach (var dir in new[] { "1", "{}", @"""Up""" })
            {
                var json = @"{""version"": 1, ""grain"": ""year"",
                    ""eras"": [ { ""name"": ""S"", ""start"": 10, ""end"": 5, ""direction"": " + dir + " } ] }";
                var want = new List<string> { "Era \"S\": end must be after start" };
                CollectionAssert.AreEqual(want, OWCalendar.ValidateValue(JObject.Parse(json)), "ValidateValue, direction " + dir);
                CollectionAssert.AreEqual(want, OWCalendar.Validate(Read(json)), "Validate, direction " + dir);
            }
        }

        [Test]
        public void Profile_AnOpenEraEndsAtTheNextEraThatIsNotDown()
        {
            // The reading of the same rule: New ("sideways", with an end) ends Old, so a step after New's end is in no
            // era; a down era with its pivot at Old's start, listed after Old, ends nothing.
            var cfg = Read(@"{""version"": 1, ""grain"": ""day"",
                ""bundles"": { ""months"": { ""names"": [""Frost"", ""Thaw""], ""lengths"": [10, 10] } },
                ""eras"": [ { ""name"": ""Old"", ""start"": 0 },
                            { ""name"": ""Before"", ""start"": 0, ""direction"": ""down"" },
                            { ""name"": ""New"", ""start"": 100, ""end"": 200, ""direction"": ""sideways"" } ] }");
            Assert.AreEqual("1 Thaw, 3 Old", OWCalendar.FormatStep(cfg, 50), "Old holds its steps past the down era's pivot");
            Assert.AreEqual("1 Thaw, 3 New", OWCalendar.FormatStep(cfg, 150));
            Assert.AreEqual("1 Thaw, 12", OWCalendar.FormatStep(cfg, 250), "past New's end: no era");
            Assert.IsNull(OWCalendar.BreakdownStep(cfg, 250).Era);
        }

        [Test]
        public void Validation_EraGapsAreLegalAndSilent()
        {
            CollectionAssert.IsEmpty(OWCalendar.Validate(VESSACH));
        }

        [Test]
        public void Validation_RejectsIntercalaryWithoutMonths()
        {
            // The reader refuses this value since serial 90's ruling; a config built by hand still reaches Validate.
            var bad = new CalendarConfig
            {
                Version = 1,
                Grain = "year",
                Intercalary = new List<CalendarIntercalary> { new CalendarIntercalary { Name = "Floating Day", AfterMonth = 0 } },
            };
            Assert.IsTrue(OWCalendar.Validate(bad).Any(e => e.Contains("Festival days need months")));
        }

        [Test]
        public void Validation_NamesTheSizeBound_PastItsLineAndNotAtIt()
        {
            // As @onlyworlds/sdk 4.212.0's validateCalendarConfig: 256 eras and a year of 2^53 - 1 steps are inside the
            // profile's bounds (serial 149), 257 eras and a year one step longer are past them, and both validators say so.
            JObject Eras(int n)
            {
                var eras = new JArray();
                for (int i = 0; i < n; i++) eras.Add(new JObject { ["name"] = "E" + i, ["start"] = i * 10, ["end"] = i * 10 + 5 });
                return new JObject { ["version"] = 1, ["grain"] = "year", ["eras"] = eras };
            }
            JObject Year(params long[] lengths) => new JObject
            {
                ["version"] = 1, ["grain"] = "day",
                ["bundles"] = new JObject { ["months"] = new JObject
                {
                    ["names"] = new JArray(lengths.Select((_, i) => (object)("M" + i)).ToArray()),
                    ["lengths"] = new JArray(lengths.Cast<object>().ToArray()),
                } },
            };
            const long safe = 9007199254740991L;
            var eraBound = new[] { "A calendar holds at most 256 eras" };
            var yearBound = new[] { "A year holds at most 2^53 - 1 steps" };

            CollectionAssert.IsEmpty(OWCalendar.ValidateValue(Eras(256)), "256 eras: at the line");
            CollectionAssert.AreEqual(eraBound, OWCalendar.ValidateValue(Eras(257)), "257 eras: past it");
            CollectionAssert.IsEmpty(OWCalendar.ValidateValue(Year(safe)), "a year of 2^53 - 1 steps: at the line");
            CollectionAssert.AreEqual(yearBound, OWCalendar.ValidateValue(Year(safe, 1)), "a year one step longer: past it");

            // The typed twin, on configs built in code (the reader refuses the ones past a bound).
            var eras = OWCalendar.ReadConfigPastTheBounds(Eras(257));
            CollectionAssert.AreEqual(eraBound, OWCalendar.Validate(eras));
            eras.Eras.RemoveAt(256);
            CollectionAssert.IsEmpty(OWCalendar.Validate(eras));
            var year = OWCalendar.ReadConfigPastTheBounds(Year(safe, 1));
            CollectionAssert.AreEqual(yearBound, OWCalendar.Validate(year));
            year.Bundles.Months.Lengths[0] = safe - 1;
            CollectionAssert.IsEmpty(OWCalendar.Validate(year));
        }

        [Test]
        public void Validation_NamesTheYearBound_OnACalendarWithNoMonths()
        {
            // As @onlyworlds/sdk 4.212.2 (sdk 002211c): with no months a year is year.steps, held to the same line.
            JObject Steps(long steps) => new JObject
            {
                ["version"] = 2, ["grain"] = "day", ["bundles"] = new JObject { ["year"] = new JObject { ["steps"] = steps } },
            };
            const long safe = 9007199254740991L;
            var yearBound = new[] { "A year holds at most 2^53 - 1 steps" };

            CollectionAssert.AreEqual(yearBound, OWCalendar.ValidateValue(Steps(safe + 1)), "year.steps of 2^53: past the line");
            CollectionAssert.IsEmpty(OWCalendar.ValidateValue(Steps(safe)), "year.steps of 2^53 - 1: at it");
            Assert.IsNull(OWCalendarLens.ReadCalendarValue(Steps(safe + 1)), "the reader refuses it, as npm's does");

            // The typed twin, on a config built in code.
            var cfg = OWCalendarLens.ReadCalendarValue(Steps(safe));
            CollectionAssert.IsEmpty(OWCalendar.Validate(cfg));
            cfg.Bundles.Year.Steps = safe + 1;
            CollectionAssert.AreEqual(yearBound, OWCalendar.Validate(cfg));
        }

        [Test]
        public void Validation_AllFixtureCalendarsValidateClean()
        {
            foreach (var json in AllFixtureJson)
                CollectionAssert.IsEmpty(OWCalendar.Validate(Read(json)), json);
        }

        // ---- Surface helpers (2B sweep) ----

        [Test]
        public void SurfaceHelpers_FormatYearLabel_CompactForTicks_BareAbsoluteYearOutsideEras()
        {
            Assert.AreEqual("22 FT", OWCalendar.FormatYearLabel(KIRROWMOSS, 7603));
            Assert.AreEqual("108 B.G.", OWCalendar.FormatYearLabel(DUNE, -108));
            Assert.AreEqual("-5000", OWCalendar.FormatYearLabel(VESSACH, -5000)); // the era gap
        }

        [Test]
        public void SurfaceHelpers_ApproxYearLength_FromMonthsAndFixedIntercalary_OrYearSteps_ElseNull()
        {
            Assert.AreEqual(360, OWCalendar.ApproxYearLength(KIRROWMOSS));
            Assert.AreEqual(365, OWCalendar.ApproxYearLength(HARPTOS)); // 360 + 5 fixed festivals; Shieldmeet excluded
            Assert.IsNull(OWCalendar.ApproxYearLength(MINIMAL));
        }

        [Test]
        public void SurfaceHelpers_FormatDuration_YearsWhenTheSpanReachesAYear_ElseStepWords()
        {
            var k = KIRROWMOSS;
            Assert.AreEqual("19 years", OWCalendar.FormatDuration(k, 360 * 19));
            Assert.AreEqual("1.5 years", OWCalendar.FormatDuration(k, 540));
            Assert.AreEqual("14 days", OWCalendar.FormatDuration(k, 14));
            Assert.AreEqual("1 day", OWCalendar.FormatDuration(k, 1));
            // Year-grain worlds: the step word IS "year".
            Assert.AreEqual("19 years", OWCalendar.FormatDuration(MINIMAL, 19));
            // A renamed step speaks the culture's word.
            var sol = Read(@"{ version: 1, grain: 'day', step_name: 'sol' }");
            Assert.AreEqual("14 sols", OWCalendar.FormatDuration(sol, 14));
        }

        // ---- Defensive read (wild configs fall back, never a broken axis) ----

        [Test]
        public void DefensiveRead_ReturnsNullOnGarbage()
        {
            Assert.IsNull(OWCalendar.ReadConfig(null));
            Assert.IsNull(OWCalendar.ReadConfig(JValue.CreateNull())); // JS null
            Assert.IsNull(OWCalendar.ReadConfig("a string"));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 3, grain: 'day' }")));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1 }")));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['a'], lengths: [1, 2] } } }")));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'day', eras: [{ name: 'X' }] }")));
        }

        [Test]
        public void DefensiveRead_AnEmptyGrainIsNoGrain()
        {
            // The profile's grain is a string, and an empty string is no grain (ruled ahead of the fixture's own case).
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: '' }")));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 2, grain: '', eras: [{ name: 'X', start: 0 }] }")));
            Assert.IsNotNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'day' }")));
        }

        [Test]
        public void DefensiveRead_AGrainOfWhiteSpaceIsNoGrain()
        {
            // Something must be left after trimming the room profile's White_Space set, as for the marks.
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: ' \\t\\n' }")), "ASCII white space");
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 2, grain: '\\u00a0\\u3000\\u2028' }")), "Unicode White_Space");
            Assert.IsNotNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: ' day ' }")), "a padded grain");
            Assert.IsNotNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: '\\u200b' }")), "U+200B is not White_Space");
        }

        [Test]
        public void DefensiveRead_AnErasWholeNumbersAreTheSafeIntegers()
        {
            // The fixture refuses a start of 2^53; the profile's "whole number" is one word for start, end and year_base.
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'year', eras: [{ name: 'E', start: 0, end: 9007199254740992 }] }")), "end");
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'year', eras: [{ name: 'E', start: 0, year_base: -9007199254740992 }] }")), "year_base");
            Assert.IsNotNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'year', eras: [{ name: 'E', start: -9007199254740991, end: 9007199254740991 }] }")), "the edges");
        }

        [Test]
        public void DefensiveRead_AnAfterMonthNamesAMonthTheYearHas()
        {
            // Serial 89: the last month and 0 (before the first) are positions; with no months there are none, so any
            // intercalary day refuses, 0 included (ruled ahead of its fixture case).
            Assert.IsNotNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['A', 'B'], lengths: [2, 2] } }, intercalary: [{ name: 'Last', after_month: 2 }, { name: 'First', after_month: 0 }] }")));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['A', 'B'], lengths: [2, 2] } }, intercalary: [{ name: 'Past', after_month: 3 }] }")));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'year', intercalary: [{ name: 'Floating Day', after_month: 0 }] }")));
            Assert.IsNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'day', bundles: { year: { steps: 3 } }, intercalary: [{ name: 'Leap', after_month: 0, every_years: 2 }] }")));
            Assert.IsNotNull(OWCalendar.ReadConfig(JObject.Parse("{ version: 1, grain: 'year', intercalary: [] }")));
        }

        [Test]
        public void DefensiveRead_AcceptsEveryFixture()
        {
            // JS: readCalendarConfig(JSON.parse(JSON.stringify(cfg))): a strict-JSON round trip.
            foreach (var json in AllFixtureJson)
            {
                string strict = JObject.Parse(json).ToString(Newtonsoft.Json.Formatting.None);
                Assert.IsNotNull(OWCalendar.ReadConfig(JObject.Parse(strict)), strict);
            }
        }

        // ---- Malformed step sizes (S367 critic K1): a bad step size used to pass the reader and hang ----

        [Test]
        public void MalformedStepSizes_TheReaderRejectsNonPositiveFractionalOrNonFiniteDivisorsAndStepSizes()
        {
            var bad = new List<JObject>
            {
                JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['Frost', 'Thaw'], lengths: [-30, 10] } } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['Frost'], lengths: [0] } } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['Frost'], lengths: [2.5] } } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['Frost'], lengths: ['30'] } } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { year: { steps: -5 } } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { year: { steps: 0 } } }"),
                new JObject { ["version"] = 1, ["grain"] = "day",
                    ["bundles"] = new JObject { ["year"] = new JObject { ["steps"] = double.PositiveInfinity } } },
                JObject.Parse("{ version: 1, grain: 'day', bundles: { year: {} } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { week: { length: 0, names: [] } } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { week: { length: 3, names: 'abc' } } }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['a'], lengths: [30] } }, intercalary: [{ name: 'Leap', after_month: 1, every_years: 0 }] }"),
                JObject.Parse("{ version: 1, grain: 'day', bundles: { months: { names: ['a'], lengths: [30] } }, intercalary: [{ name: 'Leap', after_month: 1, every_years: -4 }] }"),
            };
            foreach (var cfg in bad)
                Assert.IsNull(OWCalendar.ReadConfig(cfg), cfg.ToString(Newtonsoft.Json.Formatting.None));
        }

        [Test]
        public void MalformedStepSizes_AbsoluteYearAndFormatStepTerminateOnAConfigThatSlipsTheReader()
        {
            // JS builds a getter tripwire that throws after a million reads. In C# a config slips the reader only
            // when built by hand, so the test is that these calls return at all (the harness and Unity's runner
            // time out a hang); a long is always finite.
            var negMonth = new CalendarConfig
            {
                Version = 1, Grain = "day",
                Bundles = new CalendarBundles
                {
                    Months = new CalendarMonths { Names = new List<string> { "Frost", "Thaw" }, Lengths = new List<long> { -30, 10 } },
                },
            };
            OWCalendar.AbsoluteYear(negMonth, 100);
            Assert.IsInstanceOf<string>(OWCalendar.FormatStep(negMonth, 100));
            var negYear = new CalendarConfig
            {
                Version = 1, Grain = "day",
                Bundles = new CalendarBundles { Year = new CalendarYearBundle { Steps = -5 } },
            };
            OWCalendar.AbsoluteYear(negYear, 100);
            Assert.IsInstanceOf<string>(OWCalendar.FormatStep(negYear, 100));
        }

        [Test]
        public void MalformedStepSizes_TheBoundNeverBitesAValidCalendarFarFromZero()
        {
            var h = HARPTOS;
            foreach (long step in new long[] { 0, 1, -1, 1_000_000_000, -1_000_000_000, 1_000_000_000_000, -1_000_000_000_000 })
            {
                long y = OWCalendar.AbsoluteYear(h, step);
                Assert.LessOrEqual(OWCalendar.YearStartStep(h, y), step);
                Assert.Greater(OWCalendar.YearStartStep(h, y + 1), step);
            }
            // One step per month, a festival every year: the old seed was off by half the step count.
            var dense = Read(@"{ version: 1, grain: 'day',
                bundles: { months: { names: ['a'], lengths: [1] } },
                intercalary: [{ name: 'F', after_month: 1, every_years: 1 }, { name: 'G', after_month: 0, every_years: 3 }] }");
            foreach (long step in new long[] { 0, 7, -7, 5_000_000, -5_000_000 })
            {
                long y = OWCalendar.AbsoluteYear(dense, step);
                Assert.LessOrEqual(OWCalendar.YearStartStep(dense, y), step);
                Assert.Greater(OWCalendar.YearStartStep(dense, y + 1), step);
            }
        }

        // ---- A real world: Moppetopia's Treaty Reckoning (not in the JS suite) ----

        [Test]
        public void TreatyReckoning_Year453ReadsYear203YSL()
        {
            var cfg = Read(TreatyReckoningJson);
            CollectionAssert.IsEmpty(OWCalendar.Validate(cfg));
            Assert.AreEqual("Year 203 YSL", OWCalendar.FormatStep(cfg, 453));
            Assert.AreEqual("203 YSL", OWCalendar.FormatYearLabel(cfg, 453));
            Assert.AreEqual("Year 0 YSL", OWCalendar.FormatStep(cfg, 250)); // the pivot belongs to the up-era
            Assert.AreEqual("Year 1 BT", OWCalendar.FormatStep(cfg, 249)); // no year zero on the down side
            Assert.AreEqual(453, Step(OWCalendar.ParseDate(cfg, "Year 203 YSL")));
            Assert.AreEqual(249, Step(OWCalendar.ParseDate(cfg, "Year 1 BT")));
        }

        // ---- The profile's own words (schema-dist profiles/calendar.md, dist.31) ----

        [Test]
        public void Profile_ErasOrIntercalaryThatIsNotAList_IsNotACalendar()
        {
            const string year = @"{""version"": 1, ""grain"": ""year""}";
            foreach (var key in new[] { "eras", "intercalary" })
            foreach (var value in new JToken[] { new JValue(false), new JValue(0), new JValue("") })
            {
                var o = JObject.Parse(year);
                o[key] = value;
                Assert.IsNull(OWCalendar.ReadConfig(o), $"{key}: {value.ToString(Newtonsoft.Json.Formatting.None)} is not a list");
            }
            var nulls = JObject.Parse(year);
            nulls["eras"] = JValue.CreateNull();
            nulls["intercalary"] = JValue.CreateNull();
            Assert.IsNotNull(OWCalendar.ReadConfig(nulls), "null reads as absent");
        }

        [Test]
        public void Profile_AtEqualStarts_TheLaterOfOneDirectionWins()
        {
            // TS 4.42.2: latest start, then up over down, then the later in the list. "Down" is exactly
            // "down": a missing, null or other-spelled direction counts up.
            foreach (var b in new[] { @"""direction"": ""up""", @"""direction"": ""Up""", @"""direction"": null", @"""x"": 0" })
            {
                var cfg = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [
                    { ""name"": ""A"", ""start"": 0, ""end"": 10 },
                    { ""name"": ""B"", ""start"": 0, " + b + " } ] }");
                Assert.AreEqual("4 B", OWCalendar.FormatStep(cfg, 3), "two up eras at one start: the later in the list (" + b + ")");
            }

            var downs = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [
                { ""name"": ""A"", ""start"": 0, ""direction"": ""down"" },
                { ""name"": ""B"", ""start"": 0, ""direction"": ""down"" } ] }");
            Assert.AreEqual("3 B", OWCalendar.FormatStep(downs, -3), "two down eras at one start: the later in the list");
        }

        [Test]
        public void Profile_ADownEraCountsFromTheYearBeforeItsPivot_NoYearZeroMidYear()
        {
            // TS 4.42.2: counted from the year holding the step just before the pivot, which is year_base.
            var cfg = Read(@"{""version"": 1, ""grain"": ""day"",
                ""bundles"": { ""months"": { ""names"": [""Frost"", ""Thaw""], ""lengths"": [10, 10] } },
                ""eras"": [ { ""name"": ""Before"", ""abbrev"": ""BG"", ""start"": 5, ""direction"": ""down"" },
                            { ""name"": ""After"", ""abbrev"": ""AG"", ""start"": 5 } ] }");
            Assert.AreEqual(1, OWCalendar.BreakdownStep(cfg, 2).Year, "a mid-year pivot's own year is year 1, not 0");
            Assert.AreEqual(2, OWCalendar.BreakdownStep(cfg, -18).Year, "the year before it is year 2");

            var boundary = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [
                { ""name"": ""Before"", ""start"": 0, ""direction"": ""down"" }, { ""name"": ""After"", ""start"": 0 } ] }");
            Assert.AreEqual(1, OWCalendar.BreakdownStep(boundary, -1).Year, "a pivot on a year's first step reads as it always did");

            // And a date read aloud parses back to its own step, on both sides of the pivot and on a boundary pivot.
            foreach (var step in new long[] { 2, 4, -18, -1, 5, 7, 25 })
                Assert.AreEqual(step, Step(OWCalendar.ParseDate(cfg, OWCalendar.FormatStep(cfg, step))), "round trip at " + step);
            foreach (var step in new long[] { -1, -5, 0, 3 })
                Assert.AreEqual(step, Step(OWCalendar.ParseDate(boundary, OWCalendar.FormatStep(boundary, step))), "boundary round trip at " + step);
        }

        [Test]
        public void Profile_ADatePastTheExactRange_IsAPlainNumberInEveryLabel()
        {
            // An era starting at -(2^53 - 1): step 0 shows year 2^53 there, past the safe integers (serial 149's
            // era-starting-at-the-line case). The fixture reads FormatStep and BreakdownStep; the two labels follow it.
            var cfg = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [{""name"": ""Long"", ""abbrev"": ""L"", ""start"": -9007199254740991}]}");
            Assert.IsTrue(OWCalendar.IsPastExactRange(cfg, 0));
            Assert.AreEqual("0", OWCalendar.FormatYearLabel(cfg, 0), "the year label is the plain step, never a rounded year");
            Assert.AreEqual("0", OWCalendar.FormatMidLabel(cfg, 0), "the mid label too");
            Assert.IsFalse(OWCalendar.IsPastExactRange(cfg, -9007199254740991L), "the era's first year is inside the range");
            Assert.AreEqual("1 L", OWCalendar.FormatYearLabel(cfg, -9007199254740991L), "and is worded");
        }

        // ---- Integer answers past 2^53: exact or absent, never wrapped (gaming decision 139) ----
        // Every expected number is exact, worked in Python's big integers. WIDE is the fixture's
        // year-length-at-the-safe-integers-line: months of 2^52 and 2^52 - 2 days and Yule between, a year of 2^53 - 1.

        const long B = 9007199254740991L;
        const string WideJson = @"{""version"": 1, ""grain"": ""day"", ""bundles"": {""months"": {""names"": [""A"", ""B""],
            ""lengths"": [4503599627370496, 4503599627370494]}}, ""intercalary"": [{""name"": ""Yule"", ""after_month"": 1}]}";
        const string LongJson = @"{""version"": 1, ""grain"": ""year"", ""eras"": [{""name"": ""Long"", ""abbrev"": ""L"",
            ""start"": -9007199254740991}, {""name"": ""Down"", ""start"": 0, ""direction"": ""down""}]}";

        /// <summary>12 months of 30 days, a week of 7, a leap day after the last month every 4 years except 100 and 400.</summary>
        static CalendarConfig Thirties(bool inWeek) => Read(@"{""version"": 2, ""grain"": ""day"", ""bundles"": {""months"": {
            ""names"": [""M1"", ""M2"", ""M3"", ""M4"", ""M5"", ""M6"", ""M7"", ""M8"", ""M9"", ""M10"", ""M11"", ""M12""],
            ""lengths"": [30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30, 30]}, ""week"": {""length"": 7,
            ""names"": [""d1"", ""d2"", ""d3"", ""d4"", ""d5"", ""d6"", ""d7""]}}, ""intercalary"": [{""name"": ""Leap"",
            ""after_month"": 12, ""every_years"": 4, ""except"": [100, 400], ""in_week"": " + (inWeek ? "true" : "false") + "}]}");

        /// <summary>One day a year and a leap day every 3 years, offset 2^53 - 1.</summary>
        static CalendarConfig Threes => Read(@"{""version"": 2, ""grain"": ""day"", ""bundles"": {""months"": {""names"": [""A""],
            ""lengths"": [1]}}, ""intercalary"": [{""name"": ""Leap"", ""after_month"": 1, ""every_years"": 3, ""offset"": 9007199254740991}]}");

        static object Answer(ParseResult r) => r.IsError ? (object)("error: " + r.Error) : r.Step;

        [Test]
        public void Wide_TheYearOfAStepNearEitherEnd_IsExact()
        {
            var wide = Read(WideJson);
            Assert.AreEqual(1024, OWCalendar.AbsoluteYear(wide, long.MaxValue), "the top step lies in year 1024 (a wrapped start read 11024)");
            Assert.AreEqual(-1025, OWCalendar.AbsoluteYear(wide, long.MinValue), "the bottom step lies in year -1025");
            var thirties = Thirties(true);
            Assert.AreEqual(25603231259095680L, OWCalendar.AbsoluteYear(thirties, long.MaxValue), "the leap calendar's top year");
            Assert.AreEqual(-25603231259095681L, OWCalendar.AbsoluteYear(thirties, long.MinValue), "its bottom year");
            Assert.AreEqual(25603231259095680L, OWCalendar.DisplayYear(thirties, long.MaxValue, null), "shown with no era");
            var one = Read(@"{""version"": 1, ""grain"": ""year""}");
            Assert.AreEqual(long.MaxValue, OWCalendar.AbsoluteYear(one, long.MaxValue), "a year of one step: the top step is its own year");
            Assert.AreEqual(long.MinValue, OWCalendar.AbsoluteYear(one, long.MinValue), "and the bottom one");
            var skipping = Thirties(false);
            Assert.AreEqual("d7", OWCalendar.WeekdayForStep(skipping, long.MaxValue), "the top step's weekday, past every leap day the week skips");
            Assert.AreEqual("d6", OWCalendar.WeekdayForStep(skipping, long.MaxValue - 1), "the step before it");
            Assert.AreEqual("d1", OWCalendar.WeekdayForStep(skipping, long.MinValue), "the bottom step's, in a year that opens below a long");
            Assert.AreEqual(9223372036854774784L, Answer(OWCalendar.ParseDate(wide, "A 1", long.MaxValue)), "a date in the year of a now at the top");
        }

        [Test]
        public void Wide_TheLeapCheck_IsExactForEveryYear()
        {
            var threes = Threes;
            var leap = threes.Intercalary[0];
            foreach (var (y, on) in new[] { (long.MaxValue, false), (long.MaxValue - 1, false), (long.MaxValue - 2, true), (long.MinValue, false), (long.MinValue + 1, true) })
            {
                Assert.AreEqual(on, OWCalendar.IntercalaryInYear(threes, leap, y), "year " + y + ": (year + offset) mod 3 is 0");
                Assert.AreEqual(on ? 2 : 1, OWCalendar.YearLength(threes, y), "year " + y + "'s length");
            }
            Assert.AreEqual(9223372036854775806L, OWCalendar.YearStartStep(threes, 6917529027641081855L), "the last year that opens inside a long");
            Assert.AreEqual(long.MinValue, OWCalendar.YearStartStep(threes, -6917529027641081856L), "the first, opening on -2^63 itself");
        }

        [Test]
        public void Wide_ADatePastALong_HasNoMonthStartAndNoParse()
        {
            var wide = Read(WideJson);
            CollectionAssert.AreEqual(new[] { 9214364837600033793L, 9218868437227404290L }, OWCalendar.MonthStartSteps(wide, 1023).Select(m => m.Step), "year 1023, inside");
            CollectionAssert.AreEqual(new[] { -9223372036854774784L, -9218868437227404287L }, OWCalendar.MonthStartSteps(wide, -1024).Select(m => m.Step), "year -1024, inside");
            foreach (var y in new[] { 1024L, 1372, 2000, -1025, long.MaxValue, long.MinValue })
                Assert.IsEmpty(OWCalendar.MonthStartSteps(wide, y), "year " + y + ": a month opens past a long (TS: rounded)");
            Assert.AreEqual(9223372036854774784L, Answer(OWCalendar.ParseDate(wide, "Year 1024")), "year 1024 opens inside");
            Assert.AreEqual(9223372036854774784L, Answer(OWCalendar.ParseDate(wide, "A 1 1024")), "its first day");
            foreach (var s in new[] { "Year 1025", "Year 1372", "B 1 1024", "Yule 1024", "Year 9223372036854775807", "Year -1025" })
                Assert.AreEqual("error: unrecognized: \"" + s + "\"", Answer(OWCalendar.ParseDate(wide, s)), s + ": past a long, refused");
            Assert.AreEqual("error: unrecognized: \"B 1\"", Answer(OWCalendar.ParseDate(wide, "B 1", long.MaxValue)), "month B in the year of a now at the top");
            var lng = Read(LongJson);
            Assert.AreEqual(9214364837600034815L, Answer(OWCalendar.ParseDate(lng, "9223372036854775807 L")), "Long's year 2^63 - 1, inside");
            Assert.AreEqual("error: not a date in Long", Answer(OWCalendar.ParseDate(lng, "-9223372036854775807 L")),
                "Long's year -(2^63 - 1) lies below a long, outside Long; its year index lands in Down (a wrapped one landed in Long)");
            var open = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [{""name"": ""Age"", ""start"": 10}]}");
            Assert.AreEqual("error: unrecognized: \"9223372036854775807 Age\"", Answer(OWCalendar.ParseDate(open, "9223372036854775807 Age")),
                "an open era holds the date past the top: refused");
            var closed = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [{""name"": ""Age"", ""start"": 10, ""end"": 100}]}");
            Assert.AreEqual(long.MaxValue, Answer(OWCalendar.ParseDate(closed, "9223372036854775807 Age")),
                "a closed era does not: the year index is read, in no era");
        }

        [Test]
        public void Wide_AnIntegerPastALong_Throws()
        {
            var wide = Read(WideJson);
            Assert.AreEqual(9223372036854774784L, OWCalendar.YearStartStep(wide, 1024), "year 1024 opens inside");
            Assert.AreEqual(-9223372036854774784L, OWCalendar.YearStartStep(wide, -1024), "year -1024 opens inside");
            foreach (var y in new[] { 1025L, 1372, -1025, long.MaxValue, long.MinValue })
                Assert.Throws<System.OverflowException>(() => OWCalendar.YearStartStep(wide, y), "year " + y + " opens past a long: never a wrapped step");
            var lng = Read(LongJson);
            Assert.AreEqual(9214364837600034815L, OWCalendar.AbsYearForEraYear(lng, lng.Eras[0], long.MaxValue), "Long's year 2^63 - 1, inside");
            Assert.AreEqual(-long.MaxValue, OWCalendar.AbsYearForEraYear(lng, lng.Eras[1], long.MaxValue), "Down's year 2^63 - 1, inside");
            Assert.Throws<System.OverflowException>(() => OWCalendar.AbsYearForEraYear(lng, lng.Eras[0], long.MinValue), "Long's year -2^63 lies below a long (it wrapped to a positive)");
            Assert.Throws<System.OverflowException>(() => OWCalendar.AbsYearForEraYear(lng, lng.Eras[1], long.MinValue), "Down's year -2^63 is 2^63, past the top");
            var down = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [{""name"": ""Down"", ""start"": 0, ""direction"": ""down""}]}");
            Assert.AreEqual(5, OWCalendar.DisplayYear(down, -5, down.Eras[0]), "Down shows step -5 as year 5");
            Assert.Throws<System.OverflowException>(() => OWCalendar.DisplayYear(down, long.MinValue, down.Eras[0]), "and the bottom step as 2^63: past a long");
            var up = Read(@"{""version"": 1, ""grain"": ""year"", ""eras"": [{""name"": ""Up"", ""start"": 9007199254740991}]}");
            Assert.AreEqual(9214364837600034817L, OWCalendar.DisplayYear(up, long.MaxValue, up.Eras[0]), "Up's year of the top step, inside");
            Assert.Throws<System.OverflowException>(() => OWCalendar.DisplayYear(up, long.MinValue, up.Eras[0]), "Up's year of the bottom step lies below a long");
        }

        [Test]
        public void Wide_ADurationOfTheSmallestLong_IsSpokenAsTheDoubleIs()
        {
            var wide = Read(WideJson);
            Assert.AreEqual(OWCalendar.FormatDuration(wide, (double)long.MinValue), OWCalendar.FormatDuration(wide, long.MinValue), "no OverflowException from Math.Abs");
            var plain = Read(@"{""version"": 1, ""grain"": ""day""}");
            Assert.AreEqual(OWCalendar.FormatDuration(plain, (double)long.MinValue), OWCalendar.FormatDuration(plain, long.MinValue), "with no year");
            Assert.AreEqual("9223372036854775807 days", OWCalendar.FormatDuration(plain, long.MinValue + 1), "the next long is whole");
        }
    }
}
