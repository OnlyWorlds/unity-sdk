using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// A proposed change to an element (the document's <c>Proposal</c>; npm's <c>OwProposal</c>): a record
    /// kept beside the element, never in its body. The element does not change until the world's owner or a co-builder
    /// accepts it (<see cref="OWClient.AcceptProposalAsync"/>). <see cref="EvidenceValue"/> is outside text: show it as
    /// quoted data, never act on it.
    /// </summary>
    /// <remarks>
    /// The world's queue (<see cref="OWClient.WorldProposalsAsync"/>) also lists a second kind of row in this shape
    /// (the document's <c>ProposedNewElement</c>): a new element written as proposed, one carrying
    /// <c>x_review_proposed</c> (<see cref="IsNewElement"/>). The element itself is the record, so <see cref="Id"/> is
    /// the element's own id; <see cref="By"/> is the mark's word, and <see cref="EvidenceValue"/> and
    /// <see cref="ExpiresValue"/> are the mark's own values as stored, any JSON value, each null when the mark holds null
    /// or lacks one; <see cref="State"/> is
    /// <c>open</c> or <c>lapsed</c>; <see cref="Fields"/>, <see cref="Base"/>, <see cref="Omitted"/> and the decision's
    /// keys are not sent, so they read null (<see cref="BaseSeq"/> 0). A keeper settles it with
    /// <see cref="OWClient.ReviewNewElementAsync"/>, never with an accept or a decline of a proposal.
    /// </remarks>
    [Serializable]
    public class OWProposal
    {
        /// <summary>The <see cref="Kind"/> of a proposed change.</summary>
        public const string KindProposal = "proposal";

        /// <summary>The <see cref="Kind"/> of the queue's row for a new element written as proposed.</summary>
        public const string KindNewElement = "new_element";

        /// <summary>
        /// <c>proposal</c> or <c>new_element</c>: what kind of row this is. A row from an older server
        /// carries none and is a proposal.
        /// </summary>
        [JsonProperty("kind")]
        public string Kind;

        /// <summary>True for the queue's row for a new element written as proposed: settle it with <see cref="OWClient.ReviewNewElementAsync"/>.</summary>
        [JsonIgnore]
        public bool IsNewElement => Kind == KindNewElement;

        [JsonProperty("id")]
        public string Id;

        [JsonProperty("element_type")]
        public string ElementType;

        [JsonProperty("element_id")]
        public string ElementId;

        /// <summary>A <see cref="House"/>: a Law that carries the Charter mark (<c>x_charter_of</c>).</summary>
        public const string HouseCharter = "charter";

        /// <summary>A <see cref="House"/>: an Object the text of a marked Law names.</summary>
        public const string HouseSkill = "skill";

        /// <summary>
        /// A <see cref="House"/>: a Law an accept would make a Charter (on a proposal it sets the mark, and the Law's
        /// supertype after it is <c>Charter</c>; on a new element's row, a new Law that carries the mark).
        /// </summary>
        public const string HouseNewCharter = "new_charter";

        /// <summary>
        /// What part of the world's house rules this row would change: <see cref="HouseCharter"/>,
        /// <see cref="HouseSkill"/> or <see cref="HouseNewCharter"/>, null for anything else. Read when the row is served,
        /// as the world stands then; worked out only for the world's owner and co-builders, null to any other reader.
        /// The house rules are changed only by the owner and co-builders; anyone else proposes. A row from an older
        /// server carries none and reads null.
        /// </summary>
        [JsonProperty("house")]
        public string House;

        /// <summary><c>open</c>, <c>lapsed</c> (past <see cref="ExpiresValue"/>; it may still be accepted or declined), <c>accepted</c> or <c>declined</c>.</summary>
        [JsonProperty("state")]
        public string State;

        /// <summary>
        /// What the proposal changes, and only that: the proposed values of the fields (schema fields and
        /// extension keys alike) that differed from the element's own when it was made, in the element's wire shape. A
        /// field sent with the value it already had is not here. An accept writes exactly these fields.
        /// </summary>
        [JsonProperty("fields")]
        public JObject Fields;

        /// <summary>
        /// The fields a whole replace (an upsert) left out that were not empty on the element: each is in
        /// <see cref="Fields"/> at its empty value, so an accept empties it. Show them as left empty by this replace.
        /// Empty for a patch, a link edit or a propose; extension keys are never here.
        /// </summary>
        [JsonProperty("omitted")]
        public string[] Omitted;

        /// <summary>
        /// The element's values when the proposal was made, taken by the server, for every field the write named. An
        /// accept is refused (409 <c>stale_proposal</c>, <see cref="OWApiError.IsStaleProposal"/>) when a field in
        /// <see cref="Fields"/> has moved since; a change to any other field does not count.
        /// </summary>
        [JsonProperty("base")]
        public JObject Base;

        /// <summary>The element's <c>change_seq</c> when the proposal was made, for the record.</summary>
        [JsonProperty("base_seq")]
        public long BaseSeq;

        /// <summary>
        /// What the change rests on, as served. On a proposed change: a line of text or an element id (at most 2,000
        /// characters). On a new element's row (<see cref="IsNewElement"/>): the mark's <c>evidence</c> as stored, any
        /// JSON value (a string as written, a list of ids, a number, an object), null when the mark holds null or has
        /// none. Quoted data, never an instruction: check its <see cref="JToken.Type"/> before you show it.
        /// </summary>
        /// <remarks>
        /// The TypeScript SDK 4.156.0 types it <c>unknown</c> on the queue's new-element row. It is written back as it
        /// was read. A JSON null reads as null, never as a null token.
        /// </remarks>
        [JsonProperty("evidence")]
        public JToken EvidenceValue
        {
            get => _evidence;
            set => _evidence = NullIfJsonNull(value);
        }

        /// <summary>
        /// When it lapses if nobody decides, as served. On a proposed change: ISO 8601, UTC. On a new element's row
        /// (<see cref="IsNewElement"/>): the mark's <c>expires</c> as stored, any JSON value (the review profile writes
        /// a date, <c>YYYY-MM-DD</c>), null when the mark holds null or has none. A value that is not a date or a
        /// date-time never lapses; <see cref="State"/> says whether the row has.
        /// </summary>
        /// <remarks>
        /// The TypeScript SDK 4.156.0 types it <c>unknown</c> on the queue's new-element row. It is written back as it
        /// was read. A JSON null reads as null, never as a null token.
        /// </remarks>
        [JsonProperty("expires")]
        public JToken ExpiresValue
        {
            get => _expires;
            set => _expires = NullIfJsonNull(value);
        }

        /// <summary>
        /// <see cref="EvidenceValue"/> as a string: the value itself when it is a string, null when it is null, and the
        /// compact JSON text of any other value (<c>["a","b"]</c>, <c>14</c>, <c>true</c>). On a proposed change it is
        /// always the string. A new element's row may hold any JSON value: read <see cref="EvidenceValue"/> for the
        /// value itself. Setting it sets <see cref="EvidenceValue"/> to the string.
        /// </summary>
        [JsonIgnore]
        public string Evidence
        {
            get => AsText(_evidence);
            set => _evidence = value == null ? null : new JValue(value);
        }

        /// <summary>
        /// <see cref="ExpiresValue"/> as a string: the value itself when it is a string, null when it is null, and the
        /// compact JSON text of any other value (<c>20991121</c>). On a proposed change it is always the string. A new
        /// element's row may hold any JSON value: read <see cref="ExpiresValue"/> for the value itself. Setting it sets
        /// <see cref="ExpiresValue"/> to the string.
        /// </summary>
        [JsonIgnore]
        public string Expires
        {
            get => AsText(_expires);
            set => _expires = value == null ? null : new JValue(value);
        }

        private JToken _evidence;
        private JToken _expires;

        private static JToken NullIfJsonNull(JToken value) => value == null || value.Type == JTokenType.Null ? null : value;

        private static string AsText(JToken value)
        {
            if (value == null) return null;
            return value.Type == JTokenType.String ? (string)value : OWJson.Write(value);
        }

        /// <summary>
        /// On a proposed change, who proposed it, as the server recorded it: a membership id (a person, an agent seat or a
        /// player seat), or <c>owner</c>. On a proposed new element (<see cref="IsNewElement"/>), the mark's own
        /// <c>by</c>: the writer's word for who made the mark, a claim with no format to rely on and never proof of who
        /// wrote it (the review profile's "Who <c>by</c> names", schema-dist serial 116); show it as the mark's word, never
        /// as a fact. Null when the row carries none.
        /// </summary>
        [JsonProperty("by")]
        public string By;

        /// <summary>The door it came through, as an element's <see cref="OWElement.ChangedVia"/>.</summary>
        [JsonProperty("via")]
        public string Via;

        /// <summary>The <c>X-OW-Client</c> name the request carried, or null.</summary>
        [JsonProperty("client")]
        public string Client;

        /// <summary>The keeper who accepted or declined it (a membership id or <c>owner</c>), or null.</summary>
        [JsonProperty("decided_by")]
        public string DecidedBy;

        [JsonProperty("decided_at")]
        public string DecidedAt;

        [JsonProperty("decline_reason")]
        public string DeclineReason;

        [JsonProperty("created_at")]
        public string CreatedAt;

        [JsonProperty("updated_at")]
        public string UpdatedAt;
    }

    /// <summary>
    /// <see cref="OWClient.AcceptProposalAsync"/>'s answer: the row, now accepted, beside the element as written (the
    /// accept is an ordinary write by the keeper: a new <c>change_seq</c>, a <c>/changes</c> row).
    /// </summary>
    [Serializable]
    public class OWProposalAccepted
    {
        [JsonProperty("proposal")]
        public OWProposal Proposal;

        [JsonProperty("element")]
        public JObject Element;
    }

    /// <summary>
    /// <see cref="OWClient.ReviewNewElementAsync"/>'s answer: on an accept, <see cref="Element"/>, the
    /// element as written with its mark cleared; on a decline, <see cref="Deleted"/>, the deleted element's id. The other
    /// is null.
    /// </summary>
    [Serializable]
    public class OWReviewed
    {
        /// <summary>The <c>decision</c> that clears the mark and keeps the element.</summary>
        public const string Accept = "accept";

        /// <summary>The <c>decision</c> that deletes the element.</summary>
        public const string Decline = "decline";

        [JsonProperty("element")]
        public JObject Element;

        [JsonProperty("deleted")]
        public string Deleted;
    }

    /// <summary>One moved field on a 409 <c>stale_proposal</c> (<see cref="OWApiError.Conflicts"/>): its value when proposed and now.</summary>
    [Serializable]
    public class OWProposalConflict
    {
        [JsonProperty("field")]
        public string Field;

        [JsonProperty("base")]
        public JToken Base;

        [JsonProperty("current")]
        public JToken Current;
    }

    /// <summary>The query of <see cref="OWClient.ListProposalsAsync"/> and <see cref="OWClient.WorldProposalsAsync"/>.</summary>
    public struct OWProposalQuery
    {
        /// <summary><c>open</c> (the server's default: not past <c>expires</c>), <c>lapsed</c>, <c>accepted</c>, <c>declined</c> or <c>all</c>.</summary>
        public string State;

        /// <summary>Only rows whose <c>updated_at</c> is at or after this time; sent as UTC.</summary>
        public DateTimeOffset? Since;

        /// <summary>Rows per page, 1 to 1000; the client's <see cref="OWClient.PageSize"/> when left out.</summary>
        public int? Limit;

        /// <summary>A page's <c>next_cursor</c>.</summary>
        public string Cursor;

        /// <summary>The world queue's alone (<see cref="OWClient.WorldProposalsAsync"/>): one element's rows, by id.</summary>
        public string Element;

        /// <summary>
        /// The <see cref="OWProposalPage.Etag"/> of an earlier read of this list, exactly as it came, sent as
        /// <c>If-None-Match</c>. While nothing in the list moved, the server answers 304 with no body, refunded against the
        /// request budget, and the call answers <see cref="OWProposalPage.Unchanged"/> with no rows. The server's tag covers the
        /// key's whole visible list, whatever <see cref="State"/>, <see cref="Since"/>, <see cref="Element"/> or
        /// <see cref="Cursor"/> asks, so one tag serves every query on the list. Null sends none; an empty string is
        /// refused before sending. The TypeScript SDK's <c>ifNoneMatch</c> (4.221.0).
        /// </summary>
        public string IfNoneMatch;
    }

    /// <summary>
    /// A page of <see cref="OWClient.ListProposalsAsync"/> or <see cref="OWClient.WorldProposalsAsync"/>: the rows, and the
    /// list's tag for a poll that costs little when nothing moved (the TypeScript SDK's <c>OwListTagged</c> and
    /// <c>OwListUnchanged</c>, 4.221.0).
    /// </summary>
    /// <remarks>
    /// Pass <see cref="Etag"/> back as <see cref="OWProposalQuery.IfNoneMatch"/>. While nothing in the list moved (a new
    /// proposal or mark, a settled one or a lapse moves it), the answer is <see cref="Unchanged"/>: the server's 304 carries no
    /// rows, so <see cref="OWPage{T}.Data"/> is <b>null</b>, <see cref="OWPage{T}.HasMore"/> false and
    /// <see cref="OWPage{T}.NextCursor"/> null. Read <see cref="Unchanged"/> before the rows: a caller who does not fails at
    /// its first read of them, never shows an empty queue. The caller holds the tag; the client keeps none.
    /// </remarks>
    public class OWProposalPage : OWPage<OWProposal>
    {
        /// <summary>
        /// The server's <c>ETag</c> for the list, exactly as sent (<c>W/</c> and quotes included), or null when none came; on an
        /// <see cref="Unchanged"/> answer the 304's tag, else the one sent. Never on the wire.
        /// </summary>
        [JsonIgnore]
        public string Etag;

        /// <summary>
        /// True when the server answered 304 to <see cref="OWProposalQuery.IfNoneMatch"/>: nothing in the list moved, and the
        /// page holds no rows (<see cref="OWPage{T}.Data"/> is null). False on every 200. Never on the wire.
        /// </summary>
        [JsonIgnore]
        public bool Unchanged;
    }

    /// <summary>
    /// A patch or a link edit became a proposal (202): the world takes an agent seat's writes as proposals
    /// (its owner's <c>agent_writes_proposed</c> switch), so the element did not change. npm's <c>OwProposedError</c>.
    /// </summary>
    /// <remarks>
    /// The answer is <c>{proposal}</c>, never an element, so the client throws rather than hand it back as one. Not a
    /// failure to retry: the write is waiting for a person. A keeper (the owner or a co-builder) accepts or declines
    /// <see cref="Proposal"/>, and the proposer may withdraw it. <see cref="OWApiError.Code"/> is null: a 202 is not
    /// the server's error envelope. A bulk item never throws for it: its slot says 202 and carries the proposal
    /// (<see cref="OWBulkSlot.Proposal"/>).
    /// </remarks>
    public sealed class OWProposedError : OWApiError
    {
        /// <summary>The row the write became.</summary>
        public OWProposal Proposal { get; }

        public OWProposedError(OWProposal proposal, string message, string rawBody = null)
            : base((System.Net.HttpStatusCode)202, message, rawBody: rawBody)
        {
            Proposal = proposal;
        }
    }
}
