using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// One page of what links to an element (<see cref="OWClient.BacklinksAsync"/>, GET /{type}/{id}/backlinks; npm's
    /// <c>OwBacklinks</c>): the elements this reader can read, of every type, that name it in a link field or as a Pin's
    /// <c>element</c>, each a short row. Types come in the registry's order, each type's elements by <c>change_seq</c>,
    /// then id.
    /// </summary>
    [Serializable]
    public class OWBacklinks
    {
        /// <summary>The rows of this page.</summary>
        [JsonProperty("data")]
        public List<OWBacklinkRow> Data = new List<OWBacklinkRow>();

        [JsonProperty("has_more")]
        public bool HasMore;

        /// <summary>
        /// Pass back as <see cref="OWBacklinksQuery.Cursor"/>, with the same <see cref="OWBacklinksQuery.SourceType"/> and
        /// <see cref="OWBacklinksQuery.Field"/>, for the next page; null on the last.
        /// </summary>
        [JsonProperty("next_cursor")]
        public string NextCursor;

        /// <summary>
        /// First page only, else null: every type that can link here (or the one <see cref="OWBacklinksQuery.SourceType"/>
        /// names), zeros included, by type slug.
        /// </summary>
        [JsonProperty("counts")]
        public Dictionary<string, OWBacklinkCount> Counts;

        /// <summary>First page only, else null: how many elements link here, all pages.</summary>
        [JsonProperty("total")]
        public int? Total;
    }

    /// <summary>
    /// One element that links to the element asked about (npm's <c>OwBacklinkRow</c>): a short head, never a whole body.
    /// </summary>
    [Serializable]
    public class OWBacklinkRow
    {
        [JsonProperty("id")]
        public string Id;

        /// <summary>The linking element's type slug.</summary>
        [JsonProperty("type")]
        public string Type;

        [JsonProperty("name")]
        public string Name;

        [JsonProperty("supertype")]
        public string Supertype;

        [JsonProperty("subtype")]
        public string Subtype;

        /// <summary>
        /// The fields of this element, as this reader is served it, that carry the id: a link field's name, or
        /// <c>element</c> for a Pin's.
        /// </summary>
        [JsonProperty("via")]
        public List<string> Via = new List<string>();

        /// <summary>True when this reader is served the element as a known-of stub; null where the row does not say.</summary>
        [JsonProperty("known_of")]
        public bool? KnownOf;

        /// <summary>True when the element carries the hidden mark; null where the row does not say.</summary>
        [JsonProperty("hidden")]
        public bool? Hidden;

        /// <summary>
        /// Every other key of the row, as served: the marks that say what it is (<c>x_review_proposed</c>,
        /// <c>x_record</c>, <c>x_room_of</c>, <c>x_charter_of</c>) where it has them, and with
        /// <see cref="OWBacklinksQuery.Fields"/> those keys of its body.
        /// </summary>
        [JsonExtensionData]
        public IDictionary<string, JToken> Extra = new Dictionary<string, JToken>();
    }

    /// <summary>How many elements of one type link here, and how many through each of its link fields (npm's <c>OwBacklinkCount</c>).</summary>
    [Serializable]
    public class OWBacklinkCount
    {
        /// <summary>An element linking through two fields counts once here and once under each field.</summary>
        [JsonProperty("elements")]
        public int Elements;

        /// <summary>By link field name (a Pin's <c>element</c> included).</summary>
        [JsonProperty("fields")]
        public Dictionary<string, int> Fields = new Dictionary<string, int>();
    }

    /// <summary>The options of <see cref="OWClient.BacklinksAsync"/> (npm's <c>OwBacklinksQuery</c>). Null or empty sends nothing.</summary>
    public struct OWBacklinksQuery
    {
        /// <summary>
        /// Only the elements of this type, sent as <c>source_type</c>; a type that holds no link to the element's type is a
        /// 422 (<c>param</c> <c>source_type</c>).
        /// </summary>
        public string SourceType;

        /// <summary>With <see cref="SourceType"/> only: one of that type's link fields (a Pin's <c>element</c> included).</summary>
        public string Field;

        /// <summary>
        /// With <see cref="SourceType"/> only: keys of that type's body to add to each row (into
        /// <see cref="OWBacklinkRow.Extra"/>), sent as <c>fields</c>, joined by commas.
        /// </summary>
        public string[] Fields;

        /// <summary>Page size; the server clamps it to 1 to 1000. Null sends the client's <see cref="OWClient.PageSize"/>.</summary>
        public int? Limit;

        /// <summary>The <see cref="OWBacklinks.NextCursor"/> of the previous page.</summary>
        public string Cursor;

        /// <summary>View as, sent as <c>as</c>, as <see cref="OWListParams.ViewAs"/> reads.</summary>
        public string ViewAs;
    }
}
