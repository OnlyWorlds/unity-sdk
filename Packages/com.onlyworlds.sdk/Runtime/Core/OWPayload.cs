using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// The fields the server owns and the platform's marks, which a client leaves out of an element write
    /// (<c>hidden</c> aside on a create).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A read body carries <c>type</c> and the three stamps; the site serves no <c>world</c> in an
    /// element's body (folder format 0.3.22: a writer adds no <c>world</c> to an element file, and a
    /// reader gives one no meaning), but a body from elsewhere may still hold one. Round-tripping a
    /// read body straight back into a PUT or PATCH is the natural thing to write and it is wrong:
    /// world identity comes from the API key, not the payload, and the server refuses the three stamps with
    /// a 422 (it ignores <c>world</c>, but a client still never sends it). The sixth, <c>known_of</c>,
    /// marks a stub (<see cref="IsKnownOf"/>); the server's write path refuses it at any value, <c>false</c>
    /// included (422 <c>known_of_not_writable</c>), so a stray one is stripped like the rest, and a
    /// body where it is <c>true</c> is refused before anything is sent.
    /// </para>
    /// <para>
    /// The other two of the platform's marks follow it (schema-dist <c>server_fields.json</c>, list <c>marks</c>): a mark
    /// is the platform's word about a copy it served, never a value a person wrote, and is not an extension whatever its
    /// prefix. <c>x_served_trimmed</c> is left out of every element write (the server answers one that carries it 422
    /// <c>served_trimmed_not_writable</c>, naming the key), while every other <c>x_*</c> key passes; the fields it names
    /// (<c>characters</c>, <c>narrator</c>) stay in the body and <c>left_out_seal</c> goes back as served. <c>hidden</c>
    /// goes only on a create: <see cref="OWClient.CreateAsync{T}"/>, <see cref="OWClient.UpsertAsync{T}"/> and
    /// <see cref="OWClient.BulkAsync"/> keep it, a patch and a proposal leave it out.
    /// </para>
    /// <para>
    /// Mirrors <c>READ_ONLY_FIELDS</c> in the npm SDK's <c>client.ts</c> exactly, as of 4.255.0. If that
    /// list ever grows, this one has to grow with it -- the two clients are speaking the same wire and a
    /// divergence here means one of them starts getting 422s the other does not.
    /// </para>
    /// </remarks>
    public static class OWPayload
    {
        public static readonly IReadOnlyList<string> ReadOnlyFields = new[]
        {
            "world",
            "type",
            "created_at",
            "updated_at",
            "change_seq",
            KnownOf,
            Hidden,
            "x_served_trimmed",
        };

        /// <summary>
        /// The one key of <see cref="ReadOnlyFields"/> a create takes: <c>hidden</c>. <c>hidden: true</c> on a create
        /// (<see cref="OWClient.CreateAsync{T}"/>, <see cref="OWClient.UpsertAsync{T}"/>, <see cref="OWClient.BulkAsync"/>)
        /// makes the element hidden from its first moment; an update ignores it, so a patch and a proposal leave it out.
        /// The TypeScript SDK's <c>CREATE_FIELDS</c> (4.255.0).
        /// </summary>
        internal static readonly IReadOnlyList<string> CreateFields = new[] { Hidden };

        /// <summary>
        /// The world's own keys <c>GET /world</c> serves and <c>PATCH /world</c> refuses (a 422 for each), stripped by
        /// <see cref="OWClient.PatchWorldAsync"/> on top of <see cref="ReadOnlyFields"/> so a read body can be sent back.
        /// </summary>
        /// <remarks>
        /// <c>id</c> (the server's World marks it read-only); <c>slug</c> and <c>public_page</c> and the owner's
        /// switches <c>public_read</c>, <c>agent_narrator_rule</c> and <c>agent_writes_proposed</c>, each set on
        /// the world page; and <c>origin</c>, the world's first import, which is written as the plain keys
        /// <c>source</c> and <c>producer</c> and never as itself; and <c>counts</c> (read-only in the server's World), the element
        /// counts a keyless read serves, absent with a key. <c>owner_character</c> is not here: PATCH takes it. The same
        /// list as the npm SDK's <c>WORLD_READ_ONLY_FIELDS</c> (4.65.0) and the Python package's (0.34.0), plus
        /// <c>counts</c>, which neither strips yet. Kept apart from <see cref="ReadOnlyFields"/> so an element write never
        /// loses a field of these names.
        /// </remarks>
        public static readonly IReadOnlyList<string> WorldReadOnlyFields = new[]
        {
            "id",
            "slug",
            "public_page",
            "public_read",
            "agent_narrator_rule",
            "agent_writes_proposed",
            "origin",
            "counts",
        };

        /// <summary>
        /// A Map's key for the picture its world folder keeps under <c>media/</c>: the folder's own, no field of the
        /// standard and none of the server's, which answers a write that carries it 422. Left out of every element write,
        /// beside <see cref="ReadOnlyFields"/> and not in it: that list is the keys a server's body holds.
        /// </summary>
        internal const string ImageMediaId = "image_media_id";

        /// <summary>The stub marker's key (folder format §4.4, v0.3.10).</summary>
        public const string KnownOf = "known_of";

        public static bool IsReadOnly(string fieldName)
        {
            for (var i = 0; i < ReadOnlyFields.Count; i++)
            {
                if (ReadOnlyFields[i] == fieldName) return true;
            }

            return false;
        }

        /// <summary>
        /// True for a stub the reader only knows of (<c>known_of: true</c>), never a whole element.
        /// </summary>
        /// <remarks>
        /// The server hands a guest or player key a stub for an element it reaches only through its own
        /// Character's sheet: <c>id</c>, <c>type</c>, <c>name</c>, <c>description</c>, <c>supertype</c>,
        /// <c>subtype</c>, <c>image_url</c>, the three server stamps and the type's public fields with
        /// their values, every other field unset. Those unset fields are unknown, not empty and not a
        /// deletion: never merge them over a whole copy, and never write a stub back (the client refuses
        /// to). Only the JSON boolean <c>true</c> counts; absent, <c>false</c> or anything else is a whole
        /// element, as the npm SDK's <c>isKnownOf</c> and the Python package's <c>is_known_of</c> read it.
        /// </remarks>
        public static bool IsKnownOf(JObject body)
        {
            var marker = body?[KnownOf];
            return marker != null && marker.Type == JTokenType.Boolean && (bool)marker;
        }

        /// <summary>The hidden mark on an element (folder format §4.8).</summary>
        public const string Hidden = "hidden";

        /// <summary>
        /// True for an element whose <c>hidden</c> is there with any value but <c>null</c> and <c>false</c>: the mark
        /// (<c>true</c>, what its source or its owner hid) or a doubt (<c>"true"</c>, <c>1</c>), which counts as the mark, so
        /// a doubt is never handed on. Absent, <c>null</c> and <c>false</c> are not hidden.
        /// </summary>
        /// <remarks>
        /// Folder format §4.8 (RULED 2026-10-23): a folder carries no viewer identity, so the mark means
        /// hidden from whoever the world is handed to, never from the person who opened it. A reader that shows a world to
        /// its holder (a viewer, this SDK's folder readers handing elements to their own caller) shows the element with
        /// the word hidden on it; a reader that hands a world on (a pack, a context packet, a share) leaves it out unless
        /// asked and counts what it left out. A writer keeps the key byte for byte. One rule for both kinds of reader, so
        /// the word a viewer shows predicts what a share leaves out: the Python package's <c>folder.is_hidden</c> (0.43.0)
        /// and the npm SDK's world-file writer (4.70.0) read it the same way.
        /// </remarks>
        public static bool IsHidden(JObject body) => IsHiddenMark(body?[Hidden]);

        /// <summary><see cref="IsHidden"/>'s rule on the mark's own value.</summary>
        internal static bool IsHiddenMark(JToken mark)
            => mark != null && mark.Type != JTokenType.Null && !(mark.Type == JTokenType.Boolean && !(bool)mark);

        /// <summary>The review profile's mark on a new element written as proposed (schema-dist <c>profiles/review.md</c>).</summary>
        public const string ReviewProposed = "x_review_proposed";

        /// <summary>
        /// True for a proposed element, one whose <c>x_review_proposed</c> is an object with something in it: not canon
        /// until a keeper settles it (<see cref="OWClient.ReviewNewElementAsync"/>). Absent, <c>null</c>, an empty mark
        /// (<see cref="IsEmptyMark"/>: <c>{}</c> too) or any other value is settled.
        /// </summary>
        /// <remarks>
        /// The review profile's rules 1 and 4, and the server's own <c>has_mark</c> (<c>proposals/marked.py</c>): the rule of the
        /// review queue and the review route, and of a reader that shows a world to its people, which shows such an
        /// element with its mark visible, apart from settled ones. A reader that hands a world on (a pack, a context
        /// packet for an AI) reads the wider <see cref="IsProposedOrInDoubt"/> instead.
        /// </remarks>
        public static bool IsProposed(JObject body) => IsAMark(body?[ReviewProposed]);

        /// <summary>
        /// True when <c>x_review_proposed</c> is there and not empty (<see cref="IsEmptyMark"/>): a mark (an object) or a
        /// doubt (a string with something left after trimming, a number, a boolean, a list with something in it). The rule
        /// of a reader that hands a world on, which leaves such an element out unless asked, so a doubt never reaches an
        /// AI as canon.
        /// </summary>
        /// <remarks>
        /// The server's <c>doubt_or_mark</c> (<c>proposals/marked.py</c>, as amended on 2026-10-23), which its
        /// draught and MCP reads use, and the Python package's <c>pack.is_proposed</c> (0.36.0). Wider than
        /// <see cref="IsProposed"/>, which the queue and the review route keep.
        /// </remarks>
        public static bool IsProposedOrInDoubt(JObject body) => IsMarkOrDoubt(body?[ReviewProposed]);

        /// <summary><see cref="IsProposed"/>'s rule on the mark's own value.</summary>
        internal static bool IsAMark(JToken mark) => mark != null && mark.Type == JTokenType.Object && !IsEmptyMark(mark);

        /// <summary><see cref="IsProposedOrInDoubt"/>'s rule on the mark's own value.</summary>
        internal static bool IsMarkOrDoubt(JToken mark) => !IsEmptyMark(mark);

        /// <summary>
        /// True when the review mark's value reads as absent: missing, <c>null</c>, a string with nothing left after
        /// trimming White_Space, an empty list or an empty object. An empty mark is settled for every reader, never a
        /// doubt, and the server refuses a write carrying one (<see cref="OWApiError.IsReviewMarkEmpty"/>).
        /// </summary>
        /// <remarks>
        /// The review profile's rule 1 (schema-dist serial 87): the mark is read by presence as the room and charter
        /// profiles read theirs (<see cref="OWRoom.IsRoomElement"/>), and an empty list or
        /// object is absent too, since a compact reader leaves both out. The server's <c>empty</c>
        /// (<c>proposals/marked.py</c>). Since serial 126 the room and charter marks read this same rule.
        /// </remarks>
        internal static bool IsEmptyMark(JToken mark)
        {
            if (mark == null) return true;
            switch (mark.Type)
            {
                case JTokenType.Null:
                case JTokenType.Undefined:
                    return true;
                case JTokenType.String:
                    return OWProfileText.TrimWhiteSpace((string)mark).Length == 0;
                case JTokenType.Array:
                case JTokenType.Object:
                    return !mark.HasValues;
                default:
                    return false;
            }
        }
    }
}
