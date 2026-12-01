using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>
    /// The games' sign-in (<see cref="OWClient.SignInForGameAsync"/>) against a fake keel, the test playing the browser
    /// over real loopback sockets: the listener's contract (only the right request ends the wait, everything else a 404,
    /// completion exactly once), each way it ends, the read-only check and its one revoke, the run-in-background switch,
    /// and that no token, code or verifier reaches a message or a printed form. Nothing here reaches onlyworlds.com.
    /// </summary>
    public class OWGameSignInTests
    {
        private const string Base = "https://www.onlyworlds.com/api/v2";
        private const string Token = "ow_a_newtokenzzqx";

        private const string TokenBody =
            @"{""token"":""" + Token + @""",""token_id"":""t1"",""token_type"":""bearer"","
            + @"""expires_at"":""2026-12-30T20:50:00.123456+00:00"",""account"":{""id"":""u1"",""username"":""ann""},"
            + @"""scope"":""world:read""}";

        private const string NoScopeBody =
            @"{""token"":""" + Token + @""",""token_id"":""t1"",""token_type"":""bearer"","
            + @"""expires_at"":""2026-12-30T20:50:00+00:00"",""account"":{""id"":""u1"",""username"":""ann""}}";

        private const string NoScopeNoIdBody =
            @"{""token"":""" + Token + @""",""token_type"":""bearer"","
            + @"""expires_at"":""2026-12-30T20:50:00+00:00"",""account"":{""id"":""u1"",""username"":""ann""}}";

        private static readonly long End = new DateTimeOffset(2026, 12, 30, 20, 50, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        private const string NotFound =
            "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";

        private static string Page(string body)
            => "HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: "
               + Encoding.UTF8.GetByteCount(body) + "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\n"
               + "Connection: close\r\n\r\n" + body;

        private static readonly string Done = Page(OWSignIn.ReturnPageDone);
        private static readonly string CancelledPage = Page(OWSignIn.ReturnPageCancelled);

        private delegate Task<OWResponse> Answer(OWRequest request, CancellationToken ct);

        private static Answer Json(int status, string body, string retryAfter = null)
            => (r, ct) => Task.FromResult(new OWResponse
            {
                Status = status,
                Body = body,
                Headers = retryAfter == null
                    ? new Dictionary<string, string> { ["content-type"] = "application/json" }
                    : new Dictionary<string, string> { ["content-type"] = "application/json", ["retry-after"] = retryAfter },
            });

        private static Answer Held(TaskCompletionSource<OWResponse> gate)
            => (r, ct) =>
            {
                ct.Register(() => gate.TrySetCanceled());
                return gate.Task;
            };

        private static Answer Throws => (r, ct) => throw new System.Net.WebException("fetch failed: " + r.Url + " " + r.Body);

        /// <summary>keel, as far as the sign-in reaches it: the exchange and the token's revoke, every request recorded.</summary>
        private sealed class FakeKeel : IOWTransport
        {
            private readonly List<OWRequest> _calls = new List<OWRequest>();
            public Answer Exchange = Json(200, TokenBody);
            public Answer Revoke = Json(204, "");

            public List<OWRequest> Calls
            {
                get { lock (_calls) return _calls.ToList(); }
            }

            public int Exchanges => Calls.Count(c => c.Method == "POST" && c.Url == Base + "/auth/token");

            public Task<OWResponse> SendAsync(OWRequest request, CancellationToken ct = default)
            {
                lock (_calls) _calls.Add(request);
                var path = new Uri(request.Url).AbsolutePath;
                if (request.Method == "POST" && path == "/api/v2/auth/token") return Exchange(request, ct);
                if (request.Method == "DELETE" && path.StartsWith("/api/v2/account/tokens/", StringComparison.Ordinal))
                    return Revoke(request, ct);
                return Task.FromResult(new OWResponse { Status = 599, Body = "", Headers = new Dictionary<string, string>() });
            }
        }

        /// <summary>One sign-in in flight: its task, what the game was told, and what the test (the browser) read from the address.</summary>
        private sealed class Run
        {
            public Task<OWSignInResult> Task;
            public string Url;
            public int Port;
            public string State;
            public readonly List<string> Events = new List<string>();
            public readonly List<bool> RunInBackground = new List<bool>();
            public int BrowserFailed;
        }

        private FakeKeel _keel;
        private OWClient _client;

        [SetUp]
        public void SetUp()
        {
            _keel = new FakeKeel();
            _client = new OWClient(new OWClientConfig { Transport = _keel, BaseUrl = Base });
        }

        /// <summary>Options that open no browser and leave the Editor's own run-in-background switch alone.</summary>
        private static OWGameSignInOptions Options(Run run, Func<string, bool> open = null, bool listening = true)
        {
            var options = new OWGameSignInOptions
            {
                OpenUrl = url =>
                {
                    run.Events.Add("open");
                    run.Url = url;
                    return open?.Invoke(url) ?? true;
                },
                OnBrowserFailed = () => run.BrowserFailed++,
                GetRunInBackground = () => false,
                SetRunInBackground = v => { lock (run.RunInBackground) run.RunInBackground.Add(v); },
            };
            if (listening) options.OnListening = url => run.Events.Add("listening " + url);
            return options;
        }

        private Run Start(Func<Run, OWGameSignInOptions> configure = null, CancellationToken ct = default)
        {
            var run = new Run();
            var options = configure == null ? Options(run) : configure(run);
            run.Task = _client.SignInForGameAsync(options, ct);
            if (run.Url != null)
            {
                var redirect = OWSignIn.QueryValue(run.Url, "redirect_uri");
                run.Port = new Uri(redirect).Port;
                run.State = OWSignIn.QueryValue(run.Url, "state");
            }

            return run;
        }

        private static string Get(int port, string target, string host = null)
            => $"GET {target} HTTP/1.1\r\nHost: {host ?? "127.0.0.1:" + port}\r\n\r\n";

        private static string Return(Run run, string query = "code=c1")
            => Get(run.Port, $"{OWSignIn.GamesReturnPath}?{query}&state={run.State}");

        private static Socket Connect(int port)
        {
            var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            s.Connect(new IPEndPoint(IPAddress.Loopback, port));
            return s;
        }

        private static void Send(Socket s, string text) => s.Send(Encoding.ASCII.GetBytes(text));

        /// <summary>Everything the listener sends until it closes (or the wait runs out), as text.</summary>
        private static string ReadToClose(Socket s, int ms = 5000)
        {
            var got = new List<byte>();
            var buffer = new byte[4096];
            s.ReceiveTimeout = ms;
            try
            {
                while (true)
                {
                    var n = s.Receive(buffer);
                    if (n == 0) break;
                    got.AddRange(buffer.Take(n));
                }
            }
            catch (SocketException)
            {
                // Reset or the wait ran out: what came is the answer.
            }

            return Encoding.UTF8.GetString(got.ToArray());
        }

        private static string Browse(int port, string head)
        {
            using (var s = Connect(port))
            {
                Send(s, head);
                return ReadToClose(s);
            }
        }

        private static bool Refuses(int port)
        {
            try
            {
                using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
                {
                    var connecting = s.BeginConnect(new IPEndPoint(IPAddress.Loopback, port), null, null);
                    if (!connecting.AsyncWaitHandle.WaitOne(5000)) return true;
                    s.EndConnect(connecting);
                    return false;
                }
            }
            catch (SocketException)
            {
                return true;
            }
        }

        private static async Task<T> Within<T>(Task<T> task, int ms = 15000)
        {
            if (await Task.WhenAny(task, Task.Delay(ms)) != task) Assert.Fail("the sign-in did not end in time");
            return await task;
        }

        /// <summary>The sign-in's refusal, checked to carry no token, code or verifier in its words or printed form.</summary>
        private async Task<OWSignInError> Fails(Run run)
        {
            OWSignInError error = null;
            try
            {
                await Within(run.Task);
            }
            catch (OWSignInError e)
            {
                error = e;
            }

            Assert.IsNotNull(error, "the sign-in was refused");
            NoSecretIn(error.Message);
            NoSecretIn(error.ToString());
            if (error.Code != null) NoSecretIn(error.Code);
            Assert.IsNull(error.InnerException, "no cause attached");
            return error;
        }

        private void NoSecretIn(string text)
        {
            StringAssert.DoesNotContain(Token, text);
            StringAssert.DoesNotContain("zzqx", text, "not even the token's last four");
            foreach (var call in _keel.Calls.Where(c => c.Body != null))
            {
                var body = JObject.Parse(call.Body);
                foreach (var key in new[] { "code_verifier" })
                {
                    if (body[key] != null) StringAssert.DoesNotContain((string)body[key], text);
                }
            }
        }

        // == The address ==================================================================================

        [Test]
        public void TheGamesEntry_IsTheOneOnlyWorldsLists()
        {
            Assert.AreEqual("worlds-only-games", OWSignIn.GamesClientId);
            Assert.AreEqual("/signin/callback", OWSignIn.GamesReturnPath);
        }

        // The design's step 3: client_id, redirect_uri on 127.0.0.1 with the bound port, state, the S256 challenge, then
        // scope=world:read always, form-encoded as URLSearchParams writes them. Kills: [::1] or localhost sent, another
        // client id, the scope left out, the verifier in the URL.
        [Test]
        public async Task TheAddress_IsTheGamesEntryOn127001_ItsPort_AndAlwaysWorldRead()
        {
            var run = Start();
            Assert.IsNotNull(run.Url, "the browser was opened");
            var redirect = "http://127.0.0.1:" + run.Port + "/signin/callback";
            var verifier = "";
            Assert.That(run.Port, Is.InRange(1, 65535));
            Assert.AreEqual(43, run.State.Length);

            StringAssert.StartsWith("https://www.onlyworlds.com/signin/authorize?client_id=worlds-only-games&redirect_uri="
                + OWSignIn.FormEncode(redirect) + "&state=" + run.State + "&code_challenge=", run.Url);
            StringAssert.EndsWith("&code_challenge_method=S256&scope=world%3Aread", run.Url);

            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            await Within(run.Task);
            verifier = (string)JObject.Parse(_keel.Calls[0].Body)["code_verifier"];
            StringAssert.DoesNotContain(verifier, run.Url);
            Assert.AreEqual(OWSignIn.PkceChallenge(verifier), OWSignIn.QueryValue(run.Url, "code_challenge"));
        }

        [Test]
        public async Task TheAddressIsShown_BeforeTheBrowserOpens()
        {
            var run = Start();
            CollectionAssert.AreEqual(new[] { "listening " + run.Url, "open" }, run.Events);
            Browse(run.Port, Return(run));
            await Within(run.Task);
        }

        // == Success ========================================================================================

        // 4.2's base assertions. Kills: a sixth key or an Authorization on the exchange, a second exchange, the page's
        // headers drifting, the port left open, the name not read from the exchange's account.
        [Test]
        public async Task TheReturn_IsAnsweredTheDonePage_TradedOnceWithTheFiveKeys_AndTheTokenComesBack()
        {
            var run = Start();
            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            var result = await Within(run.Task);

            Assert.AreEqual(Token, result.Token);
            Assert.AreEqual("t1", result.TokenId);
            Assert.AreEqual("ann", result.Account.Username);
            Assert.AreEqual("u1", result.Account.Id);
            Assert.AreEqual("world:read", result.Scope);
            Assert.AreEqual(End, result.ExpiresAtUnix);

            Assert.AreEqual(1, _keel.Calls.Count);
            var exchange = _keel.Calls[0];
            Assert.AreEqual(Base + "/auth/token", exchange.Url);
            CollectionAssert.AreEqual(new[] { "Content-Type" }, exchange.Headers.Keys.ToArray());
            var body = JObject.Parse(exchange.Body);
            CollectionAssert.AreEquivalent(new[] { "grant_type", "code", "code_verifier", "client_id", "redirect_uri" },
                body.Properties().Select(p => p.Name).ToArray());
            Assert.AreEqual("authorization_code", (string)body["grant_type"]);
            Assert.AreEqual("c1", (string)body["code"]);
            Assert.AreEqual("worlds-only-games", (string)body["client_id"]);
            Assert.AreEqual("http://127.0.0.1:" + run.Port + "/signin/callback", (string)body["redirect_uri"]);
            Assert.IsNull(body["ai_uses"], "no AI uses: the games' entry answers them 422");

            Assert.IsTrue(Refuses(run.Port), "the port is closed after the sign-in");
        }

        // keel writes expires_at with Python's isoformat: microseconds when it has them, and an offset.
        [TestCase("2026-12-30T20:50:00+00:00")]
        [TestCase("2026-12-30T20:50:00.123456+00:00")]
        [TestCase("2026-12-30T21:50:00.123456+01:00")]
        [TestCase("2026-12-30T15:50:00-05:00")]
        public async Task ExpiresAt_IsReadAsServed_AndAsUnixSeconds_WhateverItsOffset(string served)
        {
            _keel.Exchange = Json(200, TokenBody.Replace("2026-12-30T20:50:00.123456+00:00", served));
            var run = Start();
            Browse(run.Port, Return(run));
            var result = await Within(run.Task);

            Assert.AreEqual(served, result.ExpiresAt);
            Assert.AreEqual(End, result.ExpiresAtUnix);
            var end = DateTimeOffset.FromUnixTimeSeconds(End);
            Assert.IsFalse(result.IsExpired(end.AddSeconds(-1)));
            Assert.IsTrue(result.IsExpired(end.AddSeconds(1)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("in thirty days")]
        public void NoEnd_OrOneThatIsNoDate_HasNoUnixTime_AndIsNeverExpired(string served)
        {
            var result = new OWSignInResult { ExpiresAt = served };
            Assert.IsNull(result.ExpiresAtUnix);
            Assert.IsFalse(result.IsExpired(DateTimeOffset.MaxValue));
        }

        [Test]
        public void TheEnd_IsExpiredFromItsOwnInstant()
        {
            var result = new OWSignInResult { ExpiresAt = "2026-12-30T21:50:00.5+01:00" };
            var end = new DateTimeOffset(2026, 12, 30, 20, 50, 0, 500, TimeSpan.Zero);
            Assert.IsFalse(result.IsExpired(end.AddMilliseconds(-1)));
            Assert.IsTrue(result.IsExpired(end));
        }

        [Test]
        public async Task TheResultPrinted_NamesThePersonAndTheEnd_NeverTheToken()
        {
            var run = Start();
            Browse(run.Port, Return(run));
            var result = await Within(run.Task);

            var printed = result.ToString();
            StringAssert.Contains("ann", printed);
            StringAssert.Contains("2026-12-30T20:50:00.123456+00:00", printed);
            NoSecretIn(printed);
        }

        // == Only the right request ends the wait ========================================================

        private static IEnumerable<TestCaseData> Wrong()
        {
            yield return new TestCaseData("host localhost", "GET {path}?code=c1&state={state} HTTP/1.1\r\nHost: localhost:{port}\r\n\r\n");
            yield return new TestCaseData("host [::1]", "GET {path}?code=c1&state={state} HTTP/1.1\r\nHost: [::1]:{port}\r\n\r\n");
            yield return new TestCaseData("no host", "GET {path}?code=c1&state={state} HTTP/1.1\r\n\r\n");
            yield return new TestCaseData("another path", "GET /signin/callbackx?code=c1&state={state} HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\n\r\n");
            yield return new TestCaseData("another state", "GET {path}?code=c1&state=forged HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\n\r\n");
            yield return new TestCaseData("no state", "GET {path}?code=c1 HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\n\r\n");
            yield return new TestCaseData("no code", "GET {path}?state={state} HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\n\r\n");
            yield return new TestCaseData("favicon", "GET /favicon.ico HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\n\r\n");
            yield return new TestCaseData("a POST", "POST {path}?code=c1&state={state} HTTP/1.1\r\nHost: 127.0.0.1:{port}\r\nContent-Length: 5\r\n\r\nhello");
            yield return new TestCaseData("no HTTP", "hello there\r\n\r\n");
        }

        // Each wrong request is answered the four-line 404 and closed, the wait goes on, and the right request after
        // it still signs in. Kills: a forged return ending a sign-in in flight, a 404 lost to a reset (a POST's body
        // left unread), any request but the right one reaching the exchange.
        [TestCaseSource(nameof(Wrong))]
        public async Task AWrongRequest_IsA404_AndTheRightOneAfterItStillSignsIn(string what, string head)
        {
            var run = Start();
            var sent = head.Replace("{path}", OWSignIn.GamesReturnPath).Replace("{state}", run.State)
                .Replace("{port}", run.Port.ToString());
            Assert.AreEqual(NotFound, Browse(run.Port, sent), what);
            Assert.IsFalse(run.Task.IsCompleted, $"{what}: the wait goes on");
            Assert.AreEqual(0, _keel.Exchanges, $"{what}: nothing sent");

            Assert.AreEqual(Done, Browse(run.Port, Return(run)), what);
            await Within(run.Task);
            Assert.AreEqual(1, _keel.Exchanges, what);
        }

        [Test]
        public async Task ARequestBeforeTheSignInHasBegun_IsA404()
        {
            string early = null;
            var run = Start(r =>
            {
                var options = Options(r);
                options.OnBound = port => early = Browse(port, Get(port, OWSignIn.GamesReturnPath + "?code=c1&state=x"));
                return options;
            });

            Assert.AreEqual(NotFound, early);
            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            await Within(run.Task);
        }

        // == Exactly once =================================================================================

        // A browser's retry of the same tab, arriving while the exchange is in flight: the same page, no second
        // exchange. keel treats a used code's replay as theft and revokes the first token.
        [Test]
        public async Task TwoRightRequests_AreOneExchange_BothGetTheDonePage_OneResult()
        {
            var gate = new TaskCompletionSource<OWResponse>();
            _keel.Exchange = Held(gate);
            var run = Start();

            using (var first = Connect(run.Port))
            using (var second = Connect(run.Port))
            {
                var head = Return(run);
                Send(second, head.Substring(0, head.Length - 1));
                Send(first, head);
                Assert.AreEqual(Done, ReadToClose(first));
                Send(second, head.Substring(head.Length - 1));
                Assert.AreEqual(Done, ReadToClose(second));
            }

            Assert.IsTrue(Refuses(run.Port), "a new connection after the claim is refused");
            gate.SetResult(new OWResponse { Status = 200, Body = TokenBody, Headers = new Dictionary<string, string>() });
            await Within(run.Task);
            Assert.AreEqual(1, _keel.Exchanges);
        }

        [Test]
        public async Task ACancelAndACodeTogether_TheFirstReadWins_OneOutcome()
        {
            var gate = new TaskCompletionSource<OWResponse>();
            _keel.Exchange = Held(gate);
            var run = Start();

            string cancelPage, codePage;
            using (var cancel = Connect(run.Port))
            using (var code = Connect(run.Port))
            {
                Send(cancel, Return(run, "error=access_denied"));
                Send(code, Return(run));
                cancelPage = ReadToClose(cancel);
                codePage = ReadToClose(code);
            }

            Assert.AreEqual(cancelPage, codePage, "the second gets the winner's page");
            gate.TrySetResult(new OWResponse { Status = 200, Body = TokenBody, Headers = new Dictionary<string, string>() });
            if (cancelPage == CancelledPage)
            {
                var e = await Fails(run);
                Assert.AreEqual(OWSignInReason.Cancelled, e.Reason);
                Assert.AreEqual(0, _keel.Exchanges, "no exchange when Cancel won");
            }
            else
            {
                Assert.AreEqual(Done, codePage);
                await Within(run.Task);
                Assert.AreEqual(1, _keel.Exchanges);
            }
        }

        [Test]
        public async Task AnIdleConnectionFirst_BlocksNothing_AndIsClosedAtTheEnd()
        {
            var run = Start();
            using (var idle = Connect(run.Port))
            {
                Assert.AreEqual(Done, Browse(run.Port, Return(run)));
                await Within(run.Task);
                Assert.AreEqual("", ReadToClose(idle, 3000), "closed with no answer");
            }
        }

        [Test]
        public async Task AHeadOver8KiB_IsDroppedWithNoAnswer_AndTheWaitGoesOn()
        {
            var run = Start();
            using (var big = Connect(run.Port))
            {
                Send(big, "GET /signin/callback?pad=" + new string('a', 9000));
                Assert.AreEqual("", ReadToClose(big));
            }

            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            await Within(run.Task);
        }

        [Test]
        public async Task AHeadThatStalls_IsDroppedAfterItsLimit_AndTheWaitGoesOn()
        {
            var run = Start(r =>
            {
                var options = Options(r);
                options.HeadTimeout = TimeSpan.FromMilliseconds(300);
                return options;
            });

            using (var slow = Connect(run.Port))
            {
                Send(slow, "GET /signin/callback?code=c1");
                Assert.AreEqual("", ReadToClose(slow, 5000));
            }

            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            await Within(run.Task);
        }

        [Test]
        public async Task SixteenConnectionsAtOnce_AreServed_TheSeventeenthWaitsItsTurn()
        {
            var run = Start();
            var idle = Enumerable.Range(0, 16).Select(_ => Connect(run.Port)).ToList();
            try
            {
                using (var waiting = Connect(run.Port))
                {
                    Send(waiting, Return(run));
                    await Task.Delay(500);
                    Assert.IsFalse(run.Task.IsCompleted, "the seventeenth is not read while sixteen are open");
                    idle[0].Close();
                    Assert.AreEqual(Done, ReadToClose(waiting));
                }

                await Within(run.Task);
            }
            finally
            {
                foreach (var s in idle) s.Dispose();
            }
        }

        // == How it ends ==================================================================================

        [Test]
        public async Task TheTimeout_IsTimedOut_TheIdlePeerAndThePortClosed()
        {
            var run = Start(r =>
            {
                var options = Options(r);
                options.Timeout = TimeSpan.FromSeconds(1);
                return options;
            });

            using (var idle = Connect(run.Port))
            {
                var e = await Fails(run);
                Assert.AreEqual(OWSignInReason.TimedOut, e.Reason);
                Assert.AreEqual("", ReadToClose(idle, 3000));
            }

            Assert.IsTrue(Refuses(run.Port));
            Assert.AreEqual(0, _keel.Calls.Count);
        }

        [Test]
        public async Task TheGamesCancel_IsStopped_Once_AndThePortClosed()
        {
            var cts = new CancellationTokenSource();
            var run = Start(ct: cts.Token);
            cts.Cancel();
            cts.Cancel();
            var e = await Fails(run);
            Assert.AreEqual(OWSignInReason.Stopped, e.Reason);
            Assert.IsTrue(Refuses(run.Port));
            Assert.AreEqual(0, _keel.Calls.Count);
        }

        [Test]
        public async Task ACancelAfterSuccess_ChangesNothing()
        {
            var cts = new CancellationTokenSource();
            var run = Start(ct: cts.Token);
            Browse(run.Port, Return(run));
            var result = await Within(run.Task);
            cts.Cancel();
            Assert.AreEqual(Token, result.Token);
            Assert.IsTrue(run.Task.IsCompleted && !run.Task.IsFaulted);
        }

        [Test]
        public async Task TheGamesCancelDuringTheExchange_IsStopped()
        {
            var gate = new TaskCompletionSource<OWResponse>();
            _keel.Exchange = Held(gate);
            var cts = new CancellationTokenSource();
            var run = Start(ct: cts.Token);
            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            cts.Cancel();
            var e = await Fails(run);
            Assert.AreEqual(OWSignInReason.Stopped, e.Reason);
            Assert.AreEqual(1, _keel.Exchanges);
        }

        private static OWResponse Answered(int status, string body)
            => new OWResponse { Status = status, Body = body, Headers = new Dictionary<string, string>() };

        /// <summary>The DELETEs the fake keel has seen, after waiting up to <paramref name="ms"/> for <paramref name="atLeast"/> of them.</summary>
        private async Task<List<OWRequest>> Revokes(int atLeast, int ms = 5000)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (_keel.Calls.Count(c => c.Method == "DELETE") < atLeast && clock.ElapsedMilliseconds < ms) await Task.Delay(20);
            return _keel.Calls.Where(c => c.Method == "DELETE").ToList();
        }

        // The claim clears the timer: keel's answer may come after the sign-in's timeout and is still the sign-in's.
        // Kills: a timeout that ends a claimed sign-in and drops the token keel minted.
        [Test]
        public async Task TheTimeoutLandingWhileTheExchangeIsInFlight_EndsNothing_TheLateAnswerSignsIn()
        {
            var gate = new TaskCompletionSource<OWResponse>();
            _keel.Exchange = Held(gate);
            var run = Start(r =>
            {
                var o = Options(r);
                o.Timeout = TimeSpan.FromSeconds(1);
                return o;
            });

            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            await Task.Delay(1600);
            Assert.IsFalse(run.Task.IsCompleted, "past the timeout, the claimed sign-in still waits for keel");

            gate.SetResult(Answered(200, TokenBody));
            var result = await Within(run.Task);
            Assert.AreEqual(Token, result.Token);
            CollectionAssert.IsEmpty(await Revokes(0, 300), "a token handed back is never revoked");
        }

        // A stop still ends the sign-in at once; the token keel mints afterwards is the game's to end, so the SDK sends
        // one revoke with it as its own Bearer and reads nothing back. Kills: a stop that waits for keel, a stop that
        // drops a minted token (one more "A game" row on the person's account page), a second revoke.
        [Test]
        public async Task AStopLandingWhileTheExchangeIsInFlight_IsStoppedAtOnce_AndTheLateTokenIsRevokedOnce()
        {
            var gate = new TaskCompletionSource<OWResponse>();
            _keel.Exchange = Held(gate);
            var cts = new CancellationTokenSource();
            var run = Start(ct: cts.Token);

            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            cts.Cancel();
            var e = await Fails(run);
            Assert.AreEqual(OWSignInReason.Stopped, e.Reason);
            Assert.IsFalse(gate.Task.IsCompleted, "stopped before keel answered");
            CollectionAssert.IsEmpty(_keel.Calls.Where(c => c.Method == "DELETE"));

            gate.TrySetResult(Answered(200, TokenBody));
            var revokes = await Revokes(1);
            Assert.AreEqual(1, revokes.Count, "one revoke for the late token");
            Assert.AreEqual(Base + "/account/tokens/t1", revokes[0].Url);
            CollectionAssert.AreEqual(new[] { "Authorization" }, revokes[0].Headers.Keys.ToArray());
            Assert.AreEqual("Bearer " + Token, revokes[0].Headers["Authorization"]);
            Assert.IsNull(revokes[0].Body);
            Assert.AreEqual(1, (await Revokes(2, 300)).Count, "never a second");
        }

        [TestCase(400, @"{""error"":{""code"":""invalid_grant""}}")]
        [TestCase(200, NoScopeNoIdBody)]
        public async Task AStopWhileTheExchangeIsInFlight_ALateAnswerWithNoTokenId_SendsNoRevoke(int status, string body)
        {
            var gate = new TaskCompletionSource<OWResponse>();
            _keel.Exchange = Held(gate);
            var cts = new CancellationTokenSource();
            var run = Start(ct: cts.Token);

            Browse(run.Port, Return(run));
            cts.Cancel();
            Assert.AreEqual(OWSignInReason.Stopped, (await Fails(run)).Reason);

            gate.TrySetResult(Answered(status, body));
            await Task.Delay(300);
            CollectionAssert.IsEmpty(await Revokes(1, 500));
        }

        [Test]
        public void AlreadyCancelled_IsStopped_NothingBoundOrOpened()
        {
            var run = new Run();
            var e = Assert.ThrowsAsync<OWSignInError>(() => _client.SignInForGameAsync(Options(run), new CancellationToken(true)));
            Assert.AreEqual(OWSignInReason.Stopped, e.Reason);
            CollectionAssert.IsEmpty(run.Events);
            CollectionAssert.IsEmpty(run.RunInBackground);
        }

        [Test]
        public void AWrongPortOrTimeout_IsRefused_NothingBoundOrOpened()
        {
            foreach (var bad in new Action<OWGameSignInOptions>[]
            {
                o => o.Port = -1, o => o.Port = 65536,
                o => o.Timeout = TimeSpan.Zero, o => o.Timeout = TimeSpan.FromMinutes(31),
            })
            {
                var run = new Run();
                var options = Options(run);
                bad(options);
                Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _client.SignInForGameAsync(options));
                CollectionAssert.IsEmpty(run.Events);
            }
        }

        [Test]
        public async Task KeelsCancel_IsCancelled_TheCancelledPage_NoExchange()
        {
            var run = Start();
            Assert.AreEqual(CancelledPage, Browse(run.Port, Return(run, "error=access_denied")));
            var e = await Fails(run);
            Assert.AreEqual(OWSignInReason.Cancelled, e.Reason);
            Assert.AreEqual(0, _keel.Calls.Count);
        }

        [Test]
        public async Task NoBrowser_WithTheAddressShown_KeepsListening_OnTheSamePortAndState()
        {
            var run = Start(r => Options(r, open: _ => false));
            Assert.AreEqual(1, run.BrowserFailed);
            Assert.IsFalse(run.Task.IsCompleted);

            Assert.AreEqual(Done, Browse(run.Port, Return(run)));
            var result = await Within(run.Task);
            Assert.AreEqual(Token, result.Token);
            Assert.AreEqual(1, run.BrowserFailed);
        }

        [Test]
        public async Task ALauncherThatThrows_IsABrowserThatDidNotOpen()
        {
            var run = Start(r => Options(r, open: _ => throw new InvalidOperationException("no shell")));
            Assert.AreEqual(1, run.BrowserFailed);
            Browse(run.Port, Return(run));
            await Within(run.Task);
        }

        [Test]
        public async Task NoBrowser_AndNoAddressShown_IsNoBrowser_AndThePortClosed()
        {
            var run = Start(r => Options(r, open: _ => false, listening: false));
            var e = await Fails(run);
            Assert.AreEqual(OWSignInReason.NoBrowser, e.Reason);
            Assert.AreEqual(0, run.BrowserFailed);
            Assert.IsTrue(Refuses(run.Port));
        }

        [Test]
        public void APortTaken_IsNoListener_AndNoBrowserOpens()
        {
            using (var holder = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                holder.ExclusiveAddressUse = true;
                holder.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                holder.Listen(1);
                var run = new Run();
                var options = Options(run);
                options.Port = ((IPEndPoint)holder.LocalEndPoint).Port;

                var e = Assert.ThrowsAsync<OWSignInError>(() => _client.SignInForGameAsync(options));
                Assert.AreEqual(OWSignInReason.NoListener, e.Reason);
                CollectionAssert.IsEmpty(run.Events);
            }
        }

        [TestCase(31)]
        [TestCase(0)]
        [TestCase(-1)]
        public void ARandomSourceThatFails_IsFailed_BeforeTheBrowser_NothingLeftBound(int length)
        {
            var run = new Run();
            var options = Options(run);
            var port = 0;
            options.OnBound = p => port = p;
            options.RandomBytes = n => length < 0 ? throw new InvalidOperationException("no entropy") : new byte[length];

            var e = Assert.ThrowsAsync<OWSignInError>(() => _client.SignInForGameAsync(options));
            Assert.AreEqual(OWSignInReason.Failed, e.Reason);
            StringAssert.Contains("could not make a secure sign-in", e.Message);
            CollectionAssert.IsEmpty(run.Events);
            if (port != 0) Assert.IsTrue(Refuses(port));
        }

        // == The exchange's refusals ======================================================================

        [Test]
        public async Task KeelsRefusals_InvalidGrant_RateLimited_Offline()
        {
            foreach (var (answer, reason) in new (Answer, string)[]
            {
                (Json(400, @"{""error"":{""code"":""invalid_grant"",""message"":""used""}}"), OWSignInReason.InvalidGrant),
                (Json(429, @"{""error"":{""code"":""rate_limited""}}", "120"), OWSignInReason.RateLimited),
                (Throws, OWSignInReason.Offline),
            })
            {
                SetUp();
                _keel.Exchange = answer;
                var run = Start();
                Browse(run.Port, Return(run));
                var e = await Fails(run);
                Assert.AreEqual(reason, e.Reason);
                if (reason == OWSignInReason.RateLimited) Assert.AreEqual(120, e.RetryAfter);
            }
        }

        // == Read-only, or refused ========================================================================

        [Test]
        public async Task AnAnswerThatIsNotReadOnly_IsRevokedOnce_WithTheTokenAsItsOwnBearer_AndRefused()
        {
            _keel.Exchange = Json(200, NoScopeBody);
            var run = Start();
            Browse(run.Port, Return(run));
            var e = await Fails(run);

            Assert.AreEqual(OWSignInReason.NotReadOnly, e.Reason);
            StringAssert.Contains("asked OnlyWorlds to end it", e.Message);
            var revoke = _keel.Calls.Single(c => c.Method == "DELETE");
            Assert.AreEqual(Base + "/account/tokens/t1", revoke.Url);
            CollectionAssert.AreEqual(new[] { "Authorization" }, revoke.Headers.Keys.ToArray());
            Assert.AreEqual("Bearer " + Token, revoke.Headers["Authorization"]);
            Assert.IsNull(revoke.Body);
            Assert.AreEqual(2, _keel.Calls.Count);
        }

        [Test]
        public async Task NotReadOnly_WithNoTokenId_SendsNoRevoke_AndSaysItCouldNotEndIt()
        {
            _keel.Exchange = Json(200, NoScopeNoIdBody);
            var run = Start();
            Browse(run.Port, Return(run));
            var e = await Fails(run);

            Assert.AreEqual(OWSignInReason.NotReadOnly, e.Reason);
            StringAssert.Contains("could not end it", e.Message);
            Assert.AreEqual(1, _keel.Calls.Count, "no revoke");
        }

        [Test]
        public async Task NotReadOnly_WithATokenIdThatIsNoPathSegment_SendsNoRevoke_AndSaysItCouldNotEndIt()
        {
            _keel.Exchange = Json(200, NoScopeBody.Replace(@"""token_id"":""t1""", @"""token_id"":""../t1"""));
            var run = Start();
            Browse(run.Port, Return(run));
            var e = await Fails(run);

            Assert.AreEqual(OWSignInReason.NotReadOnly, e.Reason);
            StringAssert.Contains("could not end it", e.Message);
            Assert.AreEqual(1, _keel.Calls.Count, "no revoke");
        }

        [TestCase("a 500")]
        [TestCase("a throw")]
        [TestCase("no answer")]
        public async Task NotReadOnly_WhateverTheRevokeDoes_IsNotReadOnlyOnce_WithinItsDeadline(string what)
        {
            var gate = new TaskCompletionSource<OWResponse>();
            _keel.Exchange = Json(200, NoScopeBody);
            _keel.Revoke = what == "a 500" ? Json(500, @"{""error"":{""message"":""" + Token + @"""}}")
                : what == "a throw" ? Throws
                : (r, ct) => gate.Task;
            var run = Start(r =>
            {
                var options = Options(r);
                options.RevokeDeadline = TimeSpan.FromMilliseconds(500);
                return options;
            });

            Browse(run.Port, Return(run));
            var e = await Fails(run);
            Assert.AreEqual(OWSignInReason.NotReadOnly, e.Reason, what);
            Assert.AreEqual(1, _keel.Calls.Count(c => c.Method == "DELETE"), what);
            gate.TrySetResult(new OWResponse { Status = 204 });
        }

        [Test]
        public async Task NotReadOnly_TheGamesCancelDuringTheRevoke_StillNotReadOnly()
        {
            var gate = new TaskCompletionSource<OWResponse>();
            var cts = new CancellationTokenSource();
            _keel.Exchange = Json(200, NoScopeBody);
            _keel.Revoke = (r, ct) =>
            {
                cts.Cancel();
                return gate.Task;
            };

            var run = Start(ct: cts.Token);
            Browse(run.Port, Return(run));
            var e = await Fails(run);
            Assert.AreEqual(OWSignInReason.NotReadOnly, e.Reason);
            gate.TrySetResult(new OWResponse { Status = 204 });
        }

        // == Run in background ============================================================================

        // The exchange goes through the main thread, which a player with Run In Background off does not run while the
        // person is in the browser; keel's code lives 60 seconds.
        [Test]
        public async Task RunInBackground_IsOnWhileItWaits_AndTheGamesOwnComesBackAtEveryEnd()
        {
            var success = Start();
            CollectionAssert.AreEqual(new[] { true }, success.RunInBackground, "on before the browser opens");
            Browse(success.Port, Return(success));
            await Within(success.Task);
            CollectionAssert.AreEqual(new[] { true, false }, success.RunInBackground, "success");

            var cancelled = Start();
            Browse(cancelled.Port, Return(cancelled, "error=access_denied"));
            await Fails(cancelled);
            CollectionAssert.AreEqual(new[] { true, false }, cancelled.RunInBackground, "cancelled");

            var timedOut = Start(r =>
            {
                var o = Options(r);
                o.Timeout = TimeSpan.FromSeconds(1);
                return o;
            });
            await Fails(timedOut);
            CollectionAssert.AreEqual(new[] { true, false }, timedOut.RunInBackground, "timed out");

            var cts = new CancellationTokenSource();
            var stopped = Start(ct: cts.Token);
            cts.Cancel();
            await Fails(stopped);
            CollectionAssert.AreEqual(new[] { true, false }, stopped.RunInBackground, "stopped");

            var noBrowser = Start(r => Options(r, open: _ => false, listening: false));
            await Fails(noBrowser);
            CollectionAssert.AreEqual(new[] { true, false }, noBrowser.RunInBackground, "no browser");

            _keel.Exchange = Json(400, @"{""error"":{""code"":""invalid_grant""}}");
            var refused = Start();
            Browse(refused.Port, Return(refused));
            await Fails(refused);
            CollectionAssert.AreEqual(new[] { true, false }, refused.RunInBackground, "refused");
        }

        [Test]
        public async Task RunInBackground_AlreadyOn_IsLeftAlone()
        {
            var run = Start(r =>
            {
                var o = Options(r);
                o.GetRunInBackground = () => true;
                return o;
            });

            Browse(run.Port, Return(run));
            await Within(run.Task);
            CollectionAssert.IsEmpty(run.RunInBackground);
        }
    }

    /// <summary><see cref="OWApiError.NeedsSignIn"/>: a signed-in token is over, and only then.</summary>
    public class OWNeedsSignInTests
    {
        [TestCase(401, "key_revoked", ExpectedResult = true)]
        [TestCase(401, "invalid_credentials", ExpectedResult = true)]
        [TestCase(401, "world_gone", ExpectedResult = false)]
        [TestCase(403, "key_revoked", ExpectedResult = false)]
        [TestCase(403, "permission_error", ExpectedResult = false)]
        [TestCase(401, null, ExpectedResult = false)]
        public bool NeedsSignIn_Is401KeyRevokedOrInvalidCredentials(int status, string code)
            => new OWApiError((HttpStatusCode)status, "m", code: code).NeedsSignIn;
    }
}
