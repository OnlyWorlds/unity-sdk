using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The message profile's conformance fixture (schema-dist <c>profiles/message.fixture.json</c>, vendored byte for
    /// byte in <c>Tests/Editor/Fixtures/message/</c> from dist.121), read case by case through <see cref="OWMessage"/>'s
    /// readers, and its pair and read mark held equal to <see cref="OWMessage.Pair"/> and the read mark's constants. The
    /// TypeScript SDK and the Python package run the same cases; the tests beside the fixture are the TypeScript SDK's
    /// (test/message.test.mjs, 4.81.0) and the Python package's (tests/test_message.py, 0.64.0). When the dist moves
    /// the fixture, re-vendor it and update the hash below.
    /// </summary>
    public class OWMessageTests
    {
        /// <summary>The fixture's sha256 as dist.183's MANIFEST.json records it.</summary>
        private const string DistSha256 = "c845f8370a8bd0de7ad837ce39f4fbd9664d4d597ea3de0f03d55b8e0fda88a6";

        /// <summary>The fixture's cases by kind, as dist.183 holds them (160 in all, dist.180 adding the 26 of the hand, a sender and a mark).</summary>
        private static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["pair"] = 15, ["addressed"] = 14, ["recipients"] = 3, ["unseen"] = 4, ["everyone"] = 5, ["sent_by"] = 4,
            ["sender"] = 16, ["hand"] = 26, ["unread"] = 32, ["mark"] = 20, ["thread"] = 7, ["edited"] = 5, ["note"] = 9,
        };

        /// <summary>The keys of a case that hold its answer, by kind.</summary>
        private static readonly Dictionary<string, string[]> ExpectedKeys = new Dictionary<string, string[]>
        {
            ["pair"] = new[] { "is_message" },
            ["addressed"] = new[] { "addressed" },
            ["recipients"] = new[] { "recipients" },
            ["unseen"] = new[] { "addressed", "unseen_recipients" },
            ["everyone"] = new[] { "to_everyone", "unseen_recipients" },
            ["sent_by"] = new[] { "sent_by" },
            ["sender"] = new[] { "status", "claimed", "written_by" },
            ["mark"] = new[] { "mark" },
            ["unread"] = new[] { "unread" },
            ["thread"] = new[] { "thread" },
            ["edited"] = new[] { "edited", "edited_by" },
            ["note"] = new[] { "line" },
        };

        private const string Ada = "019a3b10-0000-7000-8000-0000000000a1";
        private const string Mara = "019a3b10-0000-7000-8000-0000000000a2";
        private const string Wren = "019a3b10-0000-7000-8000-0000000000a3";

        private static JObject _fixture;

        private static string FixturePath
        {
            get
            {
                var root = TestPackage.Root();
                return root == null ? null : Path.Combine(root, "Tests", "Editor", "Fixtures", "message", "message.fixture.json");
            }
        }

        private static JObject Fixture
        {
            get
            {
                if (_fixture != null) return _fixture;
                var path = FixturePath;
                return path == null || !File.Exists(path) ? null : _fixture = OWJson.ParseObject(File.ReadAllText(path));
            }
        }

        /// <summary>One case per fixture case, named after it.</summary>
        public static IEnumerable<TestCaseData> Cases()
        {
            var fixture = Fixture;
            if (fixture == null)
            {
                yield return new TestCaseData(string.Empty).SetName("Message_FixtureNotFound");
                yield break;
            }

            foreach (var c in fixture["cases"].Cast<JObject>())
            {
                var name = (string)c["name"];
                yield return new TestCaseData(name).SetName("Message_" + name.Replace('-', '_'));
            }
        }

        [Test]
        public void TheFixture_IsTheDistsBytes()
        {
            var path = FixturePath;
            Assert.IsTrue(path != null && File.Exists(path), "the vendored message fixture was not found: " + path);
            using var sha = SHA256.Create();
            var hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
            Assert.AreEqual(DistSha256, hash,
                "the vendored fixture is not dist.183's: re-vendor it from schema-dist (a checkout's line endings change the bytes)");
        }

        [Test]
        public void ThePair_IsTheFixtures_AndOneOfTheRoomPairs_AndTheReadMarkIsTheFixtures()
        {
            Assert.IsNotNull(Fixture, "the vendored message fixture was not found");
            Assert.AreEqual("message", (string)Fixture["profile"]);
            Assert.AreEqual(((string)Fixture["pair"]["type"], (string)Fixture["pair"]["supertype"]), OWMessage.Pair);
            Assert.IsTrue(OWRoom.Pairs.Contains(OWMessage.Pair), "the profile calls the message pair a line in the room");

            var mark = Fixture["read_mark"];
            Assert.AreEqual(((string)mark["type"], (string)mark["supertype"]), OWMessage.ReadMarkPair);
            Assert.AreEqual((string)mark["reader_field"], OWMessage.ReaderField);
            Assert.AreEqual((string)mark["messages_field"], OWMessage.MessagesField);

            var note = Fixture["note_pair"];
            Assert.AreEqual(((string)note["type"], (string)note["supertype"]), OWMessage.NotePair);
        }

        [Test]
        public void TheFixture_HoldsDist89sCases()
        {
            Assert.IsNotNull(Fixture, "the vendored message fixture was not found");
            var cases = Fixture["cases"].Cast<JObject>().ToList();
            Assert.AreEqual(160, cases.Count, "dist.183's fixture holds 160 cases");
            var counts = cases.GroupBy(c => (string)c["kind"]).ToDictionary(g => g.Key, g => g.Count());
            CollectionAssert.AreEquivalent(Counts, counts);
        }

        [TestCaseSource(nameof(Cases))]
        public void EveryCase_IsAnsweredAsTheProfileSays(string name)
        {
            Assert.IsNotNull(Fixture, "the vendored message fixture was not found");
            var c = Fixture["cases"].Cast<JObject>().Single(x => (string)x["name"] == name);
            var kind = (string)c["kind"];
            if (kind == "hand")
            {
                // The sender's status, which the package answers, is held on these cases too; the rest of them is not answered.
                var members = c.TryGetValue("members", out var own) ? own as JArray : Fixture["members"] as JArray;
                Assert.AreEqual((string)c["status"], Word(OWMessage.SenderStatus(Body(c["message"]), members).Status), name);
                Assert.Ignore($"case {name}: its status holds; its hand and its line are not answered here (the message "
                              + "profile's \"The hand\", serial 180): this package says whether a sender is proved, not who wrote the message");
            }

            Assert.IsTrue(ExpectedKeys.ContainsKey(kind), $"case {name}: a case of unknown kind {kind}");

            var want = new JObject();
            foreach (var key in ExpectedKeys[kind])
            {
                if (c.TryGetValue(key, out var value)) want[key] = value.DeepClone();
            }

            var got = Answer(c);
            Assert.IsTrue(JToken.DeepEquals(want, got),
                $"case {kind}/{name}: gave {got.ToString(Newtonsoft.Json.Formatting.None)}, the fixture says {want.ToString(Newtonsoft.Json.Formatting.None)}");
        }

        /// <summary>One case's answer as the fixture writes it, from the package's readers.</summary>
        private static JObject Answer(JObject c)
        {
            var members = c.TryGetValue("members", out var own) ? own as JArray : Fixture["members"] as JArray;
            switch ((string)c["kind"])
            {
                case "pair":
                    return new JObject { ["is_message"] = OWMessage.IsMessage(Body(c["element"])) };
                case "addressed":
                    return new JObject { ["addressed"] = OWMessage.IsAddressedTo(Body(c["message"]), (string)c["character"]) };
                case "recipients":
                    return new JObject { ["recipients"] = new JArray(OWMessage.RecipientsOf(Body(c["message"]))) };
                case "unseen":
                    // A case without keyless has a credential.
                    return new JObject
                    {
                        ["addressed"] = OWMessage.IsAddressedTo(Body(c["message"]), (string)c["character"]),
                        ["unseen_recipients"] = Maybe(OWMessage.HasUnseenRecipients(Body(c["message"]))),
                    };
                case "everyone":
                {
                    var keyless = (bool)c["keyless"];
                    return new JObject
                    {
                        ["to_everyone"] = OWMessage.IsToEveryone(Body(c["message"]), keyless),
                        ["unseen_recipients"] = Maybe(OWMessage.HasUnseenRecipients(Body(c["message"]), keyless)),
                    };
                }
                case "edited":
                {
                    var e = OWMessage.EditedBy(Body(c["message"]), members);
                    return new JObject { ["edited"] = e.Edited, ["edited_by"] = Str(e.By) };
                }
                case "note":
                {
                    var line = OWMessage.NoteOf((JArray)c["notes"], (string)c["character"], members);
                    return new JObject { ["line"] = Str(line) };
                }
                case "sent_by":
                    // Sent by X is the claim: narrator, which SenderStatus hands back as Claimed.
                    return new JObject { ["sent_by"] = OWMessage.IsSentBy(Body(c["message"]), (string)c["character"]) };
                case "sender":
                {
                    var s = OWMessage.SenderStatus(Body(c["message"]), members);
                    // A null string converts to a string-typed JValue, which a JSON null does not equal: write null as null.
                    var got = new JObject
                    {
                        ["status"] = Word(s.Status),
                        ["claimed"] = s.Claimed == null ? JValue.CreateNull() : new JValue(s.Claimed),
                    };
                    if (s.WrittenBy != null) got["written_by"] = s.WrittenBy;
                    return got;
                }
                case "mark":
                {
                    // A case without keyless has a credential, or is a folder.
                    var mark = OWMessage.ReadMarkOf((JArray)c["relations"], (string)c["reader"], members,
                        c["keyless"]?.Type == JTokenType.Boolean && (bool)c["keyless"]);
                    return new JObject { ["mark"] = mark == null ? JValue.CreateNull() : mark["id"].DeepClone() };
                }
                case "unread":
                    return new JObject
                    {
                        ["unread"] = Ids(OWMessage.UnreadFor((JArray)c["messages"], (string)c["reader"], c["read_mark"] as JObject, members)),
                    };
                case "thread":
                    return new JObject { ["thread"] = Ids(OWMessage.ThreadOf((JArray)c["messages"], (string)c["root"])) };
                default:
                    throw new InvalidOperationException("a case of unknown kind " + c["kind"]);
            }
        }

        /// <summary>
        /// A case's body as the readers take it. They take a <see cref="JObject"/>, so a value that is no object (a JSON
        /// null, a list, a string, a number, a boolean) reaches them as null, which is what such a value is to a reader
        /// typed so; the page says each answers for it as for a body that is not a message. A cast would throw first.
        /// </summary>
        private static JObject Body(JToken value) => value as JObject;

        private static string Word(OWSenderStatus status) => status.ToString().ToLowerInvariant();

        /// <summary>A nullable answer as the fixture writes it: null as JSON null.</summary>
        private static JToken Maybe(bool? value) => value.HasValue ? new JValue(value.Value) : JValue.CreateNull();

        /// <summary>A string answer as the fixture writes it: null as JSON null, not a string-typed null.</summary>
        private static JToken Str(string value) => value == null ? JValue.CreateNull() : new JValue(value);

        private static JArray Ids(IEnumerable<JObject> list) => new JArray(list.Select(m => m["id"].DeepClone()));

        private static List<string> IdList(IEnumerable<JObject> list) => list.Select(m => (string)m["id"]).ToList();

        // -- Beside the fixture (the TypeScript SDK's and the Python package's own tests) ------

        /// <summary>A body from JSON written with single quotes, read without coercing a value.</summary>
        private static JObject J(string json) => OWJson.ParseObject(json.Replace('\'', '"'));

        /// <summary>A body whose <c>characters</c> is the value given.</summary>
        private static JObject To(JToken characters) => new JObject { ["characters"] = characters };

        /// <summary>A message (the pair) whose <c>characters</c> is the value given: only a message has recipients (serial 128).</summary>
        private static JObject MessageTo(JToken characters) =>
            new JObject { ["type"] = "narrative", ["supertype"] = "Message", ["characters"] = characters };

        /// <summary>A message (the pair) with no <c>characters</c> key.</summary>
        private static JObject Pair() => new JObject { ["type"] = "narrative", ["supertype"] = "Message" };

        /// <summary>The pair's keys, to open a body written with single quotes: only a message is addressed (serial 128).</summary>
        private const string Msg = "'type': 'narrative', 'supertype': 'Message', ";

        [Test]
        public void RecipientsOf_GivesTheIdsAsWritten_AndEmptyIsEveryone()
        {
            CollectionAssert.AreEqual(new[] { Ada }, OWMessage.RecipientsOf(MessageTo(new JArray(Ada))));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(MessageTo(JValue.CreateNull())));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(new JObject()));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(null));
            Assert.IsTrue(OWMessage.IsAddressedTo(MessageTo(new JArray()), Ada));
        }

        [Test]
        public void Recipients_KeepTheirOrder_AndAMalformedListIsNotEveryone()
        {
            CollectionAssert.AreEqual(new[] { Mara, Ada }, OWMessage.RecipientsOf(MessageTo(new JArray(Mara, Ada))));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(new JObject()));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(MessageTo(Ada)));

            var malformed = new JToken[] { Ada, new JArray(""), new JArray(5), new JObject { ["0"] = Ada } };
            foreach (var characters in malformed)
                Assert.IsFalse(OWMessage.IsAddressedTo(MessageTo(characters), Ada), characters.ToString());
            foreach (var characters in new JToken[] { new JArray(), JValue.CreateNull() })
                Assert.IsTrue(OWMessage.IsAddressedTo(MessageTo(characters), Ada), characters.ToString());
            Assert.IsTrue(OWMessage.IsAddressedTo(Pair(), Ada));
            Assert.IsFalse(OWMessage.IsAddressedTo(MessageTo(new JArray()), ""));

            Assert.IsTrue(OWMessage.IsSentBy(J("{'narrator': '" + Ada + "'}"), Ada));
            Assert.IsFalse(OWMessage.IsSentBy(J("{'narrator': '" + Ada + "'}"), Mara));
            Assert.IsFalse(OWMessage.IsSentBy(new JObject(), ""));

            // A list of no valid id is addressed to nobody: not everyone, though RecipientsOf gives none for it.
            foreach (var characters in new JToken[] { Ada, new JArray(""), new JArray(5), new JArray(Ada) })
                Assert.IsFalse(OWMessage.IsToEveryone(MessageTo(characters)), characters.ToString());
            foreach (var m in new[] { Pair(), MessageTo(JValue.CreateNull()), MessageTo(new JArray()) })
                Assert.IsTrue(OWMessage.IsToEveryone(m), m.ToString());
            Assert.IsFalse(OWMessage.IsToEveryone(null));
        }

        [Test]
        public void Recipients_AreEachCharacterOnce_AndOnlyAMessageHasAny()
        {
            // Each once, in its first place; ids compared as written, so an id in another case is another entry.
            CollectionAssert.AreEqual(new[] { Mara, Ada }, OWMessage.RecipientsOf(MessageTo(new JArray(Mara, Ada, Mara, Ada))));
            CollectionAssert.AreEqual(new[] { Ada, Ada.ToUpperInvariant() },
                OWMessage.RecipientsOf(MessageTo(new JArray(Ada, Ada.ToUpperInvariant(), Ada))));
            // The pair is read as IsMessage reads it, trimmed and folded.
            var folded = J("{'type': ' Narrative ', 'supertype': ' MESSAGE ', 'characters': ['" + Ada + "']}");
            CollectionAssert.AreEqual(new[] { Ada }, OWMessage.RecipientsOf(folded));
            // A body that is not a message has none: no pair, a Story, a Narrative with no supertype.
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(To(new JArray(Ada))));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(J("{'type': 'narrative', 'supertype': 'Story', 'characters': ['" + Ada + "']}")));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(J("{'type': 'narrative', 'characters': ['" + Ada + "']}")));
        }

        [Test]
        public void TheAddressingReaders_AnswerOnlyForAMessage_AStoryBesideAMessage()
        {
            // The message page's own reader gates all four on the pair (serial 128): a body that is not a message has no
            // recipients, is addressed to nobody, is never to everyone, and has no unseen recipients, keyless or not.
            foreach (var characters in new JToken[] { new JArray(Ada), new JArray(), JValue.CreateNull() })
            {
                var message = MessageTo(characters);
                var story = new JObject { ["type"] = "narrative", ["supertype"] = "Story", ["characters"] = characters.DeepClone() };
                Assert.IsTrue(OWMessage.IsAddressedTo(message, Ada), "the message: " + characters);
                Assert.IsFalse(OWMessage.IsAddressedTo(story, Ada), "a Story: " + characters);
                Assert.IsFalse(OWMessage.IsToEveryone(story), "a Story is never to everyone: " + characters);
                CollectionAssert.IsEmpty(OWMessage.RecipientsOf(story), "a Story has no recipients: " + characters);
            }

            Assert.IsTrue(OWMessage.IsToEveryone(MessageTo(new JArray())));
            foreach (var bare in new[] { new JObject(), To(new JArray()), J("{'type': 'narrative', 'characters': []}") })
            {
                Assert.IsFalse(OWMessage.IsToEveryone(bare), "not a message: " + bare);
                Assert.IsFalse(OWMessage.IsAddressedTo(bare, Ada), "not a message: " + bare);
            }

            var trimmedMessage = MessageTo(new JArray());
            trimmedMessage["x_served_trimmed"] = new JArray("characters");
            var trimmedStory = (JObject)trimmedMessage.DeepClone();
            trimmedStory["supertype"] = "Story";
            Assert.AreEqual(true, OWMessage.HasUnseenRecipients(trimmedMessage));
            Assert.AreEqual(null, OWMessage.HasUnseenRecipients(trimmedMessage, keyless: true), "a message read keyless: unknown");
            Assert.AreEqual(false, OWMessage.HasUnseenRecipients(trimmedStory), "a Story has no recipients to be unseen");
            Assert.AreEqual(false, OWMessage.HasUnseenRecipients(trimmedStory, keyless: true), "keyless or not");
        }

        [Test]
        public void TheReaders_OrderByMicroseconds_AndALoopInAChainEndsTheWalk()
        {
            var msg = J("{'id': 'm', 'type': 'narrative', 'name': 'Hello', 'supertype': ' MESSAGE ', 'narrator': 'a', " +
                        "'characters': [], 'created_at': '2026-10-26T09:40:00.000100Z'}");
            var later = (JObject)msg.DeepClone();
            later["id"] = "n";
            later["created_at"] = "2026-10-26T09:40:00.000050Z";
            Assert.IsTrue(OWMessage.IsMessage(msg));
            // Microseconds order too: 50 before 100, though both are the same millisecond.
            CollectionAssert.AreEqual(new[] { "n", "m" }, IdList(OWMessage.UnreadFor(new[] { msg, later }, "b", null, null)));

            JObject Link(string id, string parent)
            {
                var m = (JObject)msg.DeepClone();
                m["id"] = id;
                m["parent_narrative"] = parent;
                return m;
            }

            var loop = new[] { Link("x", "y"), Link("y", "x") };
            CollectionAssert.IsEmpty(OWMessage.ThreadOf(loop, "r"), "a loop in the chain ends the walk");
            CollectionAssert.AreEqual(new[] { "x", "y" }, IdList(OWMessage.ThreadOf(loop, "x")), "a loop through the root reaches it");
        }

        [Test]
        public void AThreadWhoseParentsLoop_Ends()
        {
            var loop = new[]
            {
                J("{" + Msg + "'id': 'a', 'parent_narrative': 'b', 'created_at': '2026-10-26T09:00:00Z'}"),
                J("{" + Msg + "'id': 'b', 'parent_narrative': 'a', 'created_at': '2026-10-26T09:01:00Z'}"),
                J("{" + Msg + "'id': 'c', 'parent_narrative': 'a', 'created_at': '2026-10-26T09:02:00Z'}"),
            };
            CollectionAssert.IsEmpty(OWMessage.ThreadOf(loop, "r"));
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, IdList(OWMessage.ThreadOf(loop, "a")));

            // Only messages are listed (serial 151): the same chain with no pair on its bodies is no thread at all.
            var bare = new[]
            {
                J("{'id': 'a', 'parent_narrative': 'b', 'created_at': '2026-10-26T09:00:00Z'}"),
                J("{'id': 'b', 'parent_narrative': 'a', 'created_at': '2026-10-26T09:01:00Z'}"),
            };
            CollectionAssert.IsEmpty(OWMessage.ThreadOf(bare, "a"));
        }

        [Test]
        public void ThePair_IsTrimmedAndFoldedAsTheRoomProfile()
        {
            var longS = char.ConvertFromUtf32(0x17F); // simple-folds to "s"
            Assert.IsTrue(OWMessage.IsMessage(new JObject { ["type"] = "NARRATIVE", ["supertype"] = "　Me" + longS + longS + "age\t" }));
            // U+001C is not White_Space, and a byte order mark stays: neither is trimmed.
            Assert.IsFalse(OWMessage.IsMessage(new JObject { ["type"] = "narrative", ["supertype"] = "\u001CMessage" }));
            Assert.IsFalse(OWMessage.IsMessage(new JObject { ["type"] = "narrative", ["supertype"] = "﻿Message" }));
            Assert.IsFalse(OWMessage.IsMessage(new JObject { ["supertype"] = "Message" }));
            Assert.IsFalse(OWMessage.IsMessage(null));
        }

        [Test]
        public void AReadMark_IsTheReadPair_TrimmedAndFoldedAsTheRoomProfile()
        {
            Assert.IsTrue(OWMessage.IsReadMark(J("{'type': 'relation', 'supertype': 'Read', 'actor': 'a', 'narratives': []}")));
            Assert.IsTrue(OWMessage.IsReadMark(new JObject { ["type"] = "Relation", ["supertype"] = " READ\t" }));
            // A whole-word match on both: a reading list is not a mark, a message is not one, and a mark needs both keys.
            Assert.IsFalse(OWMessage.IsReadMark(new JObject { ["type"] = "relation", ["supertype"] = "Reads" }));
            Assert.IsFalse(OWMessage.IsReadMark(new JObject { ["type"] = "narrative", ["supertype"] = "Read" }));
            Assert.IsFalse(OWMessage.IsReadMark(new JObject { ["type"] = "relation", ["supertype"] = null }));
            Assert.IsFalse(OWMessage.IsReadMark(new JObject { ["supertype"] = "Read" }));
            Assert.IsFalse(OWMessage.IsReadMark(J("{'type': 'narrative', 'supertype': 'Message'}")));
            Assert.IsFalse(OWMessage.IsReadMark(null));
        }

        [Test]
        public void TheReadMarkSupertypeIsFolded_AndAMarkWithNoMembersListHasNoHand()
        {
            var members = (JArray)Fixture["members"];
            var mark = J("{'id': 'm1', 'type': 'Relation', 'supertype': ' read ', 'actor': '" + Ada + "', 'narratives': [], 'created_by': null}");
            Assert.AreSame(mark, OWMessage.ReadMarkOf(new[] { mark }, Ada, members));
            Assert.IsNull(OWMessage.ReadMarkOf(new[] { mark }, Ada, null), "created_by is there, and nothing can check it");
            var reads = (JObject)mark.DeepClone();
            reads["supertype"] = "Reads";
            Assert.IsNull(OWMessage.ReadMarkOf(new[] { reads }, Ada, members));
        }

        [Test]
        public void TheNewestMarkWins_WhereverItStandsInTheList()
        {
            // The fixture lists the newer mark first; a reader that took the first it met would pass it. Here the newest
            // stands last, a readable time beats an unreadable one, and equal times tie by the higher id.
            JObject Mark(string id, string updatedAt) =>
                J("{'id': '" + id + "', 'type': 'relation', 'supertype': 'Read', 'actor': '" + Ada + "', 'narratives': []" +
                  (updatedAt == null ? "" : ", 'updated_at': '" + updatedAt + "'") + "}");

            var older = Mark("old", "2026-10-26T08:00:00Z");
            var newer = Mark("new", "2026-10-26T11:00:00Z");
            var undated = Mark("undated", null);
            var twin = Mark("twin", "2026-10-26T11:00:00Z");
            Assert.AreEqual("new", (string)OWMessage.ReadMarkOf(new[] { older, newer }, Ada, null)["id"]);
            Assert.AreEqual("new", (string)OWMessage.ReadMarkOf(new[] { undated, older, newer }, Ada, null)["id"]);
            Assert.AreEqual("old", (string)OWMessage.ReadMarkOf(new[] { older, undated }, Ada, null)["id"]);
            Assert.AreEqual("twin", (string)OWMessage.ReadMarkOf(new[] { newer, twin }, Ada, null)["id"]);
        }

        [Test]
        public void TwoMarksAtOneInstant_TieByTheHigherId_InEitherListOrder()
        {
            // The message page: of two marks, one whose updated_at cannot be read never wins; two that can be read and
            // are the same instant tie by the higher id, by code point as written. An instant written two ways is one.
            JObject Mark(string id, string updatedAt) =>
                J("{'id': '" + id + "', 'type': 'relation', 'supertype': 'Read', 'actor': '" + Ada + "', 'narratives': []" +
                  (updatedAt == null ? "" : ", 'updated_at': '" + updatedAt + "'") + "}");
            string MarkOf(params JObject[] marks) => (string)OWMessage.ReadMarkOf(marks, Ada, null)["id"];

            const string Low = "0b5f2d8e-0000-7000-8000-00000000000a", High = "0b5f2d8e-0000-7000-8000-00000000000b";
            var a = Mark(Low, "2026-10-20T10:00:00Z");
            var b = Mark(High, "2026-10-20T10:00:00Z");
            Assert.AreEqual(High, MarkOf(a, b), "the same instant, the lower id listed first");
            Assert.AreEqual(High, MarkOf(b, a), "the same instant, the higher id listed first");

            var z = Mark(Low, "2026-10-20T10:00:00Z");
            var plusOne = Mark(High, "2026-10-20T11:00:00+01:00");
            Assert.AreEqual(High, MarkOf(z, plusOne), "10:00Z and 11:00+01:00 are one instant");
            Assert.AreEqual(High, MarkOf(plusOne, z), "10:00Z and 11:00+01:00 are one instant, either order");

            // A higher id with no readable time never wins over a readable one, in either order.
            var unreadable = Mark(High, "2026-10-20");
            Assert.AreEqual(Low, MarkOf(a, unreadable));
            Assert.AreEqual(Low, MarkOf(unreadable, a));
            // None can be read: the higher id is the mark, in either order. A readable one among them still wins. A lone
            // mark is the mark whatever its time (a folder's mark may carry none).
            var undated = Mark(Low, null);
            Assert.AreEqual(High, MarkOf(undated, unreadable), "none can be read: the higher id");
            Assert.AreEqual(High, MarkOf(unreadable, undated), "none can be read: the higher id, either order");
            Assert.AreEqual(Low, MarkOf(undated, unreadable, a), "a readable one beats every unreadable one");
            Assert.AreEqual(Low, MarkOf(a, unreadable, undated), "a readable one beats every unreadable one, either order");
            Assert.AreEqual(Low, MarkOf(undated), "a lone mark is the mark");
            Assert.AreEqual(High, MarkOf(unreadable), "a lone mark is the mark, its time unreadable");
            // Code point as written: an upper-case letter sorts before every lower-case one.
            var upper = Mark("0b5f2d8e-0000-7000-8000-00000000000B", "2026-10-20T10:00:00Z");
            Assert.AreEqual(High, MarkOf(upper, b));
            Assert.AreEqual(High, MarkOf(b, upper));
        }

        [Test]
        public void AMarkCountsOnlyWhenItsLastWriterIsItsAuthor()
        {
            var members = (JArray)Fixture["members"];
            JObject Mark(string hands) =>
                J("{'id': 'm', 'type': 'relation', 'supertype': 'Read', 'actor': '" + Ada + "', 'narratives': []" + hands + "}");

            // The owner (null) plays Ada in the fixture's members list: made and last changed by the same hand.
            Assert.IsNotNull(OWMessage.ReadMarkOf(new[] { Mark(", 'created_by': null, 'changed_by': null") }, Ada, members));
            // A last writer with no author beside it has nothing to equal: ignored, though a folder's mark with neither counts.
            Assert.IsNull(OWMessage.ReadMarkOf(new[] { Mark(", 'changed_by': null") }, Ada, members));
            Assert.IsNotNull(OWMessage.ReadMarkOf(new[] { Mark("") }, Ada, members));
            // Changed since by another membership: ignored.
            Assert.IsNull(OWMessage.ReadMarkOf(new[] { Mark(", 'created_by': null, 'changed_by': 7") }, Ada, members));
        }

        [Test]
        public void OnTheWire_AReaderWithNoMembersList_ProvesNoneOfItsOwnMessages()
        {
            var wire = J("{" + Msg + "'id': 'w', 'narrator': '" + Ada + "', 'characters': [], 'created_by': null, 'created_at': '2026-10-26T09:00:00Z'}");
            var folder = J("{" + Msg + "'id': 'f', 'narrator': '" + Ada + "', 'characters': [], 'created_at': '2026-10-26T09:01:00Z'}");
            CollectionAssert.AreEqual(new[] { "w" }, IdList(OWMessage.UnreadFor(new[] { wire, folder }, Ada, null, null)),
                "the wire's message is a claim nobody can check; the folder's narrator is trusted");
            CollectionAssert.IsEmpty(OWMessage.UnreadFor(new[] { wire, folder }, Ada, null, (JArray)Fixture["members"]));
        }

        [Test]
        public void SenderStatus_CarriesTheClaim_AndTheHandThatWroteIt()
        {
            var got = OWMessage.SenderStatus(J("{'narrator': '" + Wren + "', 'created_by': null}"), (JArray)Fixture["members"]);
            Assert.AreEqual(OWSenderStatus.Mismatch, got.Status);
            Assert.AreEqual(Wren, got.Claimed);
            Assert.AreEqual(Ada, got.WrittenBy);
        }

        [Test]
        public void TheReaders_TakeNullAndNonObjectEntries_WithoutThrowing()
        {
            Assert.IsFalse(OWMessage.IsAddressedTo(null, Ada));
            Assert.IsFalse(OWMessage.IsSentBy(null, Ada));
            var none = OWMessage.SenderStatus(null, null);
            Assert.AreEqual(OWSenderStatus.Unverifiable, none.Status);
            Assert.IsNull(none.Claimed);
            Assert.IsNull(OWMessage.ReadMarkOf(null, Ada, null));
            CollectionAssert.IsEmpty(OWMessage.UnreadFor(null, Ada, null, null));
            CollectionAssert.IsEmpty(OWMessage.ThreadOf(null, "r"));

            // A list of bodies as a JArray holds whatever the JSON held; entries that are not objects are no message.
            var list = new JArray(5, JValue.CreateNull(), J("{" + Msg + "'id': 'm', 'characters': [], 'created_at': '2026-10-26T09:00:00Z'}"));
            CollectionAssert.AreEqual(new[] { "m" }, IdList(OWMessage.UnreadFor(list, Ada, null, null)));
            CollectionAssert.AreEqual(new[] { "m" }, IdList(OWMessage.ThreadOf(list, "m")));
        }

        [Test]
        public void TheTrimmedMark_IsAListThatNamesTheField_AndNothingElse()
        {
            // Only a list naming the field is the mark: a string, a list naming another field, or a folded spelling is not.
            foreach (var mark in new JToken[] { "characters", new JArray("narrator"), new JArray(" Characters"), new JArray(), JValue.CreateNull() })
            {
                var m = MessageTo(new JArray());
                m[OWMessage.ServedTrimmedKey] = mark;
                Assert.AreEqual(false, OWMessage.HasUnseenRecipients(m), mark.ToString());
                Assert.IsTrue(OWMessage.IsToEveryone(m), mark.ToString());
            }

            var trimmed = J("{" + Msg + "'characters': null, 'x_served_trimmed': ['narrator', 'characters']}");
            Assert.AreEqual(true, OWMessage.HasUnseenRecipients(trimmed));
            Assert.IsFalse(OWMessage.IsToEveryone(trimmed));
            Assert.IsFalse(OWMessage.IsAddressedTo(trimmed, Ada), "an empty trimmed list is to someone this reader cannot see");
            Assert.AreEqual(false, OWMessage.HasUnseenRecipients(null));
            Assert.AreEqual(false, OWMessage.HasUnseenRecipients(null, keyless: true));
            Assert.IsNull(OWMessage.HasUnseenRecipients(trimmed, keyless: true), "keyless: unknown");
            Assert.IsFalse(OWMessage.IsToEveryone(Pair(), keyless: true));
        }

        [Test]
        public void AnUnseenSender_IsAMissingNarratorBesideTheMark_DecidedBeforeTheHand()
        {
            var members = (JArray)Fixture["members"];
            foreach (var narrator in new[] { "", "'narrator': null, ", "'narrator': '', " })
            {
                var m = J("{" + narrator + "'created_by': null, 'x_served_trimmed': ['narrator']}");
                var s = OWMessage.SenderStatus(m, members);
                Assert.AreEqual(OWSenderStatus.Unseen, s.Status, m.ToString());
                Assert.IsNull(s.Claimed);
                Assert.IsNull(s.WrittenBy);
            }

            // A narrator the reader can see beside the mark is read as ever: the mark names a field that lost an id.
            var kept = J("{'narrator': '" + Ada + "', 'created_by': null, 'x_served_trimmed': ['narrator']}");
            Assert.AreEqual(OWSenderStatus.Verified, OWMessage.SenderStatus(kept, members).Status);
            var other = J("{'narrator': null, 'created_by': null, 'x_served_trimmed': ['characters']}");
            Assert.AreEqual(OWSenderStatus.Unverifiable, OWMessage.SenderStatus(other, members).Status);
        }

        [Test]
        public void EditedBy_ReadsTheLastHand_AndNeverChangesTheSender()
        {
            var members = (JArray)Fixture["members"];
            Assert.IsFalse(OWMessage.EditedBy(null, members).Edited);
            // A last hand with no first hand beside it is never equal: an edit, by the Character it plays.
            var e = OWMessage.EditedBy(J("{'narrator': '" + Mara + "', 'changed_by': null}"), members);
            Assert.AreEqual((true, Ada), (e.Edited, e.By));
            // No members list: an edit by another hand, named by nobody.
            var blind = OWMessage.EditedBy(J("{'created_by': null, 'changed_by': '019a3b10-0000-7000-8000-0000000000b2'}"), null);
            Assert.AreEqual((true, (string)null), (blind.Edited, blind.By));
            // Owner made it, owner changed it: no edit.
            Assert.IsFalse(OWMessage.EditedBy(J("{'created_by': null, 'changed_by': null}"), members).Edited);

            var edited = J("{'narrator': '" + Mara + "', 'created_by': '019a3b10-0000-7000-8000-0000000000b2', 'changed_by': null}");
            Assert.AreEqual(OWSenderStatus.Verified, OWMessage.SenderStatus(edited, members).Status);
        }

        [Test]
        public void ANote_IsNoMessage_InNoInboxOrThread()
        {
            var note = J("{'id': 'n', 'type': 'narrative', 'supertype': ' note ', 'narrator': '" + Ada + "', " +
                         "'characters': ['" + Mara + "'], 'parent_narrative': 'r', 'created_at': '2026-10-26T09:00:00Z'}");
            var root = J("{'id': 'r', 'type': 'narrative', 'supertype': 'Message', 'characters': [], 'created_at': '2026-10-26T08:00:00Z'}");
            Assert.IsTrue(OWMessage.IsNote(note));
            Assert.IsFalse(OWMessage.IsMessage(note));
            Assert.IsFalse(OWMessage.IsNote(root));
            Assert.IsFalse(OWMessage.IsNote(new JObject { ["type"] = "narrative", ["supertype"] = "Notes" }));
            CollectionAssert.IsEmpty(OWMessage.RecipientsOf(note), "a Note has no recipients, whatever its characters holds");
            Assert.IsFalse(OWMessage.IsAddressedTo(note, Mara));
            Assert.IsFalse(OWMessage.IsToEveryone(note));
            CollectionAssert.AreEqual(new[] { "r" }, IdList(OWMessage.ThreadOf(new[] { root, note }, "r")));
            CollectionAssert.IsEmpty(OWMessage.ThreadOf(new[] { root, note }, "n"), "a Note is not even its own thread's root");
            CollectionAssert.AreEqual(new[] { "r" }, IdList(OWMessage.UnreadFor(new[] { note, root }, Mara, null, null)));
        }

        [Test]
        public void NoteOf_TakesTheNewestReadableTime_OrTheLastInTheList()
        {
            JObject Note(string id, string createdAt) =>
                J("{'id': '" + id + "', 'type': 'narrative', 'supertype': 'Note', 'narrator': '" + Ada + "'" +
                  (createdAt == null ? "" : ", 'created_at': '" + createdAt + "'") + "}");

            var early = Note("early", "2026-10-26T09:00:00Z");
            var late = Note("late", "2026-10-26T10:00:00Z");
            var odd = Note("odd", "09:61");
            var none = Note("none", null);
            Assert.AreEqual("late", OWMessage.NoteOf(new[] { late, odd, early, none }, Ada, null),
                "an unreadable time is never the newest");
            Assert.AreEqual("none", OWMessage.NoteOf(new[] { odd, none }, Ada, null), "none readable: the last in the list");
            Assert.IsNull(OWMessage.NoteOf(new[] { late }, Mara, null));
            Assert.IsNull(OWMessage.NoteOf(new[] { late }, "", null));
            Assert.IsNull(OWMessage.NoteOf(null, Ada, null));
            // On the wire with no members list, nobody's hand is proved: no line.
            var wire = Note("wire", "2026-10-26T09:00:00Z");
            wire["created_by"] = JValue.CreateNull();
            Assert.IsNull(OWMessage.NoteOf(new[] { wire }, Ada, null));
            Assert.AreEqual("wire", OWMessage.NoteOf(new[] { wire }, Ada, (JArray)Fixture["members"]));
        }

        [Test]
        public void NoteOf_PassesByAProposedNote_AndTakesOneWhoseMarkIsEmpty()
        {
            JObject Note(string id, JToken mark)
            {
                var n = J("{'id': '" + id + "', 'type': 'narrative', 'supertype': 'Note', 'narrator': '" + Ada + "'}");
                n[OWPayload.ReviewProposed] = mark;
                return n;
            }

            Assert.IsNull(OWMessage.NoteOf(new[] { Note("p", new JObject { ["by"] = "seat" }) }, Ada, null), "a proposed Note is no line");
            // Serial 87: an empty mark is settled (the review profile's rule 1, by presence).
            foreach (var empty in new JToken[] { new JObject(), new JArray(), "  " })
                Assert.AreEqual("e", OWMessage.NoteOf(new[] { Note("e", empty) }, Ada, null), empty.ToString(Newtonsoft.Json.Formatting.None) + " is no mark");
        }

        [Test]
        public void ABodyParsedWithDates_OrdersAsItsText()
        {
            // JObject.Parse reads an ISO time as a Date token, not a string; the order is the same instant's.
            var early = JObject.Parse("{\"type\": \"narrative\", \"supertype\": \"Message\", \"id\": \"e\", \"characters\": [], \"created_at\": \"2026-10-26T09:00:00Z\"}");
            var late = JObject.Parse("{\"type\": \"narrative\", \"supertype\": \"Message\", \"id\": \"l\", \"characters\": [], \"created_at\": \"2026-10-26T10:00:00+00:00\"}");
            CollectionAssert.AreEqual(new[] { "e", "l" }, IdList(OWMessage.UnreadFor(new[] { late, early }, Ada, null, null)));
            // An unreadable time sorts after every readable one, and two unreadable keep the list's order.
            var odd = J("{" + Msg + "'id': 'x', 'characters': [], 'created_at': 'soon'}");
            var none = J("{" + Msg + "'id': 'y', 'characters': []}");
            CollectionAssert.AreEqual(new[] { "e", "l", "x", "y" }, IdList(OWMessage.UnreadFor(new[] { odd, late, none, early }, Ada, null, null)));
        }

        [Test]
        public void ADateToken_AndAString_OrderOnOneClock()
        {
            // A body read with dates as tokens and one read as text, in one list: one instant scale for both.
            var token = JObject.Parse("{\"type\": \"narrative\", \"supertype\": \"Message\", \"id\": \"t\", \"characters\": [], \"created_at\": \"2026-10-26T09:00:00Z\"}");
            var text = J("{" + Msg + "'id': 's', 'characters': [], 'created_at': '2026-10-26T10:00:00Z'}");
            Assert.AreEqual(JTokenType.Date, token["created_at"].Type, "the parse leaves a Date token");
            Assert.AreEqual(JTokenType.String, text["created_at"].Type, "the house parse leaves a string");
            CollectionAssert.AreEqual(new[] { "t", "s" }, IdList(OWMessage.UnreadFor(new[] { text, token }, Ada, null, null)));
        }

        [Test]
        public void AYearIsAnyFourDigits_AndAnOffsetMayCarryATimePastEitherEnd()
        {
            // The message page's year sentence: 0000 reads, the Gregorian calendar runs on in both directions, and an
            // offset may carry an instant before year 0000 or past the end of 9999. Seconds since 1970 as the
            // TypeScript SDK 4.159.0 and onlyworlds 0.120.0 give them for the same four texts.
            var times = new (string id, string text, long seconds)[]
            {
                ("E1", "9999-12-31T23:00:00-02:00", 253402304400L),
                ("E2", "0000-01-01T00:00:00Z", -62167219200L),
                ("R", "2026-11-12T10:00:00Z", 1794477600L),
                ("E3", "0000-01-01T00:00:00+01:00", -62167222800L),
                // The leap rule is taken on the year number as written, so 0000 is a leap year and its 29 February reads.
                ("L", "0000-02-29T00:00:00Z", -62162121600L),
            };
            foreach (var (id, text, seconds) in times)
                Assert.AreEqual((seconds + 62135596800L) * 1000000L, OWMessage.TimeKey(new JValue(text)), id + " " + text);

            JObject Message(string id, string text) => J("{" + Msg + "'id': '" + id + "', 'characters': [], 'created_at': '" + text + "'}");
            var given = times.Select(t => Message(t.id, t.text)).ToArray();
            var want = new[] { "E3", "E2", "L", "R", "E1" };
            CollectionAssert.AreEqual(want, IdList(OWMessage.UnreadFor(given, Ada, null, null)), "as given");
            CollectionAssert.AreEqual(want, IdList(OWMessage.UnreadFor(given.Reverse(), Ada, null, null)), "reversed");
        }

        [Test]
        public void AYearAtEitherEnd_ParsedWithDates_OrdersAsItsText()
        {
            // The second door: a host that parses the body with Newtonsoft's defaults hands in whatever the parse made
            // of each text, a Date token or the string left alone. These four order as the page says either way, but
            // not every instant survives that parse: year 0000 stays a string (read by the page's rule), and
            // 9999-12-31T23:00:00-02:00 arrives as a Date held at the end of 9999 in the host's local time (measured
            // 2026-11-13 on Mono, an hour east of Greenwich: 22:59:59.999999Z, not the page's 10000-01-01T01:00Z).
            // A host that needs the page's instants at the ends reads its JSON with dates off, as OWJson does.
            var texts = new (string id, string text)[]
            {
                ("E1", "9999-12-31T23:00:00-02:00"), ("E2", "0000-01-01T00:00:00Z"),
                ("R", "2026-11-12T10:00:00Z"), ("E3", "0000-01-01T00:00:00+01:00"),
            };
            var given = texts.Select(t => JObject.Parse("{\"type\": \"narrative\", \"supertype\": \"Message\", \"id\": \"" + t.id + "\", \"characters\": [], \"created_at\": \"" + t.text + "\"}")).ToArray();
            var made = string.Join(", ", given.Select(m => m["id"] + " " + m["created_at"].Type + " " + OWMessage.TimeKey(m["created_at"])));
            var want = new[] { "E3", "E2", "R", "E1" };
            CollectionAssert.AreEqual(want, IdList(OWMessage.UnreadFor(given, Ada, null, null)), "as given: " + made);
            CollectionAssert.AreEqual(want, IdList(OWMessage.UnreadFor(given.Reverse(), Ada, null, null)), "reversed: " + made);
        }
    }
}
