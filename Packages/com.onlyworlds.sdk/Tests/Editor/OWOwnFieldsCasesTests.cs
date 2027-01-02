using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// Which keys of an element body are the world's own fields, as schema-dist publishes the rule's cases
    /// (<c>codegen/schema-dist/fixtures/folder-reader/own-fields.cases.json</c>, held to the vendored <c>MANIFEST.json</c>):
    /// each case's body, read in its order through <see cref="OWElementTypes.IsOwnField"/>, gives exactly the case's
    /// <c>own_fields</c>. The lists the predicate reads are the vendored <c>server_fields.json</c>'s and
    /// <c>schema.json</c>'s, generated, never typed. Beside them, the folder reader's other cases,
    /// <c>null-extension-key.cases.json</c>: an extension key that holds null reads as the key left out.
    /// </summary>
    public class OWOwnFieldsCasesTests
    {
        private const string CasesPath = "fixtures/folder-reader/own-fields.cases.json";
        private const string ServerFieldsPath = "server_fields.json";

        private const int CaseCount = 16;
        private const string NullCasesPath = "fixtures/folder-reader/null-extension-key.cases.json";

        private static string Dist(string relative)
        {
            var path = TestPackage.DistFile(relative);
            if (path == null) Assert.Ignore("No vendored schema-dist beside the package (an installed copy).");
            return path;
        }

        private static JObject Read(string relative) => OWJson.ParseObject(File.ReadAllText(Dist(relative)));

        private static string[] Names(JToken list) =>
            list.Select(e => e.Type == JTokenType.Object ? (string)e["name"] : (string)e).ToArray();

        [Test]
        public void TheCasesAndTheList_AreTheDists()
        {
            foreach (var relative in new[] { CasesPath, ServerFieldsPath })
            {
                var want = TestPackage.DistSha256(relative);
                Assert.IsNotNull(want, $"MANIFEST.json records {relative}");
                Assert.AreEqual(want, TestPackage.Sha256Of(Dist(relative)),
                    $"the vendored {relative} is not the dist's bytes: re-vendor it");
            }
            Assert.AreEqual(1, (int)Read(CasesPath)["version"], "the cases' version");
            Assert.AreEqual(1, (int)Read(ServerFieldsPath)["version"], "server_fields.json's version");
        }

        [Test]
        public void TheGeneratedLists_AreServerFieldsJsonsAndSchemaJsons_InTheirOrder()
        {
            var file = Read(ServerFieldsPath);
            CollectionAssert.AreEqual(Names(file["server_fields"]), OWElementTypes.ServerFields, "server_fields");
            CollectionAssert.AreEqual(Names(file["marks"]), OWElementTypes.Marks, "marks");
            CollectionAssert.AreEqual(Names(file["extension_prefixes"]), OWElementTypes.ExtensionPrefixes, "extension_prefixes");
            CollectionAssert.AreEqual(Names(Read("schema.json")["base"]), OWElementTypes.SchemaBaseFieldNames, "schema.json's base");
        }

        [Test]
        public void BaseFieldNames_StaysTheBaseFieldsAndEightOfTheServersKeys()
        {
            var want = OWElementTypes.SchemaBaseFieldNames
                .Concat(OWElementTypes.ServerFields.Where(k => k != "doors" && k != "came_in"))
                .ToArray();
            CollectionAssert.AreEqual(want, OWElementTypes.BaseFieldNames);
        }

        [Test]
        public void EveryCase_GivesItsOwnFields_InTheBodysOrder()
        {
            var cases = Read(CasesPath)["cases"].Cast<JObject>().ToList();
            Assert.AreEqual(CaseCount, cases.Count, "the cases' count");
            var off = new List<string>();
            var number = 0;
            foreach (var c in cases)
            {
                number++;
                var type = (string)c["type"];
                var body = (JObject)c["body"];
                var got = body.Properties().Select(p => p.Name).Where(k => OWElementTypes.IsOwnField(type, k)).ToArray();
                var want = c["own_fields"].Select(t => (string)t).ToArray();
                if (!got.SequenceEqual(want, StringComparer.Ordinal))
                    off.Add($"case {number} ({(string)c["name"]}): got [{string.Join(", ", got)}], want [{string.Join(", ", want)}]");
            }
            Assert.IsEmpty(off, string.Join("\n", off));
        }

        // -- An extension key that holds null (rulings.yaml extension-null-is-unset) ---------------------

        /// <summary>
        /// What a caller sees of an element's extension keys: <see cref="OWElement.Extensions"/>, by key, each with its
        /// raw JSON, on the body read as its typed model.
        /// </summary>
        private static SortedDictionary<string, string> ExtensionView(JObject body, string type)
        {
            var model = OWElementTypes.TypeFor(type);
            Assert.IsNotNull(model, $"a model for '{type}'");
            var element = (OWElement)JsonConvert.DeserializeObject(OWJson.Write(body), model, OWJson.Settings);
            var view = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var field in element.Extensions) view[field.Key] = field.RawJson;
            return view;
        }

        private static string Shown(SortedDictionary<string, string> view)
            => "{" + string.Join(", ", view.Select(p => $"{p.Key}: {p.Value ?? "(none)"}")) + "}";

        private static bool IsExtensionKey(string key)
            => OWElementTypes.ExtensionPrefixes.Any(prefix => key.StartsWith(prefix, StringComparison.Ordinal));

        [Test]
        public void NullExtensionKeyCases_AreTheDists()
        {
            var cases = Read(NullCasesPath);
            Assert.AreEqual(1, (int)cases["version"], "the cases' version");
            var root = Path.GetDirectoryName(Dist(NullCasesPath));
            var files = new List<string> { NullCasesPath };
            foreach (var row in cases["folders"])
                foreach (var side in new[] { "a", "b" })
                    files.AddRange(Directory.GetFiles(Path.Combine(root, (string)row[side]), "*.json", SearchOption.AllDirectories)
                        .Select(f => "fixtures/folder-reader/" + f.Substring(root.Length + 1).Replace('\\', '/')));
            Assert.AreEqual(5, files.Count, "the cases and the four files of their two folders");
            foreach (var relative in files)
            {
                var want = TestPackage.DistSha256(relative);
                Assert.IsNotNull(want, $"MANIFEST.json records {relative}");
                Assert.AreEqual(want, TestPackage.Sha256Of(Dist(relative)),
                    $"the vendored {relative} is not the dist's bytes: re-vendor it");
            }
        }

        [Test]
        public void NullExtensionKeyCases_ANullKeyReadsAsTheKeyLeftOut_AndAWriteKeepsIt()
        {
            var cases = Read(NullCasesPath);
            var root = Path.GetDirectoryName(Dist(NullCasesPath));
            var off = new List<string>();
            var rows = 0;

            foreach (var row in cases["folders"].Cast<JObject>())
            {
                rows++;
                var a = OWFolderReader.Read(Path.Combine(root, (string)row["a"]));
                var b = OWFolderReader.Read(Path.Combine(root, (string)row["b"]));
                var seen = new List<string>();
                var same = a.Elements.Count == b.Elements.Count;
                foreach (var ea in a.Elements)
                {
                    var eb = b.Elements.Where(e => e.Id == ea.Id && e.Type == ea.Type).ToList();
                    if (eb.Count != 1) { same = false; seen.Add($"{ea.Id}: not in b"); continue; }
                    var va = ExtensionView(ea.Body, ea.Type);
                    var vb = ExtensionView(eb[0].Body, eb[0].Type);
                    if (!va.SequenceEqual(vb)) same = false;
                    seen.Add($"{ea.Id} reads {Shown(va)} and {Shown(vb)}");
                }
                if (same != (bool)row["equal"])
                    off.Add($"folders: {(string)row["name"]}: want equal {(bool)row["equal"]}; {string.Join("; ", seen)}");

                // The reader keeps each body as its file holds it, and a write of the typed element sends each null back
                // as read: the ruling lets a writer keep it, and this package keeps a body byte for byte.
                foreach (var element in a.Elements.Concat(b.Elements))
                {
                    Assert.IsTrue(JToken.DeepEquals(OWJson.ParseObject(File.ReadAllText(element.Path)), element.Body),
                        $"the reader keeps {element.Path} as written");
                    var typed = (OWElement)JsonConvert.DeserializeObject(
                        OWJson.Write(element.Body), OWElementTypes.TypeFor(element.Type), OWJson.Settings);
                    var written = OWJson.ParseObject(OWJson.Serialize(typed));
                    foreach (var p in element.Body.Properties().Where(p => p.Value.Type == JTokenType.Null && IsExtensionKey(p.Name)))
                        Assert.IsTrue(written.TryGetValue(p.Name, out var v) && v.Type == JTokenType.Null,
                            $"a write of {element.Id} keeps {p.Name}: null as read");
                }
            }

            foreach (var row in cases["bodies"].Cast<JObject>())
            {
                rows++;
                var a = (JObject)row["a"];
                var b = (JObject)row["b"];
                var va = ExtensionView(a, (string)a["type"]);
                var vb = ExtensionView(b, (string)b["type"]);
                if (va.SequenceEqual(vb) != (bool)row["equal"])
                    off.Add($"bodies: {(string)row["name"]}: reads {Shown(va)} and {Shown(vb)}, want equal {(bool)row["equal"]}");
            }

            Assert.AreEqual(5, rows, "one pair of folders and four pairs of bodies");
            Assert.IsEmpty(off, string.Join("\n", off));
        }

        [Test]
        public void AnUnknownSlug_HasOnlyItsPrefixedKeys()
        {
            var keys = new[] { "id", "name", "x_crew" };
            CollectionAssert.AreEqual(new[] { "x_crew" }, keys.Where(k => OWElementTypes.IsOwnField("starship", k)).ToArray(),
                "a type the schema does not know has only its prefixed keys, as the TypeScript SDK's isOwnField");
            Assert.IsFalse(OWElementTypes.IsOwnField(null, "name"), "no slug");
            Assert.IsFalse(OWElementTypes.IsOwnField("Character", "physicality"), "the slug as written");
            Assert.IsTrue(OWElementTypes.IsOwnField("character", "physicality"));
            Assert.IsFalse(OWElementTypes.IsOwnField("character", null));
            Assert.IsFalse(OWElementTypes.IsOwnField("character", ""));
        }
    }
}
