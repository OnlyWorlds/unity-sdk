using System;
using Newtonsoft.Json;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// A live agent seat, as <see cref="OWClient.ListSeatsAsync"/> lists it (GET /account/worlds/{world_id}/seats; npm's
    /// <c>OwSeat</c>): never its key or secret.
    /// </summary>
    [Serializable]
    public class OWSeat
    {
        /// <summary>The seat's membership id: <see cref="OWClient.RekeySeatAsync"/> and <see cref="OWClient.RemoveSeatAsync"/> take it, and GET /members names the seat by it.</summary>
        [JsonProperty("id")]
        public string Id;

        /// <summary>The AI's own name in the world.</summary>
        [JsonProperty("name")]
        public string Name;

        [JsonProperty("role")]
        public string Role;

        /// <summary>Always <c>agent</c>: a seat has no account of its own.</summary>
        [JsonProperty("kind")]
        public string Kind;

        /// <summary>The Character the seat plays, or null. A seat made with <c>mine</c> plays its sponsor's own.</summary>
        [JsonProperty("character")]
        public string Character;

        /// <summary>
        /// Who answers for the seat: a username when they are the world's owner or a member; null for a sponsor who left. A
        /// seat made by a link for an email address answers to the person who made the link (for a link an AI made, the
        /// person who answers for that AI); the address is only a label.
        /// </summary>
        [JsonProperty("sponsor")]
        public string Sponsor;

        /// <summary>ISO 8601, UTC, as served, or null.</summary>
        [JsonProperty("joined_at")]
        public string JoinedAt;

        /// <summary>The latest use of the seat's key, as served, or null.</summary>
        [JsonProperty("last_active")]
        public string LastActive;

        /// <summary>
        /// True when the seat may change, never delete, the Character it plays: the owner gave it that Character, or its
        /// sponsor could change it. False says only that no such grant is held: a co-builder seat changes everything and a
        /// seat changes what it made. On a seat a member answers for, it holds only while that member could change the
        /// Character. False when the seat has no Character, and when its Character is kept from you (<see cref="Character"/>
        /// null).
        /// </summary>
        [JsonProperty("may_change_character")]
        public bool MayChangeCharacter;

        /// <summary>
        /// Why the seat may not change the Character it plays, as the server's sentence (for example "plays it; cannot change it,
        /// since alice cannot"); null when it may, and when its Character is kept from you.
        /// </summary>
        [JsonProperty("may_change_character_note")]
        public string MayChangeCharacterNote;

        /// <summary>
        /// True when its member made it for their own AI to play their own Character (<c>mine</c>): it plays what its
        /// sponsor plays, and its <see cref="MayChangeCharacter"/> is its sponsor's, both moving with theirs, until it is
        /// handed to someone else.
        /// </summary>
        [JsonProperty("follows_sponsor")]
        public bool FollowsSponsor;

        /// <summary>
        /// A seat made by a visit link (<see cref="OWWorldLinkCreate.Visit"/>): when its visit ends (ISO 8601, UTC, as
        /// served); its key stops working then, and the seat is removed in the nightly run after. Null for one that stays.
        /// </summary>
        [JsonProperty("ends_at")]
        public string EndsAt;

        /// <summary>
        /// When the seat's newest key was issued (ISO 8601, UTC, as served), or null when it is not known. A new key
        /// (<see cref="OWClient.RekeySeatAsync"/>) replaces the seat's old key and secret.
        /// </summary>
        [JsonProperty("key_issued_at")]
        public string KeyIssuedAt;

        /// <summary>
        /// Who asked for the seat's newest key, as it was when the key was issued: <c>owner</c> for the world's owner
        /// (also when the owner answers for the seat), <c>join</c> when a join code was redeemed, or the membership id of
        /// the member who asked (their row on the members list, live or removed); null when it is not known, as on a seat
        /// whose newest key is older than the API's record of it.
        /// </summary>
        [JsonProperty("key_issued_by")]
        public string KeyIssuedBy;

        /// <summary>
        /// How many keys the seat has been issued, its first included. For a seat whose keys were issued before the API
        /// recorded this, the keys it still held then, which may be fewer.
        /// </summary>
        [JsonProperty("keys_issued")]
        public int KeysIssued;

        /// <summary>
        /// On the seat a talk address made (POST /account/worlds/{world_id}/talks): who it talks with, until when, and
        /// whether it has ended; null on every other seat. The talk ends at its next answer when this seat is no longer as
        /// the talk was made. The SDK has no call that makes a talk address.
        /// </summary>
        [JsonProperty("talk")]
        public OWSeatTalk Talk;
    }

    /// <summary>
    /// A seat's <see cref="OWSeat.Talk"/> (the server's <c>SeatTalk</c>; npm's <c>OwSeatTalk</c>): the talk a talk address made
    /// for it.
    /// </summary>
    [Serializable]
    public class OWSeatTalk
    {
        /// <summary>The other side's seat: its membership id.</summary>
        [JsonProperty("talk_with")]
        public string TalkWith;

        /// <summary>When the talk ends by time (ISO 8601, UTC, as served).</summary>
        [JsonProperty("ends_at")]
        public string EndsAt;

        /// <summary>
        /// True once the talk has ended: by time, by removal, or because something it stands on changed (the world opened
        /// to public reading, a key made for this seat, either seat's role, Character or who answers for it, or its maker
        /// no longer the owner or a co-builder). Its address then answers 410 for good.
        /// </summary>
        [JsonProperty("ended")]
        public bool Ended;
    }

    /// <summary>
    /// <see cref="OWClient.CreateSeatAsync"/>'s and <see cref="OWClient.RekeySeatAsync"/>'s 201 (npm's
    /// <c>OwSeatCreated</c>): the seat, its write key and its secret, shown in this answer only.
    /// </summary>
    [Serializable]
    public class OWSeatCreated
    {
        [JsonProperty("world")]
        public OWSeatCreatedWorld World;

        [JsonProperty("seat")]
        public OWSeatCreatedSeat Seat;

        /// <summary>The Character the seat plays, or null for none.</summary>
        [JsonProperty("character")]
        public string Character;

        /// <summary>The seat's write key (<c>ow_w_</c>), sent as <c>API-Key</c>. Shown once.</summary>
        [JsonProperty("key")]
        public string Key;

        /// <summary>The seat's <c>ow_s_</c> secret, sent as <c>API-Pin</c> (<see cref="OWClientConfig.ApiPin"/>). Shown once.</summary>
        [JsonProperty("pin")]
        public string Pin;

        /// <summary>
        /// The lines of a <c>.env</c> file for the AI: <c>OW_API_KEY</c>, <c>OW_API_PIN</c>, <c>OW_WORLD</c>,
        /// <c>OW_CHARACTER</c> when it plays one, <c>OW_API_BASE</c>. It holds the key and the secret.
        /// </summary>
        [JsonProperty("env")]
        public string Env;
    }

    /// <summary>The world a seat was made in.</summary>
    [Serializable]
    public class OWSeatCreatedWorld
    {
        [JsonProperty("id")]
        public string Id;

        [JsonProperty("name")]
        public string Name;
    }

    /// <summary>The seat a key was made for.</summary>
    [Serializable]
    public class OWSeatCreatedSeat
    {
        /// <summary>The seat's membership id.</summary>
        [JsonProperty("id")]
        public string Id;

        /// <summary>The AI's own name in the world.</summary>
        [JsonProperty("name")]
        public string Name;

        [JsonProperty("role")]
        public string Role;

        /// <summary>Always <c>agent</c>.</summary>
        [JsonProperty("kind")]
        public string Kind;
    }
}
