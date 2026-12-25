// World calendars: which calendars a world holds, and the tolerant read of the field.
//
// Ported from @onlyworlds/sdk 4.23.0 src/calendar/index.ts (commit 60f08f3), which adapts Atlas's
// calendar-lens to any element shape; here the element shape is a JObject. A kernel change starts in the npm
// SDK and is ported here.
//
// The field: a calendar is an element (a Construct by convention) carrying `atlas_calendar`. Atlas owns the
// field, its meaning and its writes (its calendar design, sections 5 and 5b); every other tool reads it and
// never writes it. Detection keys on the field's presence, never on the supertype. Everything degrades to bare
// numbers: a missing, dangling or malformed calendar is null, never an error.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>A usable calendar found in a world.</summary>
    public sealed class WorldCalendar
    {
        /// <summary>The calendar element's id.</summary>
        public string Id { get; set; }
        /// <summary>The element's name: the calendar's display name.</summary>
        public string Name { get; set; }
        public CalendarConfig Config { get; set; }
    }

    /// <summary>Which calendars a world holds, over elements as JObjects.</summary>
    public static class OWCalendarLens
    {
        /// <summary>Atlas's field for a calendar's config (owned by Atlas: read it, never write it).</summary>
        public const string CalendarField = "atlas_calendar";

        /// <summary>The supertype Atlas gives a calendar Construct: convention and display only.</summary>
        public const string CalendarSupertype = "calendar";

        /// <summary>
        /// The tolerant `atlas_calendar` read: an object or a JSON string (another tool may serialize it; Atlas
        /// writes objects). Null for anything unusable. Read the field only through this: a reader that took
        /// objects alone would blank a string config. Pass the field's value (not the element).
        /// </summary>
        public static CalendarConfig ReadCalendarValue(JToken raw)
        {
            if (raw == null || raw.Type == JTokenType.Null || raw.Type == JTokenType.Undefined) return null;
            JToken value = raw;
            if (raw.Type == JTokenType.String)
            {
                value = ParseJson((string)raw);
                if (value == null) return null;
            }
            return OWCalendar.ReadConfig(value);
        }

        /// <summary>The calendar an element carries in its `atlas_calendar` field, or null.</summary>
        public static CalendarConfig ReadElementCalendar(JObject element)
        {
            return element == null ? null : ReadCalendarValue(element[CalendarField]);
        }

        /// <summary>
        /// Every usable calendar in the world: the elements with a valid `atlas_calendar`. A malformed config is
        /// skipped: a broken calendar is invisible, not an error.
        /// </summary>
        public static List<WorldCalendar> WorldCalendars(IEnumerable<JObject> elements)
        {
            var output = new List<WorldCalendar>();
            if (elements == null) return output;
            foreach (var el in elements)
            {
                if (el == null) continue;
                var config = ReadCalendarValue(el[CalendarField]);
                if (config == null) continue;
                // A name JavaScript reads as false (absent, null, "", 0, false) is no name, as the TS `el.name || ...`.
                var name = el["name"];
                output.Add(new WorldCalendar
                {
                    Id = Text(el["id"]),
                    Name = OWCalendarJs.Truthy(name) ? Text(name) : "(unnamed calendar)",
                    Config = config,
                });
            }
            return output;
        }

        /// <summary>
        /// Resolve a CHOSEN calendar id against the elements. A null id (an explicit "no calendar"), a dangling
        /// id or an invalid config resolve to null: bare numbers. (The TypeScript SDK's resolveCalendar with a string or
        /// null activeId; for "never chosen", the TS `undefined`, use <see cref="ResolveCalendarNeverChosen"/>.) The id
        /// matches an element's id only when that is a string, as the TS `===` compares: an element whose id is the
        /// number 5 is not chosen by "5".
        /// </summary>
        public static WorldCalendar ResolveCalendar(IEnumerable<JObject> elements, string activeId)
        {
            if (string.IsNullOrEmpty(activeId) || elements == null) return null;
            var withTextIds = elements.Where(el => el != null && el["id"]?.Type == JTokenType.String);
            foreach (var c in WorldCalendars(withTextIds))
                if (c.Id == activeId) return c;
            return null;
        }

        /// <summary>
        /// Resolve when no calendar was ever chosen (the TS `activeId === undefined`). With
        /// <paramref name="fallbackToOnly"/> and exactly one calendar in the world, use it; with several, nothing
        /// is guessed; without the flag, bare numbers.
        /// </summary>
        public static WorldCalendar ResolveCalendarNeverChosen(IEnumerable<JObject> elements, bool fallbackToOnly = false)
        {
            if (!fallbackToOnly) return null;
            var all = WorldCalendars(elements);
            return all.Count == 1 ? all[0] : null;
        }

        private const string LensDeprecated =
            "Since 0.58.0. Leaves in 1.0. Use ResolveCalendar(elements, activeId), the same answers under the TypeScript "
            + "SDK's name (\"lens\" now names a cut of a world, not a chosen calendar).";

        private const string LensNeverChosenDeprecated =
            "Since 0.58.0. Leaves in 1.0. Use ResolveCalendarNeverChosen(elements, fallbackToOnly), the same answers under "
            + "the TypeScript SDK's name (\"lens\" now names a cut of a world, not a chosen calendar).";

        /// <summary>The old name of <see cref="ResolveCalendar"/>, with the same answers.</summary>
        /// <remarks>Deprecated since 0.58.0, leaves in 1.0, as the TypeScript SDK's resolveCalendarLens.</remarks>
        [Obsolete(LensDeprecated)]
        public static WorldCalendar ResolveLens(IEnumerable<JObject> elements, string activeId) =>
            ResolveCalendar(elements, activeId);

        /// <summary>The old name of <see cref="ResolveCalendarNeverChosen"/>, with the same answers.</summary>
        /// <remarks>Deprecated since 0.58.0, leaves in 1.0, as the TypeScript SDK's resolveCalendarLens.</remarks>
        [Obsolete(LensNeverChosenDeprecated)]
        public static WorldCalendar ResolveLensNeverChosen(IEnumerable<JObject> elements, bool fallbackToOnly = false) =>
            ResolveCalendarNeverChosen(elements, fallbackToOnly);

        /// <summary>The World's key that names its calendar: the id of the element that carries it.</summary>
        public const string WorldKey = "x_calendar";

        /// <summary>
        /// Which calendar speaks for a world (the calendar profile's "Which calendar speaks"). <paramref name="world"/>
        /// is the World's own keys (world.json, or the body GET /world returns). Its <see cref="WorldKey"/> names the
        /// element whose calendar speaks, by an id matched as written: when an element with that id carries a calendar
        /// that reads, the first such one speaks; anything else named (an id no element has, the id in another letter
        /// case, an element with no calendar or one that does not read, a value that is no string) gives null, never
        /// another calendar in its place. Named none (the key absent or null): the world's only calendar, or null when
        /// it holds several. A tool may keep its person's own pick over this (<see cref="ResolveCalendar"/>).
        /// </summary>
        public static WorldCalendar SpeakingCalendar(JObject world, IEnumerable<JObject> elements)
        {
            var named = world?[WorldKey];
            if (named == null || named.Type == JTokenType.Null || named.Type == JTokenType.Undefined)
                return ResolveCalendarNeverChosen(elements, fallbackToOnly: true);
            if (named.Type != JTokenType.String) return null;
            return ResolveCalendar(elements, (string)named);
        }

        /// <summary>
        /// When it is in a world: its now, a whole number of steps, or null where the world does not say (the calendar
        /// profile's "The world's now"). <paramref name="world"/> is the World's own keys: <c>world.json</c> in a folder
        /// says <c>time_current</c>, the body GET /world returns says <c>time_range_current</c>, and either is taken,
        /// <c>time_current</c> first.
        /// </summary>
        /// <remarks>
        /// A 0 says nothing, since it is what a world holds that nobody ever set, and neither does a key left out,
        /// <c>null</c> or anything that is no whole number: the other key is read then. So a world whose years run through
        /// 0 has no now at that one step, and a game that steps a world keeps its position somewhere besides
        /// <c>time_current</c>. A date somebody asks for (<see cref="OWLensOptions.AsOf"/>) is another matter: 0 is a date there.
        /// </remarks>
        public static long? WorldNow(JObject world)
        {
            foreach (var key in new[] { "time_current", "time_range_current" })
                if (world != null && world.TryGetValue(key, out var t) && OWLens.Whole(t, out var now) && now != 0) return now;
            return null;
        }

        static string Text(JToken t)
        {
            if (t == null || t.Type == JTokenType.Null || t.Type == JTokenType.Undefined) return null;
            return t.Type == JTokenType.String ? (string)t : OWJson.Write(t);
        }

        /// <summary>JSON.parse, or null when the text is not JSON. Dates stay strings (Newtonsoft would turn
        /// them into DateTime), and trailing content is refused as JSON.parse refuses it. Strict JSON only (the
        /// profile, dist.32): Newtonsoft alone also reads single quotes, bare names, comments, NaN, hex and trailing
        /// commas, so <see cref="StrictJson"/> checks the text first.</summary>
        static JToken ParseJson(string text)
        {
            if (!StrictJson.IsValid(text)) return null;
            try
            {
                using (var reader = OWJson.Reader(text))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    var token = JToken.ReadFrom(reader);
                    while (reader.Read())
                    {
                        if (reader.TokenType != JsonToken.Comment) return null;
                    }
                    return token;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// Whether a text is one JSON value by RFC 8259 and nothing else, as <c>JSON.parse</c> takes it: double-quoted
    /// strings and names, no comments, no trailing commas, numbers without hex, leading zeros, NaN or Infinity,
    /// whitespace of space, tab, LF and CR only. Reads the grammar, builds nothing.
    /// </summary>
    internal static class StrictJson
    {
        const int MaxDepth = 512;

        public static bool IsValid(string text)
        {
            if (text == null) return false;
            var i = 0;
            Ws(text, ref i);
            if (!Value(text, ref i, 0)) return false;
            Ws(text, ref i);
            return i == text.Length;
        }

        static void Ws(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
        }

        static bool Value(string s, ref int i, int depth)
        {
            if (i >= s.Length || depth > MaxDepth) return false;
            switch (s[i])
            {
                case '{': return Object(s, ref i, depth + 1);
                case '[': return Array(s, ref i, depth + 1);
                case '"': return String(s, ref i);
                case 't': return Literal(s, ref i, "true");
                case 'f': return Literal(s, ref i, "false");
                case 'n': return Literal(s, ref i, "null");
                default: return Number(s, ref i);
            }
        }

        static bool Object(string s, ref int i, int depth)
        {
            i++;
            Ws(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return true; }
            while (true)
            {
                if (i >= s.Length || s[i] != '"' || !String(s, ref i)) return false;
                Ws(s, ref i);
                if (i >= s.Length || s[i] != ':') return false;
                i++;
                Ws(s, ref i);
                if (!Value(s, ref i, depth)) return false;
                Ws(s, ref i);
                if (i >= s.Length) return false;
                if (s[i] == '}') { i++; return true; }
                if (s[i] != ',') return false;
                i++;
                Ws(s, ref i);
            }
        }

        static bool Array(string s, ref int i, int depth)
        {
            i++;
            Ws(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return true; }
            while (true)
            {
                if (!Value(s, ref i, depth)) return false;
                Ws(s, ref i);
                if (i >= s.Length) return false;
                if (s[i] == ']') { i++; return true; }
                if (s[i] != ',') return false;
                i++;
                Ws(s, ref i);
            }
        }

        static bool String(string s, ref int i)
        {
            i++;
            while (i < s.Length)
            {
                var c = s[i++];
                if (c == '"') return true;
                if (c < 0x20) return false;
                if (c != '\\') continue;
                if (i >= s.Length) return false;
                var e = s[i++];
                if (e == 'u')
                {
                    if (i + 4 > s.Length) return false;
                    for (var k = 0; k < 4; k++) if (!Uri.IsHexDigit(s[i + k])) return false;
                    i += 4;
                }
                else if ("\"\\/bfnrt".IndexOf(e) < 0) return false;
            }
            return false;
        }

        static bool Literal(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        static bool Number(string s, ref int i)
        {
            var start = i;
            if (i < s.Length && s[i] == '-') i++;
            if (i >= s.Length) return false;
            if (s[i] == '0') i++;
            else if (s[i] >= '1' && s[i] <= '9') Digits(s, ref i);
            else return false;
            if (i < s.Length && s[i] == '.')
            {
                i++;
                if (!Digits(s, ref i)) return false;
            }
            if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
            {
                i++;
                if (i < s.Length && (s[i] == '+' || s[i] == '-')) i++;
                if (!Digits(s, ref i)) return false;
            }
            return i > start;
        }

        static bool Digits(string s, ref int i)
        {
            var start = i;
            while (i < s.Length && s[i] >= '0' && s[i] <= '9') i++;
            return i > start;
        }
    }
}
