using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The strand on the front door (schema-dist <c>profiles/strand.md</c> rule 2, serial 100): <c>GET /me</c> and an
    /// agent's join reply serve <c>reading_aids.strand</c>, the six slots of the strand as that key reads the world, six
    /// null slots when the world has none or its story is out of the key's view. The bodies are keel's
    /// <c>READING_AIDS_SCHEMA</c> (<c>accounts/front_door.py</c>) field for field; the slots its tests serve
    /// (<c>tests/test_strand_front_door.py</c>).
    /// </summary>
    public class OWFrontDoorStrandTests
    {
        private const string Base = "https://example.test/api/v2";
        private const string Code = "ow_j_EoEUrAfQ9xumy-lbBJqXix3q1xl49-P4";

        private const string FullStrand = @"{""narrative"":{""id"":""019a7f00-0000-7000-8000-000000000301"",""type"":""narrative"",""name"":""The Night the Lighthouse Went Dark""},
            ""event"":{""id"":""019a7f00-0000-7000-8000-000000000311"",""type"":""event"",""name"":""The lamp fails""},
            ""location"":{""id"":""019a7f00-0000-7000-8000-000000000321"",""type"":""location"",""name"":""The Lighthouse""},
            ""character"":{""id"":""019a7f00-0000-7000-8000-000000000331"",""type"":""character"",""name"":""Ilse the Keeper""},
            ""now"":{""id"":""019a7f00-0000-7000-8000-000000000322"",""type"":""location"",""name"":""The Docks""},
            ""same"":false}";

        private const string NoStrand =
            @"{""narrative"":null,""event"":null,""location"":null,""character"":null,""now"":null,""same"":null}";

        private const string Aids = @"{""charter"":{""id"":""law-1"",""type"":""law"",""name"":""House rules"",""rules"":[],""skill"":[]},
            ""guide"":{""id"":""con-g"",""type"":""construct"",""name"":""Start here""},""domains"":[],""strand"":";

        private static string Me(string strand) =>
            @"{""world"":{""id"":""w1"",""name"":""W""},""scope"":""read"",""kind"":""owner"",
                ""front_door"":{""sponsor"":null,""sponsor_character"":null,""my_character"":null,""charter"":""law-1"",""charter_skill"":[]},
                ""reading_aids"":" + Aids + strand + "}}";

        private static OWClient Make(FakeTransport t) => new OWClient(new OWClientConfig
        {
            ApiKey = "ow_w_test",
            ApiPin = "0000",
            Transport = t,
            BaseUrl = Base,
        });

        [Test]
        public async Task Me_ReadsTheServedStrand_EverySlot()
        {
            var t = new FakeTransport { ResponseBody = Me(FullStrand) };
            var me = await Make(t).GetMeAsync();
            var strand = OWReadingAids.Of(me).Strand;

            Assert.IsNotNull(strand, "a served strand is read");
            Assert.IsFalse(strand.IsEmpty);
            Assert.AreEqual("019a7f00-0000-7000-8000-000000000301", strand.Narrative.Id);
            Assert.AreEqual("The Night the Lighthouse Went Dark", strand.Narrative.Name);
            Assert.AreEqual("019a7f00-0000-7000-8000-000000000311", strand.Event.Id);
            Assert.AreEqual("The lamp fails", strand.Event.Name);
            Assert.AreEqual("019a7f00-0000-7000-8000-000000000321", strand.Location.Id);
            Assert.AreEqual("The Lighthouse", strand.Location.Name);
            Assert.AreEqual("019a7f00-0000-7000-8000-000000000331", strand.Character.Id);
            Assert.AreEqual("Ilse the Keeper", strand.Character.Name);
            Assert.AreEqual("019a7f00-0000-7000-8000-000000000322", strand.Now.Id);
            Assert.AreEqual("The Docks", strand.Now.Name);
            Assert.AreEqual(false, strand.Same);
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(FullStrand), strand.ToJson()), "the six slots as served");
            Assert.IsTrue(JToken.DeepEquals(me["reading_aids"], OWReadingAids.Of(me).ToJson()),
                "read back, the packet as served, the strand in it");
        }

        [Test]
        public void Me_SixNullSlots_ReadAsAnEmptyStrand_NotAsNone()
        {
            var aids = OWReadingAids.Of(JObject.Parse(Me(NoStrand)));

            Assert.IsNotNull(aids.Strand, "six null slots are a strand served empty, not an absent key");
            Assert.IsTrue(aids.Strand.IsEmpty);
            Assert.IsNull(aids.Strand.Narrative);
            Assert.IsNull(aids.Strand.Event);
            Assert.IsNull(aids.Strand.Location);
            Assert.IsNull(aids.Strand.Character);
            Assert.IsNull(aids.Strand.Now);
            Assert.IsNull(aids.Strand.Same);
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(NoStrand), aids.ToJson()["strand"]), "six nulls written back");
        }

        [Test]
        public void Me_APacketWithoutTheKey_HasNoStrand_AndWritesNone()
        {
            // A keel from before serial 100 serves {charter, guide, domains}.
            var aids = OWReadingAids.Of(JObject.Parse(
                @"{""reading_aids"":{""charter"":null,""guide"":null,""domains"":[]}}"));

            Assert.IsNotNull(aids);
            Assert.IsNull(aids.Strand, "an absent key reads as absent");
            CollectionAssert.AreEqual(new[] { "charter", "guide", "domains" },
                aids.ToJson().Properties().Select(p => p.Name).ToArray());
        }

        [Test]
        public void Me_TheStrandComesFourth()
        {
            // The charter profile's rule 2: the Charter, the Guide, the Domains, then the strand.
            var aids = OWReadingAids.Of(JObject.Parse(Me(NoStrand)));
            CollectionAssert.AreEqual(new[] { "charter", "guide", "domains", "strand" },
                aids.ToJson().Properties().Select(p => p.Name).ToArray());
        }

        [Test]
        public void Me_AServedSlotIsReadAsServed()
        {
            // Then and now one place: `same` as served. A slot served with no name reads an empty string.
            var aids = OWReadingAids.Of(JObject.Parse(Me(
                @"{""narrative"":{""id"":""n-1"",""name"":""The Crossing""},""event"":null,
                    ""location"":{""id"":""loc-1"",""name"":null},""character"":{""id"":""c-1"",""name"":""The Judge""},
                    ""now"":{""id"":""loc-1"",""name"":null},""same"":true}")));

            Assert.AreEqual(true, aids.Strand.Same);
            Assert.IsNull(aids.Strand.Event);
            Assert.AreEqual("loc-1", aids.Strand.Location.Id);
            Assert.AreEqual("", aids.Strand.Location.Name);
            Assert.AreEqual("loc-1", aids.Strand.Now.Id);
        }

        [Test]
        public void Me_ASlotServedWithoutAType_ReadsTheKindItsSlotHolds()
        {
            // A keel from before serial 133 serves {id, name}: each slot's type is fixed by its slot, `now` a location.
            var strand = OWReadingAids.Of(JObject.Parse(Me(
                @"{""narrative"":{""id"":""n-1"",""name"":""N""},""event"":{""id"":""e-1"",""name"":""E""},
                    ""location"":{""id"":""loc-1"",""name"":""L""},""character"":{""id"":""c-1"",""name"":""C""},
                    ""now"":{""id"":""loc-2"",""name"":""M""},""same"":false}"))).Strand;

            CollectionAssert.AreEqual(new[] { "narrative", "event", "location", "character", "location" },
                new[] { strand.Narrative.Type, strand.Event.Type, strand.Location.Type, strand.Character.Type, strand.Now.Type });
            CollectionAssert.AreEqual(new[] { "id", "type", "name" },
                strand.Now.ToJson().Properties().Select(p => p.Name).ToArray(), "written back in the page's order");
        }

        [Test]
        public void Me_AStrandOfThree_IsReadWithItsTies()
        {
            // Serial 175: a strand of three is served with `ties`, read as served; an entry without its three strings is no tie.
            const string three = @"{""narrative"":null,""event"":null,""location"":{""id"":""loc-1"",""type"":""location"",""name"":""L""},
                ""character"":{""id"":""c-1"",""type"":""character"",""name"":""C""},""now"":null,""same"":null,
                ""ties"":[{""from"":""c-1"",""field"":""birthplace"",""to"":""loc-1""},{""from"":""c-1"",""field"":7,""to"":""loc-1""},""x""]}";
            var strand = OWReadingAids.Of(JObject.Parse(Me(three))).Strand;
            Assert.IsFalse(strand.IsEmpty, "a strand with no story is no empty strand");
            Assert.AreEqual(1, strand.Ties.Count);
            Assert.AreEqual("c-1", strand.Ties[0].From);
            Assert.AreEqual("birthplace", strand.Ties[0].Field);
            Assert.AreEqual("loc-1", strand.Ties[0].To);
            Assert.AreEqual(@"[{""from"":""c-1"",""field"":""birthplace"",""to"":""loc-1""}]",
                strand.ToJson()["ties"].ToString(Newtonsoft.Json.Formatting.None));

            Assert.IsNull(OWReadingAids.Of(JObject.Parse(Me(NoStrand))).Strand.Ties, "none served, none read");
            Assert.IsNull(OWReadingAids.Of(JObject.Parse(Me(NoStrand))).Strand.ToJson()["ties"], "and none written");
        }

        [Test]
        public async Task AnAgentsJoinAnswer_CarriesTheStrand_AsItsMeDoes()
        {
            // keel's test: the hero hidden from the new seat, so the hero's two slots and `same` are null.
            const string partial = @"{""narrative"":{""id"":""n-1"",""type"":""narrative"",""name"":""The Gang""},
                ""event"":{""id"":""e-1"",""type"":""event"",""name"":""The Crossing""},
                ""location"":{""id"":""loc-1"",""type"":""location"",""name"":""The River""},""character"":null,""now"":null,""same"":null}";
            var t = new FakeTransport
            {
                Status = 201,
                ResponseBody = @"{""kind"":""agent"",
                    ""world"":{""id"":""w1"",""name"":""W"",""description"":""""},
                    ""seat"":{""id"":""s1"",""role"":""contributor"",""agent_name"":""Moss""},
                    ""with_character"":false,""character"":null,""key"":""ow_w_seat"",""pin"":""ow_s_secret"",
                    ""base_url"":""https://example.test/api/v2"",""env"":""OW_KEY=ow_w_seat"",""next"":[],""members"":[],
                    ""front_door"":{""sponsor"":null,""sponsor_character"":null,""my_character"":null,""charter"":null,""charter_skill"":[]},
                    ""reading_aids"":{""charter"":null,""guide"":null,""domains"":[],""strand"":" + partial + "}}",
            };

            var strand = (await OWJoin.RedeemAsync(Code, t, agentName: "Moss", baseUrl: Base)).ReadingAids.Strand;

            Assert.IsNotNull(strand);
            Assert.AreEqual("The Gang", strand.Narrative.Name);
            Assert.AreEqual("e-1", strand.Event.Id);
            Assert.AreEqual("The River", strand.Location.Name);
            Assert.IsNull(strand.Character);
            Assert.IsNull(strand.Now);
            Assert.IsNull(strand.Same);
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(partial), strand.ToJson()));
        }
    }
}
