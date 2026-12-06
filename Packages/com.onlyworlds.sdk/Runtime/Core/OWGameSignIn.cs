// Sign in with OnlyWorlds for a desktop game (OWClient.SignInForGameAsync): the games' one entry, a listener on
// 127.0.0.1 for the browser's return, and the exchange, completed exactly once.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// <see cref="OWClient.SignInForGameAsync"/>'s options: where to listen, how long to wait, and what the game shows
    /// while it waits. Every member has a default; most games set only <see cref="OnListening"/>.
    /// </summary>
    public sealed class OWGameSignInOptions
    {
        /// <summary>The port on 127.0.0.1; 0 (the default) lets the system pick a free one.</summary>
        public int Port;

        /// <summary>How long to wait for the person to finish on onlyworlds.com: 1 second to 30 minutes, 5 minutes by default.</summary>
        public TimeSpan Timeout = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Called with the address on onlyworlds.com before the browser opens, so the game can show it as a fallback
        /// ("If no browser opened, open this address"). Opening it by hand is the same sign-in.
        /// </summary>
        public Action<string> OnListening;

        /// <summary>
        /// Called once when <see cref="OpenUrl"/> reports that no browser opened, while the sign-in keeps waiting on the
        /// same address: make the address from <see cref="OnListening"/> prominent. Without <see cref="OnListening"/>
        /// the sign-in ends <see cref="OWSignInReason.NoBrowser"/> instead.
        /// </summary>
        public Action OnBrowserFailed;

        /// <summary>
        /// Opens the address in the person's browser and says whether it did (false, or a throw, is a failure). Null:
        /// <c>Application.OpenURL</c>, which reports nothing, so with it <see cref="OnBrowserFailed"/> and
        /// <see cref="OWSignInReason.NoBrowser"/> never happen and the address shown through <see cref="OnListening"/> is
        /// the only fallback.
        /// </summary>
        public Func<string, bool> OpenUrl;

        // For the package's tests: a random source, a look between bind and the sign-in's start, shorter limits, and
        // the run-in-background switch without touching the Editor's own.
        internal Func<int, byte[]> RandomBytes;
        internal Action<int> OnBound;
        internal TimeSpan HeadTimeout = TimeSpan.FromSeconds(10);
        internal TimeSpan RevokeDeadline = TimeSpan.FromSeconds(10);
        internal Func<bool> GetRunInBackground;
        internal Action<bool> SetRunInBackground;
    }

    /// <summary>The games' sign-in, whole: the steps of <see cref="OWClient.SignInForGameAsync"/>.</summary>
    internal static class OWGameSignIn
    {
        private static readonly TimeSpan MinTimeout = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan MaxTimeout = TimeSpan.FromMinutes(30);

        internal static async Task<OWSignInResult> RunAsync(OWClient client, OWGameSignInOptions options, CancellationToken ct)
        {
            options = options ?? new OWGameSignInOptions();
            if (options.Port < IPEndPoint.MinPort || options.Port > IPEndPoint.MaxPort)
                throw new ArgumentOutOfRangeException(nameof(options), "SignInForGameAsync: Port is 0 to 65535 (0: the system picks). Nothing was bound.");
            if (options.Timeout < MinTimeout || options.Timeout > MaxTimeout)
                throw new ArgumentOutOfRangeException(nameof(options), "SignInForGameAsync: Timeout is 1 second to 30 minutes. Nothing was bound.");

            // 1. Refuse early: nothing bound, opened or sent.
            if (ct.IsCancellationRequested) throw Stopped();
#if (UNITY_WEBGL || UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            throw new OWSignInError(OWSignInReason.NoListener,
                "Sign in with OnlyWorlds for games needs a desktop player: this platform cannot listen for the browser's "
                + "return. Nothing was opened.");
#else
            // 2. Bind 127.0.0.1.
            var listener = new OWLoopbackListener(OWSignIn.GamesReturnPath, options.HeadTimeout);
            if (!listener.TryBind(options.Port))
            {
                throw new OWSignInError(OWSignInReason.NoListener,
                    options.Port == 0
                        ? "The game could not listen on 127.0.0.1 for the sign-in's return. Nothing was opened."
                        : $"The game could not listen on 127.0.0.1:{options.Port}: the port is taken. Nothing was opened.");
            }

            var restore = (Action)null;
            try
            {
                options.OnBound?.Invoke(listener.Port);

                // 3. Begin: the games' entry, read-only always.
                var state = OWSignIn.RandomToken(32, options.RandomBytes);
                var verifier = OWSignIn.RandomToken(32, options.RandomBytes);
                if (state == null || verifier == null)
                    throw new OWSignInError(OWSignInReason.Failed, "The game could not make a secure sign-in: no browser was opened.");

                var begun = client.Begin(OWSignIn.GamesClientId,
                    "http://127.0.0.1:" + listener.Port.ToString(CultureInfo.InvariantCulture) + OWSignIn.GamesReturnPath,
                    OWSignIn.ReadScope, state, verifier);
                begun.RequireReadOnly = true;
                begun.RevokeDeadline = options.RevokeDeadline;

                // 4. Expect its state: before this, every request is a 404.
                listener.Expect(begun.State);

                // The exchange reaches the main thread through the transport; a player that does not run in the
                // background would hold it there while the person is in the browser.
                restore = RunInBackground(options);

                // 5. Show the address, then open the browser.
                options.OnListening?.Invoke(begun.Url);
                bool opened;
                try
                {
                    opened = (options.OpenUrl ?? DefaultOpenUrl)(begun.Url);
                }
                catch (Exception)
                {
                    opened = false;
                }

                if (!opened)
                {
                    if (options.OnListening == null)
                    {
                        throw new OWSignInError(OWSignInReason.NoBrowser,
                            "No browser could be opened for the sign-in, and the game shows no address to open by hand.");
                    }

                    options.OnBrowserFailed?.Invoke();
                }

                // 6. Wait for the right request, the timeout or the game's stop.
                var url = await listener.WaitAsync(options.Timeout, ct).ConfigureAwait(OWAwait.OnCaller);

                // 7, 8. Claimed: complete at once (the server's code lives 60 s), exactly once. The claim has cleared the
                // timer. A stop does not cancel the exchange: the server may be minting a token when the stop lands, and that
                // token must be ended, not dropped. The stop still ends the sign-in at once.
                async Task<OWSignInResult> Complete() =>
                    await client.CompleteSignInAsync(begun, url, CancellationToken.None).ConfigureAwait(OWAwait.OnCaller);

                var exchange = Complete();
                var stop = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                using (ct.Register(() => stop.TrySetResult(true)))
                {
                    if (await Task.WhenAny(exchange, stop.Task).ConfigureAwait(OWAwait.OnCaller) == exchange)
                        return await exchange.ConfigureAwait(OWAwait.OnCaller);
                }

                client.RevokeLateAnswer(exchange, begun.RevokeDeadline);
                throw begun.Refused ?? Stopped();
            }
            finally
            {
                listener.Close();
                restore?.Invoke();
            }
#endif
        }

        private static OWSignInError Stopped() => new OWSignInError(OWSignInReason.Stopped, "The game stopped the sign-in: nothing was shared.");

        private static bool DefaultOpenUrl(string url)
        {
            UnityEngine.Application.OpenURL(url);
            return true;
        }

        /// <summary>Turns run-in-background on when it is off, and answers how to put the game's own value back (null: nothing changed).</summary>
        private static Action RunInBackground(OWGameSignInOptions options)
        {
            var get = options.GetRunInBackground ?? (() => UnityEngine.Application.runInBackground);
            var set = options.SetRunInBackground ?? SetOnMainThread;
            try
            {
                if (get()) return null;
                set(true);
                return () =>
                {
                    try
                    {
                        set(false);
                    }
                    catch (Exception)
                    {
                        // The game's value could not be put back: the switch stays on, which costs nothing but battery.
                    }
                };
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void SetOnMainThread(bool value)
        {
            if (OWMainThread.IsMainThread) UnityEngine.Application.runInBackground = value;
            else OWMainThread.TryRun(() => UnityEngine.Application.runInBackground = value);
        }
    }

    /// <summary>
    /// The listener the browser's return reaches: 127.0.0.1 only, one background thread serving every open connection
    /// at once (at most <see cref="MaxPeers"/>) through <c>Socket.Select</c>. Only the right request (GET, the return
    /// path exactly, <c>Host: 127.0.0.1:&lt;port&gt;</c>, this sign-in's state, and a code or an error) claims the
    /// sign-in, once; every other request is a 404 and the wait goes on. Never logs; holds the request only to read it.
    /// </summary>
    internal sealed class OWLoopbackListener
    {
        internal const int MaxPeers = 16;
        internal const int MaxHeadBytes = 8192;
        private const int DrainBytes = 65536;
        private static readonly TimeSpan DrainTime = TimeSpan.FromSeconds(1);

        // waiting (bound, no state yet) -> expecting -> claimed | ended
        private const int Waiting = 0, Expecting = 1, Claimed = 2, Ended = 3;

        private static readonly List<OWLoopbackListener> Live = new List<OWLoopbackListener>();
        private static bool _unloadHooked;

        private readonly string _path;
        private readonly TimeSpan _headTimeout;
        private readonly List<Peer> _peers = new List<Peer>();
        private readonly TaskCompletionSource<string> _result =
            new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim _listenerClosed = new ManualResetEventSlim(false);

        private Socket _socket;
        private Thread _thread;
        private volatile string _state;
        private int _phase = Waiting;
        private volatile bool _closing;
        private byte[] _page;

        internal OWLoopbackListener(string path, TimeSpan headTimeout)
        {
            _path = path;
            _headTimeout = headTimeout;
        }

        internal int Port { get; private set; }

        internal bool TryBind(int port)
        {
            Socket socket = null;
            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    // Windows lets a second socket share a port unless the first claims it alone.
                    socket.ExclusiveAddressUse = true;
                }
                catch (Exception)
                {
                    // Not every platform has the option; the bind below still refuses a taken port there.
                }

                socket.Bind(new IPEndPoint(IPAddress.Loopback, port));
                socket.Listen(MaxPeers);
            }
            catch (Exception)
            {
                socket?.Close();
                return false;
            }

            _socket = socket;
            Port = ((IPEndPoint)socket.LocalEndPoint).Port;
            _thread = new Thread(Loop) { IsBackground = true, Name = "OnlyWorlds sign-in listener" };
            _thread.Start();
            Track(this);
            return true;
        }

        internal void Expect(string state)
        {
            _state = state;
            Interlocked.CompareExchange(ref _phase, Expecting, Waiting);
        }

        /// <summary>The address the right request reached, or <see cref="OWSignInReason.TimedOut"/> or <see cref="OWSignInReason.Stopped"/>.</summary>
        internal async Task<string> WaitAsync(TimeSpan timeout, CancellationToken ct)
        {
            using (var timer = new CancellationTokenSource())
            using (ct.Register(() => End(OWSignInReason.Stopped)))
            {
                var delay = Task.Delay(timeout, timer.Token);
                var first = await Task.WhenAny(_result.Task, delay).ConfigureAwait(OWAwait.OnCaller);
                timer.Cancel();
                if (first != _result.Task) End(OWSignInReason.TimedOut);
                try
                {
                    return await _result.Task.ConfigureAwait(OWAwait.OnCaller);
                }
                catch (OperationCanceledException)
                {
                    // Closed under the wait (an Editor's script reload).
                    throw new OWSignInError(OWSignInReason.Stopped, "The game stopped the sign-in: nothing was shared.");
                }
            }
        }

        /// <summary>Ends a wait that nothing claimed: the first of a timeout, a stop and a close wins, and a claim beats them all.</summary>
        private void End(string reason)
        {
            if (Interlocked.CompareExchange(ref _phase, Ended, Expecting) != Expecting
                && Interlocked.CompareExchange(ref _phase, Ended, Waiting) != Waiting)
            {
                return;
            }

            // A close with nobody waiting ends the wait as cancelled, so no exception is left unobserved.
            if (reason == null) _result.TrySetCanceled();
            else
            {
                _result.TrySetException(new OWSignInError(reason, reason == OWSignInReason.TimedOut
                    ? "The sign-in was not finished in time: nothing was shared."
                    : "The game stopped the sign-in: nothing was shared."));
            }
        }

        /// <summary>Closes the port and every connection that has no answer yet; answered ones finish draining on their own.</summary>
        internal void Close()
        {
            End(null);
            _closing = true;
            Untrack(this);
            if (_thread != null && _thread != Thread.CurrentThread) _listenerClosed.Wait(2000);
        }

        private void Loop()
        {
            var read = new List<Socket>();
            try
            {
                while (true)
                {
                    if (_closing) CloseListener(true);
                    if (_socket == null && _peers.Count == 0) return;

                    read.Clear();
                    if (_socket != null && _peers.Count < MaxPeers) read.Add(_socket);
                    foreach (var p in _peers) read.Add(p.Socket);

                    if (read.Count > 0)
                    {
                        try
                        {
                            Socket.Select(read, null, null, 50 * 1000);
                        }
                        catch (Exception)
                        {
                            read.Clear();
                            Thread.Sleep(10);
                        }
                    }
                    else
                    {
                        // Sixteen open and none readable is impossible here; a full house waits for a peer to go.
                        Thread.Sleep(10);
                    }

                    // Accept first, so a connection made before a request is read is served by the same rules.
                    if (_socket != null && read.Contains(_socket)) AcceptAll();

                    foreach (var peer in _peers.ToArray())
                    {
                        if (read.Contains(peer.Socket)) Read(peer);
                        if (!peer.Closed) Tick(peer);
                        if (peer.Closed) _peers.Remove(peer);
                    }
                }
            }
            finally
            {
                CloseListener(true);
                foreach (var peer in _peers) Drop(peer);
                _peers.Clear();
            }
        }

        private void AcceptAll()
        {
            while (_socket != null && _peers.Count < MaxPeers)
            {
                try
                {
                    if (!_socket.Poll(0, SelectMode.SelectRead)) return;
                    var client = _socket.Accept();
                    client.Blocking = true;
                    _peers.Add(new Peer(client));
                }
                catch (Exception)
                {
                    return;
                }
            }
        }

        private void Read(Peer peer)
        {
            var buffer = new byte[4096];
            int n;
            try
            {
                n = peer.Socket.Receive(buffer);
            }
            catch (Exception)
            {
                Drop(peer);
                return;
            }

            if (n == 0)
            {
                Drop(peer);
                return;
            }

            if (peer.Answered)
            {
                peer.Drained += n;
                if (peer.Drained > DrainBytes) Drop(peer);
                return;
            }

            peer.Head.AddRange(buffer.Take(n));
            var end = HeadEnd(peer.Head);
            if (end < 0)
            {
                if (peer.Head.Count > MaxHeadBytes) Drop(peer);
                return;
            }

            if (end > MaxHeadBytes)
            {
                Drop(peer);
                return;
            }

            Serve(peer, Encoding.ASCII.GetString(peer.Head.ToArray(), 0, end));
        }

        /// <summary>A head too slow is dropped with no answer; an answered connection is closed once drained or after its time.</summary>
        private void Tick(Peer peer)
        {
            if (peer.Answered)
            {
                if (peer.Clock.Elapsed > peer.AnsweredAt + DrainTime) Drop(peer);
            }
            else if (_closing || peer.Clock.Elapsed > _headTimeout)
            {
                Drop(peer);
            }
        }

        private void Serve(Peer peer, string head)
        {
            var url = RightRequest(head, out var cancelled);
            if (url != null)
            {
                if (Interlocked.CompareExchange(ref _phase, Claimed, Expecting) == Expecting)
                {
                    // The claim: the only way to the exchange. The page is fixed now, the port closes, the wait ends.
                    _page = Response200(cancelled ? OWSignIn.ReturnPageCancelled : OWSignIn.ReturnPageDone);
                    Answer(peer, _page);
                    CloseListener(false);
                    _result.TrySetResult(url);
                    return;
                }

                if (Volatile.Read(ref _phase) == Claimed && _page != null)
                {
                    // A retry of the same return: the same page, no second exchange.
                    Answer(peer, _page);
                    return;
                }
            }

            Answer(peer, Response404);
        }

        /// <summary>The address the browser reached when the head is the right request, else null.</summary>
        private string RightRequest(string head, out bool cancelled)
        {
            cancelled = false;
            var state = _state;
            var phase = Volatile.Read(ref _phase);
            if (state == null || (phase != Expecting && phase != Claimed)) return null;

            var lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
            var parts = lines[0].Split(' ');
            if (parts.Length != 3 || parts[0] != "GET" || !parts[2].StartsWith("HTTP/1.", StringComparison.Ordinal)) return null;

            string host = null;
            for (var i = 1; i < lines.Length; i++)
            {
                var colon = lines[i].IndexOf(':');
                if (colon <= 0 || !string.Equals(lines[i].Substring(0, colon).Trim(), "Host", StringComparison.OrdinalIgnoreCase)) continue;
                if (host != null) return null;
                host = lines[i].Substring(colon + 1).Trim();
            }

            if (host != "127.0.0.1:" + Port.ToString(CultureInfo.InvariantCulture)) return null;

            var target = parts[1];
            var q = target.IndexOf('?');
            if ((q < 0 ? target : target.Substring(0, q)) != _path) return null;
            if (OWSignIn.QueryValue(target, "state") != state) return null;

            var code = OWSignIn.QueryValue(target, "code");
            var error = OWSignIn.QueryValue(target, "error");
            if (string.IsNullOrEmpty(code) && error == null) return null;
            cancelled = string.IsNullOrEmpty(code);
            return "http://" + host + target;
        }

        private static int HeadEnd(List<byte> head)
        {
            for (var i = 3; i < head.Count; i++)
            {
                if (head[i] == '\n' && head[i - 1] == '\r' && head[i - 2] == '\n' && head[i - 3] == '\r') return i + 1;
            }

            return -1;
        }

        private static byte[] Response200(string page)
        {
            var body = Encoding.UTF8.GetBytes(page);
            var head = Encoding.ASCII.GetBytes(
                "HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: "
                + body.Length.ToString(CultureInfo.InvariantCulture)
                + "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n");
            return head.Concat(body).ToArray();
        }

        private static readonly byte[] Response404 = Encoding.ASCII.GetBytes(
            "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");

        /// <summary>Sends the answer and stops sending; what the browser still sends (a body) is read and dropped, then the connection closes.</summary>
        private static void Answer(Peer peer, byte[] answer)
        {
            peer.Head.Clear();
            try
            {
                peer.Socket.SendTimeout = 2000;
                peer.Socket.Send(answer);
                peer.Socket.Shutdown(SocketShutdown.Send);
                peer.Answered = true;
                peer.AnsweredAt = peer.Clock.Elapsed;
            }
            catch (Exception)
            {
                Drop(peer);
            }
        }

        private static void Drop(Peer peer)
        {
            if (peer.Closed) return;
            peer.Closed = true;
            try
            {
                peer.Socket.Close();
            }
            catch (Exception)
            {
                // Already gone.
            }
        }

        private void CloseListener(bool all)
        {
            if (_socket != null)
            {
                try
                {
                    _socket.Close();
                }
                catch (Exception)
                {
                    // Closing is all that is left to do.
                }

                _socket = null;
            }

            if (all) _listenerClosed.Set();
        }

        private static void Track(OWLoopbackListener listener)
        {
            lock (Live)
            {
                Live.Add(listener);
                if (_unloadHooked) return;
                AppDomain.CurrentDomain.DomainUnload += (_, __) => CloseAll();
                _unloadHooked = true;
            }
        }

        private static void Untrack(OWLoopbackListener listener)
        {
            lock (Live) Live.Remove(listener);
        }

        private static void CloseAll()
        {
            OWLoopbackListener[] running;
            lock (Live) running = Live.ToArray();
            foreach (var listener in running) listener.Close();
        }

        private sealed class Peer
        {
            public Peer(Socket socket) { Socket = socket; }

            public readonly Socket Socket;
            public readonly List<byte> Head = new List<byte>();
            public readonly Stopwatch Clock = Stopwatch.StartNew();
            public bool Answered;
            public TimeSpan AnsweredAt;
            public int Drained;
            public bool Closed;
        }
    }
}
