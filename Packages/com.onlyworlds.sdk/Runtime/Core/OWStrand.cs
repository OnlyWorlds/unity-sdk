// The strand profile (schema-dist profiles/strand.md): what a world is about, in miniature: a story or something that
// happened, a Character and a Location. The World's mark x_strand names them, and its member `character` tells which of
// two forms it is. With it, null included, a strand of three: each slot is what a person chose, and how the three belong
// together is read off the links as ties. Without it the older strand of five: a story, one of its events and one of that
// event's Locations, the story's `protagonist`, and where that Character is now.
//
// Written from the profile and its conformance fixture, profiles/strand.fixture.json, which is this file's own test
// (OWStrandTests); keel's reader (elements/strand.py, strand_of) and the packages' (the TypeScript SDK's strandOf, the
// Python package's strand_of) answer the same cases. Who sees what is the lens reader's own reading (OWLens's view),
// never a second copy.

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>A filled strand slot: the element's id, its type and its name as the reader is served it.</summary>
    public sealed class OWStrandSlot
    {
        internal OWStrandSlot(string id, string type, string name)
        {
            Id = id;
            Type = type;
            Name = name;
        }

        /// <summary>The element's id.</summary>
        public string Id { get; }

        /// <summary>
        /// The kind the slot holds, in the standard's lowercase word (serial 133): <c>narrative</c>, <c>event</c>,
        /// <c>location</c>, <c>character</c>, and <c>location</c> for <see cref="OWStrand.Now"/>. A reader handed the
        /// strand alone fetches the id by its type.
        /// </summary>
        public string Type { get; }

        /// <summary>Its name as served; empty when it has none.</summary>
        public string Name { get; }

        /// <summary>The profile's <c>{id, type, name}</c>.</summary>
        public JObject ToJson() => new JObject { ["id"] = Id, ["type"] = Type, ["name"] = Name };
    }

    /// <summary>
    /// One way two things of a strand of three belong together: the element <see cref="From"/> names the element
    /// <see cref="To"/> in its link <see cref="Field"/>.
    /// </summary>
    public sealed class OWStrandTie
    {
        internal OWStrandTie(string from, string field, string to)
        {
            From = from;
            Field = field;
            To = to;
        }

        /// <summary>The id of the element that holds the link.</summary>
        public string From { get; }

        /// <summary>The link field, in the standard's spelling: <c>protagonist</c>, <c>birthplace</c>, <c>founders</c>.</summary>
        public string Field { get; }

        /// <summary>The id of the element it names.</summary>
        public string To { get; }

        /// <summary>The profile's <c>{from, field, to}</c>.</summary>
        public JObject ToJson() => new JObject { ["from"] = From, ["field"] = Field, ["to"] = To };
    }

    /// <summary>
    /// A world's strand as one reader sees it (<see cref="Of"/>): what the world is about, whether then and now are one
    /// Location, and for a strand of three how its elements belong together (<see cref="Ties"/>). An empty slot is null,
    /// and an empty slot is what there is to make next, never an error.
    /// </summary>
    public sealed class OWStrand
    {
        /// <summary>The World's field that carries the mark: an object of ids.</summary>
        public const string MarkField = "x_strand";

        /// <summary>The members of the older form, a strand of five, in the profile's order; only <c>narrative</c> is required.</summary>
        public static readonly IReadOnlyList<string> Members = new[] { "narrative", "event", "location" };

        /// <summary>
        /// The members of a strand of three, in the profile's order: a story or an Event, a Character and a Location, at
        /// least one of them set. A mark is one when it has the member <c>character</c>, null included.
        /// </summary>
        public static readonly IReadOnlyList<string> MembersOfThree = new[] { "narrative", "event", "character", "location" };

        /// <summary>A strand of three's rows: every link field the standard has between its kinds, in the profile's order; many: a list.</summary>
        private static readonly (string From, string Field, string To, bool Many)[] TieRows =
        {
            ("narrative", "protagonist", "character", false),
            ("narrative", "antagonist", "character", false),
            ("narrative", "narrator", "character", false),
            ("narrative", "characters", "character", true),
            ("event", "characters", "character", true),
            ("character", "location", "location", false),
            ("character", "birthplace", "location", false),
            ("location", "founders", "character", true),
            ("narrative", "locations", "location", true),
            ("event", "locations", "location", true),
        };

        private OWStrand(OWStrandSlot narrative, OWStrandSlot @event, OWStrandSlot location, OWStrandSlot character,
            OWStrandSlot now, IReadOnlyList<OWStrandTie> ties = null)
        {
            Narrative = narrative;
            Event = @event;
            Location = location;
            Character = character;
            Now = now;
            Ties = ties;
            Same = now != null && location != null ? now.Id == location.Id : (bool?)null;
        }

        private OWStrand(OWStrandSlot narrative, OWStrandSlot @event, OWStrandSlot location, OWStrandSlot character,
            OWStrandSlot now, bool? same, IReadOnlyList<OWStrandTie> ties) : this(narrative, @event, location, character, now, ties)
        {
            Same = same;
        }

        /// <summary>The story: the Narrative the mark names.</summary>
        public OWStrandSlot Narrative { get; }

        /// <summary>The happening: the Event the mark names; in a strand of five, when it is in the story's <c>events</c>.</summary>
        public OWStrandSlot Event { get; }

        /// <summary>The Location the mark names; in a strand of five, when it is in the event's <c>locations</c>.</summary>
        public OWStrandSlot Location { get; }

        /// <summary>The Character the mark names; in a strand of five, the story's <c>protagonist</c>.</summary>
        public OWStrandSlot Character { get; }

        /// <summary>Where that Character is now: their <c>location</c>.</summary>
        public OWStrandSlot Now { get; }

        /// <summary>
        /// True when <see cref="Now"/> and <see cref="Location"/> are both filled with one id, false when with two, null
        /// otherwise. Ids, never names: two Locations may share a name.
        /// </summary>
        public bool? Same { get; }

        /// <summary>
        /// How the filled slots of a strand of three belong together, one for each link from one to another, in the
        /// profile's order; an empty list when there is none. Null on a strand of five and on an empty strand, which is how
        /// a holder of the answer alone tells the two forms apart.
        /// </summary>
        public IReadOnlyList<OWStrandTie> Ties { get; }

        /// <summary>True when no slot is filled: the world has not begun a strand, or this reader sees none of it.</summary>
        public bool IsEmpty => Narrative == null && Event == null && Location == null && Character == null && Now == null;

        /// <summary>
        /// The profile's <c>{narrative, event, location, character, now, same}</c>, an empty slot null, and <c>ties</c>
        /// after them on a strand of three.
        /// </summary>
        public JObject ToJson()
        {
            var json = new JObject
            {
                ["narrative"] = Slot(Narrative),
                ["event"] = Slot(Event),
                ["location"] = Slot(Location),
                ["character"] = Slot(Character),
                ["now"] = Slot(Now),
                ["same"] = Same.HasValue ? new JValue(Same.Value) : JValue.CreateNull(),
            };
            if (Ties != null) json["ties"] = new JArray(Ties.Select(tie => tie.ToJson()));
            return json;
        }

        /// <summary>
        /// A world's strand as <paramref name="reader"/> sees it: the profile's <c>strandOf(world, reader)</c>. One pure
        /// function over a world snapshot; it never writes, and never changes a body it is given.
        /// </summary>
        /// <param name="world">
        /// The World body (a <c>GET /world</c> answer or a folder's <c>world.json</c>); its <see cref="MarkField"/> is read
        /// as given. Null reads as no mark.
        /// </param>
        /// <param name="elements">
        /// The world's elements as its holder has them: the whole world (a folder, the owner's pull) for every rung but
        /// <see cref="OWLensRung.Served"/>, whose bodies are already a key's served view; a hidden one by its own
        /// <c>hidden</c> or by <paramref name="hiddenIds"/>.
        /// </param>
        /// <param name="reader">Who reads (<see cref="OWLensReader"/>); the owner reading as another is judged by that reader's rung.</param>
        /// <param name="open">True for a world open to anyone: only then does the public reader read anything of it.</param>
        /// <param name="hiddenIds">The world's own hidden list, beside each element's own mark; null for none.</param>
        /// <remarks>
        /// <para>
        /// <b>A strand of three</b> is a mark with the member <c>character</c>, null included. The story, the Event, the
        /// Character and the Location are the elements it names, each when it is of its kind and in the reader's view: no
        /// link is asked for, so a Character a person chose stands there whoever the story's <c>protagonist</c> is. With a
        /// story and an Event both named the story is read and the Event's slot is empty. <see cref="Ties"/> says how the
        /// filled slots belong together; an answer with no slot filled has none.
        /// </para>
        /// <para>
        /// <b>A strand of five</b> is any other mark, the older form, and hangs off its story: with none in the reader's
        /// view every slot is empty. The Event is filled when it is in the story's <c>events</c>, the Location when it is in
        /// that Event's <c>locations</c>, empty when the Event is, and the Character is the story's <c>protagonist</c>.
        /// </para>
        /// <para>
        /// <b>In both</b>, where they are now is the Character's <c>location</c> when it is a Location in the reader's view.
        /// No slot is filled from another: not the Character from the Event's <c>characters</c>, not the Location from where
        /// they are now, nor the reverse. A slot holds only its own kind, and a list is read for membership, never its order.
        /// </para>
        /// <para>
        /// <b>As served.</b> Each slot's links are read from the body the reader is served, so an element the reader knows
        /// only as a stub fills its own slot, and a link the reader may not see is not followed and is no tie.
        /// </para>
        /// <para>
        /// <b>The mark.</b> An object whose members are each a non-empty string id, null or absent, and null or absent reads
        /// as unset. A strand of three names at least one; a strand of five names its story. Any other shape is no mark, and
        /// the strand is empty: a bare string, an empty string, a number or an object for a member. An id that names no
        /// element in the reader's view is an empty slot: there is no id-format test here (a malformed id is the doctor's to
        /// name). A key the reader cannot resolve, as a folder or an export may hand on, reads as an empty strand and leaks
        /// nothing.
        /// </para>
        /// <para>
        /// <b>Shapes.</b> A multi-link that is not a list lists nothing, and a slot whose element has no name reads an
        /// empty string, never null.
        /// </para>
        /// </remarks>
        public static OWStrand Of(JObject world, IEnumerable<JToken> elements, OWLensReader reader, bool open = false,
            IEnumerable<string> hiddenIds = null)
        {
            if (reader == null) throw new ArgumentNullException(nameof(reader));
            var empty = new OWStrand(null, null, null, null, null);
            if (!(world?[MarkField] is JObject mark)) return empty;
            var three = mark.ContainsKey("character");
            if (!MemberOf(mark["narrative"], out var story) || !MemberOf(mark["event"], out var happening)
                || !MemberOf(mark["location"], out var then)) return empty;
            string chosen = null;
            if (three ? !MemberOf(mark["character"], out chosen) : story == null) return empty;

            if (reader.Rung == OWLensRung.Public && !open) return empty;

            var view = new OWLens.View(elements, reader, hiddenIds);
            bool Seen(string id, string kind) => id != null && view.Els.ContainsKey(id) && view.Sees(id) && view.TypeOf(id) == kind;
            // The slot's type is its kind word, never the stored spelling (serial 133): Seen matched the type folded.
            OWStrandSlot SlotOf(string id, string kind) =>
                new OWStrandSlot(id, kind, StringOf(view.Served(id)["name"]) ?? string.Empty);
            bool Listed(string holder, string field, string id) =>
                view.Served(holder)[field] is JArray list && list.Any(entry => StringOf(entry) == id);

            OWStrandSlot NowOf(string id)
            {
                var where = StringOf(view.Served(id)["location"]);
                return Seen(where, "location") ? SlotOf(where, "location") : null;
            }

            if (three)
            {
                // One opener: with both named the story is read and the Event is not, whether the story is in view or not.
                var slots = new Dictionary<string, OWStrandSlot>();
                foreach (var (kind, id) in new[] { ("narrative", story), ("event", story == null ? happening : null), ("character", chosen), ("location", then) })
                    if (Seen(id, kind)) slots[kind] = SlotOf(id, kind);
                if (slots.Count == 0) return empty; // one answer for every reader who sees nothing of it: no ties either
                var ties = TieRows.Where(row => slots.ContainsKey(row.From) && slots.ContainsKey(row.To)
                        && (row.Many ? Listed(slots[row.From].Id, row.Field, slots[row.To].Id)
                            : StringOf(view.Served(slots[row.From].Id)[row.Field]) == slots[row.To].Id))
                    .Select(row => new OWStrandTie(slots[row.From].Id, row.Field, slots[row.To].Id)).ToList();
                OWStrandSlot At(string kind) => slots.TryGetValue(kind, out var slot) ? slot : null;
                return new OWStrand(At("narrative"), At("event"), At("location"), At("character"),
                    At("character") == null ? null : NowOf(chosen), ties);
            }

            if (!Seen(story, "narrative")) return empty;

            OWStrandSlot @event = null, location = null, character = null, now = null;
            if (Seen(happening, "event") && Listed(story, "events", happening))
            {
                @event = SlotOf(happening, "event");
                if (Seen(then, "location") && Listed(happening, "locations", then)) location = SlotOf(then, "location");
            }

            var hero = StringOf(view.Served(story)["protagonist"]);
            if (Seen(hero, "character"))
            {
                character = SlotOf(hero, "character");
                now = NowOf(hero);
            }

            return new OWStrand(SlotOf(story, "narrative"), @event, location, character, now);
        }

        /// <summary>
        /// One member of the mark: true with its id for a non-empty string, true with null for null or absent (unset), false for anything else (an empty string, a number, an object), which makes the whole value no mark.
        /// </summary>
        private static bool MemberOf(JToken token, out string id)
        {
            id = null;
            if (token == null || token.Type == JTokenType.Null) return true;
            id = StringOf(token);
            return !string.IsNullOrEmpty(id);
        }

        /// <summary>
        /// The strand as a server serves it (<c>reading_aids.strand</c> on <c>GET /me</c> and an agent's join reply,
        /// <see cref="OWReadingAids.Strand"/>), read as served, never recomputed: a slot is <c>{id, type, name}</c> or null
        /// (one that is not an object with a string id reads empty, a name that is not a string an empty string, and a slot
        /// served with no string <c>type</c>, as a server from before serial 133 serves it, the kind the slot holds),
        /// <c>same</c> a boolean or null, and <c>ties</c> the served list, null when there is none (a strand of five, an empty
        /// one, a server from before serial 175); an entry without its three strings is left out. Null for null.
        /// </summary>
        internal static OWStrand Read(JObject served)
        {
            if (served == null) return null;
            OWStrandSlot Served(string slot, string kind) => served[slot] is JObject body && StringOf(body["id"]) is string id
                ? new OWStrandSlot(id, StringOf(body["type"]) ?? kind, StringOf(body["name"]) ?? string.Empty)
                : null;
            var same = served["same"]?.Type == JTokenType.Boolean ? (bool)served["same"] : (bool?)null;
            var ties = (served["ties"] as JArray)?.OfType<JObject>()
                .Select(tie => new OWStrandTie(StringOf(tie["from"]), StringOf(tie["field"]), StringOf(tie["to"])))
                .Where(tie => tie.From != null && tie.Field != null && tie.To != null).ToList();
            return new OWStrand(Served("narrative", "narrative"), Served("event", "event"), Served("location", "location"),
                Served("character", "character"), Served("now", "location"), same, ties);
        }

        private static JToken Slot(OWStrandSlot slot) => slot?.ToJson() ?? (JToken)JValue.CreateNull();

        private static string StringOf(JToken token) =>
            token is JValue value && value.Type == JTokenType.String ? (string)value : null;
    }
}
