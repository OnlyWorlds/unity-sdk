using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// Joining by link: the code's shape in a pasted link, the two keyless POSTs,
    /// and both of /join's answers. The bodies below are keel's schemas field for field
    /// (<c>accounts/join_api.py</c>: PLAYER_JOINED_SCHEMA, JOIN_SCHEMA, PREVIEW_SCHEMA).
    /// </summary>
    public class OWJoinTests
    {
        private const string Base = "https://example.test/api/v2";
        private const string Code = "ow_j_EoEUrAfQ9xumy-lbBJqXix3q1xl49-P4";

        private const string PlayerJoined = @"{""kind"":""player"",""key"":""ow_r_guest"",
            ""world"":{""id"":""0196f0a2-0000-7000-8000-000000000001"",""name"":""Moppetopia"",""description"":""""},
            ""character"":{""id"":""0196f0a2-0000-7000-8000-0000000000c1"",""name"":""Pip""},""role"":""guest""}";

        private const string AgentJoined = @"{""kind"":""agent"",
            ""world"":{""id"":""0196f0a2-0000-7000-8000-000000000001"",""name"":""Moppetopia"",""description"":""""},
            ""seat"":{""id"":""s1"",""role"":""contributor"",""agent_name"":""Scribe""},
            ""with_character"":false,""character"":null,""key"":""ow_w_seat"",""pin"":""ow_s_secret"",
            ""base_url"":""https://example.test/api/v2"",""env"":""OW_KEY=ow_w_seat"",""next"":[],""members"":[],
            ""front_door"":{""sponsor"":{""id"":""m-sam"",""kind"":""person"",""name"":""The Mapmaker""},
                ""sponsor_character"":""c-map"",""my_character"":null,""charter"":""law-1"",""charter_skill"":[""obj-1"",""obj-2""]},
            ""reading_aids"":{""charter"":{""id"":""law-1"",""name"":""House rules"",""rules"":[],""skill"":[""obj-1"",""obj-2""]},
                ""guide"":null,""domains"":[{""id"":""con-d1"",""name"":""The Harbour"",""sentence"":""Where the ships come in."",""hubs"":[]}]}}";

        private const string Preview = @"{""reader"":""player"",""world"":{""name"":""Moppetopia"",""description"":""A demo""},
            ""invited_by"":""Sam"",""note"":null,""owner_character"":""The Mapmaker"",""role"":""guest"",""with_character"":true,
            ""expires_at"":""2026-10-26T14:00:00+00:00"",""glimpse"":null}";

        // A person link's preview with the note its maker wrote (keel's preview, accounts/join_api.py: `note`, a person
        // link's only, plain text with its line breaks, else null).
        private const string PersonPreview = @"{""reader"":""person"",""world"":{""name"":""Moppetopia"",""description"":""A demo""},
            ""invited_by"":""Sam"",""note"":""Come and help with the harbour.\nBring the maps."",""owner_character"":null,
            ""role"":""contributor"",""with_character"":false,""expires_at"":""2026-10-26T14:00:00+00:00"",""glimpse"":null}";

        // The glimpse the TypeScript SDK's test sends (4.189.0): a contributor's link, two things, one link between them.
        private const string Glimpse = @"{""picked_by"":""links"",""things"":[{""name"":""Gela"",""type"":""location""},
            {""name"":""Ada"",""type"":""character""}],""links"":[{""from"":1,""to"":0,""field"":""location"",""label"":""is at""}]}";

        private const string GlimpsePreview = @"{""reader"":""person"",""world"":{""name"":""Moppetopia"",""description"":""A demo""},
            ""invited_by"":""Sam"",""note"":null,""owner_character"":null,""role"":""contributor"",""with_character"":false,
            ""expires_at"":""2026-10-26T14:00:00+00:00"",""glimpse"":" + Glimpse + "}";

        // A party link's preview: keel's table_preview keys after the seven (accounts/agents.py, PR 110).
        private const string TablePreview = @"{""reader"":""player"",""world"":{""name"":""Moppetopia"",""description"":""A demo""},
            ""invited_by"":""Sam"",""note"":null,""owner_character"":null,""role"":""guest"",""with_character"":true,
            ""expires_at"":""2026-10-26T14:00:00+00:00"",""glimpse"":null,
            ""max_uses"":4,""uses_left"":3,""name_required"":false,
            ""characters"":[{""id"":""c-ana"",""name"":""Ana"",""image_url"":null,""taken"":false},
                            {""id"":""c-bo"",""name"":""Bo"",""image_url"":""https://media.onlyworlds.com/bo.webp"",""taken"":true}]}";

        private static FakeTransport Refusing(string code, string param) => new FakeTransport
        {
            Status = 422,
            ResponseBody = @"{""error"":{""type"":""invalid_request"",""code"":""" + code + @""",""param"":"
                + (param == null ? "null" : @"""" + param + @"""") + @",""message"":""refused""}}",
        };

        // -- ParseLink --------------------------------------------------------

        [TestCase("https://www.onlyworlds.com/join#" + Code, Code)]
        [TestCase("  http://localhost:8000/join#" + Code + "\n", Code)]
        [TestCase("https://www.onlyworlds.com/join/0196f0a2-0000-7000-8000-000000000001#" + Code, Code)]
        [TestCase(Code, Code)]
        [TestCase("#" + Code, Code)]
        public void ParseLink_FindsTheCode(string text, string expected)
        {
            Assert.AreEqual(expected, OWJoin.ParseLink(text));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("https://www.onlyworlds.com/join")]
        [TestCase("https://www.onlyworlds.com/join#")]
        [TestCase("ow_j_")]
        [TestCase("ow_r_readkey")]
        [TestCase("ow_j_two words")]
        public void ParseLink_RefusesTextWithNoCode(string text)
        {
            Assert.IsNull(OWJoin.ParseLink(text));
        }

        // -- The requests -----------------------------------------------------

        [Test]
        public async Task Redeem_PostsTheCodeAndNameWithNoCredential()
        {
            var t = new FakeTransport { Status = 201, ResponseBody = PlayerJoined };
            await OWJoin.RedeemAsync(Code, t, name: "Ana", baseUrl: Base);

            Assert.AreEqual("POST", t.Last.Method);
            Assert.AreEqual(Base + "/join", t.Last.Url);
            Assert.AreEqual(Code, (string)t.LastBody["code"]);
            Assert.AreEqual("Ana", (string)t.LastBody["name"]);
            Assert.IsFalse(t.LastBody.ContainsKey("agent_name"));
            Assert.IsFalse(t.Last.Headers.ContainsKey("API-Key"));
            Assert.IsFalse(t.Last.Headers.ContainsKey("API-Pin"));
            Assert.IsFalse(t.Last.Headers.ContainsKey("Authorization"));
        }

        [Test]
        public async Task Redeem_LeavesOutWhatTheCallerLeftOut()
        {
            var t = new FakeTransport { Status = 201, ResponseBody = PlayerJoined };
            await OWJoin.RedeemAsync(Code, t, baseUrl: Base);

            // A blank name means the Character's own name; an absent one must not arrive as null.
            Assert.AreEqual(1, t.LastBody.Count);
        }

        [Test]
        public async Task Redeem_SendsAnAgentsName()
        {
            var t = new FakeTransport { Status = 201, ResponseBody = AgentJoined };
            await OWJoin.RedeemAsync(Code, t, agentName: "Scribe", baseUrl: Base);

            Assert.AreEqual("Scribe", (string)t.LastBody["agent_name"]);
            Assert.IsFalse(t.LastBody.ContainsKey("name"));
        }

        [Test]
        public async Task Preview_PostsTheCodeWithNoCredential()
        {
            var t = new FakeTransport { ResponseBody = Preview };
            await OWJoin.PreviewAsync(Code, t, Base);

            Assert.AreEqual(Base + "/join/preview", t.Last.Url);
            Assert.AreEqual(1, t.LastBody.Count);
            Assert.IsFalse(t.Last.Headers.ContainsKey("API-Key"));
            Assert.IsFalse(t.Last.Headers.ContainsKey("Authorization"));
        }

        [Test]
        public async Task TheDefaultHostIsProduction()
        {
            var t = new FakeTransport { ResponseBody = Preview };
            await OWJoin.PreviewAsync(Code, t);

            Assert.AreEqual("https://www.onlyworlds.com/api/v2/join/preview", t.Last.Url);
        }

        // -- The answers ------------------------------------------------------

        [Test]
        public async Task APlayersAnswer_IsAReadKeyAndItsCharacter()
        {
            var t = new FakeTransport { Status = 201, ResponseBody = PlayerJoined };
            var joined = await OWJoin.RedeemAsync(Code, t, baseUrl: Base);

            Assert.IsTrue(joined.IsPlayer);
            Assert.IsFalse(joined.IsAgent);
            Assert.AreEqual("ow_r_guest", joined.Key);
            Assert.AreEqual(OWKeyKind.Read, OWKey.DetectKind(joined.Key));
            Assert.IsNull(joined.Pin);
            Assert.AreEqual("0196f0a2-0000-7000-8000-000000000001", joined.World.Id);
            Assert.AreEqual("Pip", joined.Character.Name);
            Assert.AreEqual("guest", joined.RoleInWorld);
            Assert.IsNull(joined.Seat);
        }

        [Test]
        public async Task AnAgentsAnswer_IsASeatKeyAndSecret()
        {
            var t = new FakeTransport { Status = 201, ResponseBody = AgentJoined };
            var joined = await OWJoin.RedeemAsync(Code, t, agentName: "Scribe", baseUrl: Base);

            Assert.IsTrue(joined.IsAgent);
            Assert.AreEqual("ow_w_seat", joined.Key);
            Assert.AreEqual("ow_s_secret", joined.Pin);
            Assert.AreEqual("contributor", joined.RoleInWorld);
            Assert.AreEqual("Scribe", joined.Seat.AgentName);
            Assert.IsNull(joined.Character);
            Assert.AreEqual("OW_KEY=ow_w_seat", joined.Env);
        }

        [Test]
        public async Task AnAgentsAnswer_CarriesTheWorldsFrontDoor()
        {
            // The sponsor who answers for the seat, their Character, and the Charter to read first.
            var t = new FakeTransport { Status = 201, ResponseBody = AgentJoined };
            var door = (await OWJoin.RedeemAsync(Code, t, agentName: "Scribe", baseUrl: Base)).FrontDoor;

            Assert.IsNotNull(door);
            Assert.AreEqual("m-sam", door.Sponsor.Id);
            Assert.AreEqual("person", door.Sponsor.Kind);
            Assert.AreEqual("The Mapmaker", door.Sponsor.Name);
            Assert.AreEqual("c-map", door.SponsorCharacter);
            Assert.IsNull(door.MyCharacter);
            Assert.AreEqual("law-1", door.Charter);
            CollectionAssert.AreEqual(new[] { "obj-1", "obj-2" }, door.CharterSkill);
        }

        [Test]
        public async Task AnAgentsAnswer_CarriesTheReadingAids()
        {
            // The same packet as GET /me's, as the new seat reads the world.
            var t = new FakeTransport { Status = 201, ResponseBody = AgentJoined };
            var aids = (await OWJoin.RedeemAsync(Code, t, agentName: "Scribe", baseUrl: Base)).ReadingAids;

            Assert.IsNotNull(aids);
            Assert.AreEqual("law-1", aids.Charter.Id);
            CollectionAssert.AreEqual(new[] { "obj-1", "obj-2" }, aids.Charter.Skill);
            Assert.IsNull(aids.Guide);
            Assert.AreEqual("The Harbour", aids.Domains.Single().Name);
        }

        [Test]
        public async Task APlayersAnswer_HasNoFrontDoor()
        {
            var t = new FakeTransport { Status = 201, ResponseBody = PlayerJoined };
            Assert.IsNull((await OWJoin.RedeemAsync(Code, t, baseUrl: Base)).FrontDoor);
            Assert.IsNull((await OWJoin.RedeemAsync(Code, t, baseUrl: Base)).ReadingAids, "nor the aids");
        }

        [Test]
        public async Task APreview_ReadsEveryField()
        {
            var t = new FakeTransport { ResponseBody = Preview };
            var p = await OWJoin.PreviewAsync(Code, t, Base);

            Assert.AreEqual("player", p.Reader);
            Assert.AreEqual("Moppetopia", p.World.Name);
            Assert.AreEqual("A demo", p.World.Description);
            Assert.IsNull(p.World.Id);
            Assert.AreEqual("Sam", p.InvitedBy);
            Assert.AreEqual("The Mapmaker", p.OwnerCharacter);
            Assert.AreEqual("guest", p.Role);
            Assert.IsTrue(p.WithCharacter);
            Assert.AreEqual("2026-10-26T14:00:00+00:00", p.ExpiresAt);
            Assert.IsNull(p.Note, "a player link keeps no note");
            Assert.IsNull(p.Glimpse, "a player's link shows no glimpse");

            // A link for one carries none of a table's keys.
            Assert.IsFalse(p.IsTable);
            Assert.IsNull(p.MaxUses);
            Assert.IsNull(p.UsesLeft);
            Assert.IsNull(p.NameRequired);
            Assert.IsNull(p.Characters);
        }

        // keel's join preview since 2026-12-27: an AI's link carries the name its maker gave the AI, null when they gave none, and
        // no such key on a person's or a player's link. Kills: the key unmapped or misspelt.
        [Test]
        public async Task AnAIsLink_PreviewsTheNameItsMakerGaveIt()
        {
            var named = Preview.TrimEnd().TrimEnd('}') + @",""agent_name"":""Scribe""}";
            Assert.AreEqual("Scribe", (await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = named }, Base)).AgentName);
            var none = named.Replace(@"""agent_name"":""Scribe""", @"""agent_name"":null");
            Assert.AreNotEqual(named, none, "the null was planted");
            Assert.IsNull((await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = none }, Base)).AgentName, "none given");
            Assert.IsNull((await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = Preview }, Base)).AgentName, "absent: null");
        }

        // The TypeScript SDK's OwJoinPreview.visit_days and the agent join's seat.ends_at (4.230.0): an AI's link that is a
        // visit previews how many days the seat lasts, and its join answer says when the seat ends; null for a seat that
        // stays, and absent from a server that does not send them. Kills: either key unmapped or misspelt, or null read as 0.
        [Test]
        public async Task AVisit_PreviewsItsDays_AndItsJoinSaysWhenTheSeatEnds()
        {
            var visit = @"{""reader"":""agent"",""world"":{""name"":""Moppetopia"",""description"":""A demo""},""invited_by"":""Sam"",
                ""note"":null,""owner_character"":null,""role"":""contributor"",""with_character"":false,
                ""expires_at"":""2026-12-08T14:00:00+00:00"",""glimpse"":null,""visit_days"":7}";
            Assert.AreEqual(7, (await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = visit }, Base)).VisitDays);
            var stays = visit.Replace(@"""visit_days"":7", @"""visit_days"":null");
            Assert.IsNull((await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = stays }, Base)).VisitDays, "a seat that stays");
            Assert.IsNull((await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = Preview }, Base)).VisitDays, "absent: null");

            var joined = AgentJoined.Replace(@"""agent_name"":""Scribe""}", @"""agent_name"":""Scribe"",""ends_at"":""2026-12-08T19:00:00+00:00""}");
            Assert.AreNotEqual(AgentJoined, joined, "the seat's ends_at was planted");
            var seat = (await OWJoin.RedeemAsync(Code, new FakeTransport { Status = 201, ResponseBody = joined }, agentName: "Scribe", baseUrl: Base)).Seat;
            Assert.AreEqual("2026-12-08T19:00:00+00:00", seat.EndsAt);
            var older = (await OWJoin.RedeemAsync(Code, new FakeTransport { Status = 201, ResponseBody = AgentJoined }, agentName: "Scribe", baseUrl: Base)).Seat;
            Assert.IsNull(older.EndsAt, "absent: null");
        }

        // The TypeScript SDK's OwJoinPreview.note (4.188.0): a string or null. Kills: the note left unread, read under
        // another key, or its line break lost.
        [Test]
        public async Task APersonLinksPreview_ReadsTheNoteAsWritten_LineBreakKept()
        {
            var t = new FakeTransport { ResponseBody = PersonPreview };
            var p = await OWJoin.PreviewAsync(Code, t, Base);

            Assert.AreEqual("person", p.Reader);
            Assert.AreEqual("Come and help with the harbour.\nBring the maps.", p.Note);
            Assert.AreEqual("Sam", p.InvitedBy, "the note is not the inviter's name");
        }

        // The TypeScript SDK's OwJoinPreview.character_name (4.211.0): a person's link that names the Character its person
        // will play answers that Character's name; null when it names none or the Character was since deleted, hidden or
        // taken; absent on an agent's or a player's link. Kills: the key left unread, read under another key (the owner's
        // Character), or absent read as anything but null.
        [Test]
        public async Task APersonLinksPreview_ReadsTheCharacterItNames_NullOrAbsentReadNone()
        {
            var named = PersonPreview
                .Replace(@"""owner_character"":null", @"""owner_character"":""The Mapmaker""")
                .Replace(@"""glimpse"":null}", @"""glimpse"":null,""character_name"":""Ada""}");
            var p = await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = named }, Base);
            Assert.AreEqual("Ada", p.CharacterName);
            Assert.AreEqual("The Mapmaker", p.OwnerCharacter, "the Character the link names is not the owner's");

            var none = PersonPreview.Replace(@"""glimpse"":null}", @"""glimpse"":null,""character_name"":null}");
            Assert.IsNull((await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = none }, Base)).CharacterName,
                "null: the link names none, or its Character was deleted, hidden or taken");

            Assert.IsNull((await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = PersonPreview }, Base)).CharacterName,
                "absent reads as none");
            Assert.IsNull((await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = Preview }, Base)).CharacterName,
                "a player's link has no such key");
        }

        // The TypeScript SDK's previewJoin glimpse vector (4.189.0): the group comes back as it was sent, and null reads
        // null. Written back out, the group is the JSON that came in, key for key, so a thing read with an id, a link
        // without its label or a key read under another name fails here (npm's deepEqual). keel's document holds
        // picked_by to two words, strand and links.
        [Test]
        public async Task APreview_ReadsTheGlimpse_AGroupOrNull()
        {
            var p = await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = GlimpsePreview }, Base);
            var g = p.Glimpse;

            Assert.IsNotNull(g, "a contributor's link shows its glimpse");
            Assert.AreEqual("links", g.PickedBy);
            Assert.IsTrue(g.IsLinks);
            Assert.IsFalse(g.IsStrand);
            Assert.AreEqual(new[] { "Gela", "Ada" }, g.Things.Select(x => x.Name).ToArray());
            Assert.AreEqual(new[] { "location", "character" }, g.Things.Select(x => x.Type).ToArray());
            Assert.AreEqual(1, g.Links.Count);
            Assert.AreEqual(1, g.Links[0].From, "from is the thing whose field holds the link: Ada");
            Assert.AreEqual(0, g.Links[0].To);
            Assert.AreEqual("location", g.Links[0].Field);
            Assert.AreEqual("is at", g.Links[0].Label);

            var back = Newtonsoft.Json.Linq.JToken.FromObject(g);
            Assert.IsTrue(Newtonsoft.Json.Linq.JToken.DeepEquals(Newtonsoft.Json.Linq.JToken.Parse(Glimpse), back),
                "the glimpse written back is the one sent: " + back.ToString(Newtonsoft.Json.Formatting.None));

            var strand = await OWJoin.PreviewAsync(Code,
                new FakeTransport { ResponseBody = GlimpsePreview.Replace(@"""picked_by"":""links""", @"""picked_by"":""strand""") }, Base);
            Assert.IsTrue(strand.Glimpse.IsStrand);
            Assert.IsFalse(strand.Glimpse.IsLinks);

            var none = await OWJoin.PreviewAsync(Code, new FakeTransport { ResponseBody = PersonPreview }, Base);
            Assert.IsNull(none.Glimpse, "null reads null");
        }

        [Test]
        public async Task ATablePreview_ReadsItsPlacesAndItsCharactersInOrder()
        {
            var t = new FakeTransport { ResponseBody = TablePreview };
            var p = await OWJoin.PreviewAsync(Code, t, Base);

            Assert.IsTrue(p.IsTable);
            Assert.AreEqual(4, p.MaxUses);
            Assert.AreEqual(3, p.UsesLeft);
            Assert.AreEqual(false, p.NameRequired);
            Assert.IsNull(p.OwnerCharacter);
            Assert.AreEqual(new[] { "c-ana", "c-bo" }, p.Characters.ConvertAll(c => c.Id));
            Assert.AreEqual("Bo", p.Characters[1].Name);
            Assert.IsNull(p.Characters[0].ImageUrl);
            Assert.AreEqual("https://media.onlyworlds.com/bo.webp", p.Characters[1].ImageUrl);
            Assert.AreEqual((false, true), (p.Characters[0].Taken, p.Characters[1].Taken));
        }

        [Test]
        public async Task Redeem_SendsThePick()
        {
            var t = new FakeTransport { Status = 201, ResponseBody = PlayerJoined };
            await OWJoin.RedeemAsync(Code, t, baseUrl: Base, character: "c-ana");

            Assert.AreEqual("c-ana", (string)t.LastBody["character"]);
            Assert.AreEqual(2, t.LastBody.Count, "the code and the pick, nothing else");
        }

        // -- Refusals ---------------------------------------------------------

        [Test]
        public void ABadCode_IsKeelsOneNotFound()
        {
            var t = new FakeTransport
            {
                Status = 404,
                ResponseBody = @"{""error"":{""type"":""invalid_request"",""code"":""not_found"",
                    ""message"":""This join code is not valid. It may have been used, revoked, or expired.""}}",
            };

            var ex = Assert.ThrowsAsync<OWApiError>(async () => await OWJoin.RedeemAsync(Code, t, baseUrl: Base));
            Assert.IsTrue(ex.IsNotFound);
        }

        // Kills: no code reaching the transport; the server answers it 404 as any bad code. Parity with the TypeScript
        // SDK 4.191.0.
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t\n")]
        [TestCase("\u00a0")]
        public void NoCode_IsRefused_NothingSent(string code)
        {
            var t = new FakeTransport { ResponseBody = Preview };

            Assert.ThrowsAsync<System.ArgumentException>(async () => await OWJoin.PreviewAsync(code, t, Base));
            Assert.ThrowsAsync<System.ArgumentException>(async () => await OWJoin.RedeemAsync(code, t, baseUrl: Base));
            Assert.IsEmpty(t.Calls);
        }

        [Test]
        public void AMissingAgentName_NamesItsParam()
        {
            var t = new FakeTransport
            {
                Status = 422,
                ResponseBody = @"{""error"":{""type"":""invalid_request"",""code"":""invalid_request"",
                    ""param"":""agent_name"",""message"":""agent_name is required.""}}",
            };

            var ex = Assert.ThrowsAsync<OWApiError>(async () => await OWJoin.RedeemAsync(Code, t, baseUrl: Base));
            Assert.AreEqual("agent_name", ex.Param);
        }

        [Test]
        public void ATakenPick_IsCharacterTakenAndNothingElse()
        {
            var ex = Assert.ThrowsAsync<OWApiError>(async () =>
                await OWJoin.RedeemAsync(Code, Refusing("character_taken", "character"), baseUrl: Base, character: "c-bo"));
            Assert.AreEqual((true, false, false), (ex.IsCharacterTaken, ex.IsCharacterInvalid, ex.IsWorldFull));
        }

        [Test]
        public void APickOffTheList_IsCharacterInvalid_ButAMissingName_IsNot()
        {
            var off = Assert.ThrowsAsync<OWApiError>(async () =>
                await OWJoin.RedeemAsync(Code, Refusing("invalid_request", "character"), baseUrl: Base, character: "c-zed"));
            Assert.AreEqual((false, true, false), (off.IsCharacterTaken, off.IsCharacterInvalid, off.IsWorldFull));

            var noName = Assert.ThrowsAsync<OWApiError>(async () =>
                await OWJoin.RedeemAsync(Code, Refusing("invalid_request", "name"), baseUrl: Base));
            Assert.IsFalse(noName.IsCharacterInvalid);
            Assert.AreEqual("name", noName.Param);
        }

        [Test]
        public void AFullWorld_IsWorldFull_OnlyAsA422()
        {
            var full = Assert.ThrowsAsync<OWApiError>(async () =>
                await OWJoin.RedeemAsync(Code, Refusing("world_full", null), baseUrl: Base));
            Assert.AreEqual((false, false, true), (full.IsCharacterTaken, full.IsCharacterInvalid, full.IsWorldFull));

            var t = Refusing("world_full", null);
            t.Status = 409;
            var other = Assert.ThrowsAsync<OWApiError>(async () => await OWJoin.RedeemAsync(Code, t, baseUrl: Base));
            Assert.IsFalse(other.IsWorldFull, "the code on another status is not it");
        }

        [Test]
        public void NoCodeOrNoTransport_IsTheCallersError()
        {
            var t = new FakeTransport();

            Assert.ThrowsAsync<System.ArgumentException>(async () => await OWJoin.RedeemAsync("", t));
            Assert.ThrowsAsync<System.ArgumentNullException>(async () => await OWJoin.PreviewAsync(Code, null));
            Assert.IsEmpty(t.Calls);
        }
    }
}
