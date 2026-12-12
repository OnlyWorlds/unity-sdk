using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The TypeScript SDK's calls this client gained in its first tranche (0.27.0): <see cref="OWClient.HealthAsync"/>,
    /// <see cref="OWClient.UpsertAsync{T}"/>, <see cref="OWClient.AdoptAsync{T}"/>, <see cref="OWClient.HideAsync"/>,
    /// <see cref="OWClient.UnhideAsync"/>, <see cref="OWClient.ListHiddenAsync"/>, <see cref="OWClient.SetMyCharacterAsync"/>.
    /// What each sends, what it answers, and what is refused before anything is sent, on every kind of client.
    /// </summary>
    public class OWClientRouteTests
    {
        private const string Base = "https://example.test/api/v2";

        // An agent client with its own name and a PIN: every header an element write would carry, so a call that must
        // leave one out is seen leaving it out.
        private static OWClient Make(FakeTransport t, string key = "ow_w_test", string pin = "1234", string world = null)
            => new OWClient(new OWClientConfig
            {
                ApiKey = key,
                ApiPin = pin,
                Transport = t,
                BaseUrl = Base,
                World = world,
                Agent = true,
                Client = "atlas",
            });

        private static string Query(OWRequest sent) => new Uri(sent.Url).Query.TrimStart('?');

        // -- HealthAsync ------------------------------------------------------------------------------------

        // The TypeScript SDK's health() (3.0.0; a keyless client from 4.30.0): GET /health/ with no credential, on every
        // client. Kills: the key, PIN or Bearer sent (keel's document declares no header there), world= added on a client
        // with World set, a keyless or an account client refused, or the answer reshaped.
        [Test]
        public async Task Health_SendsGetHealth_WithNoCredential_OnEveryKindOfClient()
        {
            var clients = new (string Name, string Key, string Pin, string World)[]
            {
                ("a write key with its PIN", "ow_w_test", "1234", null),
                ("a read key", "ow_r_test", null, null),
                ("a legacy key with its PIN", "0123456789", "1234", null),
                ("an account token", "ow_a_test", "1234", null),
                ("an account token with World", "ow_a_test", null, "w1"),
                ("no key, World set", null, null, "w1"),
            };

            foreach (var (name, key, pin, world) in clients)
            {
                var t = new FakeTransport { ResponseBody = @"{""status"":""ok""}" };
                var answer = await Make(t, key, pin, world).HealthAsync();
                Assert.IsTrue(JToken.DeepEquals(JObject.Parse(@"{""status"":""ok""}"), answer), $"{name}: the answer as served");

                var a = t.Calls.Single();
                Assert.AreEqual("GET", a.Method, name);
                Assert.AreEqual(Base + "/health/", a.Url, $"{name}: the path, no query");
                Assert.IsNull(a.Body, name);
                CollectionAssert.IsEmpty(a.Headers.Keys, $"{name}: no header at all");
            }
        }

        // -- UpsertAsync ------------------------------------------------------------------------------------

        private const string Proposal =
            @"{""proposal"":{""kind"":""proposal"",""id"":""p1"",""element_type"":""location"",""element_id"":""l1"",""state"":""open""}}";

        // The TypeScript SDK's upsert() (3.0.0): PUT /{type}/{id}/ with the element cleaned as every element write is,
        // the PIN, X-OW-Agent and X-OW-Client, and no Idempotency-Key or If-Match (keel's document declares neither
        // there). Kills: the wrong verb or path, the read-only fields sent, a null scalar string sent as null (this SDK's
        // ruling sends ""), an extension key stripped, the PIN or either write header left off, or the answer reshaped.
        [Test]
        public async Task Upsert_SendsPutTypeId_TheBodyCleaned_WithThePinAgentAndClient_AndAnswersTheElement()
        {
            var t = new FakeTransport { ResponseBody = @"{""id"":""l1"",""name"":""Harbour"",""change_seq"":4}" };
            var answer = await Make(t).UpsertAsync<OWLocation>("location", "l1", new JObject
            {
                ["id"] = "l1", ["name"] = "Harbour", ["description"] = null, ["x_atlas_pinned"] = true,
                ["world"] = "w9", ["type"] = "location", ["created_at"] = "2026-01-01T00:00:00Z",
                ["updated_at"] = "2026-01-02T00:00:00Z", ["change_seq"] = 3, ["known_of"] = false,
            });

            Assert.AreEqual("l1", answer.Id);
            Assert.AreEqual("Harbour", answer.Name);

            var a = t.Calls.Single();
            Assert.AreEqual("PUT", a.Method);
            Assert.AreEqual(Base + "/location/l1/", a.Url, "the path, no query");
            Assert.IsTrue(JToken.DeepEquals(
                JObject.Parse(@"{""id"":""l1"",""name"":""Harbour"",""description"":"""",""x_atlas_pinned"":true}"),
                JObject.Parse(a.Body)), a.Body);
            CollectionAssert.AreEquivalent(
                new[] { "API-Key", "API-Pin", "Content-Type", "X-OW-Agent", "X-OW-Client" }, a.Headers.Keys.ToArray());
            Assert.AreEqual("1234", a.Headers["API-Pin"]);
            Assert.AreEqual("1", a.Headers["X-OW-Agent"]);
            Assert.AreEqual("atlas", a.Headers["X-OW-Client"]);
        }

        // npm 4.58.0's vector: an agent seat's PUT on an existing element, in a world that takes its writes as proposals,
        // answers 202. Kills: the 202's proposal handed back as if it were the element.
        [Test]
        public void Upsert_A202_IsAnOWProposedError_CarryingTheProposal()
        {
            var t = new FakeTransport { Status = 202, ResponseBody = Proposal };
            var e = Assert.ThrowsAsync<OWProposedError>(
                () => Make(t).UpsertAsync<JObject>("location", "l1", new JObject { ["name"] = "Harbour" }));
            Assert.AreEqual(202, e.StatusCode);
            Assert.AreEqual("p1", e.Proposal.Id);
        }

        // Kills: a known-of stub PUT (it would blank every field it does not keep) or a null element reaching the
        // transport.
        [Test]
        public void Upsert_AKnownOfStub_OrNoElement_IsRefused_NothingSent()
        {
            var t = new FakeTransport();
            var stub = Assert.ThrowsAsync<ArgumentException>(() => Make(t).UpsertAsync<JObject>("location", "l1",
                new JObject { ["id"] = "l1", ["name"] = "Harbour", ["known_of"] = true }));
            StringAssert.StartsWith("upsert: this body is a known-of stub", stub.Message);

            Assert.ThrowsAsync<ArgumentNullException>(() => Make(t).UpsertAsync<JObject>("location", "l1", null));
            Assert.IsEmpty(t.Calls);
        }

        // -- AdoptAsync -------------------------------------------------------------------------------------

        // The TypeScript SDK's adopt() since 4.242.0: the API no longer changes who made an element, so every call is
        // refused before anything is sent, in npm's words, whatever its arguments (none is read: a path segment that
        // would be refused, a member that would be refused, and none, all meet the same refusal), on every kind of
        // client. Kills: any adopt reaching the transport, an argument read before the refusal, another exception type
        // or other words, the deprecation mark dropped.
        [Test]
        public void Adopt_DeprecatedSince0650_RefusesEveryCall_NothingSent_InTheTypeScriptSDKsWords()
        {
            const string Words = "adopt: the API no longer changes who made an element (created_by is set when an element "
                + "is made and never changes after); nothing was sent";
            var t = new FakeTransport { ResponseBody = @"{""id"":""l1"",""name"":""Harbour"",""created_by"":""m1""}" };
            var clients = new[]
            {
                Make(t),
                Make(t, key: "ow_a_acct", pin: null, world: "w1"),
                new OWClient(new OWClientConfig { Transport = t, BaseUrl = Base }),
            };

#pragma warning disable CS0618 // deprecated: what it does until it leaves is refuse
            foreach (var c in clients)
            {
                foreach (var (type, id, member) in new[]
                {
                    ("location", "l1", "m1"), ("location", "l1", "owner"), ("location", "l1", ""), ("location", "l1", null),
                    ("Location", "l/1", "m1"), (null, null, null),
                })
                {
                    var e = Assert.ThrowsAsync<InvalidOperationException>(() => c.AdoptAsync<JObject>(type, id, member),
                        $"{type} {id} {member ?? "null"}");
                    Assert.AreEqual(Words, e.Message);
                }
            }
#pragma warning restore CS0618

            Assert.IsEmpty(t.Calls, "nothing sent");

            var mark = (ObsoleteAttribute)Attribute.GetCustomAttribute(
                typeof(OWClient).GetMethod(nameof(OWClient.AdoptAsync)), typeof(ObsoleteAttribute), false);
            Assert.IsNotNull(mark, "AdoptAsync is not marked [Obsolete]");
            Assert.IsFalse(mark.IsError, "a warning, never an error");
            StringAssert.StartsWith("Since 0.65.0. Leaves in 1.0.", mark.Message);
        }

        // -- HideAsync, UnhideAsync, ListHiddenAsync --------------------------------------------------------

        // The TypeScript SDK's hide() (4.45.0; X-OW-Agent from 4.240.3): PUT /{type}/{id}/hidden with {}, the PIN, a 204
        // with no body. keel's document declares X-OW-Agent there (kept as the mark's set_via) and no X-OW-Client, so an
        // agent client sends the one and never the other. Kills: the wrong verb or path, a body with keys or none, the PIN
        // left off, X-OW-Agent left off or X-OW-Client sent, or an empty 204 read as an error.
        [Test]
        public async Task Hide_SendsPutHidden_AnEmptyBody_WithThePin_TheAgentHeader_NoClientHeader()
        {
            var t = new FakeTransport { Status = 204, ResponseBody = "" };
            await Make(t).HideAsync("location", "l1");

            var a = t.Calls.Single();
            Assert.AreEqual("PUT", a.Method);
            Assert.AreEqual(Base + "/location/l1/hidden", a.Url, "the path, no query");
            Assert.AreEqual("{}", a.Body);
            CollectionAssert.AreEquivalent(new[] { "API-Key", "API-Pin", "Content-Type", "X-OW-Agent" }, a.Headers.Keys.ToArray());
            Assert.AreEqual("1234", a.Headers["API-Pin"]);
            Assert.AreEqual("1", a.Headers["X-OW-Agent"]);
        }

        // The TypeScript SDK's unhide() (4.45.0; X-OW-Agent from 4.240.3): DELETE /{type}/{id}/hidden, no body, the PIN;
        // X-OW-Agent on an agent client (kept as cleared_via) and no X-OW-Client, as on the hide. Kills: the wrong verb or
        // path, a body sent, the PIN left off, X-OW-Agent left off or X-OW-Client sent.
        [Test]
        public async Task Unhide_SendsDeleteHidden_NoBody_WithThePin_TheAgentHeader_NoClientHeader()
        {
            var t = new FakeTransport { Status = 204, ResponseBody = "" };
            await Make(t).UnhideAsync("location", "l1");

            var a = t.Calls.Single();
            Assert.AreEqual("DELETE", a.Method);
            Assert.AreEqual(Base + "/location/l1/hidden", a.Url, "the path, no query");
            Assert.IsNull(a.Body);
            CollectionAssert.AreEquivalent(new[] { "API-Key", "API-Pin", "X-OW-Agent" }, a.Headers.Keys.ToArray());
            Assert.AreEqual("1", a.Headers["X-OW-Agent"]);
        }

        // The TypeScript SDK's listHidden() (4.48.0): GET /world/hidden, the key alone (a read: no PIN), the rows of
        // keel's { data } in its order, newest first. Kills: the wrong path, a query or the PIN sent, the rows reordered or
        // a key misread, set_by's null (the owner) read as anything else, or an answer without data thrown on.
        [Test]
        public async Task ListHidden_SendsGetWorldHidden_TheKeyAlone_AndAnswersTheRowsInOrder()
        {
            var t = new FakeTransport
            {
                ResponseBody = @"{""data"":[{""type"":""location"",""id"":""l2"",""set_at"":""2026-10-25T08:30:00Z"",""set_by"":""m-42""},"
                    + @"{""type"":""character"",""id"":""c1"",""set_at"":""2026-10-24T08:30:00Z"",""set_by"":null}]}",
            };
            var rows = await Make(t).ListHiddenAsync();

            var a = t.Calls.Single();
            Assert.AreEqual("GET", a.Method);
            Assert.AreEqual(Base + "/world/hidden", a.Url, "the path, no query");
            Assert.AreEqual(new[] { "API-Key" }, a.Headers.Keys.ToArray(), "a read: the key alone");

            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(("location", "l2", "2026-10-25T08:30:00Z", "m-42"), (rows[0].Type, rows[0].Id, rows[0].SetAt, rows[0].SetBy));
            Assert.AreEqual(("character", "c1", "2026-10-24T08:30:00Z", (string)null), (rows[1].Type, rows[1].Id, rows[1].SetAt, rows[1].SetBy));

            t.ResponseBody = @"{""data"":[]}";
            CollectionAssert.IsEmpty(await Make(t).ListHiddenAsync(), "none hidden");
            t.ResponseBody = "{}";
            CollectionAssert.IsEmpty(await Make(t).ListHiddenAsync(), "no data: no rows");
        }

        // -- SetMyCharacterAsync ----------------------------------------------------------------------------

        private const string MeBody = @"{""kind"":""person"",""role"":""contributor"",""membership"":""m1"",""character"":""c1"",""lenses"":[]}";

        // The TypeScript SDK's setMyCharacter() (4.50.0): PUT /me/character with { character }, an id or null (none),
        // the PIN; keel's document declares no header there, so neither X-OW-Agent nor X-OW-Client goes, where the
        // TypeScript SDK sends X-OW-Agent on an agent client. Kills: the wrong verb or path, a null left out of the body
        // or sent as "", the PIN left off, a write header sent, or an answer other than GET /me's body as served.
        [Test]
        public async Task SetMyCharacter_SendsPutMeCharacter_TheIdOrNull_WithThePin_NoAgentOrClientHeader_AndAnswersTheMeBody()
        {
            var t = new FakeTransport { ResponseBody = MeBody };
            var c = Make(t);

            var me = await c.SetMyCharacterAsync("c1");
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(MeBody), me), "the /me body as served: " + me);
            await c.SetMyCharacterAsync(null);

            Assert.AreEqual(2, t.Calls.Count);
            var a = t.Calls[0];
            Assert.AreEqual("PUT", a.Method);
            Assert.AreEqual(Base + "/me/character", a.Url, "the path, no query");
            Assert.AreEqual(@"{""character"":""c1""}", a.Body);
            CollectionAssert.AreEquivalent(new[] { "API-Key", "API-Pin", "Content-Type" }, a.Headers.Keys.ToArray());
            Assert.AreEqual("1234", a.Headers["API-Pin"]);

            Assert.AreEqual(@"{""character"":null}", t.Calls[1].Body, "none is sent as null");
        }

        // Kills: an account token (with World or without) or a keyless client reaching the transport: the pick is a
        // member's own, and an account token is no member of one world.
        [Test]
        public void SetMyCharacter_OnAnAccountToken_OrNoKey_IsRefused_NothingSent()
        {
            foreach (var (key, world) in new[] { ("ow_a_test", (string)null), ("ow_a_test", "w1"), (null, "w1") })
            {
                var t = new FakeTransport { ResponseBody = MeBody };
                var e = Assert.ThrowsAsync<InvalidOperationException>(() => Make(t, key, null, world).SetMyCharacterAsync("c1"),
                    $"{key ?? "no key"}, World {world ?? "null"}");
                StringAssert.Contains(key == null ? "needs a key" : "needs a world key", e.Message);
                StringAssert.Contains("Nothing was sent", e.Message);
                Assert.IsEmpty(t.Calls);
            }
        }

        // -- The kept place: ChangesAsync(OWKept.Place) and KeepMyPlaceAsync --------------------------------

        private const string KeptMoveBody = @"{""moved"":false,""why"":""nothing_past_kept"",""kept_cursor"":""k1""}";

        // The TypeScript SDK's keepMyPlace() (4.251.0), its vector: POST /me/kept with { cursor } and the PIN, no query, the
        // answer as served; keel's document declares no header there, so neither X-OW-Agent nor X-OW-Client goes. Kills:
        // the wrong verb, path or body key, a query added, the PIN left off, a write header sent, or an answer misread.
        [Test]
        public async Task KeepMyPlace_SendsPostMeKept_TheCursor_WithThePin_AndAnswersTheMoveAsServed()
        {
            var t = new FakeTransport { ResponseBody = KeptMoveBody };
            var move = await Make(t).KeepMyPlaceAsync("t.abc");

            Assert.IsFalse(move.Moved, "moved: false is an answer");
            Assert.AreEqual("nothing_past_kept", move.Why);
            Assert.AreEqual("k1", move.KeptCursor);

            var a = t.Calls.Single();
            Assert.AreEqual("POST", a.Method);
            Assert.AreEqual(Base + "/me/kept", a.Url, "the path, no query");
            Assert.AreEqual(@"{""cursor"":""t.abc""}", a.Body);
            CollectionAssert.AreEquivalent(new[] { "API-Key", "API-Pin", "Content-Type" }, a.Headers.Keys.ToArray());
            Assert.AreEqual("ow_w_test", a.Headers["API-Key"]);
            Assert.AreEqual("1234", a.Headers["API-Pin"]);

            t.ResponseBody = @"{""moved"":true,""why"":null,""kept_cursor"":null}";
            var moved = await Make(t).KeepMyPlaceAsync("t.def");
            Assert.IsTrue(moved.Moved);
            Assert.IsNull(moved.Why);
            Assert.IsNull(moved.KeptCursor);
        }

        // The same vector's refusals: a cursor that is null or empty, an account token (with World or without, which keeps
        // no place) and a keyless client, each before anything is sent. Kills: the cursor's check dropped, or the route
        // opened to an account token (an OWAccountTokenRoute on the call).
        [Test]
        public void KeepMyPlace_WithNoCursor_OnAnAccountToken_OrNoKey_IsRefused_NothingSent()
        {
            foreach (var bad in new[] { "", null })
            {
                var t = new FakeTransport { ResponseBody = KeptMoveBody };
                var e = Assert.Throws<ArgumentException>(() => Make(t).KeepMyPlaceAsync(bad), bad ?? "null");
                StringAssert.Contains("cursor of the last page of a walk", e.Message);
                StringAssert.Contains("Nothing was sent", e.Message);
                Assert.IsEmpty(t.Calls, "a refused cursor sends nothing");
            }

            foreach (var (key, world) in new[] { ("ow_a_test", (string)null), ("ow_a_test", "w1"), (null, "w1") })
            {
                var t = new FakeTransport { ResponseBody = KeptMoveBody };
                var e = Assert.ThrowsAsync<InvalidOperationException>(() => Make(t, key, null, world).KeepMyPlaceAsync("t.abc"),
                    $"{key ?? "no key"}, World {world ?? "null"}");
                StringAssert.Contains(key == null ? "needs a key" : "needs a world key", e.Message);
                Assert.IsEmpty(t.Calls, "a refused client sends nothing");
            }
        }

        // A walk: ChangesAsync(OWKept.Place) sends since=kept, and the page's kept is read into OWChangesPage.Kept; a page
        // without it (any other read) leaves Kept null. Kills: the constant spelled otherwise, the key unmapped or misnamed.
        [Test]
        public async Task ChangesFromTheKeptPlace_SendsSinceKept_AndReadsThePagesKept()
        {
            Assert.AreEqual("kept", OWKept.Place);
            var t = new FakeTransport
            {
                ResponseBody = @"{""changes"":[],""cursor"":""t.1"",""has_more"":false,""head"":7,""epoch"":null,"
                    + @"""kept"":{""from"":""newest"",""why"":""nothing_kept"",""token"":true}}",
            };
            var page = await Make(t).ChangesAsync(OWKept.Place);

            var a = t.Calls.Single();
            Assert.AreEqual("GET", a.Method);
            CollectionAssert.Contains(Query(a).Split('&'), "since=kept");
            Assert.IsNotNull(page.Kept, "a walk's page carries kept");
            Assert.AreEqual("newest", page.Kept.From);
            Assert.AreEqual("nothing_kept", page.Kept.Why);
            Assert.IsTrue(page.Kept.Token);
            Assert.AreEqual("t.1", page.Cursor);

            t.ResponseBody = @"{""changes"":[],""cursor"":""5"",""has_more"":false,""head"":7,""epoch"":null}";
            Assert.IsNull((await Make(t).ChangesAsync("4")).Kept, "any other read: no kept");
        }
    }
}
