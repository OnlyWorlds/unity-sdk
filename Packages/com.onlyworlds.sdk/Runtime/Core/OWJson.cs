using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// The SDK's single JSON configuration. Every read and write goes through these settings.
    /// </summary>
    public static class OWJson
    {
        /// <summary>
        /// Serializer settings for the OnlyWorlds v2 wire format.
        /// </summary>
        /// <remarks>
        /// <c>NullValueHandling.Include</c> is deliberate and load-bearing: an unset nullable field
        /// must reach the wire as explicit <c>null</c>. Switching this to Ignore would turn every
        /// "the author unset this" into "leave it alone", silently.
        /// </remarks>
        public static JsonSerializerSettings Settings => BuildSettings();

        /// <summary>
        /// A fresh settings instance per call. Deliberately NOT a shared mutable static.
        /// </summary>
        /// <remarks>
        /// A static settings object with a mutable Converters collection is a live hazard: any
        /// consumer inserting a converter at index 0 wins over ours, and an int converter placed
        /// there turns unset into <c>{"level":0}</c> -- the exact null-to-zero collapse this whole
        /// type exists to prevent, silently, for every caller in the process.
        /// </remarks>
        private static JsonSerializerSettings BuildSettings() => new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Include,

            // Pinned explicitly. DefaultValueHandling.Ignore would OMIT unset fields entirely --
            // the converter never even runs -- and omission on a destructive PATCH means the
            // user's deliberate clear is silently dropped. Pinning NullValueHandling alone does
            // not protect the write path; this is the other half of the same guarantee.
            DefaultValueHandling = DefaultValueHandling.Include,

            // MissingMemberHandling stays at its default (Ignore) ONLY because unmodeled fields are
            // captured by the extensions bag via [JsonExtensionData] on the element base -- they are
            // not dropped. The March build set Ignore with no extensions bag, which silently
            // destroyed other tools' x_* state on every write-back. If the extensions bag is ever
            // removed, this line becomes a data-loss bug.
            MissingMemberHandling = MissingMemberHandling.Ignore,

            DateParseHandling = DateParseHandling.None,
            Converters = { new SerializableNullableConverterFactory() },

            // The standard's depth (OW-25), not Newtonsoft's default of 64: what the readers read, the typed models hold.
            MaxDepth = MaxDepth,
        };

        /// <summary>
        /// The deepest an object or array may sit in a JSON text the SDK reads, the text's top value at 1 (the folder
        /// format's OW-25; the TypeScript SDK's <c>OUTSIDE_JSON_MAX_DEPTH</c>). A text nested deeper is refused by name
        /// (<see cref="TooDeep"/>).
        /// </summary>
        public const int MaxDepth = 200;

        /// <summary>
        /// The name of the refusal of a text nested past <see cref="MaxDepth"/> (<see cref="OWTooDeepException"/>): the
        /// word the TypeScript SDK's and the Python package's folder readers skip such a file by.
        /// </summary>
        public const string TooDeep = "too_deep";

        /// <summary>
        /// Serializes with <see cref="Settings"/>, as <c>JsonConvert.SerializeObject</c> does, except that every
        /// finite double and float is written as <c>JSON.stringify</c> writes it.
        /// </summary>
        /// <remarks>
        /// Newtonsoft's own spelling is the runtime's <c>"R"</c>, and under Unity's Mono that writes seventeen digits
        /// where sixteen read back (<c>0.33333333333333331</c>) and some strings that an exact reader (the server, npm) reads
        /// as the neighbouring double (<c>51.672104437815896</c> for <c>51.6721044378159</c>). An integral double is
        /// written without <c>.0</c> (<c>1</c>) and both zeros as <c>0</c>, as <c>JSON.stringify</c> writes them;
        /// integers, strings, NaN and the infinities are written as before.
        /// </remarks>
        public static string Serialize(object value)
        {
            var serializer = JsonSerializer.CreateDefault(Settings);
            var buffer = new StringWriter(new StringBuilder(256), CultureInfo.InvariantCulture);
            using (var writer = new OWJsNumberWriter(buffer))
            {
                writer.Formatting = serializer.Formatting;
                serializer.Serialize(writer, value, null);
            }

            return buffer.ToString();
        }

        /// <summary>
        /// A token as compact JSON text, as <c>token.ToString(Formatting.None)</c> writes it, except that every finite
        /// double and float is written as <c>JSON.stringify</c> writes it. Every text the SDK keeps and reads back (the
        /// cache, an extension's raw JSON) is written through this; a request body through <see cref="WriteBody"/>.
        /// </summary>
        /// <remarks>
        /// Writer and reader go together: once <see cref="ParseObject"/> reads exactly, a text written with the
        /// runtime's <c>"R"</c> would no longer always read back as the double it came from.
        /// </remarks>
        internal static string Write(JToken token)
        {
            if (token == null) throw new ArgumentNullException(nameof(token));
            var buffer = new StringWriter(CultureInfo.InvariantCulture);
            using (var writer = new OWJsNumberWriter(buffer) { Formatting = Formatting.None })
            {
                token.WriteTo(writer);
            }

            return buffer.ToString();
        }

        /// <summary>The deepest request body the server's reader takes, its top counted as 1 (it answers 422 past it).</summary>
        internal const int BodyMaxDepth = 256;

        /// <summary>
        /// A request body as compact JSON text, as <see cref="Write"/> writes it, or an <see cref="ArgumentException"/>
        /// before anything is sent, in the TypeScript SDK's words (4.219.2 and 4.219.3), for the two bodies the server cannot
        /// read as written:
        /// <list type="bullet">
        /// <item>nested more than <see cref="BodyMaxDepth"/> (256) deep, an object or array at the top at 1: the server's reader
        /// of a body takes no more. What the server stores is held to 16 levels (<see cref="MaxDepth"/> is what a
        /// reader reads), counted from the element a value sits in (inside a bulk item too), and the server refuses past that
        /// by name, so no value the server would store is refused here.</item>
        /// <item>a NaN or an infinity anywhere in it, named with its place (a dotted path, a list index in brackets:
        /// <c>items[1].element.x_weight</c>). Written as <c>null</c>, it would clear the field without a word.</item>
        /// </list>
        /// A body with both is refused for its depth. Every body the client sends is written through this.
        /// </summary>
        internal static string WriteBody(JToken token)
        {
            if (token == null) throw new ArgumentNullException(nameof(token));
            RefuseBody(token);
            return Write(token);
        }

        /// <summary>
        /// The body walked with a stack of its own, in the order it is written: past <see cref="BodyMaxDepth"/> it is
        /// refused at once; the first non-finite number met is refused after the whole walk.
        /// </summary>
        private static void RefuseBody(JToken body)
        {
            string nonFinite = null;
            var stack = new Stack<(JToken Value, int Parent, string Place)>();
            stack.Push((body, 0, ""));
            while (stack.Count > 0)
            {
                var (value, parent, place) = stack.Pop();
                if (value is JContainer container)
                {
                    var depth = parent + 1;
                    if (depth > BodyMaxDepth)
                    {
                        throw new ArgumentException(
                            $"a request body is nested more than {BodyMaxDepth.ToString(CultureInfo.InvariantCulture)} deep (an "
                            + "object or list at the top is depth 1), past what onlyworlds.com reads. Nothing was sent.");
                    }

                    if (container is JObject obj)
                    {
                        var properties = new List<JProperty>(obj.Properties());
                        for (var i = properties.Count - 1; i >= 0; i--)
                        {
                            var key = properties[i].Name;
                            stack.Push((properties[i].Value, depth, place.Length == 0 ? key : place + "." + key));
                        }
                    }
                    else if (container is JArray array)
                    {
                        for (var i = array.Count - 1; i >= 0; i--)
                            stack.Push((array[i], depth, place + "[" + i.ToString(CultureInfo.InvariantCulture) + "]"));
                    }
                }
                else if (nonFinite == null && value is JValue number && NonFiniteText(number.Value) is string text)
                {
                    nonFinite = text + " at " + (place.Length == 0 ? "the top" : place);
                }
            }

            if (nonFinite != null)
            {
                throw new ArgumentException(
                    $"a request body holds {nonFinite}, which JSON cannot carry: send a finite number, or null to clear the "
                    + "field. Nothing was sent.");
            }
        }

        /// <summary>A NaN or an infinity as JavaScript's <c>String(value)</c> spells it, or null for any other value.</summary>
        private static string NonFiniteText(object value)
        {
            double d;
            if (value is double asDouble) d = asDouble;
            else if (value is float asFloat) d = asFloat;
            else return null;

            if (double.IsNaN(d)) return "NaN";
            if (double.IsPositiveInfinity(d)) return "Infinity";
            if (double.IsNegativeInfinity(d)) return "-Infinity";
            return null;
        }

        /// <summary>
        /// Parses JSON text into a <see cref="JObject"/> <b>without coercing any value</b>. Use this,
        /// never <c>JObject.Parse</c>, for anything that can be written back or cached as text.
        /// </summary>
        /// <remarks>
        /// <c>JObject.Parse</c> defaults <c>DateParseHandling</c> to <c>DateTime</c>: an ISO-8601
        /// string such as <c>"2026-09-04T20:36:14.605251+00:00"</c> comes back as a DateTime token
        /// and re-serializes in the machine's local zone (<c>…T22:36:14.605251+02:00</c> here).
        /// Same instant, different bytes, and a whole-repository diff whose content depends on
        /// which machine ran the write. Measured 2026-09-07 across all 4,769 files of a real world.
        /// Large integers stay integers (<c>FloatParseHandling.Double</c>) for the same reason.
        /// <para>
        /// A number with a fraction or an exponent is read to the nearest double, ties to even, exactly, on every
        /// runtime (<see cref="OWExactReader"/>): Newtonsoft reads it with the runtime's <c>double.TryParse</c>, and
        /// Unity's Mono misreads ordinary numbers that the server and npm write (<c>263.2953629956518</c>, one step off).
        /// </para>
        /// <para>
        /// The text is one value and nothing after it but whitespace (folder spec §4.8): a second value, a comment or any
        /// other character after the object is refused (<see cref="OWContentAfterValueException"/>), where
        /// <c>JObject.Load</c> alone would hand back the first object of <c>{"id": "c-9"} {"hidden": true}</c>.
        /// </para>
        /// </remarks>
        public static JObject ParseObject(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            using (var reader = new OWExactReader(text))
            {
                reader.DateParseHandling = DateParseHandling.None;
                reader.FloatParseHandling = FloatParseHandling.Double;
                var value = JObject.Load(reader);
                reader.RefuseContentAfterValue();
                return value;
            }
        }

        /// <summary>
        /// Deserializes with <see cref="Settings"/>, as <c>JsonConvert.DeserializeObject</c> does, reading every double
        /// exactly as <see cref="ParseObject"/> does: an element's <c>x_</c> doubles as much as a typed field. Content
        /// after the value is refused as <see cref="ParseObject"/> refuses it, a comment and every character but JSON's
        /// whitespace included (Newtonsoft's own check passes over a comment and U+00A0).
        /// </summary>
        public static T Deserialize<T>(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            var serializer = JsonSerializer.CreateDefault(Settings);
            serializer.CheckAdditionalContent = false;
            using (var reader = new OWExactReader(json))
            {
                var value = serializer.Deserialize<T>(reader);
                reader.RefuseContentAfterValue();
                return value;
            }
        }

        /// <summary>
        /// <c>JToken.Parse</c> with its own settings (an ISO-8601 string still becomes a date token, as it did at the
        /// one caller), reading every double exactly, and refusing content after the value as <see cref="ParseObject"/>
        /// does.
        /// </summary>
        internal static JToken ParseToken(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            using (var reader = new OWExactReader(text))
            {
                var token = JToken.ReadFrom(reader);
                reader.RefuseContentAfterValue();
                return token;
            }
        }

        /// <summary>A reader over <paramref name="text"/> that reads every double exactly, for a caller with its own settings.</summary>
        internal static JsonTextReader Reader(string text) => new OWExactReader(text);

        /// <summary>
        /// A live, statically-typed reference to the closed generic forms the schema uses, so the
        /// IL2CPP linker cannot strip them.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This must be a REACHABLE static field, not an uncalled method. An uncalled
        /// <c>internal static void AotHint()</c> -- the first attempt -- roots nothing; the linker
        /// removes it along with everything it referenced. A static field initialized in a type
        /// that is itself constructed on every serialize call is genuinely reachable.
        /// </para>
        /// <para>
        /// The schema's 70 nullable scalars are all integers today. A nullable float or bool would
        /// need its own entry here, and would fail ONLY on an IL2CPP build (iOS/Android/WebGL) --
        /// never in the editor, which is what makes it worth pinning deliberately.
        /// </para>
        /// <para>
        /// UNVALIDATED against a real IL2CPP build. Verify before shipping to a stripped platform.
        /// </para>
        /// </remarks>
        [UnityEngine.Scripting.Preserve]
        private static readonly SerializableNullableConverter<int> AotIntConverter =
            new SerializableNullableConverter<int>();

        /// <summary>Prevents the AOT anchor from being considered unused.</summary>
        [UnityEngine.Scripting.Preserve]
        internal static object AotAnchor => AotIntConverter;

        /// <summary>
        /// The name of the one refusal for a number the reader cannot hold (<see cref="OWNumberOutOfRangeException"/>):
        /// the word the TypeScript SDK's and the Python package's folder readers skip such a file by.
        /// </summary>
        public const string NumberOutOfRange = "number_out_of_range";
    }

    /// <summary>
    /// A JSON number the reader cannot hold, refused by name (<see cref="OWJson.NumberOutOfRange"/>): an integer of more
    /// than 380 characters, its sign counted, or a number past the largest double (<c>1e400</c>). JSON has no form for an
    /// infinity, and a value read as one would be written back as another (<c>null</c>, or a string).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every reader of the SDK throws it where Newtonsoft threw a bare <see cref="JsonReaderException"/> (its inner
    /// exception), so a caller that catches <see cref="JsonException"/> still catches it. <see cref="JsonReaderException.Path"/>
    /// is the number's place in the text (<c>data[1].x_n</c> in a page). A folder or a <c>.owworld</c> skips such a file
    /// and serves the rest, its <see cref="OWSkippedFile.Reason"/> starting with the word; a <c>world.json</c> or an
    /// export file holding one is refused by it; a response holding one throws this, its message naming the request.
    /// </para>
    /// <para>
    /// The TypeScript SDK's folder reader (4.195.0) and the Python package's (0.143.0) skip such a file by the same word;
    /// where each draws the line differs (TypeScript: any number a double cannot hold, an integer from 309 digits; Python: an
    /// integer of more than 4,300 digits), and no profile says yet.
    /// </para>
    /// </remarks>
    public sealed class OWNumberOutOfRangeException : JsonReaderException
    {
        /// <summary>Always <see cref="OWJson.NumberOutOfRange"/>.</summary>
        public string Reason => OWJson.NumberOutOfRange;

        private OWNumberOutOfRangeException(string message, string path, int lineNumber, int linePosition, Exception inner)
            : base(message, path, lineNumber, linePosition, inner)
        {
        }

        /// <summary>The refusal of <paramref name="literal"/>, found at <paramref name="path"/>.</summary>
        internal static OWNumberOutOfRangeException Of(string literal, string path, int lineNumber, int linePosition, Exception inner)
            => new OWNumberOutOfRangeException(
                $"A number too large for this reader to hold ({OWJson.NumberOutOfRange}): {Shown(literal)}. "
                + $"Path '{path}', line {lineNumber}, position {linePosition}.",
                path, lineNumber, linePosition, inner);

        /// <summary>The same refusal, its message saying where the text came from (a request, a file).</summary>
        internal OWNumberOutOfRangeException At(string where)
            => new OWNumberOutOfRangeException(where + ": " + Message, Path, LineNumber, LinePosition, this);

        /// <summary>A long literal shortened, with its length: a 4,301-digit number is not a message.</summary>
        private static string Shown(string literal)
            => literal.Length <= 40
                ? literal
                : literal.Substring(0, 12) + "..." + literal.Substring(literal.Length - 4)
                  + " (" + literal.Length.ToString(CultureInfo.InvariantCulture) + " characters)";
    }

    /// <summary>
    /// A JSON text with content after its one value (folder spec §4.8): a second value, a comment, or any character but
    /// JSON's whitespace (space, tab, LF, CR). <c>{"id": "c-9"} {"hidden": true}</c> is read by no reader of the SDK, since
    /// one that took the first object would serve as visible what its writer meant hidden.
    /// </summary>
    /// <remarks>
    /// A <see cref="JsonReaderException"/>, so a caller that catches <see cref="JsonException"/> still catches it. Its
    /// <see cref="JsonReaderException.LineNumber"/> and <see cref="JsonReaderException.LinePosition"/> are where the
    /// content starts (both from 1). A folder or a <c>.owworld</c> skips such a file and serves the rest, its
    /// <see cref="OWSkippedFile.Reason"/> starting "content after the JSON value"; a <c>world.json</c> or an export file
    /// holding one is refused; a response holding one throws this, its message naming the request.
    /// </remarks>
    internal sealed class OWContentAfterValueException : JsonReaderException
    {
        private OWContentAfterValueException(string message, int lineNumber, int linePosition, Exception inner)
            : base(message, "", lineNumber, linePosition, inner)
        {
        }

        /// <summary>The words a skipped file's reason and a refusal's message carry.</summary>
        internal const string Words = "content after the JSON value";

        /// <summary>The refusal of <paramref name="found"/>, the first character after the value that is not whitespace.</summary>
        internal static OWContentAfterValueException Of(char found, int lineNumber, int linePosition)
            => new OWContentAfterValueException(
                $"Not one JSON value: {Words} at line {lineNumber.ToString(CultureInfo.InvariantCulture)}, position "
                + $"{linePosition.ToString(CultureInfo.InvariantCulture)} ({Shown(found)}). A JSON text holds one value and "
                + "nothing after it but whitespace, so it is not read.",
                lineNumber, linePosition, null);

        /// <summary>The same refusal, its message saying where the text came from (a request, a file).</summary>
        internal OWContentAfterValueException At(string where)
            => new OWContentAfterValueException(where + ": " + Message, LineNumber, LinePosition, this);

        private static string Shown(char c)
            => c >= 0x21 && c <= 0x7E ? "'" + c + "'" : "U+" + ((int)c).ToString("X4", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A JSON text with an object or array nested past <see cref="OWJson.MaxDepth"/>, the text's top value at 1, refused
    /// by name (<see cref="OWJson.TooDeep"/>) where Newtonsoft threw a bare <see cref="JsonReaderException"/> (its inner
    /// exception).
    /// </summary>
    /// <remarks>
    /// A folder or a <c>.owworld</c> skips such a file and serves the rest, its <see cref="OWSkippedFile.Reason"/> starting
    /// with the word; a <c>world.json</c> or an export file nested that deep is refused by it. Objects and arrays both count,
    /// so a plain value inside the 200th is read. The line is the folder format's OW-25, measured in every reader.
    /// </remarks>
    public sealed class OWTooDeepException : JsonReaderException
    {
        /// <summary>Always <see cref="OWJson.TooDeep"/>.</summary>
        public string Reason => OWJson.TooDeep;

        internal OWTooDeepException(string path, int lineNumber, int linePosition, Exception inner)
            : base($"A JSON text nested more than {OWJson.MaxDepth.ToString(CultureInfo.InvariantCulture)} deep ({OWJson.TooDeep}), "
                   + $"at line {lineNumber.ToString(CultureInfo.InvariantCulture)}, position "
                   + $"{linePosition.ToString(CultureInfo.InvariantCulture)}: it is not read.",
                path, lineNumber, linePosition, inner)
        {
        }
    }
}
