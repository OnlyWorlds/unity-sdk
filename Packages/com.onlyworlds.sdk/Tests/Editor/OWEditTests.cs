using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The typed write path: change a few fields, send exactly those.
    /// </summary>
    /// <remarks>
    /// The design decision this implements was ruled on 2026-07-28 and then went unbuilt for a day,
    /// while a converter comment cheerfully deferred to "the dirty-tracker's job". Writing without
    /// it meant hand-building a JObject and hoping.
    /// </remarks>
    public class OWEditTests
    {
        private FakeTransport _transport;

        [SetUp]
        public void SetUp() => _transport = new FakeTransport();

        private OWClient Client() => new OWClient(new OWClientConfig
        {
            ApiKey = "ow_w_test",
            ApiPin = "1234",
            Transport = _transport,
            BaseUrl = "https://example.test/api/v2",
        });

        private const string CharacterJson = @"{
            ""id"": ""11111111-2222-4333-8444-555555555555"",
            ""name"": ""Quillon"",
            ""type"": ""character"",
            ""world"": ""w-1"",
            ""change_seq"": 42,
            ""supertype"": ""Rigger"",
            ""height"": 180,
            ""weight"": null,
            ""charisma"": null,
            ""x_atlas_pinned"": true
        }";

        private static OWCharacter Load() => OWJson.Deserialize<OWCharacter>(CharacterJson);

        // -- The core promise -------------------------------------------------

        [Test]
        public void UntouchedElement_ProducesAnEmptyPatch()
        {
            var edit = OWEdit.Begin(Load());

            Assert.IsFalse(edit.HasChanges);
            Assert.AreEqual(0, edit.BuildPatch().Count,
                "Nothing changed, so nothing may be sent -- a no-op PATCH still bumps updated_at "
                + "and shows up as a false edit in everyone else's change feed.");
        }

        [Test]
        public void OnlyChangedFields_AreSent()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);

            character.Name = "Quillon the Rigger";

            var patch = edit.BuildPatch();

            Assert.AreEqual(1, patch.Count, "One field changed, so exactly one field is sent.");
            Assert.AreEqual("Quillon the Rigger", patch["name"].ToString());
            Assert.IsNull(patch["height"],
                "An unchanged field must NOT ride along. PATCH is destructive on what it receives, "
                + "so resending a stale local value silently overwrites whatever the server holds.");
        }

        [Test]
        public void ClearingAField_SendsExplicitNull_NotOmission()
        {
            // The case the whole SerializableNullable design exists for, on the write side.
            var character = Load();
            var edit = OWEdit.Begin(character);

            character.Height = default;   // unset

            var patch = edit.BuildPatch();

            Assert.IsTrue(patch.ContainsKey("height"), "Clearing a field IS a change.");
            Assert.AreEqual(JTokenType.Null, patch["height"].Type,
                "It must go as explicit null. Omitting it means 'no opinion' and the clear is lost.");
        }

        [Test]
        public void SettingAFieldToZero_IsDistinctFromClearingIt()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);

            character.Height = 0;   // deliberate zero, not unset

            var patch = edit.BuildPatch();

            Assert.AreEqual(JTokenType.Integer, patch["height"].Type);
            Assert.AreEqual(0, patch["height"].Value<int>(),
                "A deliberate 0 and an unset field are different claims all the way to the wire.");
        }

        [Test]
        public void SettingAnAlreadyNullFieldToNull_IsNotAChange()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);

            character.Weight = default;   // it was already null

            Assert.IsFalse(edit.HasChanges,
                "Assigning the value something already had is not an edit.");
        }

        [Test]
        public void AScalarStringMovingBetweenNullAndEmpty_IsNotAChange()
        {
            // rulings.yaml string-empty-is-unset: for a string, null and "" are one state on the
            // wire. Sending it would PATCH a value onto itself and bump updated_at for nothing.
            var character = OWJson.Deserialize<OWCharacter>(
                @"{""id"":""11111111-2222-4333-8444-555555555555"",""name"":""Q"",""description"":null,""subtype"":""""}");
            var edit = OWEdit.Begin(character);

            character.Description = "";
            character.Subtype = null;

            Assert.IsFalse(edit.HasChanges, "null <-> \"\" on a scalar string is no edit.");
        }

        [Test]
        public async Task ClearingAScalarString_ReachesTheWireAsEmpty()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);

            character.Supertype = null;   // "Rigger" -> cleared
            _transport.ResponseBody = CharacterJson;
            await edit.CommitAsync(Client(), "character");

            Assert.AreEqual(JTokenType.String, _transport.LastBody["supertype"].Type,
                "A cleared string is a change, and on the wire it is \"\" -- keel has no null to store.");
            Assert.AreEqual("", _transport.LastBody["supertype"].ToString());
        }

        [Test]
        public void ServerOwnedFields_AreNeverInThePatch()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);
            character.Name = "changed";

            var patch = edit.BuildPatch();

            foreach (var field in OWPayload.ReadOnlyFields)
            {
                Assert.IsNull(patch[field], $"{field} is server-owned and must never be written.");
            }
        }

        [Test]
        public void ExtensionFields_AreNotResent_WhenUnchanged()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);
            character.Name = "changed";

            var patch = edit.BuildPatch();

            Assert.IsNull(patch["x_atlas_pinned"],
                "An untouched extension field is not a change. It survives on the server by not "
                + "being mentioned -- and PATCH only destroys what it receives.");
        }

        // Keel's write duty since the seal went on (Keel #2799, 2026-12-10; the API document's left_out_seal: "send it
        // back in the PATCH, PUT or /bulk item that sends those values"). The seal never changes between the read and the
        // edit, so a diff alone would leave it out, and a link hidden at the read and shown since would be lost. Kills:
        // the seal skipped as unchanged; the seal sent with an empty patch; a seal invented for a copy that had none.
        [Test]
        public void TheReadsSeal_RidesAPatchThatSendsAnything_AndNothingElse()
        {
            var sealedCopy = OWJson.Deserialize<OWCharacter>(CharacterJson.Replace(
                @"""x_atlas_pinned"": true", @"""x_atlas_pinned"": true, ""left_out_seal"": ""AAECAwQFBgcICQoLDA0ODw"""));
            var edit = OWEdit.Begin(sealedCopy);
            Assert.AreEqual(0, edit.BuildPatch().Count, "nothing changed: nothing is sent, the seal neither");

            sealedCopy.Name = "changed";
            var patch = edit.BuildPatch();
            Assert.AreEqual("AAECAwQFBgcICQoLDA0ODw", (string)patch["left_out_seal"], "the read's seal rides the patch");
            Assert.AreEqual("changed", (string)patch["name"]);
            Assert.IsNull(patch["x_atlas_pinned"], "the seal is the one unchanged key that goes back");
            CollectionAssert.AreEqual(new[] { "name" }, edit.ChangedFields(), "the seal rides along but is not an edit");

            var plain = Load();
            var plainEdit = OWEdit.Begin(plain);
            plain.Name = "changed";
            Assert.IsNull(plainEdit.BuildPatch()["left_out_seal"], "a copy served with no seal sends none");
        }

        [Test]
        public void ChangedFields_AreNameable()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);

            character.Name = "a";
            character.Height = 190;

            CollectionAssert.AreEquivalent(new[] { "name", "height" }, edit.ChangedFields().ToList());
        }

        // -- A multi-link's order is its value (rulings.yaml multi-link-order-is-value, serial 161) ----

        private const string OrderCasesPath = "fixtures/folder-reader/multi-link-order.cases.json";

        private static string OrderDist(string relative)
        {
            var path = TestPackage.DistFile(relative);
            if (path == null) Assert.Ignore("No vendored schema-dist beside the package (an installed copy).");
            return path;
        }

        [Test]
        public void MultiLinkOrderCases_AreTheDists()
        {
            var cases = OWJson.ParseObject(File.ReadAllText(OrderDist(OrderCasesPath)));
            Assert.AreEqual(1, (int)cases["version"], "the cases' version");
            var root = Path.GetDirectoryName(OrderDist(OrderCasesPath));
            var files = new List<string> { OrderCasesPath };
            foreach (var row in cases["folders"])
                foreach (var side in new[] { "a", "b" })
                    files.AddRange(Directory.GetFiles(Path.Combine(root, (string)row[side]), "*.json", SearchOption.AllDirectories)
                        .Select(f => "fixtures/folder-reader/" + f.Substring(root.Length + 1).Replace('\\', '/')));
            Assert.AreEqual(11, files.Count, "the cases and the ten files of their two folders");
            foreach (var relative in files)
            {
                var want = TestPackage.DistSha256(relative);
                Assert.IsNotNull(want, $"MANIFEST.json records {relative}");
                Assert.AreEqual(want, TestPackage.Sha256Of(OrderDist(relative)),
                    $"the vendored {relative} is not the dist's bytes: re-vendor it");
            }
        }

        [Test]
        public void AMultiLinkHoldingTheSameIdsInAnotherOrder_IsSent()
        {
            // A list that holds the same ids in another order is another value, so a session begun on a and given b's
            // list sends the list, in b's order. Each pair of bodies, and the pair of folders: an element whose two
            // bodies are the same sends nothing, and the folders are equal only when no element sends.
            var cases = OWJson.ParseObject(File.ReadAllText(OrderDist(OrderCasesPath)));
            var root = Path.GetDirectoryName(OrderDist(OrderCasesPath));
            var off = new List<string>();
            var rows = 0;

            foreach (var row in cases["folders"].Cast<JObject>())
            {
                rows++;
                var a = OWFolderReader.Read(Path.Combine(root, (string)row["a"]));
                var b = OWFolderReader.Read(Path.Combine(root, (string)row["b"]));
                Assert.AreEqual(a.Elements.Count, b.Elements.Count, $"folders: {(string)row["name"]}: the same elements");
                var sent = new List<string>();
                foreach (var ea in a.Elements)
                {
                    var eb = b.Elements.Single(e => e.Id == ea.Id && e.Type == ea.Type);
                    if (JToken.DeepEquals(ea.Body, eb.Body)) continue;
                    sent.AddRange(PatchFor(ea.Body, eb.Body).Properties().Select(p => $"{(string)ea.Body["name"]}'s {p.Name}"));
                }
                if ((sent.Count == 0) != (bool)row["equal"])
                    off.Add($"folders: {(string)row["name"]}: sent [{string.Join(", ", sent)}], want equal {(bool)row["equal"]}");
                CollectionAssert.AreEqual(new[] { "Kassad's traits" }, sent, $"folders: {(string)row["name"]}: what differs");
            }

            foreach (var row in cases["bodies"].Cast<JObject>())
            {
                rows++;
                var patch = PatchFor((JObject)row["a"], (JObject)row["b"]);
                if ((patch.Count == 0) != (bool)row["equal"])
                    off.Add($"bodies: {(string)row["name"]}: sent {OWJson.Write(patch)}, want equal {(bool)row["equal"]}");
            }

            Assert.AreEqual(3, rows, "one pair of folders and two pairs of bodies");
            Assert.IsEmpty(off, string.Join("\n", off));
        }

        // Begins a session on body a as its typed Character, gives it body b's traits, and returns what it would send;
        // the two bodies differ in their traits alone, and the patch carries b's list in b's order.
        private static JObject PatchFor(JObject a, JObject b)
        {
            var withTraitsOfB = (JObject)a.DeepClone();
            withTraitsOfB["traits"] = b["traits"].DeepClone();
            Assert.IsTrue(JToken.DeepEquals(withTraitsOfB, b), "the case's two bodies differ in their traits alone");

            var character = OWJson.Deserialize<OWCharacter>(OWJson.Write(a));
            var edit = OWEdit.Begin(character);
            character.Traits.Clear();
            character.Traits.AddRange(b["traits"].Select(t => (string)t));

            var patch = edit.BuildPatch();
            if (patch.Count > 0)
                Assert.IsTrue(JToken.DeepEquals(b["traits"], patch["traits"]), "the list is sent in b's order");
            return patch;
        }

        // -- Commit -----------------------------------------------------------

        [Test]
        public async Task Commit_SendsAPatchWithOnlyTheChangedFields()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);
            character.Name = "Renamed";

            _transport.Bodies.Enqueue(CharacterJson);
            await edit.CommitAsync(Client(), "character");

            Assert.AreEqual("PATCH", _transport.Last.Method);
            StringAssert.Contains("/character/11111111-2222-4333-8444-555555555555/", _transport.Last.Url);

            var sent = _transport.LastBody;
            Assert.AreEqual(1, sent.Count);
            Assert.AreEqual("Renamed", sent["name"].ToString());
        }

        [Test]
        public async Task Commit_WithNothingChanged_SendsNothingAtAll()
        {
            var edit = OWEdit.Begin(Load());

            await edit.CommitAsync(Client(), "character");

            Assert.AreEqual(0, _transport.Calls.Count,
                "The cheapest request is the one never sent -- and it is also the one that cannot "
                + "produce a phantom edit.");
        }

        [Test]
        public async Task Commit_RebaselinesSoASecondCommitIsClean()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);
            character.Name = "First";

            _transport.Bodies.Enqueue(CharacterJson);
            await edit.CommitAsync(Client(), "character");

            Assert.IsFalse(edit.HasChanges, "After committing, the session starts fresh.");

            character.Name = "Second";
            Assert.IsTrue(edit.HasChanges);
            CollectionAssert.AreEquivalent(new[] { "name" }, edit.ChangedFields().ToList());
        }

        /// <summary>A transport whose one answer waits until the test releases it: a patch in flight.</summary>
        private sealed class HeldTransport : IOWTransport
        {
            public readonly List<OWRequest> Calls = new List<OWRequest>();
            private readonly TaskCompletionSource<OWResponse> _gate = new TaskCompletionSource<OWResponse>();

            public Task<OWResponse> SendAsync(OWRequest request, CancellationToken ct = default)
            {
                Calls.Add(request);
                return _gate.Task;
            }

            public void Release(string body) => _gate.SetResult(new OWResponse
            {
                Status = 200,
                Body = body,
                Headers = new Dictionary<string, string>(),
            });
        }

        // A game can change the element while its patch is in flight (a frame later, another system): the session
        // starts again from the element as it was sent, never as it is when the answer comes, so that change is still
        // to send. The read's seal rode the patch and is kept as it was read. Kills: a re-base at answer time.
        [Test]
        public async Task Commit_KeepsAChangeMadeWhileThePatchIsInFlight()
        {
            const string seal = "AAECAwQFBgcICQoLDA0ODw";
            var held = new HeldTransport();
            var client = new OWClient(new OWClientConfig
            {
                ApiKey = "ow_w_test",
                ApiPin = "1234",
                Transport = held,
                BaseUrl = "https://example.test/api/v2",
            });
            var character = OWJson.Deserialize<OWCharacter>(CharacterJson.Replace(
                @"""x_atlas_pinned"": true", @"""x_atlas_pinned"": true, ""left_out_seal"": """ + seal + @""""));
            var edit = OWEdit.Begin(character);
            character.Name = "First";

            var commit = edit.CommitAsync(client, "character");
            Assert.AreEqual(1, held.Calls.Count, "the patch is in flight");
            Assert.IsFalse(commit.IsCompleted, "not answered yet");
            CollectionAssert.AreEqual(new[] { "name" }, edit.ChangedFields().ToList(), "pending until the patch lands");

            character.Height = 190;
            held.Release(CharacterJson);
            await commit;

            var sent = JObject.Parse(held.Calls[0].Body);
            Assert.AreEqual(2, sent.Count, "what was sent: the name and the seal");
            Assert.AreEqual("First", (string)sent["name"]);
            Assert.AreEqual(seal, (string)sent["left_out_seal"]);
            CollectionAssert.AreEqual(new[] { "height" }, edit.ChangedFields().ToList(),
                "the name landed; the height, set while it was in flight, is still to send");
            Assert.AreEqual(seal, (string)edit.BuildPatch()["left_out_seal"],
                "and the read's seal rides that next patch, as it was read");
        }

        [Test]
        public void Commit_WithoutAnId_Refuses()
        {
            var orphan = OWJson.Deserialize<OWCharacter>(@"{""name"":""No id""}");
            var edit = OWEdit.Begin(orphan);
            orphan.Name = "still no id";

            Assert.ThrowsAsync<System.InvalidOperationException>(
                async () => await edit.CommitAsync(Client(), "character"));
        }

        [Test]
        public void Rebase_DiscardsPendingChanges()
        {
            var character = Load();
            var edit = OWEdit.Begin(character);
            character.Name = "changed";

            edit.Rebase();

            Assert.IsFalse(edit.HasChanges);
        }
    }
}
