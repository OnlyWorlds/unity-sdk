using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// Which keys of an element body are the world's own fields, as schema-dist publishes the rule's cases
    /// (<c>codegen/schema-dist/fixtures/folder-reader/own-fields.cases.json</c>, held to the vendored <c>MANIFEST.json</c>):
    /// each case's body, read in its order through <see cref="OWElementTypes.IsOwnField"/>, gives exactly the case's
    /// <c>own_fields</c>. The lists the predicate reads are the vendored <c>server_fields.json</c>'s and
    /// <c>schema.json</c>'s, generated, never typed.
    /// </summary>
    public class OWOwnFieldsCasesTests
    {
        private const string CasesPath = "fixtures/folder-reader/own-fields.cases.json";
        private const string ServerFieldsPath = "server_fields.json";

        private const int CaseCount = 14;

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
                .Concat(OWElementTypes.ServerFields.Where(k => k != "doors"))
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
