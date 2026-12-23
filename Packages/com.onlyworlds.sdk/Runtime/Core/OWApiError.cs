using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// A structured error returned by the OnlyWorlds v2 API.
    /// </summary>
    /// <remarks>
    /// The API returns an RFC-7807-style envelope: <c>{type, code, message, param, doc_url}</c>.
    /// Surfacing those fields typed -- rather than as a flat message string -- is what lets calling
    /// code branch on <see cref="Code"/> and point a user at <see cref="DocUrl"/>.
    ///
    /// Distinct from <see cref="OWTransportError"/>: this means the server answered and said no.
    /// A DNS failure or a dropped connection is a different problem with different remedies, and
    /// conflating them makes "offline" indistinguishable from "your key is wrong".
    ///
    /// Not sealed: a write that became a proposal throws the one subclass, <see cref="OWProposedError"/>.
    /// </remarks>
    public class OWApiError : Exception
    {
        /// <summary>HTTP status code.</summary>
        public HttpStatusCode Status { get; }

        /// <summary>Numeric HTTP status, for callers that prefer the raw int.</summary>
        public int StatusCode => (int)Status;

        /// <summary>Broad error class, e.g. <c>invalid_request</c>.</summary>
        public string Type { get; }

        /// <summary>Specific machine-readable code, e.g. <c>invalid_link</c>.</summary>
        public string Code { get; }

        /// <summary>The offending field, when the error is about one.</summary>
        public string Param { get; }

        /// <summary>Documentation link for this error code.</summary>
        public string DocUrl { get; }

        /// <summary>The raw response body, for diagnostics the envelope did not model.</summary>
        public string RawBody { get; }

        public bool IsValidationError => StatusCode == 422 || StatusCode == 400;

        /// <summary>
        /// The key or PIN is wrong, unknown or revoked (<c>invalid_credentials</c>, <c>key_revoked</c>;
        /// <c>world_gone</c> is reserved). By code, as the npm SDK reads it: a 403 such as
        /// <c>not_author</c> or <c>owner_only</c> comes with a valid key, and checking the key
        /// will not help.
        /// </summary>
        public bool IsAuthError => Code == "invalid_credentials" || Code == "key_revoked" || Code == "world_gone";

        /// <summary>
        /// A signed-in token is over: 401 <c>key_revoked</c> (expired or revoked, which the server tells apart to no one)
        /// or 401 <c>invalid_credentials</c> (a token it no longer knows). Offer the sign-in again
        /// (<see cref="OWClient.SignInForGameAsync"/>); keep what was already read. Narrower than <see cref="IsAuthError"/>,
        /// which also takes <c>world_gone</c>, a world gone, which a new sign-in does not mend. A world key that ended with
        /// its sign-in (not kept, its token past its end, <see cref="OWWorldKeyRow.Ended"/>) answers the same 401
        /// <c>key_revoked</c>, "This key ended with its sign-in. Sign in again for a new key.", and reads true here too.
        /// </summary>
        public bool NeedsSignIn => StatusCode == 401 && Code == "key_revoked" || StatusCode == 401 && Code == "invalid_credentials";

        /// <summary>404 <c>not_found</c>: no such element or route. A 404 without the code (a proxy's) is not this.</summary>
        public bool IsNotFound => StatusCode == 404 && Code == "not_found";

        /// <summary>
        /// The host in front of onlyworlds.com refused the request before the API saw it: a 403 whose body is an HTML
        /// page titled "Blocked", not the API's JSON envelope. Nothing was written. The host refuses text that holds a
        /// shell command such as <c>python -m</c>, <c>python -c</c>, <c>perl -e</c>, or <c>curl</c> or <c>wget</c> with
        /// an address right after a backtick, a semicolon or a pipe; such a command passes in a fenced code block whose
        /// first line names a language, or with none of the three directly before it. <see cref="Code"/> is null (it is
        /// no API code) and <see cref="RawBody"/> keeps the page. npm's <c>isHostBlocked</c>.
        /// </summary>
        public bool IsHostBlocked => IsHostBlockedPage(StatusCode, RawBody);

        /// <summary>The message a person reads when the host refuses a write (<see cref="IsHostBlocked"/>), npm's words.</summary>
        internal const string HostBlockedMessage =
            "The host in front of onlyworlds.com refused this request before the API saw it (a 403 page titled \"Blocked\"), "
            + "and nothing was written. It refuses text that holds a shell command such as python -m, python -c, perl -e, "
            + "or curl or wget with an address, right after a backtick, a semicolon or a pipe. Put such a command in a fenced "
            + "code block whose first line names a language, or write it with none of the three directly before it.";

        /// <summary>
        /// A 403 whose body is not a JSON object or array and holds an HTML title "Blocked" (any case, spacing or
        /// attributes): the host's refusal, not the API's. A body that is a JSON string is read as its text, as npm reads it.
        /// </summary>
        internal static bool IsHostBlockedPage(int status, string body)
        {
            if (status != 403 || body == null) return false;

            var text = body;
            try
            {
                var token = JToken.Parse(body);
                if (token.Type != JTokenType.String) return false;
                text = (string)token;
            }
            catch (Exception)
            {
                // not JSON: the page itself
            }

            return Regex.IsMatch(text, @"<title[^>]*>\s*Blocked\s*</title>", RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// A party link's pick is played already (422 <c>character_taken</c>, param <c>character</c>): read the
        /// preview again and pick another. Nothing was spent.
        /// </summary>
        public bool IsCharacterTaken => StatusCode == 422 && Code == "character_taken";

        /// <summary>
        /// The pick is missing, not on the link's list, hidden or deleted since, or sent to a table that lists no
        /// Characters (422 <c>invalid_request</c>, param <c>character</c>). Nothing was spent.
        /// </summary>
        public bool IsCharacterInvalid => StatusCode == 422 && Code == "invalid_request" && Param == "character";

        /// <summary>The world has its 50 players (422 <c>world_full</c>), whichever player link was used.</summary>
        public bool IsWorldFull => StatusCode == 422 && Code == "world_full";

        /// <summary>
        /// A delete named a Character someone plays on the roster: the world owner's Character or a member's
        /// (422 <c>character_played</c>, param <c>id</c>). The message says who plays it. Nothing was
        /// deleted: re-point that member to another Character, or remove the member, then delete.
        /// </summary>
        public bool IsCharacterPlayed => StatusCode == 422 && Code == "character_played";

        /// <summary>
        /// An element write carried <c>known_of</c> (422 <c>known_of_not_writable</c>, param <c>known_of</c>),
        /// true or false: the key marks a stub and is never written. This client never sends
        /// it (<see cref="OWPayload.ReadOnlyFields"/> strips it, and a stub is refused before sending), so it
        /// reaches you only from a body sent some other way. <c>/bulk/</c> never throws for it: the item's
        /// slot carries the code, and its siblings apply.
        /// </summary>
        public bool IsKnownOfNotWritable => StatusCode == 422 && Code == "known_of_not_writable";

        /// <summary>
        /// An element write carried <c>x_served_trimmed</c> (422 <c>served_trimmed_not_writable</c>), the server's mark
        /// on a body it served with ids the reader's key may not see left out. The mark is never written. The typed
        /// element writes leave it out themselves (<see cref="OWPayload.ReadOnlyFields"/>), so this is met only on a
        /// hand-made request (<see cref="OWClient.RequestAsync(string, string, OWRequestOptions, System.Threading.CancellationToken)"/>).
        /// Drop the mark and send again: a trimmed list sent back loses nobody the writer cannot see, because the
        /// server keeps, after what was sent, the ids the writer's key cannot see at the write. Keep the same read's
        /// <c>left_out_seal</c> in it: that keeps a link the copy left out and that was shown since. Mirrors the
        /// TypeScript SDK's <c>isServedTrimmedNotWritable</c>.
        /// </summary>
        public bool IsServedTrimmedNotWritable => StatusCode == 422 && Code == "served_trimmed_not_writable";

        /// <summary>
        /// A contributor or guest key changed, relinked or deleted an element someone else created
        /// (403 <c>not_author</c>). Retrying will not help: the element is not theirs, unless it is the Character they
        /// play and the owner gave them the right to change it (<c>may_change_character</c> on
        /// <see cref="OWClient.GetMeAsync"/>'s body); that right never covers its delete, which answers this same 403
        /// ("You can change this Character, never delete it."). Mirrors the TypeScript SDK's <c>isNotAuthor</c>.
        /// </summary>
        public bool IsNotAuthor => StatusCode == 403 && Code == "not_author";

        /// <summary>A member key tried what only the world's owner may do (403 <c>owner_only</c>).</summary>
        public bool IsOwnerOnly => StatusCode == 403 && Code == "owner_only";

        /// <summary>
        /// A member asked for a write key while the account has no PIN yet (409 <c>pin_required</c>,
        /// <see cref="OWClient.MintWorldKeyAsync"/>): a member's key writes with the account PIN. Set one on
        /// onlyworlds.com, then ask again. Mirrors the TypeScript SDK's <c>isPinRequired</c>.
        /// </summary>
        public bool IsPinRequired => StatusCode == 409 && Code == "pin_required";

        /// <summary>
        /// The account is already a member of the world a person's link names (409 <c>already_member</c>,
        /// <see cref="OWClient.AcceptJoinAsync"/>). The code is not spent. Mirrors the TypeScript SDK's
        /// <c>isAlreadyMember</c>.
        /// </summary>
        public bool IsAlreadyMember => StatusCode == 409 && Code == "already_member";

        /// <summary>
        /// A daily allowance is used up (429 <c>quota_exceeded</c>): the world's image tickets, its file tickets (200 a
        /// day), or the account's asks. <see cref="RetryAfter"/> runs to midnight UTC. Mirrors the TypeScript SDK's
        /// <c>isQuotaExceeded</c>.
        /// </summary>
        public bool IsQuotaExceeded => StatusCode == 429 && Code == "quota_exceeded";

        /// <summary>
        /// <see cref="OWClient.CreateFileTicketAsync"/> or <see cref="OWClient.UploadFileAsync"/>: the file is over the 25
        /// MB a file may be (413 <c>file_too_large</c>, param <c>size</c>); the message gives both sizes. Nothing was
        /// issued. Not the upload host's 413 <c>too_large</c> (bytes past a ticket's <c>max_bytes</c>). Mirrors the
        /// TypeScript SDK's <c>isFileTooLarge</c>.
        /// </summary>
        public bool IsFileTooLarge => StatusCode == 413 && Code == "file_too_large";

        /// <summary>
        /// <see cref="OWClient.CreateFileTicketAsync"/> or <see cref="OWClient.UploadFileAsync"/>: the world's files have no
        /// room for this one (403 <c>files_full</c>: 250 MB a world); the message gives the world's use, its cap and the
        /// file's size. Remove a file, or ask the owner. Nothing was issued. Mirrors the TypeScript SDK's
        /// <c>isFilesFull</c>.
        /// </summary>
        public bool IsFilesFull => StatusCode == 403 && Code == "files_full";

        /// <summary>
        /// <see cref="OWClient.AskAsync"/> or <see cref="OWClient.SortAsync"/>: the AI proxy is switched off, or paused for
        /// the day by the server-wide cap (503 <c>ask_unavailable</c>). Not counted. Mirrors the TypeScript SDK's
        /// <c>isAskUnavailable</c>.
        /// </summary>
        public bool IsAskUnavailable => StatusCode == 503 && Code == "ask_unavailable";

        /// <summary>
        /// <see cref="OWClient.AskAsync"/> or <see cref="OWClient.SortAsync"/>: today's token rating is spent and the call
        /// ran on the account's own AI key, which its provider refused (422 <c>own_key_refused</c>: a key revoked, wrong or
        /// out of credit). Nothing was counted and nothing ran on the platform's key: send the person to their account page
        /// to check or replace the key, and do not retry. Mirrors the TypeScript SDK's <c>isOwnKeyRefused</c>.
        /// </summary>
        public bool IsOwnKeyRefused => StatusCode == 422 && Code == "own_key_refused";

        /// <summary>
        /// <see cref="OWClient.AskAsync"/> or <see cref="OWClient.SortAsync"/>: the model gave no answer (502
        /// <c>ask_failed</c>). Not counted; try again in a moment. Mirrors the TypeScript SDK's <c>isAskFailed</c>.
        /// </summary>
        public bool IsAskFailed => StatusCode == 502 && Code == "ask_failed";

        /// <summary>
        /// <see cref="OWClient.AiAsync(string, JObject, string, System.Threading.CancellationToken)"/>: this use's calls for
        /// the day are made (429 <c>use_ceiling</c>, param <c>use</c>): the use's own daily ceiling per account, not the
        /// token rating (<see cref="IsQuotaExceeded"/>). <see cref="RetryAfter"/> runs to midnight UTC. Mirrors the
        /// TypeScript SDK's <c>isUseCeiling</c>.
        /// </summary>
        public bool IsUseCeiling => StatusCode == 429 && Code == "use_ceiling";

        /// <summary>
        /// <see cref="OWClient.AiAsync(string, JObject, string, System.Threading.CancellationToken)"/>: another call to this
        /// use is running for this account (429 <c>use_in_flight</c>, param <c>use</c>): a use with a ceiling runs one call
        /// at a time. Wait <see cref="RetryAfter"/> seconds (a short wait) and send again. Mirrors the TypeScript SDK's
        /// <c>isUseInFlight</c>.
        /// </summary>
        public bool IsUseInFlight => StatusCode == 429 && Code == "use_in_flight";

        /// <summary>
        /// <see cref="OWClient.AiAsync(string, JObject, string, System.Threading.CancellationToken)"/>: an AI door token
        /// called a use it was not minted for (403 <c>use_not_granted</c>, param <c>use</c>). Nothing was counted. Mint one
        /// that names this use (<see cref="OWClient.MintAiTokenAsync"/>), or call with an account token. Mirrors the
        /// TypeScript SDK's <c>isUseNotGranted</c>.
        /// </summary>
        public bool IsUseNotGranted => StatusCode == 403 && Code == "use_not_granted";

        /// <summary>
        /// The account token works on some routes only (401 <c>wrong_audience</c>): an AI door token on any route but
        /// <see cref="OWClient.AiUsesAsync"/>, its uses and its own revoke, or a hosted MCP client's token anywhere but
        /// /mcp. Not <see cref="IsAuthError"/>: the token is good where it belongs. Mirrors the TypeScript SDK's
        /// <c>isWrongAudience</c>.
        /// </summary>
        public bool IsWrongAudience => StatusCode == 401 && Code == "wrong_audience";

        /// <summary>
        /// <see cref="OWClient.AiAsync(string, JObject, string, System.Threading.CancellationToken)"/>: the use's model
        /// answered, but not in the shape the use promises, and asked again gave no usable answer either (422
        /// <c>answer_not_parsed</c>, param <c>answer</c>). The provider billed it to the use's own budget, not the token
        /// rating; under an idempotency key the same refusal is replayed. Fall back to the tool's own answer, and do not
        /// retry. Mirrors the TypeScript SDK's <c>isAnswerNotParsed</c>.
        /// </summary>
        public bool IsAnswerNotParsed => StatusCode == 422 && Code == "answer_not_parsed";

        /// <summary>
        /// This world deleted the element with this id (409 <c>id_deleted</c>), and only the world's owner, a co-builder or
        /// whoever deleted it can put it back: a create under its id wrote nothing. Leave the element out, or ask one of
        /// them. Never send it again under a new id: that makes a copy of what was deleted. <c>/bulk</c> answers it in the
        /// item's slot, and an item that links to a refused one is refused with it. A guest, and a member the element was
        /// hidden from, reads a 404 instead. Mirrors the TypeScript SDK's <c>isIdDeleted</c>.
        /// </summary>
        public bool IsIdDeleted => StatusCode == 409 && Code == "id_deleted";

        /// <summary>
        /// <c>/changes</c> refused the cursor (409 <c>resync_required</c>): a guest key's view of the
        /// world changed, or the key's role did. Walk the feed again from the start and REPLACE the
        /// local copy: a guest never receives deletes, so only a replace drops what it no longer sees.
        /// <see cref="OWSync.IncrementalAsync"/> does this itself.
        /// </summary>
        public bool IsResyncRequired => StatusCode == 409 && Code == "resync_required";

        /// <summary>
        /// Why <c>/changes</c> refused the cursor, from the 409 <c>resync_required</c> envelope's <c>reason</c> (only
        /// while the server's hidden mark is on): <c>role</c> (this key's own role or membership moved: keep what the
        /// local copy holds that the new walk does not name; it is out of view now, not gone) or <c>view</c> (something
        /// left this key's view: drop what the new walk does not name). When both happened since the cursor, the server says
        /// <c>role</c>. Null for any other error, or when the server sends no reason (then keep the copy: a reset never empties
        /// one).
        /// </summary>
        public string ResyncReason
        {
            get
            {
                if (!IsResyncRequired || string.IsNullOrEmpty(RawBody)) return null;

                try
                {
                    var reason = (JObject.Parse(RawBody)["error"] as JObject)?["reason"] as JValue;
                    var text = reason?.Type == JTokenType.String ? (string)reason : null;
                    return text == "role" || text == "view" ? text : null;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Which size limit a write passed, from the envelope's <c>limit</c>: a key of the API document's
        /// <c>info.x-ow-limits</c>, where its number and unit are. Set on a 422 <c>invalid_request</c> only, and only for
        /// the limits the server names this way: an element's size, its links, its extension fields, and a world's totals
        /// (<c>world_elements</c>, <c>world_bytes</c>, <c>world_links</c>; a world at or past one can still be read, changed
        /// and made smaller). A world with all its players (<see cref="IsWorldFull"/>), a file too large or a request body
        /// too large keep their own codes. An open string: more values may come. Null for any
        /// other error, when the server sends none, or when it is not a string. Mirrors the TypeScript SDK's
        /// <c>limit</c>.
        /// </summary>
        public string Limit
        {
            get
            {
                if (StatusCode != 422 || string.IsNullOrEmpty(RawBody)) return null;

                try
                {
                    var limit = (JObject.Parse(RawBody)["error"] as JObject)?["limit"] as JValue;
                    return limit?.Type == JTokenType.String ? (string)limit : null;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// The element a refused link names, from the envelope's <c>target_type</c> (its type slug) and <c>target_id</c>:
        /// set on a 400 <c>invalid_link</c> only, and only when the server sends both as strings. The server answers alike
        /// for an element the world does not hold and one the caller may not link to (hidden from it, or a Collective a
        /// guest is not in), so this names the element and never says which. Null for any other error. Mirrors the
        /// TypeScript SDK's <c>linkTarget</c>; a failed bulk slot carries the two keys on <see cref="OWApiErrorBody"/>.
        /// </summary>
        public OWLinkTarget LinkTarget
        {
            get
            {
                if (!(StatusCode == 400 && Code == "invalid_link") || string.IsNullOrEmpty(RawBody)) return null;

                try
                {
                    var error = JObject.Parse(RawBody)["error"] as JObject;
                    var type = error?["target_type"] as JValue;
                    var id = error?["target_id"] as JValue;
                    return type?.Type == JTokenType.String && id?.Type == JTokenType.String
                        ? new OWLinkTarget((string)type, (string)id)
                        : null;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// A write would make the element larger than an element may be (422, <see cref="Limit"/>
        /// <c>element_bytes</c>). Nothing is saved. Mirrors the TypeScript SDK's <c>isElementTooLarge</c>.
        /// </summary>
        public bool IsElementTooLarge => Limit == "element_bytes";

        /// <summary>
        /// A write would give the element more link ids, across all its link fields, than it may hold (422,
        /// <see cref="Limit"/> <c>element_link_ids</c>). Nothing is saved. Mirrors the TypeScript SDK's
        /// <c>isElementTooManyLinks</c>.
        /// </summary>
        public bool IsElementTooManyLinks => Limit == "element_link_ids";

        /// <summary>
        /// A write would put an element's or the World's extension fields past their cap (422, <see cref="Limit"/>
        /// <c>extensions_bytes</c>). Nothing is saved. Mirrors the TypeScript SDK's <c>isExtensionsTooLarge</c>.
        /// </summary>
        public bool IsExtensionsTooLarge => Limit == "extensions_bytes";

        /// <summary>
        /// On a 422 whose <see cref="Param"/> is <c>fields</c>, when a read's <c>fields</c> list named fields its type
        /// does not have: every unknown name in the order sent, for each one another element type has, those types, and
        /// the names this type takes. The server refuses the whole list once, so the list is corrected in one try. Null
        /// for any other error, when the server sends no <c>unknown_fields</c>, or when the body is not JSON; an entry
        /// that is not a string is left out. npm's <c>fieldsRefusal</c>.
        /// </summary>
        public OWFieldsRefusal FieldsRefusal
        {
            get
            {
                if (StatusCode != 422 || Param != "fields" || string.IsNullOrEmpty(RawBody)) return null;

                try
                {
                    var nested = JObject.Parse(RawBody)["error"] as JObject;
                    if (!(nested?["unknown_fields"] is JArray unknown)) return null;

                    var held = nested["types_with_field"] is JObject byName
                        ? StringLists(byName)
                        : new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

                    return new OWFieldsRefusal(Strings(unknown), held, Strings(nested["allowed_fields"] as JArray));
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>The strings of <paramref name="list"/> in its order; anything that is not a string is left out, and null reads empty.</summary>
        internal static IReadOnlyList<string> Strings(JArray list)
        {
            var result = new List<string>();
            if (list == null) return result;
            foreach (var t in list)
                if (t.Type == JTokenType.String) result.Add((string)t);
            return result;
        }

        /// <summary>
        /// For each name in <paramref name="byName"/> whose value is a list, the strings of that list (<see cref="Strings"/>);
        /// a value that is not a list is left out.
        /// </summary>
        internal static IReadOnlyDictionary<string, IReadOnlyList<string>> StringLists(JObject byName)
        {
            var held = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            foreach (var p in byName.Properties())
                if (p.Value is JArray types) held[p.Name] = Strings(types);
            return held;
        }

        /// <summary>
        /// On a 422 <c>answer_not_parsed</c> from an AI use the server reads itself (<c>lens</c>, <c>subs-captain</c>):
        /// each answer it refused, in order, with its <see cref="OWAiRefusal.Word"/>, the provider's
        /// <see cref="OWAiRefusal.StopReason"/> and its <see cref="OWAiRefusal.OutputTokens"/>, so an answer cut off at
        /// <c>max_tokens</c> reads apart from one that finished in the wrong shape. Never the answer's text; a replay under
        /// the same idempotency key carries the same list. Null for any other error, or when the server sends no list; a
        /// row not in that shape is left out. Mirrors the TypeScript SDK's <c>refusals</c>.
        /// </summary>
        public IReadOnlyList<OWAiRefusal> Refusals
        {
            get
            {
                if (!IsAnswerNotParsed || string.IsNullOrEmpty(RawBody)) return null;

                try
                {
                    return OWAiRefusal.ListOf((JObject.Parse(RawBody)["error"] as JObject)?["refusals"]);
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// A conditional write's <c>If-Match</c> was stale (412 <c>precondition_failed</c>: a patch, a link edit or a delete): the
        /// element changed since the <c>change_seq</c> you sent, and nothing was written. <see cref="Current"/> is
        /// the element as it is now; decide from it, then send again with its <c>change_seq</c>.
        /// </summary>
        public bool IsPreconditionFailed => StatusCode == 412 && Code == "precondition_failed";

        /// <summary>
        /// The <c>current</c> object beside the envelope of a 412 (<see cref="IsPreconditionFailed"/>) or a 409
        /// <c>stale_proposal</c> (<see cref="IsStaleProposal"/>): the element as the server holds it now. Null on any
        /// other answer, when the server sent none, or when the body is not JSON.
        /// </summary>
        public JObject Current
            => StatusCode == 412 || IsStaleProposal ? BesideTheEnvelope()?["current"] as JObject : null;

        /// <summary>
        /// On a 409 <c>stale_proposal</c> (<see cref="IsStaleProposal"/>): each proposed field that moved since the
        /// proposal was made, with its value then and now (npm's <c>OwStaleProposalError.conflicts</c>). Empty on any
        /// other error, or when the server sent none. A change to a field the proposal does not name does not count.
        /// </summary>
        public IReadOnlyList<OWProposalConflict> Conflicts
        {
            get
            {
                var list = new List<OWProposalConflict>();
                if (!IsStaleProposal || !(BesideTheEnvelope()?["conflicts"] is JArray items)) return list;

                foreach (var item in items)
                {
                    if (item is JObject o && o["field"]?.Type == JTokenType.String)
                    {
                        list.Add(new OWProposalConflict { Field = (string)o["field"], Base = o["base"], Current = o["current"] });
                    }
                }

                return list;
            }
        }

        /// <summary>The whole answer as an object (the envelope and what the server sends beside it), or null when it is not JSON.</summary>
        private JObject BesideTheEnvelope()
        {
            if (string.IsNullOrEmpty(RawBody)) return null;

            try
            {
                return JObject.Parse(RawBody);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// A patch or a link edit became a proposal (202): this error is an <see cref="OWProposedError"/>,
        /// whose <see cref="OWProposedError.Proposal"/> is the row a keeper decides. The element did not change. Not a
        /// failure to retry: the write is waiting for a person.
        /// </summary>
        public bool IsProposed => StatusCode == 202 && this is OWProposedError;

        /// <summary>
        /// A proposal named a field the proposer's own view of the element does not hold (422 <c>field_not_visible</c>,
        /// <see cref="Param"/> names it): the element reaches this key only as a stub, and a proposal changes
        /// only what its proposer can read.
        /// </summary>
        public bool IsFieldNotVisible => StatusCode == 422 && Code == "field_not_visible";

        /// <summary>
        /// This proposer already has 5 open proposals on the element, or 50 in the world (422 <c>too_many_open</c>).
        /// Wait for a keeper to decide, or withdraw one; a lapsed proposal no longer counts.
        /// </summary>
        public bool IsTooManyOpen => StatusCode == 422 && Code == "too_many_open";

        /// <summary>
        /// An accept found a proposed field moved since the proposal was made (409 <c>stale_proposal</c>).
        /// Nothing was written and the proposal stays open; <see cref="Conflicts"/> lists each moved field and
        /// <see cref="Current"/> is the element as it is now. The proposer proposes again on the current text.
        /// </summary>
        public bool IsStaleProposal => StatusCode == 409 && Code == "stale_proposal";

        /// <summary>
        /// While the world takes agent seats' writes as proposals, an agent seat's key tried what it may not:
        /// delete an element it did not create, or accept or decline a proposal (403 <c>proposed_only</c>). On any world,
        /// a review of a new element by the member its mark names is the same 403. Retrying will not help; a
        /// person decides.
        /// </summary>
        public bool IsProposedOnly => StatusCode == 403 && Code == "proposed_only";

        /// <summary>
        /// An accept or decline of the key's own proposal (403 <c>own_proposal</c>): another keeper (the owner
        /// or a co-builder) decides it. Retrying will not help.
        /// </summary>
        public bool IsOwnProposal => StatusCode == 403 && Code == "own_proposal";

        /// <summary>
        /// A review of a new element that carries no <c>x_review_proposed</c> mark (422 <c>not_proposed</c>):
        /// nothing to settle. It was never written as proposed, or an accept already landed (a retried accept meets
        /// this; a retried decline meets a 404). npm's <c>isNotProposed</c>, the Python package's <c>is_not_proposed</c>.
        /// </summary>
        public bool IsNotProposed => StatusCode == 422 && Code == "not_proposed";

        /// <summary>
        /// A write whose <c>x_review_proposed</c> was empty (422 <c>review_mark_empty</c>, <c>param</c> the field): an
        /// empty string, one of White_Space only, <c>[]</c> or <c>{}</c>. The mark is read by presence, so an empty one
        /// marks nothing and the server never stores it; send the mark as an object (<c>by</c>, <c>evidence</c>,
        /// <c>expires</c>), or <c>null</c> to clear it. On every element write, a bulk write item by item. The review
        /// profile's rule 1 (schema-dist serial 87); <see cref="OWPayload.IsProposedOrInDoubt"/> reads a stored empty
        /// mark as settled.
        /// </summary>
        public bool IsReviewMarkEmpty => StatusCode == 422 && Code == "review_mark_empty";

        /// <summary>
        /// A write from a key below co-builder whose <c>x_review_proposed</c> or <c>x_review_checked</c> carries a
        /// <c>by</c> that holds something (a value that is not a string included; White_Space alone holds nothing) and is
        /// not the writer's own membership id, in a mark that is not exactly the one the element holds
        /// (403 <c>review_by_another</c>, <c>param</c> the mark; nothing written). Send your own membership id as
        /// <c>by</c>, or the mark exactly as the element holds it now. On a create, an update, a proposal and a bulk
        /// write item by item. Retrying will not help. npm's <c>isReviewByAnother</c> (4.152.0).
        /// </summary>
        public bool IsReviewByAnother => StatusCode == 403 && Code == "review_by_another";

        /// <summary>
        /// Seconds to wait before retrying, from the <c>Retry-After</c> header (a delay in seconds,
        /// or an HTTP date turned into one), else null. The server sends it on 503 <c>server_busy</c>,
        /// 429 <c>rate_limited</c> and <c>quota_exceeded</c>, and 409 <c>idempotency_in_flight</c>.
        /// This client never retries on its own; the value is here so callers can back off politely.
        /// </summary>
        public int? RetryAfter { get; }

        /// <summary>
        /// True when sending the same request again, after <see cref="RetryAfter"/> when there is
        /// one, could succeed once that wait has passed: a server fault, a busy server (503 <c>server_busy</c>),
        /// the PIN wait (429 <c>rate_limited</c>, <see cref="Param"/> naming the PIN: ten different PINs were tried on
        /// this key or account inside fifteen minutes, and every request carrying a PIN there waits, the right one too;
        /// <see cref="RetryAfter"/> is the real wait, 15 s just after a PIN arrives, else up to 900 s; the same wrong PIN
        /// sent again never counts), or a same-key request still running (409
        /// <c>idempotency_in_flight</c>: send the same key and body again, and it replays the first
        /// one's answer; the image routes' 409 <c>upload_pending</c> and <c>removal_in_flight</c>
        /// likewise). False for a daily allowance used up (429 <c>quota_exceeded</c>, and an AI use's
        /// own 429 <c>use_ceiling</c>, each lasting until midnight UTC), for a feature switched off (503 <c>ask_unavailable</c>,
        /// <c>media_unavailable</c>), and for every other 4xx, which fails again identically.
        /// </summary>
        public bool IsRetryable
        {
            get
            {
                switch (Code)
                {
                    case "idempotency_in_flight":
                    case "upload_pending":
                    case "removal_in_flight":
                        return StatusCode == 409;
                    case "quota_exceeded":
                    case "use_ceiling":
                    case "ask_unavailable":
                    case "media_unavailable":
                        return false;
                    default:
                        return StatusCode == 429 || StatusCode >= 500;
                }
            }
        }

        public OWApiError(
            HttpStatusCode status,
            string message,
            string type = null,
            string code = null,
            string param = null,
            string docUrl = null,
            string rawBody = null,
            int? retryAfter = null)
            : base(BuildMessage(status, message, code, param))
        {
            Status = status;
            Type = type;
            Code = code;
            Param = param;
            DocUrl = docUrl;
            RawBody = rawBody;
            RetryAfter = retryAfter;
        }

        /// <summary>
        /// <c>Retry-After</c> as seconds: a non-negative delay, or an HTTP date turned into one; else
        /// null. As the npm SDK's <c>parseRetryAfter</c>: only a value with a letter in it is read as
        /// a date, so <c>"1.5"</c>, <c>"-1"</c> or <c>"+5"</c> is null, never "retry now".
        /// </summary>
        public static int? ParseRetryAfter(string value, DateTimeOffset now)
        {
            if (value == null) return null;
            var v = value.Trim();
            if (v.Length == 0) return null;

            var digits = true;
            var letter = false;
            foreach (var c in v)
            {
                if (c < '0' || c > '9') digits = false;
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) letter = true;
            }

            if (digits) return int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out var s) ? s : int.MaxValue;
            if (!letter) return null;

            if (!DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var when))
            {
                return null;
            }

            var seconds = Math.Ceiling((when - now).TotalSeconds);
            return seconds <= 0 ? 0 : seconds >= int.MaxValue ? int.MaxValue : (int)seconds;
        }

        private static string BuildMessage(HttpStatusCode status, string message, string code, string param)
        {
            var text = $"OnlyWorlds API {(int)status}";
            if (!string.IsNullOrEmpty(code)) text += $" [{code}]";
            if (!string.IsNullOrEmpty(param)) text += $" (field: {param})";
            if (!string.IsNullOrEmpty(message)) text += $": {message}";
            return text;
        }
    }

    /// <summary>
    /// What a 422 with <c>param</c> <c>fields</c> carries beside its message, when a read's <c>fields</c> list names
    /// fields its type does not have: the whole list is refused once, with every unknown name, so a caller corrects it
    /// in one try. Read from <see cref="OWApiError.FieldsRefusal"/>. npm's <c>OwFieldsRefusal</c>.
    /// </summary>
    public sealed class OWFieldsRefusal
    {
        /// <summary>Every name in the list that the type does not have, in the order sent.</summary>
        public IReadOnlyList<string> UnknownFields { get; }

        /// <summary>For each unknown name another element type has, those types. A name no type has is not a key here.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> TypesWithField { get; }

        /// <summary>
        /// The names this type's <c>fields</c> takes. An extension field name (<c>x_</c>, <c>atlas_</c>, <c>shadow_</c>)
        /// passes too and is not listed.
        /// </summary>
        public IReadOnlyList<string> AllowedFields { get; }

        internal OWFieldsRefusal(
            IReadOnlyList<string> unknownFields,
            IReadOnlyDictionary<string, IReadOnlyList<string>> typesWithField,
            IReadOnlyList<string> allowedFields)
        {
            UnknownFields = unknownFields;
            TypesWithField = typesWithField;
            AllowedFields = allowedFields;
        }
    }

    /// <summary>
    /// The element a refused link names (<see cref="OWApiError.LinkTarget"/>): its type slug and its id. The world may
    /// not hold it, or the caller may not link to it; the server does not say which. npm's <c>linkTarget</c>.
    /// </summary>
    public sealed class OWLinkTarget
    {
        /// <summary>The element's type slug, as a body's <c>type</c> (<c>character</c>).</summary>
        public string Type { get; }

        /// <summary>The element's id.</summary>
        public string Id { get; }

        internal OWLinkTarget(string type, string id)
        {
            Type = type;
            Id = id;
        }
    }

    /// <summary>
    /// One answer the server refused before it gave up on an AI use it reads itself (<c>lens</c>, <c>subs-captain</c>),
    /// from a 422 <c>answer_not_parsed</c>'s <c>refusals</c> (<see cref="OWApiError.Refusals"/>, or a failed bulk slot's
    /// <see cref="OWApiErrorBody.Refusals"/>). It never carries the answer's text. npm's <c>OwAiRefusal</c>.
    /// </summary>
    public sealed class OWAiRefusal
    {
        /// <summary>Why the server refused the answer (<c>empty</c>, <c>not_json</c>, ...).</summary>
        public string Word { get; }

        /// <summary>
        /// How the provider says the answer ended: <c>max_tokens</c> means it ran out of room, unlike one that finished in
        /// the wrong shape.
        /// </summary>
        public string StopReason { get; }

        /// <summary>The output tokens the answer spent.</summary>
        public long OutputTokens { get; }

        internal OWAiRefusal(string word, string stopReason, long outputTokens)
        {
            Word = word;
            StopReason = stopReason;
            OutputTokens = outputTokens;
        }

        /// <summary>The largest whole number a double holds exactly, 2^53 - 1 (the TypeScript SDK's <c>Number.MAX_SAFE_INTEGER</c>).</summary>
        private const double SafeWhole = 9007199254740991.0;

        /// <summary>
        /// The rows of a <c>refusals</c> list, in order: a row is kept when <c>word</c> and <c>stop_reason</c> are strings
        /// and <c>output_tokens</c> is a whole number within 2^53 - 1 either way (the TypeScript SDK's
        /// <c>Number.isSafeInteger</c>, so <c>7.0</c> is 7, as JSON Schema's <c>integer</c> admits it); anything else is
        /// left out. Null when <paramref name="list"/> is not a list.
        /// </summary>
        internal static IReadOnlyList<OWAiRefusal> ListOf(JToken list)
        {
            if (!(list is JArray rows)) return null;
            var kept = new List<OWAiRefusal>();
            foreach (var row in rows)
            {
                if (!(row is JObject o)) continue;
                if (o["word"]?.Type != JTokenType.String || o["stop_reason"]?.Type != JTokenType.String) continue;
                if (!SafeInteger(o["output_tokens"], out var tokens)) continue;
                kept.Add(new OWAiRefusal((string)o["word"], (string)o["stop_reason"], tokens));
            }

            return kept;
        }

        private static bool SafeInteger(JToken token, out long value)
        {
            value = 0;
            if (!(token is JValue v) || (v.Type != JTokenType.Integer && v.Type != JTokenType.Float)) return false;
            double d;
            try
            {
                d = Convert.ToDouble(v.Value, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return false;
            }

            if (double.IsNaN(d) || double.IsInfinity(d) || Math.Floor(d) != d || d < -SafeWhole || d > SafeWhole) return false;
            value = v.Type == JTokenType.Integer && v.Value is long l ? l : (long)d;
            return true;
        }
    }

    /// <summary>
    /// A network-layer failure: the request never got an answer.
    /// </summary>
    /// <remarks>
    /// Deliberately not an <see cref="OWApiError"/>. "The server rejected this" and "the server was
    /// unreachable" want different handling -- the first is a bug in the request, the second is a
    /// condition to retry or surface as offline.
    /// </remarks>
    public sealed class OWTransportError : Exception
    {
        public OWTransportError(string message, Exception inner = null) : base(message, inner) { }
    }
}
