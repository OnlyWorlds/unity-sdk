using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// One cursor page of elements: <c>{data, has_more, next_cursor}</c>.
    /// </summary>
    /// <remarks>
    /// The v2 list surface is cursor-paginated, not offset-paginated. The server also SILENTLY
    /// CLAMPS limit at 1000 -- asking for more does not error, it just returns fewer than requested
    /// with <c>has_more</c> true. Code that treats a short page as "that was everything" will lose
    /// elements without any signal. Always drive iteration from <see cref="HasMore"/>.
    /// </remarks>
    [Serializable]
    public class OWPage<T>
    {
        [JsonProperty("data")]
        public List<T> Data = new List<T>();

        [JsonProperty("has_more")]
        public bool HasMore;

        [JsonProperty("next_cursor")]
        public string NextCursor;
    }

    /// <summary>Query options for a list request.</summary>
    public struct OWListParams
    {
        /// <summary>Page size. Server clamps at 1000.</summary>
        public int? Limit;

        /// <summary>Opaque cursor from a previous page's <c>next_cursor</c>.</summary>
        public string Cursor;

        /// <summary>Sparse fieldset, e.g. <c>id,name,supertype</c>.</summary>
        public string[] Fields;

        /// <summary>
        /// Link fields to expand one level into stubs (<c>friends</c>, <c>location</c>); sent as <c>expand</c>, joined by
        /// commas. Null or empty sends nothing. Mirrors the TypeScript SDK's <c>list</c> option <c>expand</c>.
        /// </summary>
        public string[] Expand;

        /// <summary>
        /// Only these ids (1 to 200), in the list's own order; one this key cannot see is simply absent. Sent as <c>ids</c>,
        /// joined by commas. Null or empty sends nothing. Mirrors the TypeScript SDK's <c>list</c> option <c>ids</c>.
        /// </summary>
        public string[] Ids;

        /// <summary>
        /// Only what one member created: a membership id, or <c>owner</c> for the owner's own writes. Sent as
        /// <c>created_by</c>. Null or empty sends nothing. Mirrors the TypeScript SDK's <c>list</c> option <c>createdBy</c>.
        /// </summary>
        public string CreatedBy;

        /// <summary>
        /// View as, sent as <c>as</c>, last: the owner's key reads as another reader of this world would, a membership id
        /// as that member's own key, a Character id as a guest of that Character, <c>public</c> as the public. A member key
        /// gets a 403 <c>view_as_owner_only</c>; an element hidden from that reader is absent; an unknown value is a 422
        /// (<c>param</c> <c>as</c>). Null or empty sends nothing. Mirrors the TypeScript SDK's <c>list</c> option
        /// <c>viewAs</c> (4.37.0).
        /// </summary>
        public string ViewAs;

        /// <summary>Exact match on name (<c>name</c>).</summary>
        public string Name;

        /// <summary>Case-insensitive substring match on name (<c>name__icontains</c>).</summary>
        public string NameContains;

        /// <summary>Exact match on supertype.</summary>
        public string Supertype;

        /// <summary>Exact match on subtype.</summary>
        public string Subtype;

        /// <summary>
        /// Filters on the type's single links, by field name: <c>{"parent_location": id}</c> lists a place's rooms,
        /// and an empty value lists the rows with none (<c>parent_location=</c>). The Pin list also takes
        /// <c>{"element": id}</c> (served since 2026-11-12): the Pins that place that element, of any type, so
        /// <c>Filter = {"element": id}</c> with <see cref="Expand"/> <c>["map"]</c> gives an element its maps in one
        /// call, and <c>{"element": ""}</c> lists the Pins placing nothing. The server answers 422 for a malformed id or
        /// a field the type does not filter on, naming every filter it takes; a container the reader cannot see gives
        /// an empty page. Sent in field order, after the named filters above. <c>world</c> is no filter: an
        /// <see cref="ArgumentException"/> before sending (the client's <see cref="OWClientConfig.World"/> names it). A key
        /// one of the members above sends in the same request is refused the same way, since it would go out twice:
        /// <c>limit</c> always, <c>ids</c> with <see cref="Ids"/> set, <c>as</c> with <see cref="ViewAs"/>, and so on.
        /// </summary>
        public IDictionary<string, string> Filter;
    }

    /// <summary>A single entry from the <c>/changes</c> feed.</summary>
    [Serializable]
    public class OWChange
    {
        [JsonProperty("op")]
        public string Op;

        [JsonProperty("type")]
        public string Type;

        [JsonProperty("id")]
        public string Id;

        /// <summary>
        /// The change's place in the world's feed. On a hide's or an unhide's row (the one carrying
        /// <see cref="ChangedVia"/>) it is that act's place; the element's own <c>change_seq</c> stays where it was.
        /// </summary>
        [JsonProperty("change_seq")]
        public long ChangeSeq;

        /// <summary>
        /// Only on a hide's or an unhide's upsert row, sent to the readers who still see the element (the owner's
        /// keys, a co-builder, the member who made it): when it was hidden or unhidden. Null on every other row.
        /// </summary>
        [JsonProperty("changed_at")]
        public string ChangedAt;

        /// <summary>
        /// Only on a hide's or an unhide's upsert row: the membership that hid or unhid it, or null for the world's
        /// owner (as a hidden delete row's <see cref="DeletedBy"/>).
        /// </summary>
        [JsonProperty("changed_by")]
        public string ChangedBy;

        /// <summary>
        /// Only on a hide's or an unhide's upsert row: its door (<see cref="OWWriteDoor"/>),
        /// <see cref="OWWriteDoor.Site"/> for the owner's page on onlyworlds.com. Null on every other row.
        /// </summary>
        [JsonProperty("changed_via")]
        public string ChangedVia;

        /// <summary>
        /// On an upsert: the element whole, as <c>GET /{type}/{id}</c> returns it. Null on a delete.
        /// </summary>
        [JsonProperty("element")]
        public JObject Element;

        /// <summary>On an upsert: the element's <c>updated_at</c> (ISO 8601), or null. Null on a delete.</summary>
        [JsonProperty("updated_at")]
        public string UpdatedAt;

        /// <summary>
        /// On a delete: when it was deleted, or on a <c>hidden</c> row when it was hidden (ISO 8601); null when none
        /// was recorded. Null on an upsert.
        /// </summary>
        [JsonProperty("deleted_at")]
        public string DeletedAt;

        /// <summary>
        /// On a delete: why the element left this reader's view. <c>deleted</c>: it is gone, and a GET answers 410.
        /// <c>hidden</c>: the world's owner or a co-builder hid it from this reader; it still exists, a GET answers
        /// 404, and an unhide brings it back through a 409 <c>resync_required</c>. <c>out_of_view</c>: declared by
        /// the server, sent by nothing yet. Remove the element from the local copy in every case. Null on an upsert, and
        /// when the row carries none.
        /// </summary>
        [JsonProperty("reason")]
        public string Reason;

        /// <summary>On a delete: the membership whose write deleted it; null for the owner.</summary>
        [JsonProperty("deleted_by")]
        public string DeletedBy;

        /// <summary>On a delete: the door it came through (<see cref="OWWriteDoor"/>), or null.</summary>
        [JsonProperty("deleted_via")]
        public string DeletedVia;

        /// <summary>
        /// On a delete: the name the deleting client gave in its <c>X-OW-Client</c> header, as an
        /// element's <see cref="OWElement.ChangedClient"/>: the client's claim, never proof. Null when none was
        /// recorded, and on a <c>hidden</c> row.
        /// </summary>
        [JsonProperty("deleted_client")]
        public string DeletedClient;
    }

    /// <summary>A page of the <c>/changes</c> feed.</summary>
    /// <remarks>
    /// <para>
    /// Every write to the world in order, by <c>change_seq</c> then id: an upsert carries the whole
    /// element (<see cref="OWChange.Element"/>), a delete only its type and id.
    /// </para>
    /// <para>
    /// GOTCHA: world-meta edits do NOT appear here and do not bump <c>change_seq</c>. Poll
    /// <c>GET /world</c> and compare <c>updated_at</c> separately.
    /// </para>
    /// </remarks>
    [Serializable]
    public class OWChangesPage
    {
        /// <summary>
        /// Where the next page starts: pass it back as is. Opaque: never parse or build one (a guest
        /// key's has another shape than everyone else's). The server sends a bare number on a tip read
        /// and a token after a page; both arrive here as a string.
        /// </summary>
        [JsonProperty("cursor")]
        public string Cursor;

        [JsonProperty("changes")]
        public List<OWChange> Changes = new List<OWChange>();

        [JsonProperty("has_more")]
        public bool HasMore;

        /// <summary>The world's current <c>change_seq</c>. A persisted position past it means the world was rewound.</summary>
        [JsonProperty("head")]
        public long Head;

        /// <summary>
        /// A guest key's view epoch, null for every other key. It moves when what the guest may see
        /// changes, even with <see cref="Head"/> unchanged: compare it with the epoch you last synced
        /// under, never read it out of the cursor.
        /// </summary>
        [JsonProperty("epoch")]
        public long? Epoch;

        /// <summary>
        /// Why <see cref="Epoch"/> last moved (only while the server's hidden mark is on; null when the epoch is null,
        /// and on an <see cref="Unchanged"/> tip read): <c>role</c> (this key's own role or membership moved: keep what
        /// the local copy holds that a walk from the start no longer names) or <c>view</c> (something left its view:
        /// drop it; also <c>view</c> for an epoch that never moved). It names the last move only: when the epoch moved
        /// more than once since the one you applied, walk with your cursor and read the 409's
        /// <see cref="OWApiError.ResyncReason"/>, which covers every move since it. Never empty a copy on your own.
        /// </summary>
        [JsonProperty("epoch_reason")]
        public string EpochReason;

        /// <summary>
        /// Only on a walk (a read from <see cref="OWKept.Place"/>, or from a token one of its pages gave): where this page
        /// started. Null on any other read. Since the server of 2026-12-12.
        /// </summary>
        [JsonProperty("kept")]
        public OWKept Kept;

        /// <summary>
        /// On a tip read (<c>headOnly</c>): the server answered 304 Not Modified to the tag the client held, so
        /// <see cref="Head"/>, <see cref="Cursor"/> and <see cref="Epoch"/> are the last 200's, handed back. Nothing
        /// moved since this client's last tip read, which is not the same as since your last walk: compare
        /// <see cref="Head"/> and <see cref="Epoch"/> with what you applied. False on every 200. Never on the wire.
        /// </summary>
        [JsonIgnore]
        public bool Unchanged;
    }

    /// <summary>
    /// Where a walk from the kept place started (<see cref="OWChangesPage.Kept"/>). The server keeps a key's place in the
    /// change feed for a session that keeps nothing itself: <c>ChangesAsync(OWKept.Place)</c> reads from it, each page's
    /// <see cref="OWChangesPage.Cursor"/> goes back as the next cursor as usual, and once a walk is taken in,
    /// <see cref="OWClient.KeepMyPlaceAsync"/> moves the place to its last page's cursor. A reader that keeps its own
    /// copy of a world keeps a plain cursor of its own instead.
    /// </summary>
    [Serializable]
    public class OWKept
    {
        /// <summary>
        /// The cursor that reads from the kept place: pass it to <see cref="OWClient.ChangesAsync"/>, which sends it as
        /// <c>since=kept</c>.
        /// </summary>
        public const string Place = "kept";

        /// <summary>
        /// <c>kept</c>: after the kept place. <c>walk</c>: where the token sent as the cursor left off, or where its walk
        /// started if the view changed since. <c>newest</c>: from the world's newest change, with <see cref="Why"/> saying
        /// why.
        /// </summary>
        [JsonProperty("from")]
        public string From;

        /// <summary>
        /// Said on each page that started at the newest change or found the view changed, null on the others:
        /// <c>nothing_kept</c> (the key kept no place), <c>past_head</c> (the place or the token was beyond the newest
        /// change), <c>role</c> or <c>view</c> (the key's role or view changed since the place was kept or the token was
        /// made: rows may have come into the view that these pages do not show, and what left it has no row, so beside
        /// these pages read the world as it stands).
        /// </summary>
        [JsonProperty("why")]
        public string Why;

        /// <summary>
        /// True when the page's <see cref="OWChangesPage.Cursor"/> is a token, false on a read with <c>after</c>, whose
        /// cursor is ordinary and cannot move the place.
        /// </summary>
        [JsonProperty("token")]
        public bool Token;
    }

    /// <summary>
    /// <c>POST /me/kept</c>'s answer (<see cref="OWClient.KeepMyPlaceAsync"/>). <see cref="Moved"/> false is an answer,
    /// not an error: <see cref="Why"/> says which fact held.
    /// </summary>
    [Serializable]
    public class OWKeptMove
    {
        /// <summary>Whether the kept place moved to the cursor sent.</summary>
        [JsonProperty("moved")]
        public bool Moved;

        /// <summary>
        /// Null when the place moved; else <c>nothing_past_kept</c>, <c>overtaken</c> (since the walk began the place moved
        /// past where it reached), <c>walk_not_from_kept</c>, <c>view_moved</c> (walk again), <c>key_revoked</c> or
        /// <c>past_head</c> (walk again).
        /// </summary>
        [JsonProperty("why")]
        public string Why;

        /// <summary>
        /// The kept place now, as an ordinary cursor; null when none is kept or the view changed since it was.
        /// </summary>
        [JsonProperty("kept_cursor")]
        public string KeptCursor;
    }
}
