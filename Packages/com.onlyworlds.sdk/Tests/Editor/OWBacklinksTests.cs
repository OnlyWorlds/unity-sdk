using System;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// <see cref="OWClient.BacklinksAsync"/>: one page of GET /{type}/{id}/backlinks, what links to an element. Its query,
    /// its path and the page it reads. The world reads of an account token and of no key are
    /// <see cref="OWWorldReadTests"/>'; the keys held to keel's document are <see cref="OWWireContractTests"/>'. Mirrors the
    /// TypeScript SDK's <c>backlinks</c> (4.235.0).
    /// </summary>
    public class OWBacklinksTests
    {
        private const string Api = "https://example.test/api/v2";

        private static OWClient Client(FakeTransport t, int pageSize = 0)
            => new OWClient(new OWClientConfig { ApiKey = "ow_r_test", Transport = t, BaseUrl = Api, PageSize = pageSize });

        [Test]
        public async Task Bare_SendsTheClientsPageSize_AndNothingElse()
        {
            var t = new FakeTransport { ResponseBody = @"{""data"":[],""has_more"":false,""next_cursor"":null}" };
            await Client(t, pageSize: 50).BacklinksAsync("location", "l1");

            Assert.AreEqual("GET", t.Last.Method);
            Assert.AreEqual(Api + "/location/l1/backlinks?limit=50", t.Last.Url);
            Assert.AreEqual("ow_r_test", t.Last.Headers["API-Key"]);
        }

        [Test]
        public async Task EveryOption_GoesInTheTypeScriptSDKsOrder_FieldsJoinedByCommas()
        {
            var t = new FakeTransport { ResponseBody = @"{""data"":[],""has_more"":false}" };
            await Client(t).BacklinksAsync("location", "l1", new OWBacklinksQuery
            {
                ViewAs = "public", Cursor = "c 2", Limit = 7, Fields = new[] { "name", "birthplace" }, Field = "location",
                SourceType = "character",
            });

            Assert.AreEqual(Api + "/location/l1/backlinks?source_type=character&field=location&fields=name%2Cbirthplace"
                + "&limit=7&cursor=c%202&as=public", t.Last.Url);
        }

        [Test]
        public void TheTypeAndTheId_AreEachOnePathSegment_NothingSent()
        {
            var t = new FakeTransport();
            Assert.ThrowsAsync<ArgumentException>(() => Client(t).BacklinksAsync("location", "a/b"));
            Assert.ThrowsAsync<ArgumentException>(() => Client(t).BacklinksAsync("", "l1"));
            Assert.IsEmpty(t.Calls);
        }

        [Test]
        public async Task TheFirstPage_ReadsItsRows_TheirMarks_TheCountsAndTheTotal()
        {
            var t = new FakeTransport
            {
                ResponseBody = @"{""data"":[{""id"":""c1"",""type"":""character"",""name"":""Mira"",""supertype"":""ferrywoman"","
                    + @"""subtype"":"""",""via"":[""location"",""birthplace""],""known_of"":true,""x_record"":""ledger"","
                    + @"""birthplace"":""l1""},{""id"":""p1"",""type"":""pin"",""name"":""Ostvik"",""supertype"":"""","
                    + @"""subtype"":"""",""via"":[""element""],""hidden"":true}],""has_more"":true,""next_cursor"":""n1"","
                    + @"""counts"":{""character"":{""elements"":1,""fields"":{""location"":1,""birthplace"":1}},"
                    + @"""pin"":{""elements"":1,""fields"":{""element"":1}},""event"":{""elements"":0,""fields"":{}}},""total"":2}",
            };
            var page = await Client(t).BacklinksAsync("location", "l1");

            Assert.AreEqual(2, page.Data.Count);
            var mira = page.Data[0];
            Assert.AreEqual(("c1", "character", "Mira", "ferrywoman", ""), (mira.Id, mira.Type, mira.Name, mira.Supertype, mira.Subtype));
            CollectionAssert.AreEqual(new[] { "location", "birthplace" }, mira.Via);
            Assert.AreEqual(true, mira.KnownOf);
            Assert.IsNull(mira.Hidden, "a row that does not say");
            Assert.AreEqual("ledger", (string)mira.Extra["x_record"], "a mark the row carries is kept");
            Assert.AreEqual("l1", (string)mira.Extra["birthplace"], "a key asked for with fields is kept");
            Assert.AreEqual(true, page.Data[1].Hidden);
            CollectionAssert.AreEqual(new[] { "element" }, page.Data[1].Via);

            Assert.IsTrue(page.HasMore);
            Assert.AreEqual("n1", page.NextCursor);
            Assert.AreEqual(2, page.Total);
            CollectionAssert.AreEquivalent(new[] { "character", "pin", "event" }, page.Counts.Keys);
            Assert.AreEqual(1, page.Counts["character"].Elements);
            Assert.AreEqual(1, page.Counts["character"].Fields["birthplace"]);
            Assert.AreEqual(0, page.Counts["event"].Elements, "zeros included");
        }

        [Test]
        public async Task ALaterPage_HasNoCountsAndNoTotal()
        {
            var t = new FakeTransport { ResponseBody = @"{""data"":[],""has_more"":false,""next_cursor"":null}" };
            var page = await Client(t).BacklinksAsync("location", "l1", new OWBacklinksQuery { Cursor = "n1" });

            Assert.IsNull(page.Counts);
            Assert.IsNull(page.Total);
            Assert.IsNull(page.NextCursor);
            Assert.IsFalse(page.HasMore);
            Assert.IsEmpty(page.Data);
        }
    }
}
