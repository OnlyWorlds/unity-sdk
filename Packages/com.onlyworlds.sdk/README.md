# OnlyWorlds Unity SDK

Your [OnlyWorlds](https://www.onlyworlds.com) world, its characters, locations and laws, as objects in your Unity game.

It reads and writes worlds through the OnlyWorlds API, with typed C# models for all 22 element types and a world
cache you can browse in the Editor.

![The World Browser in the Unity editor: Moppetopia's 22 element types with their icons and counts, its characters, and Admiral Fluffington's fields](https://media.onlyworlds.com/onlyworlds/readme/unity-world-browser-2.webp)

*The World Browser (**Window → OnlyWorlds → World Browser**) on Moppetopia, the demo world.*

## Install

Unity 6000.0 or later. From [OpenUPM](https://openupm.com/packages/com.onlyworlds.sdk/), with its command-line tool:

```
openupm add com.onlyworlds.sdk
```

Or without it: in the Package Manager, **+ → Add package from git URL**:

```
https://github.com/OnlyWorlds/unity-sdk.git?path=/Packages/com.onlyworlds.sdk
```

Newtonsoft JSON comes with it either way.

## First run

This reads Moppetopia, a public sample world, with its demo key. No account needed.

```csharp
using OnlyWorlds.Sdk;
using UnityEngine;

public class FirstRun : MonoBehaviour
{
    async void Start()
    {
        var client = new OWClient(new OWClientConfig {
            ApiKey    = "0000000001", // demo key: Moppetopia, read-only
            Transport = new UnityWebRequestTransport(),
        });

        var world = await client.GetWorldAsync();
        Debug.Log(world["name"]);

        var found = await client.ListAsync<OWCharacter>("character",
            new OWListParams { NameContains = "fluffington" });
        Debug.Log(found.Data[0].Name);
    }
}
```

Put it on any GameObject and press Play. The Console shows `Moppetopia`, then `Admiral Fluffington`.
`ListAllAsync<OWCharacter>("character")` pages through every character.

A fuller example ships with the package: **Package Manager → OnlyWorlds SDK → Samples → Quick Start**. It reads the
same world from the API or from a cache asset, and shows nullable fields, links and errors.

## Your own world

Create a world at [onlyworlds.com](https://www.onlyworlds.com); its keys are on the world's page. A new key is shown
once, so copy it then.

- **No key** reads a world you made public, as the public sees it: what you hid never leaves. Set `World` to
  the world's id in `OWClientConfig` and leave `ApiKey` out. In a game, use this where you can.
- **`ow_r_`** reads, with no PIN. If your game ships with a key, it is this kind. But the one you make reads what you do,
  the elements you hid included, and players can take a key out of a game. If you hid anything, make the world public
  and ship no key, or ship it as a file with those elements left out (`IncludeHidden = false`, under **World files** below).
- **`ow_w_`** reads and writes. Writes also send a secret in `ApiPin`. For code, use an
  [agent seat](https://docs.onlyworlds.com/docs/development/agents): it has its own key and secret (`ow_s_…`),
  works in one world, and the world's owner can remove it at any time. The account PIN works too, but it opens every
  world on the account.

```csharp
var client = new OWClient(new OWClientConfig {
    ApiKey    = seatKey,    // ow_w_…
    ApiPin    = seatSecret, // ow_s_…
    Transport = new UnityWebRequestTransport(),
});

var made = await client.CreateAsync<OWCharacter>("character", new { name = "The Brine Cartographer" });
await client.PatchAsync<OWCharacter>("character", made.Id, new { description = "Maps the tide lines." });
```

`PatchAsync` sends only the fields you pass; `DeleteAsync("character", id)` removes one. Keep write keys out of
builds you ship. A key or PIN typed into a serialized field in the Inspector is saved in the scene and travels inside
the build, where anyone with the build can read it (with Mono or IL2CPP alike), so read write credentials at runtime.

**A player link** (`https://www.onlyworlds.com/join#ow_j_…`, made by a world's owner for one Character) needs no
account. Redeem it once for that player's read key; the server then shows the key only what that Character may see.

```csharp
var transport = new UnityWebRequestTransport();
var code = OWJoin.ParseLink(pasted);                  // null when the text holds no code
var joined = await OWJoin.RedeemAsync(code, transport); // the code is spent: keep joined.Key
var client = new OWClient(new OWClientConfig { ApiKey = joined.Key, Transport = transport });
```

`OWJoin.PreviewAsync(code, transport)` says who invites, to which world, without spending the code.

## Signing a player in

A desktop game can let its player sign in with OnlyWorlds and read their own worlds: the game opens the player's
browser on onlyworlds.com, the player presses Continue, and the game gets a token that reads their worlds and nothing
else, for 30 days. No key or PIN is pasted.

**Open the browser only when the player presses your Sign in button**, never at start-up, on a timer or after an error.
The page on onlyworlds.com cannot tell which game is asking, so it tells the player to press Cancel if they did not
just start signing in themselves; a game that opens it unasked teaches them to press Continue anyway.

```csharp
var client = new OWClient(new OWClientConfig { Transport = new UnityWebRequestTransport() });
var cancel = new CancellationTokenSource();          // a Cancel button calls cancel.Cancel()

try
{
    var signedIn = await client.SignInForGameAsync(new OWGameSignInOptions
    {
        // Shown before the browser opens: the address to open by hand if no browser appears.
        OnListening = url => ShowAddress(url),
    }, cancel.Token);

    ShowSignedIn(signedIn.Account.Username);           // the name to show; never call /account with this token
    SaveCredential(signedIn.Token, signedIn.TokenId, signedIn.ExpiresAt);
}
catch (OWSignInError e) when (e.Reason == OWSignInReason.Cancelled)
{
    ShowLine("Sign-in cancelled. Nothing was shared.");
}
catch (OWSignInError e)
{
    ShowLine(e.Message);                               // timed_out, stopped, offline, rate_limited, ...
}
```

Then read with the token like any account token: `ListAccountWorldsAsync()` lists the player's worlds, and a client
with `World = <id>` reads that world (`GetWorldAsync`, `ListAsync`, `ListAllAsync`, `GetAsync`, `BacklinksAsync`). The token writes
nothing: a game that writes uses a key the player gives it, or an invite (`OWJoin`).

- **Keep the token between runs** where you keep a credential (the SDK keeps none), and before using a kept one check
  `IsExpired(DateTimeOffset.UtcNow)`: past it, show the Sign in button again. There is no refresh.
- **A token that has ended or was revoked while the game runs** answers `OWApiError.NeedsSignIn`: keep what you already
  read, show "Your OnlyWorlds sign-in has ended" and the Sign in button. Never open the browser for the player.
- **Sign out revokes the token**, or every sign-in leaves a row named "A game" on the player's account page:
  ```csharp
  var signedInClient = new OWClient(new OWClientConfig { ApiKey = token, Transport = new UnityWebRequestTransport() });
  await signedInClient.RevokeAccountTokenAsync(tokenId);
  ```
- **Run In Background** is switched on while the sign-in waits and put back after: the player is in the browser when
  the return arrives, and a player that pauses in the background would hold the exchange past the 60 seconds its code
  lives.
- It listens on `127.0.0.1` only, on a port the system picks. `Application.OpenURL` cannot report a failure; pass
  `OpenUrl` (a `Func<string, bool>`) for a launcher that can, and `OnBrowserFailed` hears it while the sign-in keeps
  waiting.
- **Desktop players and the Editor only.** WebGL, Android and iOS answer `no_listener` at once: a web game signs in
  through the TypeScript SDK in its page.

The Sign In sample (Package Manager → OnlyWorlds SDK → Samples) is a whole sign-in and sign-out on one screen.

## What's in it

| Part | Assembly | What it does |
|---|---|---|
| **Client and models** | `OnlyWorlds.Sdk` | The 22 typed element models, `OWClient` for the API, `OWSync` for incremental `/changes`. |
| **Cache** | `OnlyWorlds.Sdk` | `OWWorldCache`, a whole world as a ScriptableObject: offline, inspectable, survives domain reloads. `OWSync.BaselineAsync(client, cache)` fills it from the API; `OWFolderLoader.LoadInto(cache, path)` fills it from a world folder on disk, `OWEnvelopeLoader.LoadInto(cache, path)` from the one-file export an owner downloads from onlyworlds.com. In the Editor, `OWCacheAsset.LoadOrCreate` saves it as an asset. An asset ships with the game, and players can read it: filled with an owner's key or from that export it holds the elements the owner hid, and the export marks none of them. Fill the one you ship with a contributor's key, which reads the world without what the owner hid (an AI seat added as a contributor gives an owner one). |
| **Folders** | `OnlyWorlds.Sdk` | `OWFolderExport.ExportAsync(client, folder)` writes the key's world as a world folder on disk (folder format v0.3.34: its `world.json` says where it came from, which slice the key reads and which tool made it, keeps the world's first import (`origin`) as the server serves it, an element the key only knows of is written as the stub it is, and a body served with links the key may not see keeps its `x_served_trimmed` mark as served, and its `left_out_seal`, the key a write sends back, with it); `ExportFileAsync(path, folder)` writes the one-file export the same way. `OWFolderWriter.WriteWorld` and `WriteElement` write a folder from your own bodies, a draft world (one no host holds yet: no `api` block, no `source`) included: each refuses a body without an id, mints none, and adds no `world` to an element file. |
| **World files** | `OnlyWorlds.Sdk` | `OWWorldArchive.Pack(worldFolder, archivePath, options)` writes a world folder as one `.owworld` file. It leaves out who wrote each element and by which way it came in: the six author fields (`created_by`, `changed_by`, `changed_via`, `changed_client`, `doors`, `came_in`) go from every file under `elements/` and `spatial/` that is one JSON object, and `came_in` from `world.json`, since a file is handed on; `IncludeAuthorFields` keeps them for a byte copy of your own folder. `IncludeHidden = false` makes it a share, a file for somebody else: no hidden element, no file that is no element, and of `media/` only what an element in the share, or `world.json`, names by its path, or a Map by its `image_media_id`. `HiddenLeftOut`, `UnreadLeftOut` and `MediaLeftOut` name what stayed home. |
| **Profile readers** | `OnlyWorlds.Sdk` | Pure readers over a world snapshot as one reader sees it (the owner, a co-builder, a contributor, a guest, the public, or a key's own served bodies): `OWLens.Resolve` reads a saved lens, `OWCharter.CharterOf` the Charter, Guide and Domains a world's door shows first, `OWCharter.DesignPartsOf` the design parts (an Object or a Construct `in design` or `locked`) in a world whose Charter the reader sees, `OWStrand.Of` the world's strand (what it is about: a story or an Event, a Character and a Location, where that Character is now, and the ties between them), `OWGraph.Read` the world as nodes and edges (room elements, hidden and proposed ones, map space and the reading aids out by default, each brought back by its flag: `Rooms`, `Hidden`, `Proposed`, `MapSpace`, `ReadingAids`), `OWLanding.Of` a world's first picture from that graph (its most-linked Characters, each with what it links, and a small world's gaps: an orphan, a Character with no place, a Location nobody is in), `OWMostLinked.Of` the most linked elements of each type from that graph (a few of every type by degree, never one ranking; a draft reading held to the packages' own fixture), and `OWMapSpace.Of` a world's map space as geometry in each Map's pixels (each Map's frame, each Zone's outline from its Markers in order, each Pin's point and the element it stands for, and what was left aside, counted by reason; two rows of one type with one id read as the last one served), and `OWMapSpace.LayoutOf` one Map's layout keys (whether it is a layout map and by which method, the Map it stands on, and the Pins a new lay-out keeps where they are), and `OWMapSpace.PinsKnownTo` which of a map's Pins one reader knows, from the elements that reader was served (each known Pin served whole or as a stub known of, the rest only counted), and `OWReport.ThreadsOf` a world's reports grouped into threads by their `parent_narrative` (what each report's parent is, a report's thread or a board entry's talks in `created_at` order, and a lint for a chain and for a report that names itself), and `OWRoom.TalksOf` and `OWReport.TalksOf` the talks on an Object or a Construct a line is in and a report is shown with. Each passes its profile's shared fixture case by case. What the server's own front door serves (`GET /me`, an agent's join reply) is read as served by `OWReadingAids.Of`: the Charter, the Guide, the Domains, then the strand (`Strand`, six empty slots when the key sees none). How an element is shown by its kind is `OWViews.ViewOf`, from the distribution's `views.json`: the row that draws it (a report, a charter, a message, a line in a room), its one sentence for a card or a list row, the marks to show at the head of its page, and the fields its page draws in order. |
| **World Browser** | `OnlyWorlds.Sdk.Editor` | A three-panel browser for a world, live or offline: **Window → OnlyWorlds → World Browser**. |

The models follow the OnlyWorlds schema; `OWSchemaPin` names the schema version they were generated from.

## Opening `ow://` links in your Editor or game

`OWLinkListener` lets an address link clicked outside Unity reach your running Editor or player:

```csharp
var listener = new OWLinkListener(47615, reading => Select(reading.World, reading.Type, reading.Id));
if (!listener.TryStart(out var refusal)) Debug.Log($"No link listener: {refusal}"); // port_taken: another Editor has it
// ...
listener.Stop();
```

It listens on the loopback interface only, reads one line per connection (the link, at most 4096
bytes), and can do nothing but hand you an `OWAddressReading`, on the main thread. A line the address profile refuses
is answered with the refusal and goes no further. To get the line as it came as well, and to decline a link when
nothing of yours can take it now, use the second constructor:

```csharp
var listener = new OWLinkListener(47615,
    (reading, text) => addressBar.Paste(text),                // text: the link as received
    work => addressBar != null && OWMainThread.TryRun(work)); // false: the sender hears "refused no_receiver"
```

For a click in a browser to arrive, the operating system needs a handler for `ow://`. The package ships one for
Windows in `Tools~/ow-link` (Unity ignores the folder; find it under the package's path). It is opt-in and per user:
nothing is registered until you run its installer, which writes only `HKCU\Software\Classes\ow` and needs no
administrator. Copy `ow-link.example.json`, set your ports and your player, then:

```
powershell -ExecutionPolicy Bypass -File install.ps1 -Config my-ow-link.json
```

To remove it, with nothing left behind:

```
powershell -ExecutionPolicy Bypass -File "%LOCALAPPDATA%\OnlyWorlds\ow-link\install.ps1" -Uninstall
```

This is for local development: no public page offers it.

## Open with

The rows of an "Open with" menu for a world or one of its elements: the site's page first, then each listed tool that
has a link for it, in the tools list's order, each with the word it says when it cannot open now. `OWTools.All` is the
[OnlyWorlds tools list](https://github.com/OnlyWorlds/tools) as of this release.

```csharp
var surface = new OWOpenerSurface { Audience = OWOpenerSurface.Member, SignedIn = null, Browser = false };
foreach (var row in OWOpeners.For(OWTools.All, OWOpeners.Element, OWAddress.ParseLink(link), surface))
    AddMenuItem(row.Name, row.Href, row.State); // State: null, or e.g. "Opens in your browser"
```

The surface says what your game knows and nothing is guessed: `Audience` (`member` or `public`, the signed-out
reader: the public sees the rows that need nothing, and a tool that needs an account as a row that says "Needs an
account" and opens nothing, so draw it disabled and do not follow its href; a tool that needs the device is not
there), `SignedIn` (null when you cannot know, and then no row says so), `Browser` (false in a
game or a desktop app, which cannot see the browser's sign-in), `Phone`, `Online` (false with no connection, as
`Application.internetReachability` reports it: every row whose link is a web address then says "Needs a connection",
and keeps its href), and `Tool`, your own client name, whose row says "You are here". On an element's menu, pass the
element as you were served it (`new OWOpenersOptions { Element = body }`, a last argument): a tool whose element link
cannot open it (a room element, a hidden or proposed one, a Map, Pin or Marker, a reading aid: the tools list's
`element_skips`) is left out, each mark read as `OWGraph` reads it. A tool that opens only some kinds of element (the
list's `element_types`, read from the address alone) is left out of another kind's menu, its world link included. A
tool that opens only the worlds it lists (the list's `worlds`) is left out on any other world and its elements. A
tools row that cannot be read (a value outside the list's format) is left out and the rest of the menu answered:
`OnSkip` on the options hears each such row (`OWOpenerSkip`: its id, its place in the list, why), and with none the
call says it in one `Debug.LogWarning` line. A refused address throws `OWAddressException` with its reason; the rest
of a caller's mistakes throw `ArgumentException` naming what is wrong. The TypeScript SDK's `openersFor` and the Python package's `openers_for` give
the same rows.

## Names in prose

`OWNameFinder.For` reads a world's element names once and answers a finder that finds them in any text, so a game
or a tool can show which words are elements: a hover, a suggestion, a link a person chooses to make. It finds and
never writes.

```csharp
var find = OWNameFinder.For(elements, OWNameCase.Exact); // once per world: JSON rows, OWElement models, or your own
foreach (var f in find.Find("Kira's watch ends at the Iron Gate."))
    Mark(f.Start, f.End, f.Element); // Element: the object you passed in
```

The case must be given: `OWNameCase.Exact` for a page that marks names unasked, `OWNameCase.Folded` (case ignored,
by Unicode 15.1's simple folding) for an editor that only suggests. The rule, the same as the TypeScript SDK's
`nameFinder` and the Python package's `name_finder`, held by the same file of cases:

- A whole name only: the character on each side is not a letter, a combining mark, a decimal digit or an underscore,
  in any script. `Kira's` and `Kira-led` hold the name; `Kiran` does not.
- A name is trimmed and is three characters at least. Where several names start at one place, the longest whole one
  is taken.
- A name two elements share is never answered, and nothing inside it is: the text stays plain there. `find.Shared`
  lists every such name with the elements that hold it, so a tool can say why a name stays plain, or test that no
  two elements of a world share one.
- Nothing is read inside an address, a Markdown link `[label](target)`, a bare web address (`https://…` to the next
  white space or `<`) or an autolink (`<scheme:…>`). `find.Find(text, markdown: true)`, for a text you know is
  Markdown, also passes over inline code, fenced code blocks, HTML tags and comments, and reference definitions.
- Every mention is answered, in order. `Start` and `End` are C# string indexes (UTF-16 code units), as the
  TypeScript SDK counts them.

The last argument gives the names an element is found by, such as your own aliases:
`OWNameFinder.For(elements, OWNameCase.Folded, el => new object[] { el["name"] }.Concat(Aliases(el)))`. Which
elements go in is yours to choose. Limits: text is compared as written, with no Unicode normalisation; a space in a
name matches that one space; in a script written without spaces between words (Chinese, Japanese, Thai) a name is
whole only between punctuation or spaces; and what counts as a letter is the runtime's own table, Unicode 11.0 on
Unity 6's Mono, so beside a letter added to Unicode since then a name is whole here where a newer runtime reads it
inside a word (a capital added since then whose small letter is older, such as U+A7C4, is no word character here
either, so a folded name holding one inside it is found where the text writes the small letter, not the capital). The work for
one text grows with its length alone, whatever the names and however many: the text is read once.

## Things that will bite you

**Only `name` is required.** Every other field is optional, and the API sends its empty value explicitly (`null`,
`""` or `[]`) rather than leaving the key out.

**`""` is a string's unset.** Text fields have no `null` on the wire. Models start every string at `""`, and writes
send `""` where a string holds `null`. Test with `string.IsNullOrEmpty`, never `== null`. Links differ: an unset
single link is `null`, because `""` is not an id.

**`null` is not `0`.** The schema has about 70 nullable integers, and `SerializableNullable<T>` keeps three states
apart: unset, a deliberate zero, and absent. A level-0 character and a character whose level is unknown are different
claims. It converts *from* `T` implicitly but not back, so reading one makes you handle the maybe. The Inspector shows
unset as `--`, never as `0`.

**PATCH replaces the fields it receives.** Send only what changed. `OWEdit.Begin(element)` snapshots an element;
change fields and call `CommitAsync`, and it sends exactly those. Sending a whole object you fetched an hour ago
undoes an hour of someone else's work. For relationships, use `EditLinksAsync`: PATCHing a link array to add one
item replaces the whole array, while `EditLinksAsync` adds and removes atomically on the server.

**Fields this SDK doesn't model are kept.** A field a model doesn't declare (another tool's `x_*` state, say) lands
in the element's extension bag and is written back unchanged: through a read-modify-write, the cache, and Unity's own
serializer.

**An AI agent says so.** A client an agent drives sets `Agent = true` on `OWClientConfig`, and its writes are
recorded as agent-made. Every element carries `ChangedBy` and `ChangedVia` (the door of its last write;
`OWWriteDoor.IsAgent` reads it). Leave `Agent` off in anything a person uses: it describes who is writing.

**Bulk writes return HTTP 200 even when some items failed.** `BulkAsync` returns an `OWBulkResult`: check `Errors`
and `Failed`, or call `ThrowIfAnyFailed()`.

**Reading a world folder never writes to it.** `OWFolderReader` creates nothing and rewrites nothing. Files it can't
use are reported, not deleted, and one bad file doesn't cost you the rest of the world. A file holding a number too
large to hold (an integer of more than 380 characters, `1e400`) is skipped with a reason starting
`number_out_of_range`; any other read of such a number throws `OWNumberOutOfRangeException`.
A link inside the folder (a symbolic link, or a junction on Windows) is not followed: it is reported, with a reason
starting `a link:`.

**Writing a world folder is a byte contract.** `OWFolderWriter` writes an element to
`elements/<type>/<slug>--<id-tail>.json` with LF line endings, UTF-8 without a BOM, two-space indent, one trailing
newline, and keys in the order they arrived, so the same world writes the same bytes on every machine. Numbers are
spelled as `JSON.stringify` spells them (`1`, never `1.0`). Renaming an element moves its file. Parse with
`OWFolderWriter.Parse` rather than `JObject.Parse` for anything you'll write back: `JObject.Parse` rewrites
timestamps into the local timezone, which changes every file.

**In a WebGL build, a world folder is kept only if your page syncs it.** Write it under
`Application.persistentDataPath`, and turn on `config.autoSyncPersistentDataPath = true;` in your template's
`index.html` (Unity's default template has it commented out). Without that line, the folder is gone after a reload in
Chromium, Firefox and WebKit alike. With it, the folder is read back after a reload, but in Chromium and WebKit a
reload or a closed tab in the moment right after a write can lose that write. Measured with Unity 6000.4.0f1
(the unity-sdk repository's `Assets/ReloadProbe/`).

**Five fields belong to the server**: `world`, `type`, `created_at`, `updated_at` and `change_seq`. They're stripped
from every write, so a body you read can be written straight back.

**`UnityWebRequest` runs on the main thread only.** Every request goes through `OWMainThread`, so a call made after
an `await` still lands on the right thread. Never call `.Result` or `.Wait()` on a request from the Editor: the
completion comes from the update loop, so blocking it deadlocks.

**A call outlives the object that started it.** An `await` in a MonoBehaviour resumes after the object is destroyed
(a scene change, a closed panel) unless the call is cancelled. Pass the object's `destroyCancellationToken` as the
call's `CancellationToken`: when the object is destroyed, `UnityWebRequestTransport` aborts the request and the call
throws `OperationCanceledException`, so the code after the `await` does not run. As with any cancel, a write that was
already sent may still land.

## Tests

EditMode, assembly `OnlyWorlds.Sdk.Tests.Editor`, no network needed.

The live-API tests in `Tests/Integration` stay out of normal runs twice over: the assembly compiles only with the
`OW_INTEGRATION_TESTS` define (set it for the Editor platform), and every test is `[Explicit]`. They need a key and a
network.

## More

- [The Unity page](https://docs.onlyworlds.com/docs/development/unity) and [games and engines](https://docs.onlyworlds.com/docs/development/games) in the OnlyWorlds docs
- [The OnlyWorlds standard](https://github.com/OnlyWorlds/OnlyWorlds)
- Questions and bugs: [issues on this repository](https://github.com/OnlyWorlds/unity-sdk/issues), read and answered
  by its maintainer ([who writes it](https://github.com/OnlyWorlds/unity-sdk#readme))

## Licence

MIT. See [LICENSE](https://github.com/OnlyWorlds/unity-sdk/blob/main/LICENSE). A security problem goes through
[private vulnerability reporting](https://github.com/OnlyWorlds/unity-sdk/security/advisories/new), not an issue.
