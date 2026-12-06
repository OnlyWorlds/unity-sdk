using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>One element to write as part of a bulk request.</summary>
    public class OWBulkItem
    {
        [JsonProperty("type")]
        public string Type;

        [JsonProperty("element")]
        public JObject Element;

        public OWBulkItem() { }

        public OWBulkItem(string type, JObject element)
        {
            Type = type;
            Element = element;
        }
    }

    /// <summary>
    /// What the server did with one slot of a bulk request.
    /// </summary>
    /// <remarks>
    /// The per-slot <see cref="Status"/> is the only place the real outcome appears. The HTTP
    /// status of the whole request is 200 even when individual slots failed.
    /// </remarks>
    public class OWBulkSlot
    {
        [JsonProperty("status")]
        public int Status;

        [JsonProperty("id")]
        public string Id;

        [JsonProperty("created_at")]
        public string CreatedAt;

        [JsonProperty("updated_at")]
        public string UpdatedAt;

        /// <summary>Populated only on a failed slot.</summary>
        [JsonProperty("error")]
        public OWApiErrorBody Error;

        /// <summary>
        /// Only on a 202 slot: the proposal the write became. A world that takes an agent seat's writes as
        /// proposals answers its item on an existing element this way, and the element did not change.
        /// </summary>
        [JsonProperty("proposal")]
        public OWProposal Proposal;

        /// <summary>
        /// The item became a proposal (status 202, <see cref="Proposal"/>): not an error, so it counts as
        /// <see cref="Succeeded"/>, but nothing was written to the element until a keeper accepts it.
        /// </summary>
        public bool IsProposed => Status == 202;

        /// <summary>True for any 2xx slot.</summary>
        /// <remarks>
        /// After an <c>atomic: true</c> request whose <see cref="OWBulkResult.Errors"/> is true,
        /// NOTHING was written, yet the slots of the items that would have succeeded still say 201,
        /// with the ids and timestamps they would have had. There this means "would have
        /// succeeded": do not record those ids as created.
        /// </remarks>
        public bool Succeeded => Status >= 200 && Status < 300;
    }

    /// <summary>The error envelope carried by a failed bulk slot.</summary>
    public class OWApiErrorBody
    {
        [JsonProperty("type")]
        public string Type;

        [JsonProperty("code")]
        public string Code;

        [JsonProperty("message")]
        public string Message;

        [JsonProperty("param")]
        public string Param;

        [JsonProperty("doc_url")]
        public string DocUrl;

        /// <summary>
        /// On a 422 <c>invalid_request</c> for a size limit only: which limit the item passed, as a key of the API
        /// document's <c>info.x-ow-limits</c> (<c>element_bytes</c>, <c>element_link_ids</c>, <c>extensions_bytes</c>);
        /// null otherwise. An open string: more values may come. <see cref="OWApiError.Limit"/> on a thrown error.
        /// </summary>
        [JsonProperty("limit")]
        public string Limit;

        /// <summary>
        /// On a 400 <c>invalid_link</c> only: the type slug of the element the refused link names (the world may not hold
        /// it, or the caller may not link to it; the server does not say which); null otherwise.
        /// <see cref="OWApiError.LinkTarget"/> on a thrown error.
        /// </summary>
        [JsonProperty("target_type")]
        public string TargetType;

        /// <summary>On a 400 <c>invalid_link</c> only: the id of the element the refused link names; null otherwise.</summary>
        [JsonProperty("target_id")]
        public string TargetId;

        // The four keys below are read by hand from the slot's JSON, as OWApiError reads them, so an entry or a row out of
        // shape is left out instead of failing the whole bulk answer.
        [JsonProperty("unknown_fields")]
        private JToken _unknownFields = null;

        [JsonProperty("types_with_field")]
        private JToken _typesWithField = null;

        [JsonProperty("allowed_fields")]
        private JToken _allowedFields = null;

        [JsonProperty("refusals")]
        private JToken _refusals = null;

        /// <summary>
        /// When a read's <c>fields</c> list named fields its type does not have: every unknown name, in the order sent; an
        /// entry that is not a string is left out. Null when the slot carries no list. <see cref="OWApiError.FieldsRefusal"/>
        /// on a thrown error.
        /// </summary>
        public IReadOnlyList<string> UnknownFields => _unknownFields is JArray list ? OWApiError.Strings(list) : null;

        /// <summary>
        /// Beside <see cref="UnknownFields"/>: for each unknown name another element type has, those types; a value that is
        /// not a list is left out. Null when the slot carries none.
        /// </summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> TypesWithField
            => _typesWithField is JObject byName ? OWApiError.StringLists(byName) : null;

        /// <summary>Beside <see cref="UnknownFields"/>: the names the type's <c>fields</c> takes. Null when the slot carries none.</summary>
        public IReadOnlyList<string> AllowedFields => _allowedFields is JArray list ? OWApiError.Strings(list) : null;

        /// <summary>
        /// On an <c>answer_not_parsed</c>: each answer the server refused, in order (<see cref="OWAiRefusal"/>); a row not in
        /// that shape is left out. Null when the slot carries no list. <see cref="OWApiError.Refusals"/> on a thrown error.
        /// </summary>
        public IReadOnlyList<OWAiRefusal> Refusals => OWAiRefusal.ListOf(_refusals);

        public override string ToString()
            => string.IsNullOrEmpty(Param) ? $"{Code}: {Message}" : $"{Code} ({Param}): {Message}";
    }

    /// <summary>
    /// The result of a bulk write. <b>Partial failure is the normal case, not an exception.</b>
    /// </summary>
    /// <remarks>
    /// <para>
    /// A bulk request returns HTTP 200 whether every slot succeeded or half of them failed, so a
    /// caller who checks only the transport status ships silent data loss. This type is shaped so
    /// that is hard to do: <see cref="Errors"/> is the server's own flag,
    /// <see cref="ThrowIfAnyFailed"/> converts partial failure into a real exception for callers
    /// who want that, and <see cref="Failed"/> hands back exactly the slots to look at.
    /// </para>
    /// <para>
    /// Slots come back in request order, so index <c>i</c> of <see cref="Items"/> corresponds to
    /// index <c>i</c> of what was sent.
    /// </para>
    /// </remarks>
    public class OWBulkResult
    {
        /// <summary>The server's own "something in here failed" flag.</summary>
        [JsonProperty("errors")]
        public bool Errors;

        /// <summary>One slot per submitted item, in request order.</summary>
        [JsonProperty("items")]
        public List<OWBulkSlot> Items = new List<OWBulkSlot>();

        /// <summary>
        /// True when the server replayed a previous identical request rather than performing it.
        /// </summary>
        /// <remarks>
        /// Read from the <c>idempotent-replay</c> response header, which arrives lowercase on the
        /// wire. Header lookup is case-insensitive, so this holds either way -- but the wire
        /// convention is lowercase and worth knowing when reading raw traffic.
        /// </remarks>
        public bool WasReplay;

        public IEnumerable<OWBulkSlot> Failed
        {
            get
            {
                foreach (var slot in Items)
                {
                    if (!slot.Succeeded) yield return slot;
                }
            }
        }

        /// <summary>The 2xx slots. After a rolled-back <c>atomic: true</c> request, the ones that would have succeeded.</summary>
        public int SucceededCount
        {
            get
            {
                var n = 0;
                foreach (var slot in Items)
                {
                    if (slot.Succeeded) n++;
                }

                return n;
            }
        }

        /// <summary>
        /// Throws if any slot failed. For callers who would rather not handle partial success.
        /// </summary>
        /// <exception cref="OWBulkPartialFailureException">At least one slot failed.</exception>
        public void ThrowIfAnyFailed()
        {
            if (!Errors && SucceededCount == Items.Count) return;

            throw new OWBulkPartialFailureException(this);
        }
    }

    /// <summary>Raised by <see cref="OWBulkResult.ThrowIfAnyFailed"/>.</summary>
    public class OWBulkPartialFailureException : Exception
    {
        public OWBulkResult Result { get; }

        public OWBulkPartialFailureException(OWBulkResult result)
            : base(Describe(result))
        {
            Result = result;
        }

        private static string Describe(OWBulkResult result)
        {
            var failed = new List<string>();
            for (var i = 0; i < result.Items.Count; i++)
            {
                var slot = result.Items[i];
                if (slot.Succeeded) continue;

                failed.Add($"[{i}] {slot.Status} {slot.Error}");
            }

            return $"{failed.Count} of {result.Items.Count} bulk items failed: "
                   + string.Join("; ", failed);
        }
    }
}
