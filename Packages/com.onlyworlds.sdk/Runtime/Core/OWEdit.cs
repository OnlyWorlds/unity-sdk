using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// A typed edit session over one element: read it, change it, send only what changed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>PATCH is destructive on the fields it receives</b>, so "send only what changed" is not an
    /// optimisation -- it is the difference between updating a field and silently overwriting every
    /// other field with whatever your local copy happened to hold. An object fetched an hour ago
    /// and PATCHed wholesale will happily undo an hour of somebody else's work.
    /// </para>
    /// <para>
    /// <b>Why a baseline diff rather than per-field dirty flags.</b> The 22 models are generated
    /// from the schema. A design needing a <c>_dirtyHeight</c> beside every <c>_height</c> would
    /// push tracking into the emitter and multiply it by 376 fields, and every hand-written model
    /// would be one forgotten flag away from silent data loss. Diffing a before-snapshot against
    /// the current state needs nothing from the model at all: it works for types that do not exist
    /// yet, which is the whole point.
    /// </para>
    /// <para>
    /// The diff runs on the SERIALIZED form, so it inherits the SDK's semantics for free -- unset
    /// stays distinct from zero, extension fields ride along untouched, and a field cleared to
    /// <c>null</c> is a real change that sends explicit null rather than being mistaken for
    /// "absent, don't send".
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var edit = OWEdit.Begin(character);
    /// character.Name = "Mira";
    /// character.Level = 3;
    /// await edit.CommitAsync(client, "character");   // PATCHes name and level. Nothing else.
    /// </code>
    /// </example>
    public class OWEdit<T> where T : OWElement
    {
        private const string SealKey = "left_out_seal";

        private readonly T _element;
        private readonly JObject _baseline;

        internal OWEdit(T element)
        {
            _element = element ?? throw new ArgumentNullException(nameof(element));
            _baseline = Snapshot(element);
        }

        /// <summary>The element being edited.</summary>
        public T Element => _element;

        /// <summary>Its id, as captured when the session began.</summary>
        public string Id => _baseline["id"]?.ToString();

        private static JObject Snapshot(T element)
            => OWJson.ParseObject(OWJson.Serialize(element));

        /// <summary>
        /// The fields that changed since <see cref="OWEdit.Begin{T}"/>, as a PATCH body.
        /// </summary>
        /// <remarks>
        /// Empty when nothing changed -- and an empty PATCH is a request worth not sending at all.
        /// Server-owned fields are stripped by the client on the way out regardless; they are
        /// excluded here too so the diff reports what a caller can actually act on.
        /// </remarks>
        public JObject BuildPatch() => PatchOf(Snapshot(_element));

        // The patch from a snapshot of the element against the baseline.
        private JObject PatchOf(JObject current)
        {
            var patch = new JObject();
            var slug = OWElementTypes.SlugFor(_element.GetType());

            foreach (var property in current.Properties())
            {
                if (OWPayload.IsReadOnly(property.Name)) continue;

                var before = _baseline[property.Name];

                // JToken.DeepEquals treats an explicit null and an absent key as different, which
                // is exactly the distinction this SDK exists to preserve: clearing a field is a
                // change and must be sent as null, not dropped as "nothing to say".
                if (before != null && JToken.DeepEquals(before, property.Value)) continue;

                // Except for a scalar string, where null and "" are ONE state on the wire
                // (rulings.yaml string-empty-is-unset). Sending the "change" would PATCH a value
                // onto itself and bump updated_at for nothing -- a false edit in the change feed.
                if (before != null && IsEmptyString(before) && IsEmptyString(property.Value)
                    && OWElementTypes.IsStringField(slug, property.Name)) continue;

                patch[property.Name] = property.Value;
            }

            // The read's seal goes back with any write made from that read (the API document's
            // left_out_seal: "send it back in the PATCH, PUT or /bulk item that sends those values"),
            // so a link hidden from this reader at the read and shown since is not removed by the
            // save. It never changes between the read and the edit, so the diff above skips it.
            if (patch.Count > 0 && current[SealKey] is JValue seal && seal.Type == JTokenType.String)
                patch[SealKey] = seal.DeepClone();

            // A key present in the baseline but gone from the current form has been removed from
            // the model itself. That is a model-shape change rather than a value edit, and
            // inventing a null for it would send a clear the caller never asked for.
            return patch;
        }

        private static bool IsEmptyString(JToken token)
            => token.Type == JTokenType.Null || (token.Type == JTokenType.String && ((string)token).Length == 0);

        /// <summary>True when at least one writable field differs from the baseline.</summary>
        public bool HasChanges => BuildPatch().Count > 0;

        /// <summary>
        /// PATCHes only the changed fields, then re-baselines so the session can continue.
        /// </summary>
        /// <returns>The server's updated element, or the unchanged element if nothing differed.</returns>
        /// <remarks>
        /// <para>
        /// Once the PATCH lands, the new baseline is the element as it was when the patch was built
        /// (what was sent, the read's seal as it was read), never as it is when the answer arrives: a
        /// field changed while the patch is in flight still differs from the baseline and goes in the
        /// next commit. A commit that throws (a failure, or a patch that became a proposal) keeps the
        /// old baseline, so every edit stays pending.
        /// </para>
        /// <para>
        /// Sends nothing when there is nothing to send. A no-op PATCH still bumps
        /// <c>updated_at</c> server-side, which turns an accidental save into a false edit in
        /// everyone else's change feed.
        /// </para>
        /// </remarks>
        public async Task<T> CommitAsync(OWClient client, string type, CancellationToken ct = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (string.IsNullOrEmpty(type)) throw new ArgumentException("A type is required.", nameof(type));

            var id = Id;
            if (string.IsNullOrEmpty(id))
            {
                throw new InvalidOperationException(
                    "This element has no id, so there is nothing to PATCH. Create it first.");
            }

            var sent = Snapshot(_element);
            var patch = PatchOf(sent);
            if (patch.Count == 0) return _element;

            var updated = await client.PatchAsync<T>(type, id, patch, ct).ConfigureAwait(OWAwait.OnCaller);

            BaselineFrom(sent);
            return updated;
        }

        /// <summary>
        /// Treats the current state as the new baseline, discarding pending changes.
        /// </summary>
        public void Rebase() => BaselineFrom(Snapshot(_element));

        private void BaselineFrom(JObject snapshot)
        {
            _baseline.RemoveAll();
            foreach (var property in snapshot.Properties()) _baseline[property.Name] = property.Value;
        }

        /// <summary>Names of the fields that would be sent. Useful for logging and confirmations.</summary>
        public IEnumerable<string> ChangedFields()
        {
            foreach (var property in BuildPatch().Properties())
                if (property.Name != SealKey) yield return property.Name; // the seal rides along; it is no edit
        }
    }

    /// <summary>Entry point for typed edits.</summary>
    public static class OWEdit
    {
        /// <summary>
        /// Starts tracking changes to an element. Take this immediately after reading it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The baseline is captured at this moment, so anything mutated BEFORE the call is
        /// invisible to the diff and will not be sent.
        /// </para>
        /// <para>
        /// A known-of stub (<see cref="OWElement.IsKnownOf"/>) is refused here, before any edit is
        /// tracked: no PATCH is made from a <c>known_of</c> file (folder format §4.4, rule 3), even one
        /// that would send only the fields changed since. Its empty fields are not the element's, so
        /// an edit built on them edits an element nobody has read. Read the element whole first.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentException">The element is a known-of stub.</exception>
        public static OWEdit<T> Begin<T>(T element) where T : OWElement
        {
            if (element != null && element.IsKnownOf)
            {
                throw new ArgumentException(
                    $"Element {element.Id} is a known-of stub (known_of: true), not the element: its empty fields are "
                    + "not its values, so it is never edited or written back. Edit a whole copy.",
                    nameof(element));
            }

            return new OWEdit<T>(element);
        }
    }
}
