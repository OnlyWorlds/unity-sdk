using System;
using System.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The request and response types whose fields Unity cannot save (nullable values, dictionaries, <c>JObject</c> and
    /// <c>JToken</c>) carry no <see cref="SerializableAttribute"/>. With it, Unity's serialization analyzer (6000.5 and
    /// later) warns on each such field, because it checks the fields of every <c>[Serializable]</c> type. The SDK reads and
    /// writes these types with Newtonsoft, which does not look at the attribute, so their JSON is the same either way.
    /// </summary>
    public class NotUnitySerializableTypesTests
    {
        private static readonly string[] Names =
        {
            "OWAccountWorldCreate", "OWWorldKeyRow", "OWMintedKey",
            "OWAiUse", "OWAiAskAnswer", "OWAiSortAnswer",
            "OWBacklinks", "OWBacklinkRow", "OWBacklinkCount",
            "OWFrontDoor",
            "OWJoinPreview", "OWJoined",
            "OWChange", "OWChangesPage",
            "OWProposal", "OWProposalAccepted", "OWReviewed", "OWProposalConflict",
            "OWWorldLinkCreate", "OWWorldLink", "OWWorldLinkCreated",
        };

        [Test]
        public void TheTypesUnityCannotSave_AreNotSerializable()
        {
            var runtime = typeof(OWClient).Assembly;
            var missing = Names.Where(n => runtime.GetType("OnlyWorlds.Sdk." + n) == null).ToList();
            Assert.IsEmpty(missing, "not found in the runtime assembly: " + string.Join(", ", missing));

            var marked = Names
                .Select(n => runtime.GetType("OnlyWorlds.Sdk." + n))
                .Where(t => t.IsSerializable || Attribute.IsDefined(t, typeof(SerializableAttribute), inherit: false))
                .Select(t => t.Name)
                .ToList();
            Assert.IsEmpty(marked, "carry [Serializable], which makes Unity's analyzer warn on their fields: " + string.Join(", ", marked));
        }
    }
}
