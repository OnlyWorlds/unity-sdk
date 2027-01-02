# Changelog

All notable changes to the OnlyWorlds Unity SDK. Format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/); this project uses
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.74.1] - 2027-01-02

Private records stay home when a world is packed on a disk that tells upper and lower case apart, also where their list is
spelled in another letter case.

### Fixed

- **Private records no longer travel when their list is spelled in another letter case.** `records/RECORDS.json` says which
  records are private, and `OWWorldArchive.Pack` leaves those out. When the file was called `records/records.json` or
  `Records.json`, a disk that tells upper and lower case apart (Linux, as a rule) had no file of the right name, so the world
  counted as one without private records and all of them went into the world file, a copy and a share alike. That was so since
  0.15.0, the first version that leaves private records out. Windows and macOS, which as a rule ignore case, found the list
  and left them out. Now `Pack` writes nothing on any disk and throws an `OWFolderFormatException` whose `Reason` is
  `name_case`: "records/records.json has to be called RECORDS.json: under its own name nothing says which records are private.
  Rename it, or ask for the private records too." With `IncludePrivateRecords = true` it packs as before, and reading such a
  world has not changed. If you packed one on Linux for somebody else, look in the file's `records/` for what was meant to
  stay home.

## [0.74.0] - 2027-01-02

What goes along when you hand a world to somebody else now follows the standard's rules: a share no longer holds the
pictures of hidden elements, nor ever your key. If you have handed one on, read the first entry under Changed and the first
under Fixed. A minor release because it adds public API (below). Nothing you call is renamed.

### Added

- **`OWWorldArchivePackOptions.MediaLeftOut`** names the files under `media/` a share left at home (below).

- **An exported Map names the picture kept beside it.** `OWFolderExport.ExportAsync` writes a Map's picture and its note
  under `media/`, and now the picture's id on the Map as `image_media_id`, the key Atlas looks for. Without it a share of the
  folder would leave the picture at home. `image_url` stays as it was. The id belongs to the folder: the client leaves it
  out when you send such a Map to a world.

### Changed

- **A share no longer carries the pictures of what it leaves out.** A share is a world file made for somebody else:
  `OWWorldArchive.Pack` with `IncludeHidden = false`. It left a hidden element out and still carried every file under
  `media/`, a hidden Map's picture among them, and the older pictures of a Map whose picture was changed. Now such a file is
  in a share only when something in the share names it: an element or `world.json` with the file's path (`media/gate.png`) in
  one of its texts, as written or percent-encoded, or a Map by its `image_media_id`, whose picture and note go together.
  Every other file under `media/` stays out and is named in `MediaLeftOut`. If a picture you wanted is in it, write its path
  into the element it belongs to. A share you made with an earlier version may hold such pictures.
- **Where two files hold one id, a share carries the one you see.** It left both out, so the element was missing without
  being hidden. Now the one the folder reader serves is in it, and the others are in `UnreadLeftOut`. As soon as one of them
  is hidden none is carried, as before.
- A file that isn't JSON by JSON's own grammar (a comment in it, single quotes) is no longer carried in a share, since other
  readers can't read it. A copy for yourself, which is what `Pack` makes unless you ask for a share, carries every file as
  before. The rules are the standard's, [Handing a world
  on](https://github.com/OnlyWorlds/schema-dist#handing-a-world-on), and the TypeScript SDK and the Python package make the
  same share.
- **The schema pin is serial 183** (`v0.34.2-dist.183`, canonical 00.34.02, a patch step). Seventeen field descriptions
  say better what their field is for, so those summaries read differently in your editor; no type and no field moved.
  `OWElementTypes.ServerFields` names a tenth key, `came_in`: by which way an element came into its world (through an AI's
  seat or not), which a world that shows it tells its visitors. `OWElementTypes.IsOwnField` says it is no field of the
  world.
- **The folder format is 0.3.35**: an exported `world.json` says `"format_version": "0.3.35"`. That version writes down what a
  share carries (above); nothing else in a folder changes, and a folder that says 0.3.34 reads as before.
- **What to show for a sender nobody can confirm has new words**, in the help on `OWMessage.SenderStatus`: "from Mara (not
  confirmed)", where it said "claims to be from Mara", as [the message
  profile](https://github.com/OnlyWorlds/schema-dist/blob/main/profiles/message.md) now says. "Claims to be from" is for a
  message another member's key wrote. The answers themselves are the same; if you show the old words, change them.
- **The list of tools `OWOpeners` reads is newer** (`OWTools.All`). Subs now opens from a world's own menu too, on that
  world's Characters, where it opened from a Character alone. Draw (draw.onlyworlds.com) and Bring your world
  (bring.onlyworlds.com) are on the list; neither opens a world by a link, so neither stands on a menu.

### Fixed

- **A share never carries your key.** With `KeepApiBlock = true` and `IncludeHidden = false` together, `OWWorldArchive.Pack`
  wrote `world.json`'s `api` block, which holds an API key, into a file made for somebody else. The block is now left out of
  every share, asked for or not; a copy for yourself still keeps it when you ask. If you made a share with both set, make a new
  key for that world and revoke the old one.
- **A share holds what was checked.** `OWWorldArchive.Pack` read each element file to see whether it may go into a share, and
  again to write it, so an element you hid in another program in between could still go in. Each file it checks is now read
  once, and those bytes are written.
- **A world file leaves out `came_in` with the other author fields.** `OWWorldArchive.Pack` left out who wrote an element
  and with what, and would have carried `came_in`, by which way it came in. That speaks of the world you read, not of the
  copy you hand on. `world.json` loses its own `came_in`, two counts, and keeps every other key. Only a folder made from a
  visitor's read, without a key, holds any. `IncludeAuthorFields = true` carries them as before. Parity with the TypeScript
  SDK 4.300.1.
- **A file whose `id` is not a text is no element.** A world folder's file with `"id": 7` was read as the element `7`, and
  saving an element `7` could write over that file. Such a file is now skipped, left on disk and named in the read's
  `Skipped`, as the TypeScript SDK and the Python package skip it. If you wrote such a file yourself, put the id in quotes.
- **Where two files of an old `spatial/` folder hold one id, the reader serves the first by path**, as it does under
  `elements/` and as the other packages do: a Marker before a Pin before a Zone. It went by an order of its own.

## [0.73.0] - 2026-12-29

A minor release because it adds public API (below): an invite made for an AI says what the AI is called. And a world kept
deep on a Windows disk opens whole, in the Editor and in a built game. Nothing you call is renamed.

### Added

- **A join preview says what an AI is called** (`OWJoinPreview.AgentName`): a link made for an AI can carry the name its maker gave it. Read it
  before you redeem and send it as the agent's name; it is null when they gave none, and on every other link.

### Changed

- The schema pin is serial 178. The two new rules since 176 are for tools that show a book chapter by chapter (two
  Characters who turn out to be one person, and a name an element is given later, both on the [reveal
  page](https://github.com/OnlyWorlds/schema-dist/blob/main/profiles/reveal.md)), which this SDK has no reader for: nothing
  you call changes.

### Fixed

- **On Windows a world kept deep on disk opens whole.** A file whose path is 260 characters or longer was skipped as
  "unparseable JSON", which it wasn't, and a `world.json` that deep refused the whole world; an element there could be
  neither saved nor deleted. Such files are now read, written and packed like any other, and so are an archive and an
  export file at that depth. A new export into a folder too deep is still refused before the first write, since many
  other programs can't open what it would make.

## [0.72.0] - 2026-12-27

A minor release because it adds public API (below): a world's strand may be three things a person chose, with the links that
tie them. Nothing you call is renamed, and a strand of the older form reads as before. If you show a strand, a world may
now begin with a Character or a Location alone: its `Narrative` is null while the other slots are filled.
New beside it: a point on a Map, said in the pixels of a Map below it (`OWMapSpace.DownOf`).

### Added

- **`OWMapSpace.DownOf(map, from, x, y, maps)`: a point on a Map, in the pixels of a Map below it** (the map-space profile's [rule
  15](https://github.com/OnlyWorlds/schema-dist/blob/main/profiles/map-space.md); parity with the TypeScript SDK
  4.285.0's `downOf`). For a tap on a region that lands in a town, or a road drawn on the wide Map that a closer one shows:
  the other way from `CarryOf`, with the same four-part answer. Where there is no way down, `Stop` says why and the point
  is brought no part of the way. The shared fixture's 28 `down_cases` are replayed. `CarryOf` answers as before.
- **`OWStrand.Of` reads a strand of three** ([the strand profile](https://github.com/OnlyWorlds/schema-dist/blob/main/profiles/strand.md), serial 175): a story or an Event, a Character and a Location, each
  what a person chose. The World's `x_strand` is one when it has the member `character`, null included. Its slots ask for
  no link, so a chosen Character stands there whoever the story's `protagonist` is, and a world may begin with any one of
  them. `OWStrand.Ties` says how they belong together, an `OWStrandTie` (`From`, `Field`, `To`) for each link from one to
  another, and `OWStrand.MembersOfThree` names the mark's members. A front door's strand (`OWReadingAids.Strand`) carries
  its ties as served.
- A mark without `character` is read exactly as before, and its `Ties` is null: check for null before you read it.

### Changed

- **`OWStrand.IsEmpty` is true when no slot is filled**, and no longer when there is no story: a world begun with a
  Character has no story and is not empty. For a strand of the older form the answer is the same as before.
- The schema pin is serial 176. The shared strand fixture holds 87 cases where it held 42 (serial 175). The room fixture
  holds two more cases on what a line hangs on, which has no reader here yet: a message whose `x_room_of` is no text, a
  list with the word `letter` in it included, is a line like any other, as `OWRoom.TalksOf` already read it (serial 176).

## [0.71.0] - 2026-12-26

A minor release because it adds public API (below): when it is in a world, and what a world's file held that its folder
does not. Upgrade if your game or tool opens world folders other people made: a link inside such a folder no longer
brings files from outside the world into it, or into the `.owworld` you pack from it. Nothing you call is renamed.

### Added

- **`OWCalendarLens.WorldNow(world)` and `OWFolderReadResult.Now`: when it is in a world**, or nothing where the world
  does not say (the calendar profile's "The world's now", serial 174; parity with the TypeScript SDK 4.280.0's
  `worldNow`). It reads a folder's `world.json` (`time_current`) and the API's world body (`time_range_current`). A 0
  says nothing, since it is what a world holds that nobody ever set, and the second key is read past a first one that
  says nothing. `OWFolderReadResult.TimeCurrent` is unchanged: the key as it stands on disk.

### Fixed

- **A lens in a world whose now was never set no longer cuts what is dated after 0.** `OWLens.Resolve` and the graph
  with a lens took the default 0 for a date, and an Event of the year 1205 was left out as lying in the future. A
  reading that asks for 0 still gets 0.
- **A world folder is read, packed and written through no link**, as the TypeScript SDK 4.276.0 and the Python package
  0.188.0 do. A link is a symbolic link, or on Windows also a junction or mount point. Before this, a link inside a
  world folder brought files from outside it into the world and into its `.owworld`, `records/` included, and removing
  an element could delete a file outside the folder.
  - `OWFolderReader.Read` passes over a link that stands for `elements/`, `spatial/`, a folder in them or an element's
    file, and names it in `Skipped`, its reason starting `a link:`. A `world.json` that is a link counts as missing.
  - `OWWorldArchive.Pack` refuses a folder in which a file or folder it would carry is a link, with the reason `link`
    and the path, and writes nothing. A name the pack leaves out anyway refuses nothing.
  - `OWFolderWriter` refuses to write through a link with the same reason, and `DeleteElement` looks behind none.
  - **If you keep links inside a world on purpose**, those elements are no longer read: put the files themselves in the
    folder. The path you give may still be a link, or lie under one. A world in OneDrive reads as before: its files
    carry the Windows attribute links carry, and are no links.

### Changed

- **The world download from onlyworlds.com (`OWEnvelopeReader`) is read as what it is.** A group under `elements` whose
  key is not one of the 22 types is left out whole and named once in `Skipped`, with its key in the new
  `OWSkippedFile.Group` and its number of bodies in `GroupCount`. Before this, its elements came in with the unknown
  word as their type, or as the type a body declared.
  - **`OWFolderExport.ExportFileAsync` now writes the rest of such a file**, where it refused one with a body of no known
    type and wrote a body that declared one. What it left out is in the new `OWFolderExportReport.Skipped`: if you
    show a person that their download was saved, show them that list too.
  - A file with no `elements` object is refused with `OWFolderFormatException` and nothing is written, where it read
    as an empty world. An empty world's file has `"elements": {}` and reads as before.
- A message marked `letter`, one member's message to another sent outside any room, is in no talk: `OWRoom.TalksOf`
  answers an empty list for it, where it named the Objects and Constructs the message links. A game that shows the
  talk on an element by this call no longer shows those messages there. The word counts only as written: `Letter`, or
  the word with a space round it, is still a line. Such a message is still a room element, and is unread for its
  recipient like any other.
- The schema pin is serial 174. The shared calendar fixture gains 16 cases of a world's now and the shared lens fixture
  three; the room fixture gained the cases for the word `letter` (serial 173), and the message fixture one (serial 172).
  The new profile on ties to a Location, who lives there, who holds it and who works there, has no reader here yet.

## [0.70.0] - 2026-12-23

A minor release because it adds public API: `OWApiError.IsIdDeleted`. When a game sends an element this world deleted
and the server refuses it, the game can now tell that from an id that is merely taken. The README also says what a key
shipped in a game shows its players, and how to ship without one. Upgrade from 0.69.5; nothing you call is renamed.

### Added

- `OWApiError.IsIdDeleted` (409 `id_deleted`, new on the server): a create under the id of an element this world deleted, by
  someone who may not put it back. The world's owner, a co-builder and whoever deleted it can; from anyone else nothing is
  written. Leave that element out and go on, and never send it under a new id, which makes a copy of what was deleted. In a
  bulk write it is that item's slot. Parity with the TypeScript SDK 4.274.0, its test vector ported.

### Changed

- The list of OnlyWorlds tools at `defd462`, as the TypeScript and Python SDKs carry it. No row a game reads differs.
- The schema pin is serial 171. The shared record fixture gains a case, a marked Event that names no Character and so is
  on nobody's list, which this package already answered. The comment on a record's `version` says what the record page
  now says: with `seed` it fixes the engine's dice, not what a setup or a person chose.
- The README called a read key (`ow_r_`) the one to ship in a game. One the world's owner made also reads the elements
  they hid, so a game that ships it hands those to its players. It now says so, and names the two ways that keep it in:
  a public world read with no key, by its id, and a file packed without what is hidden.

## [0.69.5] - 2026-12-22

A patch release. The list of OnlyWorlds tools this package carries is current again: a visitor looking at a public
world's Character is offered Subs, the convoy game, with no account. Upgrade from 0.69.4; nothing you call is renamed.

### Changed

- **The tools list** at `602fc32` (the OnlyWorlds tools list): Subs now opens a public world's Character with nothing
  signed in, so `OWOpeners.For` offers it to a visitor as a plain row, no longer as one that needs an account.

## [0.69.4] - 2026-12-21

A patch release. Institution is now drawn in pink and Trait in blue, the standard's new drawing defaults (serial
170), and a layout keeps its shape when a type's colour changes. Upgrade from 0.69.3; nothing you call is renamed.

### Changed

- **Institution is drawn in pink and Trait in blue** (the standard's drawing defaults, serial 170): `OWPresentation.GroupOf` and `ColorFor`
  answer them so. The four colours themselves stay, and a picture already laid out keeps its shape. A game that
  drew either type by its default colour shows the new one.

### Fixed

- **`LayoutByKind` and `LayoutAround` no longer follow the colours a type is drawn in.** The kinds
  stand in the order the layout page gives them, read from the shared fixture's `groups` and `group_order`; until now
  the order came from the presentation file's colour groups, which held the same words. When a type's colour changes,
  its picture keeps its shape. No point moves with this release.
- The schema pin is serial 170, and the client's documentation comments say onlyworlds.com stores a value at most 16 levels
  deep (it was 200); a deeper one is sent and answered by the server's 422, which names the key.

## [0.69.3] - 2026-12-20

A patch release. A visitor's menu of tools now offers Tactical Tangle as a plain row on a public world, since Tangle
opens one with nothing signed in; and the schema pin moves to serial 169, the folder format to 0.3.34. Upgrade from
0.69.2; nothing you call is renamed.

### Changed

- **Schema pin to serial 169** (`v0.34.1-dist.169`), and the folder format to 0.3.34: an exported `world.json` now says
  `"format_version": "0.3.34"`. The folder format now says a writer never emits `__MACOSX`, `.DS_Store` or
  `Thumbs.db` at any depth, `records/` and `media/` included, which this package already did since 0.69.2. The world
  file test set's three new OW-4 cases run here: a reader holds none of the four such names inside `records/` and
  `media/`, and the source they come from packs to its writer case's files byte for byte, the four left out. The rest of
  the serial is nothing this package reads; the generated models changed in their serial stamp only.

- **The tools list** at `417b8be` (the OnlyWorlds tools list): Tactical Tangle now opens a public world with nothing
  signed in, so `OWOpeners.For` offers it to a visitor as a plain row, no longer as one that needs an account.

## [0.69.2] - 2026-12-20

A patch release. A world file no longer carries the files an operating system leaves in a folder (`__MACOSX`,
`.DS_Store`, `Thumbs.db`), as the folder format now rules; and the schema pin moves to serial 168. Upgrade from 0.69.1;
nothing you call is renamed.

### Changed

- **Schema pin to serial 168** (`v0.34.1-dist.168`), and the folder format to 0.3.33: an exported `world.json` now says
  `"format_version": "0.3.33"`, its one changed byte. The standard now says any text field may hold Markdown, which a
  reader shows as it is or draws (never raw HTML, never a fetched image); this package hands a text over as it is, so a
  game that draws one runs the standard's 26 cases (`fixtures/folder-reader/markdown-in-text.cases.json`). A calendar
  may carry an `x_identity_key`, so two worlds' dates can be told comparable (`profiles/identity.md`, 29 cases);
  nothing here compares two worlds' dates. A saved `by-links-3d` Map may say where the method's 0 lies
  (`x_layout.settings.origin`, three whole numbers), so a tool can hand its Pins back as `held`, each less `origin`, at
  a held unit of 1; nothing here saves or reads back such a Map. The method's fixture holds one case more, 117, which
  the layout already answered as written. The generated models changed in their serial stamp only.
- **`OWCharter` passes on one more sentence of the charter profile**: a world's house rules may narrow what an AI does
  in the world, never rule its connection to it (the credentials it holds, where it keeps them, and the address, world
  and headers its calls carry). A game that hands a Charter to an AI tells it so. No answer moves.

### Fixed

- **A world file leaves out `__MACOSX`, `.DS_Store` and `Thumbs.db`** at any depth, `records/` and `media/` included,
  as the folder format's OW-4 now rules: the operating system writes them, never a producer. `OWWorldArchive.Pack` no
  longer carries them (`Thumbs.db` and anything under `records/` went in before), and `OWFolderExport` names a Map's
  image served under one of them `<map id>.img` and refuses a Map whose id is one as a folder name (a media problem
  line). A reader already ignored them; any other name, `thumbs.db` included, keeps what it had.

## [0.69.1] - 2026-12-16

A patch release. The image and file tickets send the client's name, as the element writes do, and Windrose's
links in the tools list carry `{from}`. Upgrade from 0.69.0; nothing you call is renamed.

### Changed

- **The image and file tickets name the client.** `CreateMediaTicketAsync` (so `UploadImageAsync` too) and
  `CreateFileTicketAsync` (so `UploadFileAsync` too) now send `X-OW-Client` with the client's name
  (`OWClientConfig.Client`, or `unity-sdk` when none is given), as the element writes do. The server's API document
  declares the header on `POST /media/ticket` and the 22 `POST /{type}/{id}/files` routes, and the server names the
  tool in its record of a ticket refused at a world's daily count. Nothing the server answers changes. Parity with the
  TypeScript SDK 4.256.7, its test vector ported.
- **`OWTools` repinned at the tools list's `c49b245`: Windrose's links carry `{from}`.** Its world and element links
  now end in `&from={from}`, which `OWOpeners.For` fills as it fills every other row's, so Windrose can tell a press
  from onlyworlds.com. Still eight rows (tools.json sha256 `8a9d4be3…`), the same pin as the TypeScript SDK 4.258.1.
- Tests only: the wire fixture refetched from the server's API document (`a56c47f90a30`), which declares `X-OW-Client`
  on the image and file ticket routes; no route, body key or error code moved.

## [0.69.0] - 2026-12-15

A minor release because 21 request and response types are no longer `[Serializable]` (below), which changes what
one of them saves when a game holds it in an Inspector field. With it, Unity 6000.7's serialization analyzer no
longer warns on the package. Tested on Unity 6000.0, 6000.4 and 6000.7.

### Changed

- **21 request and response types are no longer `[Serializable]`**: `OWAccountWorldCreate`, `OWWorldKeyRow`,
  `OWMintedKey`, `OWAiUse`, `OWAiAskAnswer`, `OWAiSortAnswer`, `OWBacklinks`, `OWBacklinkRow`, `OWBacklinkCount`,
  `OWFrontDoor`, `OWJoinPreview`, `OWJoined`, `OWChange`, `OWChangesPage`, `OWProposal`, `OWProposalAccepted`,
  `OWReviewed`, `OWProposalConflict`, `OWWorldLinkCreate`, `OWWorldLink` and `OWWorldLinkCreated`. Unity could never
  save their nullable, dictionary and `JToken` fields, and Unity 6000.7's serialization analyzer warned on each of them
  (35 warnings in the console when the package compiled); nothing in the package serialized these types with Unity.
  Reading and writing them as JSON is unchanged: the SDK uses Newtonsoft, which does not look at the attribute. If you
  kept one of these types in an Inspector field of your own, Unity no longer saves that field; keep the values you
  need in your own serializable fields, or the JSON text from `OWJson.Serialize`. A test pins the absence.

## [0.68.2] - 2026-12-15

A patch release. Validation gives an era whose direction is anything but `"down"` the up check, as the reading
already counts it, so an era running up with its end before its start is reported. `OWApiError.Limit` documents the
three world totals onlyworlds.com now refuses a write past. Upgrade from 0.68.1; nothing you call is renamed.

### Changed

- **`OWApiError.Limit` names a world's three totals**: keel now refuses a write that would take a world past 50,000
  elements, 16 MB of text or 250,000 links with a 422 whose `limit` is `world_elements`, `world_bytes` or
  `world_links` (the numbers are in the API document's `info.x-ow-limits`). The reading was already an open string;
  its documentation names the three, and a test reads each with no element predicate claiming it.

### Fixed

- **Validation gives an era whose direction is anything but `"down"` the up check**: its end must come after its
  start, as the reading already counts it up. Parity with the TypeScript SDK 4.256.4.

## [0.68.1] - 2026-12-15

A patch release for the calendar. An open era now ends at the next era whose direction is anything but `"down"`,
so a step past such an era's end is in no era instead of the open one, and validation no longer reports the two as
overlapping. Calendar arithmetic near the ends of a long is exact or refused, never a wrapped number: a year near the
top reads exactly, a typed date past the range is refused instead of landing in the wrong era, and `YearStartStep`,
`AbsYearForEraYear` and `DisplayYear` throw `OverflowException` where the answer does not fit a long. The schema pin
moves to serial 165, whose calendar cases this package already read as written. Upgrade from 0.68.0; nothing you call
is renamed.

### Changed

- **Schema pin to serial 165** (`v0.34.1-dist.165`). The calendar profile now says that `{era}` prints an era's
  `abbrev`, or its `name` when the `abbrev` is absent, and that an optional key of the wrong kind reads as absent: an
  era's `direction` is down only when it is the string `"down"` and its `restart` off only when it is `false`, and an
  `abbrev` or a `step_name` that is not a string is ignored and counts toward no size bound. Its steps 4 and 5 now say
  what every reader here already did: an `up` era holds the steps from its `start` up to its `end`, which is not in it,
  and a `down` era the steps below its pivot down to its `end`, which is; an `up` era without `end` runs to the next
  `up` era in order of `start`; and a line closes up around an empty token in three passes. Its fixture holds 30 new
  cases, 221 in all, which `OWCalendar` reads as written with the open era's end below. No schema file moved and the
  folder format stays 0.3.32. Nothing else changes in a reader; the generated models changed in their serial stamp
  only.

### Fixed

- **An open era ends at the next era that is not down.** An era with no `end` runs to the start of the next era whose
  `direction` is anything but the string `"down"`: `"sideways"`, `"DOWN"`, a number, an object, absent or null all end
  it, and a down era is still passed over. In the reading (`OWCalendar.FormatStep`, `BreakdownStep`, `EraForStep`,
  `ResolveEraDomains`) an era whose direction was another word, such as `"sideways"`, used to leave the open era
  before it running on, so a step past that era's `end` was read in the open one; it is now in no era. In validation
  the open era and the later one were reported as overlapping, by `OWCalendar.Validate` for such a word and by
  `OWCalendar.ValidateValue` for any direction but absent, null or `"up"` (a number, an object, `"sideways"`); both
  now find no overlap there. Parity with serial 164's calendar fixture.
- **Calendar integers are exact or absent near the ends of a long, never wrapped.** Before, a year whose first step
  lies past a long wrapped to a step of the other sign (year 1372 of a year of 2^53 - 1 steps opened at a negative
  step), and so did the month starts and parsed dates in it; a step near either end of the range read a wrong year
  (`OWCalendar.AbsoluteYear` answered 11024 for the top step where the year is 1024, and 0 for any step past 9.2e18 on
  a calendar of one step a year, so `DisplayYear`, `WeekdayForStep` and a `ParseDate` with such a `now` were wrong
  too); a leap rule with an `offset` gave a wrong `YearLength` and `IntercalaryInYear` for years near ±2^63; and a year
  read through an era could flip sign, so `ParseDate` read a date below the range as one inside the era named. Now
  every answer that fits a long is exact, and one that does not has none: `MonthStartSteps` answers an empty list for
  such a year, `ParseDate` the error `unrecognized: "<the input>"` (the kind a number past a long already gets), and
  `YearStartStep`, `AbsYearForEraYear` and `DisplayYear` throw `OverflowException`. On a year of 2^53 - 1 steps that
  is year 1025 and -1025 on; on a year of 365 days, years past about ±2.5 × 10^16. The TypeScript SDK answers rounded
  numbers there. `FormatDuration(cfg, long.MinValue)` no longer throws: it speaks the span as the `double` overload does.

## [0.68.0] - 2026-12-14

A minor release because it adds public API (below): a world key bound to the token that minted it
(`MintWorldKeyAsync(worldId, bound: true)`, with `Bound` and `Ended` on a key's row), `{from}` in an Open with link,
and `OWWorldCache.Syncing`. An element write now leaves the platform's marks out, a tools row the SDK cannot read is
left out and named while the rest of the menu answers, a second sync on a cache already syncing is refused, and
`OWEdit.CommitAsync` keeps a change made while its patch is in flight. It follows the standard to serial 163.

### Added

- **`MintWorldKeyAsync(worldId, bound: true)`: a key bound to the token that minted it.** Such a key is never passed
  to the tool's newest token, and revoking its own token revokes it. Sent only when given, true or false. The server
  refuses `bound` together with `keep` (422), and for a token that keeps its keys; the client sends both as given and
  leaves both rules to it. The new parameter comes last, so a call that passes the others by position keeps working.
- **`Bound` and `Ended` on a world key's row** (`OWWorldKeyRow`, so `OWMintedKey` too), and **`Ended` on the keys of
  an account world's row** (`OWAccountWorldKey`, read by `ListAccountWorldsAsync` and `CreateAccountWorldAsync`).
  `Ended` is true for a key that is not kept and whose sign-in token has reached its end; `Revoked` keeps its own
  meaning. A request with such a key answers 401 `key_revoked`, "This key ended with its sign-in. Sign in again for a
  new key.", which `OWApiError.NeedsSignIn` reads true. `MintWorldKeyAsync`'s doc also says the server's other new
  rule: `keep: true` from a token that has an end is refused with a 422. Parity with the TypeScript SDK 4.252.0, its
  test vector ported.
- **`{from}` in an Open with link template: a tool learns which menu a reader pressed.** A tools row's `open.world`
  or `open.element` may hold `{from}` as the whole value of one query parameter (`?NAME={from}` or `&NAME={from}`,
  then `&`, `#` or the end, at most once). `OWOpeners.For` fills it with `OWOpenerSurface.Tool`, percent-encoded
  (`A-Z a-z 0-9 - . _ ~` kept, every other UTF-8 byte as `%XX`), before `{world}`, `{type}` and `{id}`; when `Tool` is
  null or empty, the parameter is dropped with its separator, and a `?` left dangling or an `&` left first is mended
  (`X?from={from}&a=1` opens `X?a=1`). Any other use of `{from}` refuses the row with an `ArgumentException` naming
  it. A game that draws the menu sets `Tool` to its own client name to be named in the links. Parity with the
  TypeScript SDK 4.253.0: the shared Open with fixture holds 15 new cases, the same bytes as the TypeScript and Python
  packages' copies.
- **`OWWorldCache.Syncing`**: true while an `OWSync` sync is in flight on the cache, from before its first request to
  its answer or its throw. Not serialized.

### Changed

- **`OWOpeners.For` leaves out a tools row it cannot read, and answers the rest of the menu.** A row that is not an
  object, has no id or name, or carries an `open` value outside the tools list's format (a link template that is
  refused, a `needs`, `element_skips`, `element_types`, `opens_public` or `worlds` it does not allow) no longer throws
  and takes the whole menu away: that row is left out, and the menu is answered as if it were not in the list. A row
  left out is never silent: the new `OWOpenersOptions.OnSkip` is called once for each, in the list's order, with an
  `OWOpenerSkip` (`Id`, `Index`, `Reason`: the row's id when it has one, else null, its place in the list, and what is
  wrong with it); with no `OnSkip`, the call names every row left out in one `Debug.LogWarning` line.
  `OWTool.FromJson(JArray)` no longer throws on a row it cannot read either: the row keeps its place as an `OWTool`
  whose new `Fault` says why, and `OWOpeners.For` leaves it out at that place (`OWTool.FromJson(JObject)`, one row
  read alone, still throws). A caller's own mistakes (the address, the kind, the surface, the options, a null
  `tools`) are still refused. Parity with the TypeScript SDK 4.256.0, its test vector ported.
- **An element write leaves the platform's marks out.** The marks are `hidden`, `known_of` and `x_served_trimmed`
  (schema-dist's `server_fields.json`, list `marks`): each is the platform's word about a copy it served, never a value
  a person wrote, so `CreateAsync`, `UpsertAsync`, `PatchAsync`, `BulkAsync` and `ProposeAsync` no longer send
  `x_served_trimmed`, as they already left out `known_of`; `OWPayload.ReadOnlyFields` now lists both, and an `OWEdit`
  never sends them. A mark is not an extension whatever its prefix: every other `x_*` key still goes as given.
  `hidden` goes only on a create (`CreateAsync`, `UpsertAsync`, `BulkAsync`), where `hidden: true` makes the element
  hidden; `PatchAsync` and `ProposeAsync` now leave it out, since an update ignores it. Nothing is lost: the fields a
  mark names (`characters`, `narrator`) stay in the body, so a trimmed list sent back keeps what the writer cannot see,
  and `left_out_seal` goes back as served. A whole body read and sent back no longer meets the server's 422 naming
  `x_served_trimmed`; `OWApiError.IsServedTrimmedNotWritable` now comes only from a hand-made `RequestAsync`. Parity
  with the TypeScript SDK 4.255.0, its test vector ported.
- **Schema pin to serial 163** (`v0.34.1-dist.163`; serials 161 and 162 before it) and folder exports stamp
  `format_version` 0.3.32. Serial 161: the standard now rules that a multi-link's order is part of its value: the same
  ids in another
  order are another value, and a tool that decides whether a list has changed compares it place by place. `OWEdit`
  already did, so a reorder alone is sent; a test now holds it to the standard's cases. The address profile gains
  eight cases (`ow://Event` refuses as `bad_world`; a read at or past the end of a text finds nothing), which
  `OWAddress` already answered. Serial 162 moves the README's and the message page's wording and the Markdown
  profile, which this package does not read. Serial 163: the message profile's fixture holds eight room-mark cases,
  131 in all: a message carrying the room mark (`x_room_of`) is read as any other, which `OWMessage` already did.
  Nothing changes in a reader; the generated models changed in their serial stamp only.

- **Schema pin to serial 160** (`v0.34.1-dist.160`). One phrase in the presentation file `phrases.json` changes: read
  from the Character, the protagonist link now says "protagonist of". This package does not read that file. No schema
  file moved; the generated models changed in their serial stamp only.

- **`OWTools` repinned at the tools list's `626e166`: Windrose opens on its two worlds.** Its row now opens a world
  (`?world={world}`) and an element (`&element={id}`), needs nothing, skips rooms, hidden and proposed elements, and
  lists the two worlds it carries in `open.worlds`, so `OWOpeners.For` offers it only on Sikelia and Moppetopia and
  on their elements; its client name is `windrose`. Still eight rows (tools.json sha256 `eb1b0ce5…`), the same pin
  as the TypeScript SDK 4.253.0.

### Fixed

- **A second sync on a cache already syncing is refused, nothing sent.** `OWSync.BaselineAsync` and
  `IncrementalAsync` let two syncs run on one cache at once (a scene starts a sync, the next starts another before the
  first has answered). The two walks interleaved on one copy, and when the first threw after the second had answered
  (a dropped connection, a 500, a cancel), the first put the cache back as it had held it: the game read an older
  world after a sync that reported success, until the next sync. A sync asked while another is in flight now throws
  `InvalidOperationException` ("A sync is already in flight on the cache ... Nothing was sent."), as a read-only
  cache already does, and leaves the first to finish. The mark is cleared on every way out, a throw and a cancel
  included, so the next sync is accepted. The Unreal and Godot SDKs refuse the same way.

- **`OWEdit.CommitAsync` no longer loses a change made while its patch is in flight.** A commit awaits the server's
  answer, and a game can change the element meanwhile (a frame later, another system). The session used to re-base
  on the element as it was when the answer arrived, so that change counted as already saved and was never sent. It
  now re-bases on the element as it was when the patch was built, what was sent, so the change is still pending and
  goes in the next commit. The read's `left_out_seal` is kept as it was read. A commit that throws still leaves every
  edit pending.

### Documented

- The wire test's copy of the platform's API document is refetched: a world key's mint now takes `bound`, its answer
  and the made key's row carry `bound` and `ended`, and the key on a created world's row carries `ended`. The wire
  test now holds `MintWorldKeyAsync`'s body and the made key's row (`OWWorldKeyRow`) to them.
- `PatchWorldAsync` states the server's current rule for a co-builder (every writable field but `owner_character`,
  with `source`, `producer` and extension keys), where it named an older, narrower one. `CreateAccountWorldAsync`
  says a game's worlds-only sign-in token is refused there, and that the server takes an `Idempotency-Key` on it
  which this client, as the TypeScript SDK's, chooses not to send.
- The README says how to end a call with the MonoBehaviour that started it: pass its `destroyCancellationToken`, and
  the transport aborts the request when the object is destroyed.

## [0.67.0] - 2026-12-12

A minor release because it adds public API (below): the server can keep a key's place in the change feed,
read with `ChangesAsync(OWKept.Place)` and moved with `KeepMyPlaceAsync`, and a tools list row may name the only
worlds its links open (`OWToolOpen.Worlds`). It also follows the standard to serial 159, refetches the API document
the wire test holds the client to, and says what `OWFileAddedBy.Name` holds for a reader who sees no usernames.

### Added

- **The kept place: the server can keep a key's place in the change feed**, for a session that keeps nothing itself
  (the platform's of 2026-12-12). `ChangesAsync(OWKept.Place)` reads from that place (`since=kept`), and each such page
  carries `OWChangesPage.Kept` (`OWKept`: `From` is `kept`, `newest` or `walk`; `Why` is null or `nothing_kept`,
  `past_head`, `role` or `view`; `Token`). Once a walk is taken in, `KeepMyPlaceAsync(cursor)` sends the last page's
  cursor to `POST /me/kept` and answers `OWKeptMove` (`Moved`, `Why`, `KeptCursor`): `Moved` false is an answer with its
  reason, never an error. A classic ten-digit key and the practice world's key keep no place (422); an account token
  and a keyless client are refused before anything is sent. `GetMeAsync`'s answer now carries `kept_cursor`, the place
  as an ordinary cursor (its doc says so; the answer is the body as served). A reader that keeps its own copy of a world
  keeps a plain cursor of its own, as before. Parity with the TypeScript SDK 4.251.0, its test vector ported.
- **`OWToolOpen.Worlds`: a tools list row may name the only worlds its links open.** The tools list's new optional key
  `open.worlds` is a non-empty list of distinct world ids in lower case, for a tool that carries a few worlds of its
  own. `OWOpeners.For` offers such a row only on a listed world and on an element of one, for a member and on a public
  page alike, and leaves it out elsewhere; the address's world is read in either case. Left out or `null`, a row opens
  any world, as before. A `worlds` that is not `null` or such a list is refused as a row that is not one.
  `OWTool.FromJson` reads the key, and a new `OWToolOpen` constructor takes it. Parity with the TypeScript SDK 4.250.0:
  the shared Open with fixture holds 14 new cases, the same bytes as the TypeScript and Python packages' copies.

### Documented

- **`OWFileAddedBy.Name` says what a reader who sees no usernames is served.** On onlyworlds.com a reader the world's
  member list shows no usernames (anyone but the owner and the co-builders) reads "a member" for a person member's file
  and "the owner" for the owner's own, since 2026-12-11. `Membership` and `Owner` say whose file it is; the name is for
  showing. Parity with the TypeScript SDK's note on `OwFileAddedBy.name`. No code changed.
- The wire test's copy of the platform's API document is refetched: the document now lists `left_out_seal` on every
  element it serves and `may_change_character` on the account's answer, both of which this package already reads.
  Refetched again for the kept place (`POST /me/kept`, a walk's `kept`, `kept_cursor` on `GET /me`), which the
  wire test now holds `KeepMyPlaceAsync`, `OWKept` and `OWKeptMove` to.

### Changed

- **Schema pin to serial 159** (`v0.34.1-dist.159`). The standard adds a presentation file, `phrases.json`: a short
  phrase for each end of a link field, for a tool that draws links as lines. This package does not read it. No schema
  file moved; the generated models changed in their serial stamp only.

## [0.66.1] - 2026-12-11

A patch release: no call added. `OWElement.Extensions` reads an extension key that holds `null` as the key left out,
as the standard's serial 158 now rules; folder exports stamp format 0.3.31.

### Changed

- **Schema pin to serial 158** (`v0.34.1-dist.158`) and folder exports stamp `format_version` 0.3.31. The standard
  now rules that an extension key holding `null` reads as the key left out (a reader reads the two alike; a writer may
  keep the `null` or leave the key out), and lists `date_labels`, a key the platform's MCP server adds to a body it
  serves, as derived: not a field of the world, never sent in a write. No schema file moved; the generated models
  changed in their serial stamp only, and `OWElementTypes.IsOwnField` already left `date_labels` out.
- **`OWElement.Extensions` no longer lists an extension key that holds `null`**, so an element read with
  `"x_mood": null` shows the same extensions as one read without the key, as the standard's new rule asks. The element
  still holds the key, so a write of the whole element or a folder sends it back as it was read. Only `null` is
  left out: an extension key holding `""`, `[]` or `{}` is listed with its value, and a key without an extension prefix
  is listed whatever it holds. A test replays the standard's cases (`null-extension-key.cases.json`).
- `OWApiError.IsNotAuthor`'s summary names the one exception onlyworlds.com now makes: a contributor whose owner gave
  them the right may change the Character they play (`may_change_character` on `GetMeAsync`'s body), never delete it,
  and that delete answers this same 403. Parity with the TypeScript SDK 4.245.0.

## [0.66.0] - 2026-12-10

A minor release because it adds public API: a seat names its newest key (below). It also sends the read's seal back
on a patch, follows the standard to serial 157, and follows the API's removal of `adopt`.

### Added

- **A seat says when its newest key was issued, who asked for it, and how many keys it has had.** `OWSeat` (from
  `ListSeatsAsync`) reads three fields the API now serves on an AI seat's row: `KeyIssuedAt` (ISO 8601, UTC, as served,
  or null when not known), `KeyIssuedBy` (`owner`, `join`, or the membership id of the member who asked; null when not
  known, as on a seat whose newest key is older than the API's record) and `KeysIssued` (the count, its first key
  included). `GetMembersAsync` already passes them through as served.

### Fixed

- **`OWEdit.BuildPatch` sends the read's `left_out_seal` with any change.** onlyworlds.com now serves the seal on a
  copy of an element read by a guest, a contributor or an AI seat, and asks for it back with the values that copy
  served: the write then keeps a link that was hidden from you when you read and has been shown since. The seal never
  changes between a read and an edit, so the patch left it out; it now rides every non-empty patch made from a copy
  that has one (an empty patch still sends nothing). `ChangedFields` does not name it. A PUT of a whole element and
  a folder's bodies already kept the key.

### Changed

- **Schema pin to serial 157** (`v0.34.1-dist.157`): prose only. The standard's README now says onlyworlds.com serves
  `left_out_seal`, and its report profile no longer says a keeper may move an element's maker. No schema file moved;
  the generated models changed in their serial stamp only.
- The API test fixture is refetched from the live document: `POST /{type}/{id}/adopt` has left the API (it answers
  404), which `AdoptAsync` already expected since 0.65.0, and the seat rows carry the three fields above.

## [0.65.0] - 2026-12-09

A minor release because a public call changes what it does: `OWClient.AdoptAsync` no longer sends, since the API
no longer moves an element's maker (below). Nothing is added.

### Deprecated

- **`OWClient.AdoptAsync` refuses before sending, and is deprecated.** The API no longer changes who made an element:
  `created_by` is set when an element is made and never changes after, and `POST /{type}/{id}/adopt` is being removed.
  `AdoptAsync` now throws an `InvalidOperationException` for every call, reads none of its arguments and sends nothing,
  so no caller meets a bare 404 when the route is gone. It has no replacement. It is marked `[Obsolete("Since 0.65.0.
  Leaves in 1.0. ...")]`, a warning, and the name stays, as this refusal, until 1.0. Parity with the TypeScript SDK
  4.242.0, whose `adopt` throws a `TypeError` in the same words.

## [0.64.3] - 2026-12-09

A patch release: no public API is added. Reading a large `.owworld` file is faster, most of all in a browser: a
20,930-entry world read in 1.2 to 2.1 s in a web player where it took 4.6 to 6.2 s. What is read and what is refused
are unchanged.

### Changed

- `OWWorldArchive.Read` is faster on a large world, most of all in a browser: a name's case fold answers ASCII
  without searching Unicode's table, each folder above a path is folded once rather than once per path under it, and
  a stored entry is read from the archive's own stream in order instead of seeking back to its local header (whose
  signature is still checked). What is read and what is refused are unchanged.

## [0.64.2] - 2026-12-09

A patch release: no public API is added. One id given to the folder writer under two or more types is written under
none of them, the writer naming it; an agent client sends `X-OW-Agent` on hide, unhide, propose, accept and review.
The schema pin moves to `v0.34.1-dist.156` and folder exports stamp `format_version` 0.3.30. Parity with the
TypeScript SDK 4.241.0.

### Changed

- Schema pin to `v0.34.1-dist.156` (`8dd364d`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 156). No
  field or type moved, so the generated models change only in their header lines. Folder exports now stamp
  `format_version` 0.3.30, the version that says a world file's name check refuses the 22 device names and no other
  (`com0`, `lpt0` and `com` or `lpt` with a superscript digit are written), that an id given twice in one type is one
  element, as it was last given, that an id given under two or more types is written under none of them (the entry
  under Fixed), and that of three or more elements still one name once folded, a writer names at least the two whose
  ids come first in code point order. The folder writer already did all four, so nothing it writes changes. Its
  shared cases grow to 39 refused and 16 written ids (`unsafe-ids.cases.json`) and 21 and 12 (`case-collide.cases.json`),
  and `one-id-twice.cases.json` (3 and 5) is now read from the vendored distribution, held to its `MANIFEST.json`, in
  place of the copy the tests held. Every row passes.

### Fixed

- **One id given to the folder writer under two or more types is written under none of them, and the writer names
  it** (folder spec §4, ruled for the next serial: those are two elements, since an element does not change its type,
  and a writer cannot pick one). Before, `OWFolderWriter.Write` wrote one file in each type folder
  (`elements/character/ann--dup1.json` and `elements/location/bob--dup1.json`), a folder whose reader then serves the
  first and skips the second as a duplicate. Now the batch is refused before any file is written, with an
  `OWFolderFormatException` naming the id and its types in ordinal order: `Element id dup1 was given under both
  character and location; nothing was written.` (three or more: `under character, location and pin`). Within one type
  a repeated id still keeps its last body. Only the batch is checked: a file of that id under another type already in
  the folder is not. `OWFolderExport.ExportAsync` already refused it, in its own words. The shared cases
  (`one-id-twice.cases.json`, eight) are the distribution's since serial 156 (above).
- **An agent client says so on hide, unhide, propose, accept and review too.** With `Agent = true`, `HideAsync`,
  `UnhideAsync`, `ProposeAsync`, `AcceptProposalAsync` and `ReviewNewElementAsync` now send `X-OW-Agent`, which
  onlyworlds.com's API document declares on them, so a proposal records the agent's door (`via`) instead of `api`,
  and a hide or an unhide records it as its `set_via` or `cleared_via`, as an element write does. `X-OW-Client` still
  goes on propose, accept and review and not on hide or unhide. `DeclineProposalAsync`, `WithdrawProposalAsync`,
  `SetMyCharacterAsync` and the account routes still send none: the document declares it on none of them. A client
  without `Agent` sends what it sent before. The wire test now holds the other way too: every call an agent client
  makes to an operation the document declares `X-OW-Agent` on carries it, read per operation from the document (it
  failed on these five before the fix). Parity with the TypeScript SDK 4.240.3, its test vectors ported.
- `OWFolderElement.Path`'s doc said the path is always absolute. It now says which path it holds: from
  `OWFolderReader.Read`, the folder path as given joined with the file's (absolute only when that folder path is);
  from `OWFolderReader.ReadEntries` and an `.owworld` read, the path inside the world, forward slashes
  (`elements/character/x.json`). The values did not change.

## [0.64.1] - 2026-12-09

A patch release: no public API is added and nothing a game sends changes. The schema pin moves two serials, to
`v0.34.1-dist.155`, and folder exports stamp `format_version` 0.3.29; a copy's `left_out_seal`, which the platform
does not serve yet, is held by a test to stay with its copy. Parity with the TypeScript SDK 4.240.0.

### Changed

- Schema pin to `v0.34.1-dist.155` (`9c80552`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 155). No
  field or type moved, so the generated models change only in their header lines. `server_fields.json` gains a fourth
  list, `sent_back`: the keys a tool sends back with a write. Its one key, `left_out_seal`, is an opaque string the
  platform will put in a copy of an element served to a reader who is not served all of the world; it names, sealed,
  the ids that copy leaves out, and it is not a field of the world (the own-fields cases gain a 15th saying so).
  Folder exports now stamp `format_version` 0.3.29, the version that lets an element's file keep the key with that
  copy's values. For a game nothing changes in what the package sends: a read element's `left_out_seal` stays with
  its copy, through the folder reader and writer, an export and a write's body, as any key the package does not know
  does; a test now holds it, from the dist's own case. The platform does not serve the key yet.
- Schema pin to `v0.34.1-dist.154` (`78a0252`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 154). No
  field or type moved, so the generated models change only in their header lines. The folder writers' shared
  unsafe-id cases now write two more ids (`abc` with U+FFFD, `abc` with an emoji: 24 refused, 7 written), and the two
  ids holding half of a surrogate pair move to a file of their own. Folder exports now stamp `format_version` 0.3.28,
  the version that says a world file's name check refuses a name that is not well-formed Unicode; the writer already
  refused such an id, so nothing else a writer writes changed.
- The writer's shared cases gain `lone-surrogate-ids.cases.json` from the vendored schema-dist (held to its
  `MANIFEST.json`, 2 refused). The package's JSON reader turns half of a surrogate pair into U+FFFD, so a row read
  from the file cannot carry the half to the writer: the test builds the two ids in C#, checks each against the
  file's own spelling, and the writer refuses both in the file's words, with nothing written.
- A test now holds that a refused answer's row whose `output_tokens` is written `1e3` is kept, as 1000, beside the
  `7.0` row already held; `1.5` and 2^53 written with a fraction are left out. The reader already did this, so no
  behaviour changed. Parity with the TypeScript SDK 4.238.0 (`403e903`), its test vector ported.

## [0.64.0] - 2026-12-07

A minor release because it adds public API (below). A refused link now names the element it points at
(`OWApiError.LinkTarget`), an AI use's refused answers are read (`OWApiError.Refusals`), a failed bulk slot's error
carries the fields refusal and the refusals, and the wire test fails on any key of the server's error answer the
package neither reads nor names. Parity with the TypeScript SDK 4.237.0.

### Added

- **`OWApiError.LinkTarget`: the element a refused link names.** A 400 `invalid_link` carries `target_type` (the
  element's type slug) and `target_id`, and `LinkTarget` reads them as an `OWLinkTarget` (`Type`, `Id`); null for any
  other error, or when either key is missing. A failed bulk slot carries the two keys on `OWApiErrorBody`
  (`TargetType`, `TargetId`). The server answers alike for an element the world does not hold and one the caller may
  not link to, so `LinkTarget` names the element and never says which. Parity with the TypeScript SDK 4.237.0, its
  test vector ported.
- **`OWApiError.Refusals`: the answers an AI use refused.** On a 422 `answer_not_parsed` from a use the server reads
  itself (`lens`, `subs-captain`), each answer it refused, in order, as an `OWAiRefusal` (`Word`, the provider's
  `StopReason`, `OutputTokens`), so an answer cut off at `max_tokens` reads apart from one that finished in the wrong
  shape. Never the answer's text. Null for any other error, or when the server sends no list; a row not in that shape
  is left out. `OutputTokens` is read as a whole number, `7.0` included, as JSON Schema's `integer` admits it. Parity
  with the TypeScript SDK 4.145.0, its test vector ported.
- **A failed bulk slot's `OWApiErrorBody` carries the fields refusal and the refusals**: `UnknownFields`,
  `TypesWithField` and `AllowedFields` (as `OWApiError.FieldsRefusal` reads them on a thrown error), and `Refusals`;
  null when the slot carries none. They are read as the thrown error reads them, so an entry or a row out of shape is
  left out and never fails the rest of the bulk answer. Parity with the TypeScript SDK 4.145.0 and 4.179.0, which
  declare them on `OwErrorBody`.

### Changed

- Tests only: the wire fixture records the error envelope's keys (`error_keys`, the API document's `Error.error`
  properties; `tools/refresh_wire.py` writes them, and `--check` reports the fixture moved when they change), and
  `OWWireContractTests` fails on a key the document declares that `OWApiError` does not read, and on a key it names
  that the document no longer declares. Each key named as read is driven through the client's own error parser on an
  answer that carries it, the keys of a `refusals` row included (`refusals[].word` and its two neighbours: the
  fixture's names go one level down). A second test holds every top-level key but `reason` mapped on
  `OWApiErrorBody`, a failed bulk slot's error. Before this, a new envelope key moved only the fixture's stamp. The
  fixture is refreshed from production (the same document).

## [0.63.0] - 2026-12-06

A minor release because it adds public API (below). A game can ask what links to an element
(`BacklinksAsync`), and whether a key in an element body is one of the world's own fields (`IsOwnField`, with the
server's keys and the extension prefixes as data). The package follows serial 153 of the standard, and folder
exports stamp format 0.3.27. `OWMessage.ThreadOf` lists messages only, and public text names the server as a reader
meets it. Parity with the TypeScript SDK 4.236.0.

### Added

- **`OWClient.BacklinksAsync(type, id, query)`: what links to an element**, one page of the server's
  `GET /{type}/{id}/backlinks`. Its rows (`OWBacklinkRow`) are the elements you can read, of every type, that name the
  element in a link field or as a Pin's `element`: a short head with `Via`, the fields that carry the id, and any
  other key the row carries in `Extra`. The first page adds `Counts` (every type that can link here, zeros included)
  and `Total`. `OWBacklinksQuery` takes `SourceType` (one type), `Field` and `Fields` (with it), `Limit`, `Cursor` and
  `ViewAs`. It reads as `ListAsync` does: a world key, or with `World` set an account token or no key on an open
  world. Parity with the TypeScript SDK 4.235.0, its test vectors ported.
- **`OWElementTypes.IsOwnField(slug, key)`: whether a key in an element body is one of the world's own fields**, the
  rule schema-dist states from serial 153: the fields the schema lists for the type, each under the key it has in a
  body, and any key with an extension prefix, matched as written; never `world`, a key the server adds, or a mark
  (`hidden`, `known_of`, `x_served_trimmed`), whatever its prefix. A type the schema does not know has only its
  prefixed keys. The slug is matched as written, as the TypeScript SDK matches it: `"Character"` is not a slug here,
  though `FieldNames` and the other per-type lists read a slug without case. A tool that shows or publishes an
  element's fields asks it of each key. Beside it, generated from
  the distribution's `server_fields.json`: `ServerFields` (the nine keys the server adds) and `ExtensionPrefixes`
  (`x_`, `atlas_`, `shadow_`). `BaseFieldNames` is unchanged: the base fields and eight of the server's keys (all but
  `doors`). Held to the distribution's 14 own-fields cases. Parity with the TypeScript SDK 4.236.0 (`isOwnField`,
  `SERVER_FIELDS`, `EXTENSION_PREFIXES`).
- `AGENTS.md` in the package: for an AI working in a project that uses it, what the package is, how to try it with no account, where to read next and what not to invent. The README's docs links and `documentationUrl` now point at docs.onlyworlds.com.

### Changed

- `OWClientConfig.World`'s doc comment names `BacklinksAsync` among the reads a client with no key, or an account
  token, makes with `World` set; the refusals that list those reads have named it since `BacklinksAsync` came. Words
  only. Parity with the TypeScript SDK 4.235.1.
- **Public text names the server as a reader meets it.** The doc comments and three messages (`CreateAccountWorldAsync`'s
  and `MintWorldKeyAsync`'s key name refusals, `SignInWithOnlyWorlds`' missing client id) now say "the server" or
  "the API document" where they used the server's internal name. Only the name and the words a sentence needs
  changed; no name in the API was renamed and no behaviour changed beyond the message text. Parity with the
  TypeScript SDK 4.232.1.
- The tests' error bodies carry each error's `doc_url` at docs.onlyworlds.com, as the API now serves it.
- **`OWTools` repinned at the tools list's `56f7b5c`: OnlyWorlds Parlor listed**, a chat room inside your world. It
  opens a world and needs an account, so a public page's world menu says "Needs an account"; it has no element link,
  so on an element `OWOpeners.For` offers its world's link with the state "Opens the world" (on every element type,
  since it skips nothing). Eight rows, where there were seven (tools.json sha256 `0c8ac504…`), the same pin as the
  TypeScript SDK 4.231.3 and the Python package 0.160.3.
- Schema pin to `v0.34.1-dist.151` (`dc3939a`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 151). No
  field or type moved, so the generated models change only in their header lines. The serial rules what a line in a
  world's room hangs on: the test copies of the message, room and views fixtures follow the dist (the message
  fixture's two new thread cases and one addressed case; the room fixture's `hang_cases`, not read here yet).
- **`OWMessage.ThreadOf` lists messages only**, as the message profile reads at serial 151: the root is in its own
  thread only when it is a message, so the thread of a board entry is the messages under it, and a report or any other
  Narrative under the root is walked through and left out (a Note already was). Parity with the published fixture of
  schema-dist dist.151, its two new thread cases the vector, and with the TypeScript SDK 4.232.0.
- Schema pin to `v0.34.1-dist.152` (`1917c0b`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 152). No
  field or type moved, so the generated models change only in their header lines. The serial adds the Markdown
  profile (a world folder as a vault of notes for Obsidian), which this package does not read, and moves the report
  page's docs link to docs.onlyworlds.com; no fixture the tests hold a copy of changed.
- Schema pin to `v0.34.1-dist.153` (`dd42da2`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 153). No
  field or type moved, so the generated models change only in their header lines. The serial publishes
  `server_fields.json`, the keys the server adds to an element it serves, and the cases for which keys of an
  element's body are the world's own fields (folder format 0.3.27, a reading rule). Folder exports now stamp
  `format_version` 0.3.27, as the Python package does from 0.164.0; nothing else a writer writes changed, and a test
  holds the stamp to the pinned folder check's.

## [0.62.0] - 2026-12-03

A minor release because it adds public API (below). A desktop game can now sign its player in with OnlyWorlds
(the browser opens, the player presses Continue, the game reads their worlds), proven against onlyworlds.com, and
follow a world through the change feed on that token. It also reads a visit's days and end, the front door's
Charter text and a seat's talk, and refuses a name that holds half of a surrogate pair.

### Added

- **Sign in with OnlyWorlds for a desktop game, whole: `OWClient.SignInForGameAsync`.** A game's player presses Sign
  in, their browser opens on onlyworlds.com, they press Continue, and the game gets a token that reads their worlds
  (the list of worlds, a world, its elements) and nothing else, for 30 days. The call listens on `127.0.0.1` only, on a
  port the system picks, signs in as OnlyWorlds' one entry for games (`OWSignIn.GamesClientId`, `worlds-only-games`,
  returning to `http://127.0.0.1:<port>/signin/callback`, `OWSignIn.GamesReturnPath`), and asks `world:read` always.
  Only the browser's return that carries this sign-in's state ends the wait; every other request to the port is
  answered 404 and the wait goes on, and a repeat of the return gets the same page with no second exchange, since the
  server ends a token whose code is traded twice. `OWGameSignInOptions`: `OnListening` (the address, shown before the
  browser opens, to open by hand), `OnBrowserFailed`, `OpenUrl` (a launcher that can report a failure;
  `Application.OpenURL` cannot), `Port`, `Timeout` (5 minutes; 1 second to 30 minutes). Cancelling the call's token
  stops it. The player's name is `Account.Username` in the answer.
- **The sign-in's new reasons**: `OWSignInReason.TimedOut`, `Stopped`, `NoListener` (WebGL, Android and iOS answer it
  at once: a web game signs in through the TypeScript SDK in its page), `NoBrowser`, and `NotReadOnly`: an answer that
  is not read-only is never handed back; the call asks the server once to end that token (the token as its own
  Bearer, at most 10 seconds) and fails whatever the server answers.
- **Run In Background is on while the games' sign-in waits**, and the game's own value comes back at every end: the
  exchange goes through Unity's main thread, which a player that pauses in the background does not run while the
  player is in the browser, and the sign-in's code lives 60 seconds.
- `OWSignInResult.ExpiresAtUnix` and `IsExpired(now)`: the token's end as Unix seconds, read from `expires_at` with any
  offset and fractions of a second; check it before using a token kept between runs. `OWSignInResult.ToString()`
  names the account's username and the end, never the token or any part of it.
- `OWApiError.NeedsSignIn`: 401 `key_revoked` or `invalid_credentials`, a signed-in token that is over (ended or
  revoked): offer the sign-in again and keep what was already read. Narrower than `IsAuthError`, which also takes
  `world_gone`.
- **A Sign In sample** (Package Manager, Samples): a whole sign-in and a sign-out that revokes the token, on one
  screen. It opens no browser until its Open Browser box is ticked; the address is shown to open by hand.
- The README's new section, "Signing a player in", says when to open the browser (only on the player's own press),
  how to keep the token, and how to sign out.
- **The change feed on an account token.** `ChangesAsync`, its page and its tip read (`headOnly`), on a client holding
  an account token (`ow_a_`) with `World` set reads that world's feed as the token's grant there, sending the Bearer
  and `world=<id>`: a guest's or a contributor's slice as for their key, a world it cannot read a 404. Without `World`
  it is an `InvalidOperationException`, and nothing is sent; a world key sends as before, with no `world`. `OWSync`
  follows, as it reads through `ChangesAsync`. Keep a cursor per world and per signed-in person. Parity with the
  TypeScript SDK 4.229.0, its test vector ported.
- **The front door carries the Charter's own text.** `OWFrontDoor.CharterText` and `CharterTextMore`, on `GET /me`
  (`OWFrontDoor.Of`) and an AI's join answer (`OWJoined.FrontDoor`): the Charter's description as reading the Law
  serves it to that key, cut to its first 20,000 code points, and true when it was cut (read the rest from the Law).
  `""` and false for an empty description; both null where `Charter` is, and from a server that does not send them.
  Parity with the TypeScript SDK's `OwFrontDoor` (after 4.228.1), its keys held to the server's document.
- **A visit of seven days.** An AI link can be a visit: its seat ends by itself seven days after the AI joins, and its
  key stops working then. `OWWorldLinkCreate.Visit` (an agent link only; true makes it a visit, refused with role
  `co_builder`; sent as given, false too, and left out when null). The answers say so: `OWWorldLink.Visit` (and so
  `OWWorldLinkCreated.Visit`), `OWJoinPreview.VisitDays`, `OWJoinSeat.EndsAt` on an AI's join answer, and
  `OWSeat.EndsAt` on `ListSeatsAsync`'s rows. `GetMeAsync` and `GetMembersAsync` hand on `ends_at` as served. A seat
  whose visit has ended reads active on the roster until the nightly run removes it: read `ends_at`. Parity with the
  TypeScript SDK 4.230.0, its test vector ported.
- **A seat's talk.** `OWSeat.Talk` on `ListSeatsAsync`'s rows: on the seat a talk address made, who it talks with,
  until when, and whether the talk has ended (`OWSeatTalk`: `TalkWith`, `EndsAt`, `Ended`); null on every other seat,
  and from a server that does not send it. A talk address lets a world's owner or a co-builder open one conversation
  between a visitor and one of their own AI seats for seven days; the SDK has no call that makes one. Parity with the
  TypeScript SDK 4.231.0, its test vector ported.

### Changed

- `OWSignInResult.ExpiresAt` and `Scope` say that a game's token (`worlds-only-games`) always ends 720 hours after
  the exchange and is always read-only, as for a client that registered itself (the TypeScript SDK's 4.228.1).
- A keyless client's refusal names `SignInForGameAsync` among the calls that work without a key.

### Fixed

- **A name that holds half of a surrogate pair is refused.** The archive's name check, and so `OWWorldArchive.Pack`
  and the folder writer's id check (`OWFolderWriter.Write`, `WriteElement`), now refuse a name or an id that is not
  well-formed Unicode, in the TypeScript SDK's words (4.227.1): "is not well-formed Unicode: it holds half of a
  surrogate pair". An id built in C# as `"abc\ud800"` was written to disk as `abc` and U+FFFD, so a second element
  whose id is `abc` and U+FFFD wrote over the first one's file; it is now refused with
  `character element id "abc\ud800" cannot be a file name: as "abc\ud800.json" it is not well-formed Unicode: it
  holds half of a surrogate pair.`, the half written as its escape, and nothing is written. A whole pair (an emoji) is
  one character and passes as before. An id that arrives as JSON holding a lone half is already U+FFFD when
  Newtonsoft hands it over, so on that path the check sees the replaced character and the id is written as `abc`
  and U+FFFD, where the other packages refuse it.

## [0.61.5] - 2026-11-30

The writer follows serial 150's rules: an id is checked as `<id>.json` whatever the element's name, and folders
are stamped 0.3.26.

### Changed

- `world.json` is stamped `format_version` 0.3.26 by `OWFolderExport` (`OWFolderExport.FormatVersion`).
- The writer's three case files are read from the vendored schema-dist (`codegen/schema-dist/fixtures/folder-writer/`
  at the repository's root, each held to its `MANIFEST.json`), the same bytes as the TypeScript SDK's and the Python
  package's: `unsafe-ids.cases.json` (24 refused, 5 written), `case-collide.cases.json` (16 and 10, the final sigma
  beside a sigma refused and a code point order pair among the new ones) and `id-tail.cases.json` (9, new as a test,
  `OWIdTailCasesTests`, in place of its hand rows). The copies under `Tests/Editor/Fixtures/` are removed; in an
  installed copy of the package, which has no vendored dist, the three tests are ignored.

### Fixed

- **A new element's id is checked as `<id>.json`, whatever the element's name** (folder format 0.3.26, schema-dist
  serial 150). `OWFolderWriter.Write`, `OWFolderWriter.WriteElement` and `OWFolderExport` checked the file names they
  would write instead, so an element named Bob with the id `con` was written as `bob--con.json`, though `con.json` is
  a Windows device name; any id whose part before its first dot is a device name (`con`, `Con.txt`, `lpt9`) was
  written once it had a name. Such an id is now refused, named or not (`OWFolderFormatException`, reason `name`). No
  other id changes outcome: a file name made from a name holds no character its id does not. A refusal from the
  archive's name check now gives the TypeScript SDK's words, `character element id "con" cannot be a file name: as
  "con.json" it is a Windows device name.` (before, `its file name "con.json" has the Windows reserved name 'con'
  …`). An empty id keeps the writer's own no-id refusal, which says what to do. An element already written under
  such a name is refused when it is written again.

## [0.61.4] - 2026-11-30

Two world folder fixes: two elements whose ids differ only in case are refused rather than written over one another,
and an id ending near a character above U+FFFF is named by its last eight code points.

### Changed

- The TypeScript SDK's and the Python package's shared case-collide cases are followed at their 4.225.0 and 0.159.0
  bytes: 23 cases, two new written ones among them (a final sigma beside a sigma in otherwise different ids, and the
  Kelvin sign beside a k), and all pass.

### Fixed

- **An element id that ends near a character above U+FFFF (an emoji) is named by its last eight code points.** A world
  folder's file name takes the id's last eight characters, and `OWFolderWriter.IdTail` counted UTF-16 units: an emoji
  counted twice, so `a1234567😀` was written as `bob--234567😀.json`, and an id such as `a😀1234567` cut the emoji in
  half and gave a file name with a lone surrogate in it. The folder format now rules the tail in code points (its
  next serial), as the Python package and the Godot and Unreal SDKs count it.

- **Two elements whose ids differ only in case are no longer written over one another.** `OWFolderWriter.Write`,
  `OWFolderWriter.WriteElement` and `OWFolderExport` wrote two elements of one type such as `Ab1` and `ab1` (or `Ä1` and
  `ä1`, `Σ1` and `σ1`) under two file names that Windows and macOS take as one file: the second landed over the first,
  and the folder held one element where two were given, with no error. For ids like these the full-id fallback of the
  collision rule folds like the short name, so the rule cannot separate them. The write is now refused before anything
  is written, with `Reason` `collision` and a message in the same words as the TypeScript and Python packages, naming
  the type, both ids and their file names (`character element ids "Ab1" and "ab1" give the file names "Ab1.json" and
  "ab1.json", which are one name once folded (NFC, then simple case folding), so a case-insensitive disk (NTFS, APFS)
  may keep one file for both.`). Names are compared after NFC and simple case folding, the fold the `.owworld` reader
  already uses, so `ǅ1` and `ǆ1`, `K1` (the Kelvin sign) and `k1`, `ς1` and `σ1`, and an `é1` written two ways (one
  letter, or `e` and an accent) are refused too, while `ß1` and `ss1`, and `İ1` and `i1`, are written as two files.
  Ids that differ in more than case are written as before. The packages' shared cases (`case-collide.cases.json`,
  TypeScript SDK 4.224.1) are held as a test.

## [0.61.3] - 2026-11-28

A refused element id now says why in the same words as the TypeScript and Python packages, and their
shared cases are held as a test.

### Fixed

- **A refused element id now says why in the same words as the TypeScript and Python packages.** An id holding a colon
  or a control character from U+0000 to U+001F was refused in the archive name check's words (`its file name "a:b.json"
  is absolute (a root, a server or a drive)`); the folder writer now checks those itself, in the packages' order (a
  path separator, a colon, a control character, `.` or `..`), and says `it holds a colon.` or `it holds a control
  character.`, with `Reason` `name` (an id such as `a:b` gave `unsafe_path`). The archive's wider name checks still
  follow in their own words, so an id holding U+007F or U+0080 to U+009F, another character Windows refuses or a
  device name is refused as before. An empty id keeps the writer's no-id refusal. The packages' shared cases
  (`unsafe-ids.cases.json`, TypeScript SDK 4.224.0) are held as a test; the one they write and this package refuses,
  `c-` followed by U+007F, is the wider check's.

## [0.61.2] - 2026-11-28

A world folder write refuses an element id that cannot be one file name inside the folder, before writing
anything; an archive or file name holding a C1 control character is refused, as the other OnlyWorlds SDKs refuse it.

### Fixed

- **A world folder write refuses an element id that cannot be one file name inside the folder** (empty, `/`, `\`, a
  colon, a control character, `.` or `..`), before writing anything. The id must be one non-empty segment, and the file
  name made from it must pass the archive's own name checks (folder spec §4.7, OW-16 and OW-22, so a drive, a
  character Windows refuses or a device name is refused too); then its resolved path must lie in its type folder.
  `OWFolderWriter.WriteElement`, `OWFolderWriter.Write` and `OWFolderExport` (from an account or a downloaded world
  file) throw `OWFolderFormatException`, whose message names the type, the id and why in the words of the TypeScript
  and Python packages (`character element id "a/b" cannot be a file name: it holds a path separator, / or \.`) and
  whose `Reason` is `unsafe_path`, or `name` for a name check. A UUID and an id such as `c-1` are written as before.
  An export of a Map whose id is `..` was written with its image left out; it is now refused whole.
- **An archive entry name or element file name holding a C1 control character, U+0080 to U+009F, is refused, as the
  other OnlyWorlds SDKs refuse it** (folder spec §4.7, OW-22: a control character is general category Cc).
  `OWWorldArchive.Read` refused only U+0000 to U+001F and U+007F; it now refuses the archive (`name`), and `Pack` and
  the folder writer's name check refuse such a name too. U+00A0 and above are read as before.

## [0.61.1] - 2026-11-28

An answer whose connection drops while its body comes in says so in the transport's words: the answer was lost
while it was read, with its status. It was already a transport failure, now held by tests against a real socket.

### Fixed

- **An answer cut off while its body is read says so.** `UnityWebRequestTransport` already answered such an answer
  (a body short of its `Content-Length`, a chunked body with no last chunk) as an `OWTransportError`, the TypeScript
  SDK 4.223.1's `OwNetworkError`, but in UnityWebRequest's own words, `Unknown Error`. When a status had been read
  before the connection was lost, the transport's failure (the `InnerException` of the client's `OWTransportError`)
  now reads `GET <url> failed: the answer was lost while it was read (status 200, Unknown Error)`; a request that got
  no status keeps its words (`Cannot connect to destination host`). New tests, `OWCutBodyTests`, hold that a cut-off
  answer is a transport failure, never a value or a parse error, the image upload host's too, against a real socket on
  127.0.0.1; a whole answer read to the end of the connection is the value, and a whole body that is not JSON keeps
  its own error.

## [0.61.0] - 2026-11-28

A game can poll the proposals queue cheaply: an unchanged queue answers without its rows. And the wrong-kind refusal
names a NaN or an infinity by its own name. Parity with the TypeScript SDK 4.221.0 and 4.220.2. A minor release
because it adds public API (below).

### Added

- **A poll of the proposals lists costs little when nothing moved.** `ListProposalsAsync` and `WorldProposalsAsync`
  now answer an `OWProposalPage`, the page they answered (`OWPage<OWProposal>`) with two members: `Etag`, keel's ETag
  exactly as sent (or null), and `Unchanged`, false on every 200. Pass the tag back as `OWProposalQuery.IfNoneMatch`
  and, while nothing in the list moved, keel answers 304 with no body, refunded against the request budget, and the
  call answers `Unchanged` true with no rows: `Data` is **null**, `HasMore` false and `NextCursor` null, so a caller
  who skips `Unchanged` fails at its first read of the rows, never shows an empty queue (the TypeScript SDK's 304
  answer carries no rows either). keel's tag covers the key's whole visible list whatever `State`, `Since`, `Element`
  or `Cursor` asks; a new proposal or mark, a settled one or a lapse moves it. The caller holds the tag; the client
  keeps none, unlike the tip read. An empty `IfNoneMatch` is an `ArgumentException` before anything is sent, and a 304
  to a read that sent no tag is an `OWApiError` (status 304). A caller that names `Task<OWPage<OWProposal>>` itself
  names `Task<OWProposalPage>` now; `var` and `OWPage<OWProposal>` callers compile as before. Parity with the
  TypeScript SDK 4.221.0, its test vectors ported.

### Fixed

- **The wrong-kind refusal names a number that is not finite by its own name.** A NaN or an infinity in an integer or
  a text field was named `null`, as JSON writes it, which read as if `null` had been sent: `create: character.height
  is an integer field; null would be stored as another value.` It now says `NaN would be stored`, and `Infinity` or
  `-Infinity` for the infinities. Parity with the TypeScript SDK 4.220.2, its test vector ported.

## [0.60.1] - 2026-11-28

A date written with its weekday parses back, and a weekday that is not the date's own is refused, naming both.
Parity with the TypeScript SDK 4.220.1. A patch release: no public name moves.

### Fixed

- **A date written with its weekday parses back.** `OWCalendar.ParseDate` read era, month and intercalary names and
  never a weekday's, so a world whose `format` prints `{weekday}` could not read its own dates: `"Moonday, 3 Frost
  454"` answered `unrecognized: "moonday"`. A weekday name is now read after every other name, longest first, as a
  whole word: a word that is both a month's and a weekday's still reads as the month, a name that reads as a number
  is never tried, and a calendar whose names do not match its week's length (it prints no weekday) reads none. A
  weekday that is not the date's own is refused, naming both (`that date falls on Tresk, not Ondel`; `that date has
  no weekday, not 1st` for a day outside the week), and a weekday alone names no date. The separators are unchanged,
  and nothing that parsed before parses differently. Parity with the TypeScript SDK 4.220.1, its test vectors
  ported, with its answers over 400 random calendars with a week (`Tests/Editor/Fixtures/calendar/weekday-parse.json`).
  The calendar parity vectors are re-vendored from the Godot SDK, made from npm 4.220.1 over the same fixture: 132
  parse vectors move, each a weekday's date that now reads.

## [0.60.0] - 2026-11-28

A standard field's value of the wrong kind is refused before sending (2.5, "7" or `true` in an integer field; a
non-string in a text field), where the server took it and stored another value. Parity with the TypeScript SDK
4.220.0. A minor release because it adds public API (below).

### Added

- **`OWElementTypes.IntegerFieldNames`, `IsIntegerField(slug, field)` and `IsTextField(slug, field)`: the kinds a write
  is checked against.** Generated from the schema beside `StringFieldNames`: the integer fields per type, and whether
  a field is an integer or a text field of a type in the standard. `IsTextField` is `IsStringField` plus the pin's
  `element_type`, which the wire carries as text, and answers false for a type outside the standard (where
  `IsStringField` answers the base fields).

### Fixed

- **A value the server would store as another is refused before sending.** The server takes a value of the wrong
  kind with a 200 and changes it: an integer field stores `2.5` as `2`, `"7"` as `7` and `true` as `1`; a text field
  stores a list as `"['a', 'b']"` and `12` as `"12"`. `CreateAsync`, `UpsertAsync`, `PatchAsync`, `BulkAsync` and
  `ProposeAsync` now throw `ArgumentException: patch: character.height is an integer field; 2.5 would be stored as
  another value. Nothing was sent.` (and `... is a text field; 12 is not a string`), the value as `JSON.stringify`
  writes it (a NaN as `null`). An integer field takes a whole number (`2.0` is one) or `null`, a text field a string
  or `null`; extensions, link fields and a type outside the standard are not checked. A typed model already holds
  its kinds. Parity with the TypeScript SDK 4.220.0, its test vector ported.

## [0.59.1] - 2026-11-28

A request body holding a NaN or an infinity is refused by name, where 0.59.0 sent it as `null`, and a body nested past
256 levels is refused before sending. Parity with the TypeScript SDK 4.219.2 and 4.219.3. A patch release: no public
name moves.

### Changed

- **A NaN or an infinity in a request body is refused before sending, by name and with its place**, where 0.59.0 sent
  it as `null`, which cleared the field without a word: keel could not tell it from a `null` that was meant. Any write
  now throws `ArgumentException: a request body holds NaN at x_score, which JSON cannot carry: send a finite number,
  or null to clear the field. Nothing was sent.` The place is read in the body as sent, a list index in brackets
  (`items[1].element.x_weight` in a `BulkAsync`, `fields.x_score` in a `ProposeAsync`). Parity with the TypeScript
  SDK 4.219.2, its test vector ported.
- **A request body nested more than 256 deep is refused before sending**, its top counted as 1, where onlyworlds.com
  stops reading a body: `ArgumentException: a request body is nested more than 256 deep (an object or list at the top
  is depth 1), past what onlyworlds.com reads. Nothing was sent.` It was sent, and answered 422. The envelope counts:
  a bulk item's element sits at depth 4, so an element 200 deep, the most the server stores counted from the
  element, is a body 203 deep and is sent. A value past 200 in an element is still refused by the server, with a 422
  that names its key. A body with both faults is refused for its depth. Parity with the TypeScript SDK 4.219.3, its
  test vector ported (its 200,000-deep case at 10,000: a caller's value past some tens of thousands of levels exhausts
  the runtime's stack in Newtonsoft's own conversion, before the client sees it).

## [0.59.0] - 2026-11-28

An error names the size limit a write passed, on its own and in a bulk item's slot, and a NaN or an infinity in a
request body is sent as `null`, not as a quoted string. Parity with the TypeScript SDK 4.219.0 and 4.219.1. A minor
release because it adds public API (below).

### Added

- **`OWApiError.Limit` names the size limit a write passed, and three predicates read it**: `IsElementTooLarge`
  (`element_bytes`), `IsElementTooManyLinks` (`element_link_ids`) and `IsExtensionsTooLarge` (`extensions_bytes`), and
  `OWApiErrorBody.Limit` for a failed item of a bulk write. The OnlyWorlds API will add `limit` to its three 422
  `invalid_request` refusals for size (an element's size, its links, its extension fields), as a key of the API
  document's `info.x-ow-limits`, where the number and its unit are; the code, `Param` and the message stay as they
  are. `Limit` is an open string, so a value this release does not know is read and no predicate claims it. Until the
  API sends the key, `Limit` is null and the predicates are false: read the message as before. Parity with the
  TypeScript SDK 4.219.0, its test vector ported.

### Changed

- **A body JSON cannot hold is pinned to throw its own error, with nothing sent.** A body that holds itself (a
  dictionary inside itself) throws Newtonsoft's `JsonSerializationException` from the call before any request, never
  an `OWTransportError`, which means a request that got no answer. The package already did this; a test now holds it.
  Parity with the TypeScript SDK 4.219.1, its test vector ported.

### Fixed

- **NaN and the infinities in a request body are sent as `null`**, as `JSON.stringify` writes them and the Godot and
  Unreal SDKs send them. They were sent as the strings `"NaN"`, `"Infinity"` and `"-Infinity"`, a string where a
  number was due. What the SDK keeps and reads back (the cache) is written as before, and the folder writer still
  refuses them.

## [0.58.1] - 2026-11-27

`OWSync` holds an upserted element under its own id, and a 409 from the read of a bodiless upsert is that read's
error rather than a reset, as the Godot and Unreal SDKs do. A patch release: no public name changes.

### Changed

- **`OWSync.IncrementalAsync` holds an upserted element under the id its body carries.** It held every upsert under
  the change row's id, so a body whose own `id` differed was held under an id the element read from the cache did
  not name, and a body with no `id` came back as a model with none. Now the body's own `id` is the key, and a body
  with none takes the row's, written into it, so the cache and the models read from it agree on one id. The Godot
  and Unreal SDKs hold it the same way.
- **A 409 `resync_required` on the read by id of an upsert with no body is that read's error, not a reset.**
  `OWSync.IncrementalAsync` walked the world again on any 409 `resync_required` during the walk, the read of a
  bodiless upsert's element included. The API names that answer for the changes feed only (its `since` parameter), so
  a reset now follows only a feed page's 409; one from the read by id is thrown as the `OWApiError` it is, with the
  cursor left where it was, as any other error from that read already left it, and the next sync reads from there
  again. The Godot and Unreal SDKs answer it the same way.

## [0.58.0] - 2026-11-27

The package makes a written promise about what a release may change, checked on every push, and takes the names
the TypeScript SDK keeps in its 5.0: `GroupOf`, `GroupOrder`, `ColorOfGroup`, `OWGroupColor` and `ResolveCalendar`,
with the old names marked to leave in 1.0. Parity with the TypeScript SDK 4.212.0 to 4.213.0 on calendar bounds,
too-deep world files and a press of Cancel, and every pack now refuses a name its own reader refuses. A minor release
because it adds public API (below).

### Added

- **The names the TypeScript SDK keeps in its 5.0: `groupOf`, `GROUP_ORDER`, `GROUP_COLORS` and `resolveCalendar`.**
  `OWPresentation.GroupOf(type)` answers a type's colour group, its word (`blue` for a Character);
  `OWPresentation.GroupOrder` the four words in the sidecar's order; `OWPresentation.ColorOfGroup(word)` a group's two
  colours as the new struct `OWGroupColor` (`Light`, `Dark`, `For(darkSurface)`). `OWCalendarLens.ResolveCalendar(elements,
  activeId)` resolves a chosen calendar and `OWCalendarLens.ResolveCalendarNeverChosen(elements, fallbackToOnly)` one
  never chosen. Each answers exactly as the name it replaces, which now calls it (see Deprecated). The family names
  always answered the colour words, as `groupOf` does; the TypeScript SDK's own `familyOf` answers its words from
  before 4.102.0 (`agents`, `world`, `abstract`, `temporal`), so the group names are the true twins.

- **The package's written promise, held on every change.** A patch release fixes and a minor release adds; neither
  removes nor renames a public name, and the package keeps to this while it is 0.x. A name that will go is marked first,
  saying since which release, what to use instead and the release it leaves in, and goes no sooner than six months
  later, in 1.0. The README's Versions line says so and links the docs' Stability page. The mark is `[Obsolete("Since
  X.Y.Z. Leaves in 1.0. Use Y.")]`, a warning. `tools/verify_promise.py` holds the package's public names, listed in
  `tools/public-names.json`, and their marks to the promise in a new workflow on every push and pull request, which
  needs no Unity install: Roslyn's parser reads the names from the source (`tools/PublicNames`).
  `tools/mutants_promise.py` watches it fail once for each rule. No release so far has removed or renamed a public name.
- **Parity with the TypeScript SDK 4.213.0: a press of Cancel is `cancelled`.** keel's consent page answers Cancel by
  returning to the registered address with `error=access_denied`, the sign-in's state and no code.
  `OWClient.CompleteSignInAsync` refused that return as `state_mismatch`, which says the page was not reached from this
  sign-in. It now throws `OWSignInError` with the new reason **`OWSignInReason.Cancelled`** (`"cancelled"`): nothing is
  sent and the sign-in has ended, so a game can put the player back where they were. A return with another `error` and
  no code is `failed`, that error as `Code`. A Cancel with another state, or at another page, is still
  `state_mismatch`. The TypeScript SDK's error also hands back the `resume` its storage kept; here the caller holds the
  pending sign-in and whatever it kept beside it, so there is nothing to hand back.

### Changed

- **`OWPresentation.ColorOfType` returns `OWGroupColor?`** (it returned `OWFamilyColor?`), the same two colours. The
  old struct converts from the new one, so `OWFamilyColor? c = OWPresentation.ColorOfType(t)` still compiles, with the
  old struct's deprecation warning. `OWGraph`'s node `Family` is filled by `GroupOf`, the same word.
- **`OWClient.AskAsync` and `OWClient.SortAsync` say when they leave.** Each `[Obsolete]` message now opens `Since
  0.37.0. Leaves in 1.0.` before the call to use instead, `AiAsync`. Both are still a warning, never an error, and keep
  working, unchanged, until 1.0.
- **Parity with the TypeScript SDK 4.212.0: the validator names the size bounds.** `OWCalendar.ValidateValue` and
  `OWCalendar.Validate` now say which of the calendar profile's size bounds a value is past, in the TypeScript SDK's
  words: "A calendar holds at most 256 eras", "A calendar holds at most 64 months", "A week holds at most 64 steps and
  64 names", "A calendar holds at most 16 festival days", "An except list holds at most 8 numbers" (version 2), "A name
  or template holds at most 256 characters" and "A year holds at most 2^53 - 1 steps". One message at most, the first
  bound in that order, after the era checks and before the overlaps. The reader already refused such a value; now the
  validator says why.
- **Parity with the TypeScript SDK 4.212.2: the year bound on a calendar with no months.** `OWCalendar.ValidateValue`
  and `OWCalendar.Validate` now say "A year holds at most 2^53 - 1 steps" when a calendar with no months has a
  `year.steps` past 2^53 - 1, as the reader already refused it.
- **Parity with the TypeScript SDK 4.212.1: a whole count is worded exactly.** `OWCalendar.FormatDuration(CalendarConfig,
  double)` showed a whole count past 2^53 / 100 rounded through `n * 100`, so 9007199254740990 steps read
  9007199254740989 days; a whole count is now shown as it is (the `long` overload already did). A `step_name` that is
  not a string already read as absent here; the TypeScript SDK now reads it the same way, so the two agree.
- **Parity with the TypeScript SDK 4.212.3: a world file refused for a `world.json` nested past 200 levels says it in
  words alone.** The message of `OWWorldArchive.Read`'s refusal no longer carries the `too_deep:` mark; it ends
  "world.json in '…' is nested more than 200 deep.", and the code is `OWFolderFormatException.WorldFault`, which a tool
  reads. The folder reader's refusal and a skipped file's reason keep `too_deep` in their text, as the TypeScript SDK's
  folder route and skip reasons do.
- **`OWWorldArchive.Pack` refuses a `world.json` nested past 200 levels in the same words**, with `Reason` set to
  `not_a_world` and `WorldFault` to `too_deep`, as the TypeScript SDK's `writeWorldFile` refuses it, in a copy and in a
  share. It said "is not valid JSON." before, of a text that
  is valid JSON.
- `Pack` already refused a folder holding `Spatial/` (or `spatial/` with a long s) beside `elements/`, as a copy and as
  a share, with the cause `name_case` and nothing written; the TypeScript SDK 4.212.3's writer now refuses it too, and
  a test holds the shape.

### Deprecated

Each is marked `[Obsolete("Since 0.58.0. Leaves in 1.0. ...")]`, a warning, never an error. Each keeps working,
unchanged, and leaves in 1.0, no sooner than six months after 0.58.0, as the TypeScript SDK drops them in its 5.0.

- **`OWPresentation.FamilyOf`, `FamilyOrder` and `ColorOfFamily`**, in favour of `GroupOf`, `GroupOrder` and
  `ColorOfGroup`: the same words and colours.
- **The struct `OWFamilyColor`** (and its `Light`, `Dark` and `For`), in favour of `OWGroupColor`, the same two colours.
- **`OWCalendarLens.ResolveLens` and `ResolveLensNeverChosen`**, in favour of `ResolveCalendar` and
  `ResolveCalendarNeverChosen`: the same answers ("lens" now names a cut of a world, not a chosen calendar).
- **`OWLayoutByKind.Version` and `OWLayoutAround.Version`**, with nothing in their place: the layout profile's mark
  carries no version key, and a method's word is its version, so read `Method`. `OWLayoutByLinks3d.Version` stays.

### Fixed

- **`OWWorldArchive.Pack` refuses to write a world file its own reader would refuse for a name**, as the folder
  format's writer rules ask (§4.7: OW-16, OW-18, OW-19, OW-22) and as the TypeScript SDK's `writeWorldFile` refuses
  it. Before a byte is written, every entry name goes through the reader's checks: a name some disk cannot hold (a
  Windows device name such as `media/aux.png`, a name ending in a dot or a space, a reserved or control character)
  is refused `name`; two names that are one after case folding are refused `collision`; a path that would be a file
  and a folder is refused `unsafe_path`, and so is a world folder named `mimetype` (the marker's name), while one
  named `MimeType` is refused `collision`. `OWFolderFormatException.Reason` carries the cause and nothing is written.
  Before, such a folder was packed into a file that `OWWorldArchive.Read` then refused.

## [0.57.0] - 2026-11-27

A join preview names the Character a person's invite link offers, and a world file or folder refused for its
`world.json` says what is wrong with it. A minor release because it adds public API (below).

### Added

- **A person's invite link can name the Character its person will play.** `OWJoinPreview.CharacterName` is that
  Character's name, or null when the link names none, when that Character has since been deleted, hidden or taken, and
  on an agent's or a player's link (where keel sends no such key). `OWWorldLinkCreate.Character` is documented for a
  person link for one contributor or co-builder too, and `OWWorldLink.Character` for a person link that names one;
  nothing the client sends changes. Parity with the TypeScript SDK 4.211.0, its preview read with and without the key.
- **A world file refused for a `world.json` it cannot read says what is wrong with it**:
  `OWFolderFormatException.WorldFault` is `too_deep` (nested past 200 levels) or `not_json` (the values of
  `OWWorldFault`, the folder read report's words), beside the reason `not_a_world`; a tool reads the field, never the
  message. It is null on every other refusal: no `world.json`, one that is JSON but no object, one with no id. A
  `world.json` holding a number too large for a double, which this reader refuses where the TypeScript reader does not,
  says `number_out_of_range`. A folder's refusal of its `world.json` carries the same field. Parity with the TypeScript
  SDK 4.212.0, its test vector ported.

## [0.56.0] - 2026-11-27

A calendar has size bounds, and a date past the exact range of whole numbers is shown as a plain number, as the
calendar profile now says. Pinned to schema-dist serial 149. A minor release because it adds public API and
changes a type (below).

### Added

- **A calendar has size bounds, and a date past the exact range is a plain number** (the calendar profile at
  schema-dist serial 149). A value with more than 256 eras, 64 months, a week longer than 64 steps or with more than 64
  names, more than 16 entries in `intercalary`, an `except` longer than 8, or a template or a name longer than 256 code
  points (counted as decoded, untrimmed, not normalised) is not a calendar, and neither is one whose longest year (the
  months plus every entry in `intercalary`) is longer than 2^53 - 1: `OWCalendar.ReadConfig` returns null and its dates
  read as plain numbers. A date whose step, year index plus any leap rule's `offset`, or shown year lies outside
  -(2^53 - 1) to 2^53 - 1 is shown as the plain step by `FormatStep`, `FormatYearLabel` and `FormatMidLabel`, and
  `OWCalendar.IsPastExactRange` names it. The profile's fixture (191 cases, 100 new) is read whole. Tests:
  `OWCalendarFixtureTests`, `OWCalendarTests`.

### Changed

- **`StepBreakdown.AbsYear` and `StepBreakdown.Year` are `long?`**: null, with every other field but `Step`, for a date
  past the exact range. Code that reads them as `long` reads `.Value`, or compares as before.
- Schema pin to `v0.34.1-dist.149` (`6792960`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 149). Only the
  calendar profile and its fixture moved; the generated models and the views table moved in their stamp only. The
  calendar's parity vectors stay those made from dist.148's fixture until the TypeScript SDK reads serial 149.

## [0.55.0] - 2026-11-26

A file nested more than 200 levels deep is left out of the world by name, `too_deep`, counted in its text as every
OnlyWorlds reader counts it, and every reader reads to 200 where Newtonsoft's own line was 64. The name finder
passes over web addresses, and over Markdown's code, HTML and definitions when told the text is Markdown. Pinned to
schema-dist serial 148 (the folder format 0.3.25). A minor release because it adds public API (below).

### Added

- **The name finder passes over web addresses, and over Markdown's code, HTML and definitions when told the text is
  Markdown.** In any text a bare web address (`http://` or `https://` in any ASCII case, to the next white space or
  `<`) and an autolink (`<scheme:…>`) are passed over. `OWNameFinder<T>.Find(text, markdown)` with `markdown` true
  also reads nothing inside an inline code span, a fenced code block, an HTML tag or comment, or a reference
  definition's line; `Find(text)` keeps a rich-text node's literal backticks as prose. Parity with the TypeScript SDK
  4.208.0, its version 3 cases (84, 16 with the option, 14 timed) vendored byte for byte.
- **A JSON text nested past 200 is refused by name, `too_deep`** (the folder format's OW-25): the depth of its deepest
  object or array, the text's top value at 1, objects and arrays both counted. A folder or a `.owworld` skips such an
  element file and serves the rest, its `OWSkippedFile.Reason` starting `too_deep`, as the TypeScript SDK's folder
  reader skips it; a `world.json` or an export file nested that deep is refused, its message naming the word (a
  `.owworld` whose world.json is that deep is `not_a_world`, as any world.json it cannot read). The count is made in
  the text as each object or array opens, so every value of a key given twice counts (`OWTooDeepException`, a
  `JsonReaderException`). `OWJson.MaxDepth` (200) and `OWJson.TooDeep` name the line.

### Changed

- Every reader and the typed models read to 200 deep, where Newtonsoft's own line was 64: a file nested 65 to 200 deep,
  skipped as unparseable before, is read, and a world file packed as a share rewrites it without its author fields.
  Tests: `OWTooDeepTests`.
- Schema pin to `v0.34.1-dist.148` (`93e7232`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 148). The
  generated models and the views table moved in their stamp only. The `.owworld` set's test copy gains OW-25's nine
  depth cases (120), each answered with its reader-side `left_out`. `OWFolderExport.FormatVersion` is 0.3.25, the
  dist's folder lint's: a file nested past 200 is not read. A writer's bytes are otherwise unchanged.

## [0.54.0] - 2026-11-25

A world says which of its calendars speaks, by the World's `x_calendar`, and a new element's file name is the one the
TypeScript and Python packages give it on every runtime, Mono included. Pinned to schema-dist serial 147. A minor
release because it adds public API (below).

### Added

- **Which calendar speaks for a world** (the calendar profile's paragraph of that name):
  `OWCalendarLens.SpeakingCalendar(world, elements)` reads the World's `x_calendar`, the id of the element whose
  calendar speaks, matched as written. A name that holds no calendar the reader reads gives none, never another in its
  place; with none named, the world's only calendar speaks, and with several, none. The calendar fixture's world cases
  are checked by `OWCalendarFixtureTests`.

### Changed

- Schema pin to `v0.34.1-dist.147` (`9d7fb97`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 147). The
  generated models and the views table moved in their stamp only. The calendar fixture gains twelve cases naming which
  calendar speaks (91 cases, 48 calendars, 256 steps), answered by `SpeakingCalendar`; the address fixture gains
  eleven (230: 109 parse, 83 prose), each answered with no change; the `.owworld` set's test copy gains its two fold
  cases (111). The calendar's parity vectors are taken again from the Godot SDK, made from the TypeScript SDK 4.206.0
  against the new fixture, and every row agrees.

### Fixed

- **A new element's file name is the TypeScript and Python packages' on every runtime** (folder spec §3.2).
  `OWFolderWriter.Slugify` took its decompositions from the runtime's `string.Normalize`, and Mono's leaves a
  ligature and the mathematical letters whole, so on Mono `ﬁre` gave `re--….json` and a name ending in two
  mathematical capitals lost a letter at the cut. It also dropped every nonspacing mark, where the rule drops only
  U+0300 to U+036F, so `a`, U+064E, `b` gave `ab` where the packages give `a-b`. The decompositions now come from the
  SDK's own table (`OWSlugData`, generated by `tools/gen_slug.py` from Unicode 15.1.0's UnicodeData.txt and checked
  there against Python's NFKD on every code point), and only U+0300 to U+036F is dropped. An element read from a file
  keeps the name it was read from. The shared file-name set (38 names and their slugs) is a test
  (`OWFileNameSetTests`).

## [0.53.0] - 2026-11-25

A world file now leaves out who wrote each element unless asked. A world folder's fixed names (`world.json`,
`elements/`, `spatial/`) are read as written, and one held only in another case is refused with the name to fix,
never read as an empty world. An element's declared type counts only when it is one of the 22 type slugs exactly,
and the writer refuses a type that is not one, which closes a write outside `elements/`. Pinned to schema-dist
serial 146. A minor release because it adds public API (below).

### Added

- **`OWWorldArchivePackOptions.IncludeAuthorFields` and `AuthorFieldsLeftOut`.** Pass `IncludeAuthorFields = true`
  for a byte copy of your own folder, author fields included; `AuthorFieldsLeftOut`, when given, receives the paths
  of the files written without them (forward slashes, code point order), as `HiddenLeftOut` does for hidden ones.
- **`OWWorldArchiveReason.NameCase` (`"name_case"`).** The cause of a refusal when a folder or a world file holds
  `world.json`, `elements/` or `spatial/` in another case and not as written (below).

### Changed

- Schema pin to `v0.34.1-dist.146` (`7f29ae4`); canonical 00.34.01 unchanged (`OWSchemaPin.DistSerial` 146). The
  generated files moved in their stamp only. The address fixture gains one prose case (219 in all) and the calendar
  fixture one calendar (79 cases), each copied byte for byte under `Tests/Editor/Fixtures/` and answered with no
  change. The `.owworld` set's new cases (a fixed name held only in another case, `spatial/`'s four types, a
  dot-folder inside a world, what a share may carry) each get the set's verdict.
- **`world.json`, `elements/` and `spatial/` are read as written, and one held in another case is refused, never
  read as an empty world** (folder spec §4.8, ruled 2026-11-25). A folder holding `Elements/`, `World.JSON` or
  `Spatial/` and not the name itself is refused by `OWFolderReader.Read` with `Reason` `name_case`, the message naming
  both spellings, whether or not the legacy layout is read. Before, on Windows and macOS the folder was read as if the
  name were right, and on Linux it read with no elements: one folder, two worlds. Every other door asks the same
  question of a listing, never of the file system: `OWFolderReader.ReadEntries`, `OWWorldArchive.Read` and
  `FindWorldRoot` (a world file holding `abbey/Elements/` or `abbey/World.JSON` alone was accepted as empty, or refused
  as `not_a_world`), `OWWorldArchive.Pack` and `DefaultArchiveName` (a pack on Windows wrote `Elements/` into the
  archive as `elements/`), and `OWFolderWriter.WriteElement`, `Write`, `WriteWorld` and `DeleteElement` (on Windows a
  write landed inside `Elements/`, where no reader looks). Nothing is written when they refuse. Names are compared by
  the archive's one fold (NFC, then simple case folding, Unicode 15.1), so `ſpatial/` is `spatial/` in another case. A
  folder holding both spellings (only a case-sensitive disk can) reads the name as written and leaves the other
  unread. The fixture set's `fail-OW-18-folder-case-alone` and `fail-OW-18-world-case-alone` pass; under `spatial/`
  only `map`, `pin`, `zone` and `marker` were already read, as `pass-OW-24-spatial-untyped` and `-type-case` ask.

- **A body's `type` counts only when it is one of the 22 type slugs, exactly** (folder spec §4.1, ruled 2026-11-22).
  `OWFolderReader.Read` and `ReadEntries` (so an `.owworld` too) and `OWEnvelopeReader` used to serve any string in
  `type` as the element's type, and a number, `true`, a list or an object as its text: a file in
  `elements/character/` saying `"type": "Location"` was served as a `Location`, and one saying `"type": 7` as a `7`.
  Now anything but one of the 22 as written (another case, a space around it, an unknown word, a plural, a number, a
  list) declares nothing: the type comes from the directory, or the export's list, and `TypeInferred` is true. One of
  the 22 still wins over the directory, as before. The body is served as written. The cases are the Python package's
  and the TypeScript SDK's shared `declared-type.cases.json`, vendored with its sha256.

- **A world file leaves out who wrote each element.** `OWWorldArchive.Pack` now removes the five author fields
  (`created_by`, `changed_by`, `changed_via`, `changed_client`, `doors`: which member and which tool wrote an element,
  a membership id and a door, nothing to someone the world is handed to) from every file under `elements/` and the
  legacy `spatial/` that is one JSON object, whatever its name, extension or depth, and whether or not it is read as
  an element. Every overload does, the Editor's **Pack World Folder...** menu included: a `.owworld` is a file handed
  on (folder spec §4.2). Only top-level keys go (an `x_` value that holds one of the names stays), and a key present
  with `null` goes too. Such a file is rewritten in the folder's own form (`OWFolderWriter.Serialize`: two-space
  indent, LF, a trailing newline, the other keys in their order, numbers and strings as `JSON.stringify` writes them,
  no byte order mark); a file holding none of the five, a file that is no JSON object (an array, a write cut short,
  not UTF-8), and `world.json`, `media/` and `records/` keep their bytes. In a share (`IncludeHidden = false`) only the
  files it carries are counted. Parity with the TypeScript SDK 4.203.2 (and 4.109.0): `author-fields.fixture.json`
  (8 cases, the same bytes as the TypeScript SDK's and the Python package's) is vendored byte for byte with its
  sha256 held, and every case passes, each entry compared byte for byte, with the count.

  "One JSON object" is read as the TypeScript SDK reads a file it did not write: strict UTF-8 (a byte order mark read
  past), one value by JSON's grammar and nothing after it, every number one a double holds. So a file Newtonsoft reads
  but `JSON.parse` does not (a comment, single quotes, a bare name, a trailing comma, `NaN`, a leading zero, a raw tab
  inside a string) keeps its bytes. **Where the two packages' readers differ, a file keeps its bytes, which is the safe
  side for every reader:** a rewrite here never writes a value the file does not hold, nor one the TypeScript SDK
  would write differently. A file holding an integer past 2^53 that JavaScript reads rounded (`12345678901234567891`,
  `9007199254740993`) keeps its bytes, as in the TypeScript SDK since 4.203.2, the author fields included, as a
  number no double holds (`1e400`) does in both. So does a file holding the escape of a lone surrogate (`"\ud800"`,
  which Newtonsoft reads as U+FFFD), and one nested more than 64 deep, past Newtonsoft's reader (the TypeScript SDK
  reads to 200). An integer-like key (`"0"`, `"12"`) keeps its place in the object, where `JSON.stringify` would put
  it first.

### Fixed

- **The writer refuses a type that is not one of the 22 type slugs, exactly, and so can no longer write outside
  `elements/`.** `OWFolderWriter.WriteElement` and `Write` take the type folder from the body's `type`, and took any
  text there: `"Character"` wrote `elements/Character/` and `7` wrote `elements/7/`, folders no reader reads, and
  `"../escape"` wrote the file beside `elements/`, `"../../x"` outside the world folder. Now a type other than the 22
  as written is refused, the message naming it and the 22, and nothing is written (a batch none of its bodies), as
  the TypeScript SDK's and the Python package's folder writers refuse it. A list or an object in `type` used to fail
  as an `ArgumentException` about the path; it is this refusal now.

- **A write into a type folder spelled in another case is refused, the folder named.** `OWFolderWriter.WriteElement`
  and `Write`, given a Character for a folder whose `elements/` holds `Character/` and no `character/`, wrote the file
  inside `Character/` on Windows and macOS, where no reader reads it (a type folder is read as written, folder spec
  §4.8, ruled 2026-11-23). They now refuse with `Reason` `name_case`, the message naming the folder's path, and write
  nothing (a batch writes none of its bodies). A folder that holds both spellings writes into the one as written. And
  an element whose id sits in the legacy `spatial/Pin/` (no pin folder) is written to `elements/pin/`, never into
  `spatial/Pin/`: the legacy layout is found by its listed name, as the reader finds it.
- **A tool's `world.json` under a dot-folder inside the world no longer refuses a world file** (folder spec §4.7,
  OW-5, ruled 2026-11-24). `OWWorldArchive.Read` refused `abbey/.atlas/world.json` as a second world
  (`more_than_one`); a dot-folder is never a world, wherever it sits (`..atlas/`, `elements/character/.trash/` too), so
  the second-world check no longer looks under one, as the folder reader never reads one. Every other check still
  reads those entries. The fixture set's `pass-OW-5-dot-folder-inside` passes.

## [0.52.0] - 2026-11-24

A stored calendar no longer sets what one date label costs: in 0.51.0 a calendar with long runs of spaces in its
labels, or a very long month, could take seconds to minutes for one label (measured on Mono, outside Unity), and now
takes under a millisecond, with every answer as before. Beside it, the most linked elements of each type, from a
reader's graph. A minor release because it adds public API (below).

### Added

- **`OWMostLinked.Of(graph, options)`: the most linked elements of each type.** From the graph `OWGraph.Read`
  answers for a reader, so only what that reader is served is counted (map space, hidden, proposed and room elements
  stay out unless the graph brought them in). For each type, at most `PerType` (default 3) of its elements by the
  landing profile's degree (`OWGraph.DegreeOf`), highest first, ties by id in code point order; a node of degree 0
  and a known-of node are never picked, and a type with nothing to pick is left out. The answer, an `OWMostLinked`,
  holds `PerType`, `Types` (in code point order) and `ByType`, each entry an `OWLinked` (`Id`, `Name` as the graph
  holds it or null, `Degree`); `ToJson()` writes `{per_type, by_type}`. A few of every type, never one ranking: it is
  "the most linked", not "where to start", since in a world with a secret the secret is often the hub. Options come
  typed (`OWMostLinkedOptions`) or as JSON (`OWMostLinkedOptions.FromJson`, the key `per_type`); an unknown key, or a
  `per_type` that is not a whole number from 1 to 2^53 - 1, is refused by name (`OWLandingRefusedException`). A draft
  reading of the packages, held to their own fixture until the landing profile takes it: `most-linked.fixture.json`
  (18 cases) is vendored byte for byte, its sha256 held, and every case compared byte for byte. Parity with the
  TypeScript SDK 4.203.0.

### Fixed

- **A stored calendar no longer sets what one date label costs.** `FormatStep` collapsed the separators around an
  empty token and trimmed a label's edges with regular expressions whose time grew with the cube or the square of a
  long run of white space or marks: measured on Mono outside Unity, a month name with 3,000 spaces took 215 seconds
  for one label, a template with 4,000 spaces 527 seconds, 20,000 commas at a label's edge about 10 seconds. A year
  was a list of every day, built on each call, so a month of 5,000,000 days cost 0.6 to 1.3 seconds a label in
  `FormatStep`, `WeekdayForStep`, `BreakdownStep` and `ParseDate`. Both are one pass now, and a year is its runs of
  days, each answer arithmetic. The package's own JavaScript trim, which `FormatDuration` reads a step word through,
  had the same fault (20,000 spaces inside a step word: 7 seconds) and is one pass too. Every answer is the same as
  before: 4,000 made templates against the old regular expressions and every step of six made calendars against the
  old list of days (weekdays, parts of a date, labels read back), and the calendar's other tests unchanged. Parity
  with the TypeScript SDK 4.201.2, its cost cases replayed: `calendar-cost.cases.json` (8 cases, the same bytes as
  the Python package's) is vendored byte for byte with its sha256 held, and each case answers its words inside the
  TypeScript SDK's 50 ms.

## [0.51.0] - 2026-11-24

The name finder reads a text once, whatever the names: a long name whose opening words a text repeats took 0.50.0
up to 50 seconds (measured on Mono, outside Unity), and now takes milliseconds. Beside it, the names two elements share, and a reader for
which of a map's Pins one Character knows, for a map drawn as that Character sees it. The folder reader now reads type
folders, extensions and ids as written on every platform, and the folder writer touches only what the reader serves.
A minor release because it adds public API (below).

### Added

- **`OWMapSpace.PinsKnownTo(pins, served)`: which of a map's Pins one reader knows**, for a map drawn as one
  Character sees it. A Pin is known when the element it places is among `served`, the elements as that reader was
  served them (a list read with the reader's own key, or the owner's read as that Character); nothing else is read,
  so a drawing cannot show a reader more than the world told them. The answer, an `OWPinsKnownTo`, lists each known
  Pin in `Known` as an `OWPinKnown` (`Pin`, `Map`, `ElementType`, `ElementId`, and `How`: `OWPinKnownHow.Whole`, or
  `OWPinKnownHow.KnownOf` when the element reached the reader as a stub with `known_of: true`, so a place heard of can
  be drawn apart from a place known), by Pin id in code point order; `Unknown` counts the Pins that place an element
  the reader was not served, as a number and never as ids; `Out["no_link"]` counts the Pins that place nothing. Type
  and id are compared as written, the last of two served rows with one type and id decides, and the answer carries no
  name or body of any element. It does not ask whether a Pin has a point or its Map exists: `OWMapSpace.Of` reads
  that, and a drawing keeps the Pins both name. `pins` may be a whole world's list: only its rows of type `pin` are
  read. A rule of the packages, not of the standard: the TypeScript SDK's cases file (`pins-known-to.cases.json`, 31
  cases and 8 refusals, each answer written by hand) is vendored byte for byte and its sha256 held, and every case is
  replayed whole, key order included. Parity with the TypeScript SDK 4.200.0.
- **`OWNameFinder<T>.Shared`: the names two or more elements hold.** Each is an `OWNameShared<T>`: `Name`, the name
  as it is compared (trimmed, and folded when the finder is `OWNameCase.Folded`), and `Elements`, the objects that
  were passed in, in the order given, in the order each name was first met. `Find` never answers such a name, and
  until now nothing said it was there: a tool reads the list to tell a writer why a name stays plain, or to test that
  no two elements of a world share one. A name too short to be looked for is not on it. The list and its entries are
  read-only and made once, with the finder.

### Changed

- **`OWNameFinder` reads a text once, whatever the names.** The work for one text was at most its length times the
  longest name's length, and a long name whose opening words the text repeats reached it: a name of 5,000 characters
  against 400,000 characters of its first word took about 25 seconds, and one of 5,000 marks and a letter against a
  text of marks about 50 (on Mono, outside Unity). The names are now held as one matcher with failure links and the
  text is read once from its end to its start, so the work grows with the text's length alone: those cases take a few
  milliseconds. No answer moves on the cases: the 47 of version 1 stand, with 15 more (names that end other names,
  names of marks alone, names nested in one another, overlaps, and what `Shared` lists), and the inputs the cases are
  silent on still answer as the TypeScript SDK does. One answer moves outside them, for three code points this
  runtime does not know: Unity 6's Mono reads Unicode 11.0's categories, so U+A7C4 to U+A7C6 (capitals of Unicode
  12.0, whose folds are older letters) are no word characters here while their folds are, and a folded name holding
  one inside it is now found where the text writes the small letter, not the capital. The word edge promises nothing
  for a code point assigned after Unicode 11.0. Parity with the TypeScript SDK 4.198.0, its cases file version 2
  replayed (`name-finder.cases.json`, 62 cases and 10 timed recipes, each recipe held to five times the TypeScript
  SDK's two-second line).

- **The folder reader reads names as written, at every door** (the folder format's rulings of 2026-11-23). A type
  folder is the type word in lower case, one of the 22 (under the old `spatial/` layout, one of `map`, `pin`, `zone`,
  `marker`), and an element file's extension is `.json` in lower case. A `.json` file in any spelling that sits in a
  folder that is no type (`elements/Character/`, `elements/widget/`, `spatial/Pin/`) is skipped and never served,
  whatever its body declares, and listed in `Skipped` with the reason `in a folder that is no type: ...`; a file in a
  type folder whose extension is spelled otherwise (`X.JSON`, `y.Json`) is skipped with the reason `the extension is
  not .json in lower case: not read`. Before, `OWFolderReader.Read` served such files on
  Windows and macOS, whose file systems fold a name's case, and not on Linux; a folder under `elements/` that is no
  type was read on every platform, its type taken from the folder's name; and the in-memory read
  (`OWFolderReader.ReadEntries`, so `OWWorldArchive.Read`) passed over `X.JSON` without saying so. Now every platform
  and every door gives the same answer. A file of another extension (`notes.txt`) is still no element file and is not
  listed, and a tool's dot-prefixed folder is still never read. An id was already compared as written, never as a
  UUID: one UUID in capitals in one file and in lower case in another is two elements, at every door and in the cache,
  and new tests hold it.
- **`OWFolderWriter` touches only what the reader serves.** `WriteElement` never writes into a file whose extension is
  spelled otherwise (on Windows `kira--c0de.json` opens `kira--c0de.JSON`): the element takes the full-id name, and
  that file keeps its bytes. A rename never removes such a file, and `DeleteElement` searches only the type folders
  under `elements/`, so a file in `elements/Character/`, `elements/widget/` or a tool's `.atlas/` is never removed.
- A share (`OWWorldArchive.Pack` with `includeHidden: false`) already left all of these files out and named them in
  `UnreadLeftOut`, and still does.

## [0.50.0] - 2026-11-23

A world's element names found in prose, and four refusals that keep a reader and a writer honest: a number the reader
cannot hold is refused by name, a file is one JSON value and nothing after it, a share carries only what the folder
reader serves as one element with no mark, and a save never writes over a file it could not read or a byte that is
not UTF-8. The package is now on OpenUPM (`openupm add com.onlyworlds.sdk`). A minor release because it adds public
API (below).

### Added

- **`OWNameFinder.For(elements, nameCase)`: a world's element names found in prose.** It reads the names once and
  answers an `OWNameFinder<T>`, whose `Find(text)` lists every `OWNameFound<T>` (`Start`, `End`, and `Element`, the
  object that was passed in) in order, none overlapping, so a game or a tool can mark the words that are elements (a
  hover, a suggestion, a link a person chooses to make). It finds and never writes. Elements are JSON rows
  (`IEnumerable<JToken>`, by their string `id` and `name`), typed models (`OWElement`, by `Id` and `Name`), or any
  kind of the caller's own with an `idOf`. `nameCase` must be given, `OWNameCase.Exact` or `OWNameCase.Folded`
  (simple case folding, Unicode 15.1): the enum has no zero value, so `default(OWNameCase)` is refused. The optional
  `names` gives the names an element is found by, by default its name alone; a name is a string or a JSON string,
  anything else is passed over. The rule: a whole name only, where the character on each side is not a letter, a
  combining mark, a decimal digit or an underscore in any script (so `Kira's` holds the name and `Kiran` does not);
  trimmed of White_Space, three code points at least; the longest whole name where several start at one place; a
  name two elements share is never answered, nor anything inside it; nothing inside an address (what
  `OWAddress.FindLinks` finds) or a Markdown link `[label](target)`. `Start` and `End` are C# string indexes, UTF-16
  code units, as the TypeScript SDK counts them (the Python package counts code points). Limits: text is compared as
  written, with no Unicode normalisation; a space in a name matches that one space; what counts as a letter is the
  runtime's own table, as in the other two packages, and Unity 6's Mono reads Unicode 11.0's, so beside a letter
  assigned since then (one of CJK Extension G, say) a name is whole here and not for the TypeScript SDK on a current
  Node. The work for one text is at most its length times the longest name's length, with no pattern that
  backtracks. The TypeScript SDK's cases file (`name-finder.cases.json`, 47 cases, each answer written by hand) is
  vendored byte for byte and its sha256 held; every case is replayed, its seven hostile or large texts timed, and ten
  inputs the cases are silent on are held to the TypeScript SDK's own answers. Parity with the TypeScript SDK
  4.194.0.

- **`OWNumberOutOfRangeException`, a number the reader cannot hold refused by name.** An integer of more than 380
  characters (its sign counted) or a number past the largest double (`1e400`, `-1e400`) is valid JSON that Newtonsoft
  cannot read, and every reader of the SDK threw its bare `JsonReaderException` for it. Each now throws this one
  refusal instead: `Reason` is `number_out_of_range` (`OWJson.NumberOutOfRange`, the word the TypeScript SDK's and the
  Python package's folder readers skip such a file by), `Path` is the number's place in the text, Newtonsoft's
  exception is the inner one. It is a `JsonReaderException`, so a caller that catches `JsonException` still catches it.
  Where the line falls is unchanged: 380 characters still read, exactly, and write back with the same bytes. The
  three packages do not draw it in one place (the TypeScript SDK refuses any number a double cannot hold, an integer
  from 309 digits; the Python package an integer of more than 4,300 digits), and no profile says yet.

- **`OWWorldArchivePackOptions.UnreadLeftOut`, and `unreadLeftOut` as the last parameter of
  `OWWorldArchive.Pack(worldFolder, archivePath, keepApiBlock, includePrivateRecords, includeHidden, hiddenLeftOut,
  unreadLeftOut)`**: on a share, the paths inside the world (code point order) of the files under `elements/` and
  `spatial/` left out because the folder reader would not serve them as one element (below), counted apart from
  `HiddenLeftOut`. Nothing is added on a copy. The new parameter is optional, so every existing call compiles as
  before.

### Changed

- **A share carries under `elements/` and `spatial/` only an element the folder reader serves with no mark** (folder
  spec §4.8, a file whose mark cannot be read, and its rulings of 2026-11-23). With `includeHidden: false`, "read as
  an element" is the folder reader's own verdict, by its own code over the bytes decoded strictly as UTF-8: a file is
  carried only when `OWFolderReader` would serve it as an element and it carries no mark; a served element with the
  mark or a doubt is left out whole and named in `HiddenLeftOut`; every other file under the two folders is left out
  whole and named in `UnreadLeftOut`. That is a file the writer could not read, whatever the reason (not UTF-8, not
  JSON, not one JSON value, cut short, nested past the parser's depth of 64, a number the parser refuses such as
  `1e400` or 4,301 digits, an array or a string, an object with no id or an empty one); a file no reader serves as an
  element (a `notes.txt` in a type folder, a `.json` in a folder deeper than a type folder, such as a hidden element's
  file moved into `old/` by hand, a file directly in `elements/` or `spatial/`, a folder under `elements/` that is not
  one of the 22 types or under `spatial/` not one of `map`, `pin`, `zone`, `marker`, a name spelled `.JSON`, which the
  archive reader never serves); and both files of an id two files hold, in one folder or across `elements/` and
  `spatial/`, since the share cannot say which file's mark is the element's (a hidden first file with a visible twin
  would hand the twin on). Before, such files were carried byte for byte: `{"id": "c-2", "hidden": true, ` cut short
  travelled; a hidden element in a file holding one byte that is not UTF-8 reached the receiver, whose reader decodes
  leniently, as a hidden element; a hidden element's visible twin, or its old `spatial/` copy, reached it as that
  element, visible; and `{"hidden": true}` with no id was counted hidden. `media/` and `records/` are not read for it
  and travel as before. A copy (`includeHidden` on, the default) is unchanged: it carries every such file byte for
  byte.
- **A JSON text is one value and nothing after it but whitespace, at every reader** (folder spec §4.8).
  `{"id": "c-9"} {"hidden": true}` was read by the folder and `.owworld` readers, a `world.json`, an export file, the
  cache's `IsKnownOf` and `OWFolderWriter.Parse` as the visible element `c-9`, the content after the first object
  ignored, while the serializer refused it; and every reader passed over a comment, U+00A0 or a NUL after the value.
  Now every reader refuses anything after the value but JSON's four whitespace characters (space, tab, LF, CR),
  saying where it starts: a folder or an `.owworld` skips the file, its `Reason` starting `content after the JSON
  value` with the line and position, and serves the rest; a `world.json` or an export file is refused with those
  words; a response throws the refusal naming the request (`GET /character/<id>: Not one JSON value: …`); the cache's
  `IsKnownOf` throws it rather than answer `false`, and `All<T>` passes over that element and logs it; a records
  manifest with content after it refuses a share, as an unreadable one does. The refusal is a `JsonReaderException`,
  so a caller that catches `JsonException` still catches it. A text that ends in newlines or other whitespace reads as
  before.

### Fixed

- **A folder or an `.owworld` skips such a file by its name.** The other elements were always served, but the skip's
  `Reason` said `unparseable JSON` for a file that is JSON; it now starts `number_out_of_range` and says where the
  number sits. A `world.json` or a portal export file holding one is refused by that name, no longer as "not valid
  JSON".
- **A response holding such a number throws the refusal, naming the request** (`GET /character/: A number too large
  …`), where it threw Newtonsoft's exception with no word of which call. A page is one JSON text, so the whole page
  fails, as before. An error response holding one still becomes an `OWApiError` of its status, its `Code` unread.
- **`OWSync.BaselineAsync` leaves the cache as it was when its walk throws.** It emptied the cache before walking, and
  a walk that failed part way (a dropped connection, a cancel, a page holding such a number) left it empty at cursor 0;
  only the resets put it back. Now the baseline puts back its elements, cursor, cursor token, epoch and sync time
  itself, and an `IncrementalAsync` with no cursor (which runs one) does too.
- **`OWWorldCache.IsKnownOf` throws the refusal for a raw body holding such a number**, where it answered `false`
  and so read a stub it could not read as a whole element.
- **A save never writes U+FFFD over bytes that are not UTF-8.** The folder reader decodes an element file leniently,
  so a file holding one Latin-1 byte reads with U+FFFD in its place, and `OWFolderWriter.Write` or `WriteElement` of
  that body wrote `EF BF BD` over the person's byte, even when nothing was edited. Now a body read from such a file and
  not edited is left as it is on disk (its path returned, nothing written), and an edited one is refused with an
  `OWFolderFormatException` naming the file; a refused `Write` writes none of its batch. Files that are UTF-8 are
  written as before.
- **A save never writes over a file it could not read** (folder spec §4.8). A new element whose short filename was
  already a file the writer could not read as an element (cut short, not JSON, not one JSON value, a number it cannot
  hold, an array, `{"hidden": true}` with no id) was written over it, since such a file was taken as holding no id and
  so as free. Now the element takes the next name, the full-id form the writer collision rule gives, and the file
  keeps its bytes; the next write of that element finds it there. When the full-id form is such a file too, nothing is
  written and `WriteElement` or `Write` throws an `OWFolderFormatException` naming the file (a refused `Write` writes
  none of its batch). A neighbour's id is read as the folder reader reads it, so an id shaped like a date is compared
  as written.

## [0.49.1] - 2026-11-23

Two calls send what the server would have answered differently: a draught left without `Compact` asks for the full
packet, and a blank join code is refused before anything is sent. A patch release: no public API is added.

### Changed

- **`DraughtAsync` with `Compact` left out sends `compact=false`**, so the answer is the full packet whatever the
  server's own default: keel's is `false` until 2027-05-02, when it becomes `true` (the MCP tool `get_draught`
  defaults to `true` already). Before, a left-out `Compact` sent nothing, and the same call would have answered the
  compact packet from that day. `Compact = true` and `Compact = false` are sent as before. Parity with the TypeScript
  SDK 4.128.1 and its draught doc as of 4.190.0, its test vector ported.
- **The join calls refuse a blank code before sending.** `OWJoin.PreviewAsync`, `OWJoin.RedeemAsync` and
  `AcceptJoinAsync` throw an `ArgumentException` for a code of white space alone, as they did for a null or empty one;
  before, it went to the server, which answers it 404 as any bad code. Parity with the TypeScript SDK 4.191.0.

## [0.49.0] - 2026-11-22

A join preview now carries a glimpse of the world it invites into: up to five of its things and the links among them,
in parity with the TypeScript SDK 4.189.0. A minor release because it adds public API (below).

### Added

- **A join preview carries a glimpse of the world.** `OWJoinPreview.Glimpse` is an `OWJoinGlimpse` for a link whose
  role reads the world (contributor or co-builder): up to five `Things` (`OWJoinGlimpseThing`, a `Name` and an element
  `Type`, no id) and the `Links` among them (`OWJoinGlimpseLink`: `From` and `To` are places in `Things`, from 0, `From`
  the thing whose `Field` holds the link, `Label` the words to show). `PickedBy` says how the things were chosen,
  `strand` (the world's chosen story) or `links` (the most linked thing and its neighbours), with `IsStrand` and
  `IsLinks`. It is null for a guest's link, and so for every player's, and when no two things a visitor could see are
  linked. The wire check now holds the preview to every key keel's document serves on it, the glimpse's included.
  Parity with the TypeScript SDK 4.189.0, its test vector ported.

## [0.48.0] - 2026-11-22

Parity with the TypeScript SDK from 4.179.0 to 4.186.0: the map-space frame reading, the packet profile's readers of
a work item, the house rules a proposal would change, the typed refusal of a read's unknown fields, and the profiles'
fold and code-point order by name. A minor release because it adds public API (below).

### Added

- **`OWMapSpace.CarryOf(map, x, y, maps)`**: the map-space profile's frame reading (rules 13 and 14), where a point
  on a child Map lies on its parent and on each Map above it, as an `OWMapCarry`. `ParentFrame` is the Map's own
  `x_parent_frame` when it is a parent frame (four finite numbers, x0 less than x1 and y0 less than y1, in the parent's
  pixels), else null; `Lint` says what is wrong with the key (`no_parent`, `not_four_numbers`, `not_a_box`, as
  `OWMapCarryLint`); `Points` is the point as given, then the point on each Map it is carried to (`OWMapCarryPoint`,
  64-bit floats), one level at a time by each level's own frame and written size, in the order the profile writes;
  `Stop` says why the walk ended (`top`, `dangling`, `cycle`, `no_frame`, `no_carry`, as `OWMapCarryStop`). A row
  that is no Map answers none of them. A point that is NaN or infinite is an `ArgumentException`. The map-space
  fixture's 66 `frame_cases` are replayed. Parity with the TypeScript SDK 4.183.0.
- **`OWPacket`**: the packet profile's readers of a work item (a Relation with supertype `Work item`).
  `WorkStateOf(item)` is its state, the subtype trimmed and without regard to case when it is `open`, `taken`, `done`
  or `standing`, else null; `IsOpenWork(item)` is true for `open` and `taken` only, so a standing item (a kept list,
  never done) and one with no state are never open work. `AskerOf(item, world)` is the Character its
  `x_packet_from` names, read as written, never the maker and never `actor`. `WorkOf(items, world, sourceWorld)`
  reads the work items one reader is given together, as an `OWWork`: each item's state, every item shown, the open
  work on each element, each item's elements in the packet's order (`OWWorkElement`), each asker, the `asker` lints
  (`OWWorkLint`) and what each Character of the world is waiting on; the world is an `OWWorkWorld` (its Characters'
  ids and the other ids the reader holds). The profile's fixture (`packet.fixture.json`, 11 state cases and 14
  asker cases) is vendored and replayed. Parity with the TypeScript SDK 4.181.0, its tests ported.
- **`OWProposal.House`**: the part of a world's house rules a queue row would change, on a proposal and on the
  queue's row for a new element written as proposed: `charter` (a Law that carries the Charter mark), `skill` (an
  Object a marked Law's text names) or `new_charter` (a Law an accept would make a Charter), as the constants
  `OWProposal.HouseCharter`, `HouseSkill` and `HouseNewCharter`; null for any other row. onlyworlds.com works it out
  only for the world's owner and co-builders and serves null to any other reader. Parity with the TypeScript SDK
  4.186.0.
- **`OWApiError.FieldsRefusal`**: on a 422 whose `Param` is `fields`, when a read's `fields` list names fields its
  type does not have, everything the server says about it, as an `OWFieldsRefusal`: `UnknownFields` (every unknown
  name, in the order sent), `TypesWithField` (for each one another element type has, those types) and
  `AllowedFields` (the names this type takes). The server refuses the whole list once, so a caller corrects it in one
  try. Null for any other error or when the server sends no `unknown_fields`; an entry that is not a string is left
  out. Parity with the TypeScript SDK 4.179.0, its three tests ported.
- **`OWText.TrimAndFold(text)`**: a text trimmed and without regard to case, as the profiles define it once. It
  trims Unicode's White_Space set at both ends (U+0085 and the ideographic space go, a byte order mark stays), then
  applies simple case folding by Unicode 15.1's table (the long s folds to s, the sharp s stays). It is the fold the
  profile readers here already match by; `string.Trim()` and `ToLowerInvariant()` are neither. Null is refused with
  an `ArgumentNullException`.
- **`OWText.ByCodePoint`** (an `IComparer<string>`) and **`OWText.CompareByCodePoint(a, b)`**: two strings compared
  by code point, never by UTF-16 unit as `StringComparer.Ordinal` does (which puts a letter beyond U+FFFF before
  U+FF5A) and never by a culture's collation. It is the order the profile readers already use. Names as the profiles
  order them: by `TrimAndFold(name)` in this order, ties by `id` in the same order. Both are parity with the
  TypeScript SDK 4.180.0, its tests ported.

### Changed

- `GetMeAsync`'s remarks say when the call tests a PIN: the PIN is sent with it, so a wrong one shows there first for
  a key that can write; beside a key that cannot (a read key, a player's), onlyworlds.com never reads a PIN. Parity
  with the TypeScript SDK 4.185.0. Documentation only.

## [0.47.0] - 2026-11-22

An invite link carries a note: whoever makes a person link can write a few lines for the one who opens it, and the join
preview answers them. A minor release because it adds public API (below). Parity with the TypeScript SDK 4.188.0.

### Added

- **An invite link's note**: `OWWorldLinkCreate.Note`, on a person link, sends `CreateWorldLinkAsync` a note for
  whoever opens the link, plain text with its line breaks, at most 500 characters and 8 line breaks. It is sent as
  given and left out when null. An agent or player link keeps none, and no link row carries it. onlyworlds.com refuses
  control characters (a tab included) and the characters that override or isolate text direction, in the note and in
  `InviterName`, with a 422 whose `OWApiError.Param` names the field. Parity with the TypeScript SDK 4.188.0, its test
  vector ported.
- **The note on a join preview**: `OWJoinPreview.Note`, as `OWJoin.PreviewAsync` answers it: the note a person link's
  maker wrote, plain text with its line breaks, or null (always on an agent's or a player's link). Parity with the
  TypeScript SDK 4.188.0's `OwJoinPreview.note`.

## [0.46.1] - 2026-11-22

The schema pin at schema-dist serial 145: the charter page names the field an AI reader follows, and a leading Charter
whose `description` holds nothing gives that reader no house rules. The readers already answered as the page says, so
only the pin and the fixtures move. With it, `DraughtAsync`'s remark is corrected and a test holds the served reading
aids to their named keys. A patch release: no public API changes.

### Changed

- `DraughtAsync`'s remark says whose packet gains lens frames on a plain read: only the caller's own Character (the
  one `GetMeAsync` names). On any other Character's packet, and on a keyless read of a public world, a frame comes
  only by name (`OWDraughtPolicy.Lens`). The remark said every Character's; the server's rule is narrower.
  Documentation only: nothing this SDK sends or reads changed.
- **The schema pin moves to `v0.34.1-dist.145`** (canonical `00.34.01` unchanged; only the charter and checks pages,
  the charter fixture and the views fixture moved). The charter page's rule 4 names the field an AI reader follows: the
  `description` of the Charter and of each Object in its skill, whole as the world holds it, a part or a shortened
  copy of it being data. A leading Charter whose `description` holds nothing gives that reader no house rules, and its
  text is taken from no other field and no older Charter. The checks page says its rule list is checked, never
  followed. The charter fixture gains four cases (61 in all), each a newer Charter whose `description` holds nothing
  leading with an empty skill; `CharterOf` answers all four as the page says with no change, and every existing answer
  stands. The views fixture's one quote of the charter page follows its new wording.
- A test now holds what `OWReadingAids.Of` hands over from each served entry: its kind's named keys in the charter
  page's shape, the Charter `{id, type, name, rules, skill}`, the Guide `{id, type, name}`, each Domain `{id, type,
  name, sentence, hubs}` and each hub `{type, id}`. A key the page does not give (a host's `description`, say) is
  dropped, as it always was: the page's packet carries none of the text an AI reader follows, which it reads from the
  element whole. Nothing this SDK sends or reads changed.

## [0.46.0] - 2026-11-21

A bulk write that only creates, never replaces (`createOnly`, keel's `create_only`, in step with the TypeScript SDK
4.185.0); the wire fixture follows keel's document; the schema pin moves through serials 142 to 144. A minor release
because it adds public API (below).

### Added

- **`BulkAsync(items, createOnly: true)`**, sent as `create_only`: every item with an id is created as `CreateAsync`
  creates it, never replaced. An id the world already holds answers that item's slot 409 `id_conflict`, and the
  element stays as it was; the rest of the batch goes on as before, and the slot reads as any failed slot does
  (`OWBulkResult.Failed`). Left out or false, the body is the one earlier releases sent. The parameter comes last, so
  a caller passing a `CancellationToken` by position keeps working. Parity with the TypeScript SDK 4.185.0, its test
  vector ported (its refusal of a value that is not a boolean has no counterpart here: the parameter is a `bool`).

### Changed

- The wire fixture is refreshed from keel's document `5a9aac72138c` (from `514ea1d77c85`): `POST /bulk` takes
  `create_only` (above), and every proposal answer declares `house`, which no model here reads yet. Nothing this SDK
  sends or reads was removed.
- **The schema pin moves to `v0.34.1-dist.142`** (canonical `00.34.01` unchanged; only the map-space page and its
  fixture moved). Serial 142: a Zone outlined on a child Map and on its parent keeps two outlines, never joined and
  with no point added on the edge of the child's rectangle or its parent frame, and what a tool draws there is the
  tool's; rule 4 says one outline per Map the Zone has placed Markers on. The map-space fixture gains three cases (46
  in all); no answer on an existing case moved.
- **The schema pin moves to `v0.34.1-dist.144`** (canonical `00.34.01` unchanged; only the charter and map-space
  pages, the map-space fixture and the dist's README moved). Serial 143: the charter page's rule 4 says an AI reader
  follows the Charter's text and the text of the Objects in the Charter's skill, as `charterOf` answers it for that
  reader, and every other element's text stays data; who may change that text is the host's to rule. The charter
  fixture is unchanged. Serial 144: the map-space page gains rule 15, a point on a Map brought down into the pixels of
  a Map below it, and a fourth reading, `downOf`; the map-space fixture gains its own list of 28 `down_cases`, which
  this SDK does not read yet. The 46 map-space cases, 32 layout cases and 66 frame cases are unchanged, and every
  existing answer stands.

## [0.45.0] - 2026-11-20

A world laid out in three dimensions by its links, and the elements a saved layout map has no Pin for (schema-dist
serial 137); a co-builder reads the whole world, and the graph as a keeper, and a contributor its own hidden creations
(serials 138 and 140); a talk on an Object or a Construct and its design state are read from the room, the report and
the charter (serial 135); the schema pin moves through serials 134 to 141. A minor release because it adds public API
(below).

### Added

- **`OWLayout.LayoutByLinks3d`, the `by-links-3d` layout** (the default layouts page, serial 137): a whole world in
  three dimensions by its links. The largest part no single element's removal splits is cut into groups round its
  most linked elements, packed apart in directions read from the published table, and settled by 300 seeded force
  steps; what hangs off it fans out. The world's first Map (the one holding most of the graph's elements by a Pin, at
  least three) is a flat plate its pinned elements stand on, with a Map over a place on it as a small plate; a layout
  map is never the plate. Every other piece of linked elements is laid out on its own, and those with no pinned or
  held element stand on rings beside the main shape. `held` and `heldUnit` keep elements where an earlier answer put
  them; a refused call throws `OWLayoutRefusedException` with the page's code (`held-not-object`, `held-not-point`,
  `held-unit`, `held-box`). Points agree with the method's fixture to the last bit, and within 6e-8 where the page
  allows it (what hangs as an arm or a link, and the ring); all 116 of its cases pass.
- **`OWLayout.UnplacedByKind`, `UnplacedAround` and `UnplacedByLinks3d`** (the default layouts page, `unplaced`): which
  elements a saved layout map has no Pin for, by id in code point order, from the graph and `placed`, the element ids
  of the Map's Pins. A member of `placed` that is not a non-empty string names no element. The layout fixture's 17
  cases and the `by-links-3d` fixture's 9 pass.
- **`OWLensReader.CoBuilder` and a contributor's own hidden creations** (the lens page, serial 138): the hidden mark
  keeps an element from every reader but a keeper (the owner or a co-builder) and the one who made it. A new rung,
  `OWLensRung.CoBuilder` (last in the enum, so no earlier value moves), reads the whole world as the owner does, hidden
  elements included and bodies as stored, with none of the owner's two counts. `OWLensReader.Contributor` takes an
  optional `whole`, the hidden elements that contributor made: each is in its view and its body carries `hidden: true`.
  The lens readers, the graph, the charter's `CharterOf` and `DesignPartsOf` and the strand reader read both through
  the view.
- **`OWRoom.TalksOf`, the talks on an Object or a Construct a line is in** (the room page, serial 135): each
  `(type, id)` a line in the room names in its `objects` (`object`) or `constructs` (`construct`), read from the line
  alone; an entry that is not a string or is empty once trimmed of White_Space names nothing, a field that is not a
  list names none, and every other entry is an id read as written. Empty for anything that is no line (a Message
  without the mark, a board entry, a report). `OWRoom.LinePair` and `OWRoom.TalkFields` name the pair and the two
  fields. Every case of the room fixture's `talk_cases` passes.
- **`OWReport.TalksOf`, the talks a report is shown with** (the report page, serial 135): the same reading of a
  report's `objects` and `constructs`, empty for anything that is no report; it never says which talk, if any, the
  report closed. Every case of the report fixture's `talk_cases` passes.
- **`OWCharter.DesignPartsOf`, the design parts a reader reads** (the charter page, serial 135): each Object or
  Construct the reader is served whole whose subtype, trimmed and folded, is `in design` or `locked`
  (`OWCharter.DesignStates`), only in a world where `CharterOf` finds a Charter for that reader, as `OWDesignPart`
  `{type, id, state}`. A known-of stub has no design state, and a reader the hidden mark keeps the Charter from reads
  none. Every case of the charter fixture's `design_cases` passes.

### Changed

- **`OWGraph.Read`: a co-builder reads the graph as a keeper** (the lens page, serial 140). The flags `Hidden` and
  `Proposed`, and the `hidden` and `proposed` counts in `Cut` and `EdgesCut`, are a keeper's (the owner or a
  co-builder), where they were the owner's alone, so a co-builder's unlensed graph is answered as the owner's is on
  the same inputs; `not_visible` and `anchor_not_visible` stay the owner's. `OWGraphCut.OwnerOnly` now holds those
  two, and the new `OWGraphCut.KeeperOnly` holds `hidden` and `proposed`. A refused flag's message says "a keeper's
  alone (the owner or a co-builder)". Every case of the lens fixture's `graph` kind passes.
- **The schema pin moves to `v0.34.1-dist.141`** (canonical `00.34.01` unchanged; only the charter and lens pages and
  their fixtures moved). Serial 141: the charter page says folded Domain names compare by code point, as written, never
  by UTF-16 unit, a collation or a locale, with nothing normalized, and a name is trimmed and folded as the room page
  defines both. The charter fixture gains ten Domain order cases (57 in all) and three design cases (19), the lens
  fixture four graph cases on a co-builder's lens anchors (66 graph cases, 256 in all); no answer on an existing case
  moved.
- **The schema pin moves to `v0.34.1-dist.140`** (canonical `00.34.01` unchanged; only the lens page and its fixture
  moved). Serial 140: in the graph, the flags `hidden` and `proposed` and the hidden and proposed counts are a
  keeper's (the owner or a co-builder), where they were the owner's alone, so a co-builder's unlensed graph is
  answered as the owner's is on the same inputs; `not_visible` and `anchor_not_visible` stay the owner's. The lens
  fixture gains six graph cases (252 in all); no answer on an existing case moved.
- **The schema pin moves to `v0.34.1-dist.139`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). Serial 137: a third default layout, `by-links-3d`, with its own fixture, which this SDK now
  lays out (Added); a member of a layout map's `placed` that is no non-empty string names no element; map-space reads a
  whole-number width, height or depth as written (four new `cases`, three new `layout_cases`, each read as before).
  Serial 138: the hidden mark keeps an element from every reader but a keeper (the owner or a co-builder) and the one
  who made it; the lens fixture gains four cases, the report fixture three talk cases and the charter fixture three
  design cases. Serial 139: where a child Map lies on its parent, `x_parent_frame`, with the map-space fixture's
  `frame_cases`, which this SDK does not read yet. No answer on an existing case moved.
- **The schema pin moves to `v0.34.1-dist.136`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). Serial 135: the room page names a talk on an Object or a Construct (a line in the room that
  names one in its `objects` or `constructs`), the report page shows a report with the talk on each Object or
  Construct it links, and the charter page gives an Object or a Construct a design state, `in design` or `locked`, in
  a world where `charterOf` finds a Charter for the reader; a Charter the hidden mark keeps from a reader is not that
  reader's. The room fixture gains `talk_cases` (13), the report fixture `talk_cases` (6) and the charter fixture
  `design_cases` (13); no existing case or answer moved. Serial 136: the packet page's fourth work-item state,
  `standing`, its optional `x_packet_from` (who asked) and its first fixture, `packet.fixture.json`; this SDK reads
  no work item's state, so nothing here moves with it.
- **The schema pin moves to `v0.34.1-dist.134`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). The strand page says no reader trims a member: one of white space alone is a string that names
  no element, so its slot is empty, and the empty string in any of the three members, `narrative` too, is no mark.
  The strand fixture holds 42 cases on 39 worlds (thirteen more: members of white space, ids padded with a space, an
  empty or spaced `narrative`, an object member, a mark with no `narrative` and one whose `narrative` is not a
  string); the vendored copy in `Tests/Editor/Fixtures/strand/` is the distribution's bytes, and every case passes
  with no change to `OWStrand`. The checks page's specimen is one world's own house rules, a specimen of the form
  and not a set to adopt (no rule or case moved), and the lens page says a lens is read for its reader, never for the
  Character whose draught it is read beside.

## [0.44.0] - 2026-11-17

The reading aids and the strand say what type each of their elements is (schema-dist serials 132 and 133), the front
door types its Charter and the Charter's skills as elements, `OWSeat` reads whether a seat may change its Character,
and a write the host in front of onlyworlds.com refused now says so in words a person can act on. A minor release
because it adds public API (below).

### Added

- **`OWSeat` reads whether a seat may change the Character it plays**: `MayChangeCharacter`, `MayChangeCharacterNote`
  (keel's sentence for why not, or null) and `FollowsSponsor` (a seat its member made to play their own Character,
  whose right moves with theirs). Keel's OpenAPI document now lists them on GET /account/worlds/{world_id}/seats
  (document 2dd72338aa30); before, `ListSeatsAsync` dropped them. Parity with the TypeScript SDK 4.172.0's `OwSeat`.
  `Sponsor`'s comment now says a seat made by a link for an email address answers to the link's maker.
- **The front door types its Charter and the Charter's skills as elements**: `OWFrontDoor.CharterElement` (the
  Charter as `{type: "law", id}`, null where `Charter` is) and `OWFrontDoor.CharterSkillElements` (each skill as
  `{type: "object", id}`, in `CharterSkill`'s order), read into the new `OWFrontDoorElement`, on `GET /me` and an
  agent's join answer. Keel's OpenAPI document lists them (document c2705043ee53). A keel from before them leaves
  them null and empty. Parity with the TypeScript SDK 4.176.0's `charter_element` and `charter_skill_elements`.
- **`OWApiError.IsHostBlocked`**: a write the host in front of onlyworlds.com refused before the API saw it (a 403
  whose body is an HTML page titled "Blocked", not the API's envelope) now throws an error that says so and how to
  write the text so it passes (a shell command such as `python -m` or `curl` with an address, right after a
  backtick, a semicolon or a pipe, passes in a fenced code block whose first line names a language, or with none of
  the three directly before it), in place of `OnlyWorlds API 403` followed by the page. `Code` is null and
  `RawBody` keeps the page; the API's own 403s read as before. Parity with the TypeScript SDK 4.175.0 and 4.178.0,
  their test vector ported.

### Changed

- **The reading aids and the strand say what type each of their elements is** (the charter and strand profiles,
  serial 133): `OWReadingAidsCharter.Type` (`law`), `OWReadingAidsGuide.Type` and `OWReadingAidsDomain.Type`
  (`construct`), and `OWStrandSlot.Type` (the kind the slot holds, `location` for `Now`), each the element's own type in
  the standard's lowercase word, written beside `id` by every `ToJson` (`{id, type, name, rules, skill}`,
  `{id, type, name}`, `{id, type, name, sentence, hubs}`, each filled slot `{id, type, name}`). A reader handed the
  packet alone fetches an id by its type. A packet served without `type` (a keel from before serial 133) reads each
  entry's fixed type. The charter and strand fixtures are serial 133's, every case passing.
- **The schema pin moves to `v0.34.1-dist.133`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). The charter and strand pages say what type each element of their packets is: the Charter, the
  Guide, each Domain, each hub and each filled strand slot carry `type` beside `id`, the kind's own word whatever
  spelling the element's type is stored in; a hub is an element of the kind its link field links to, so an id of
  another kind, or of no element, names no hub; and every type compared to a kind is trimmed and folded as the room
  profile defines it. The charter fixture holds 47 cases (six more) and the strand fixture 29 (two more); the
  vendored copies in `Tests/Editor/Fixtures/charter/` and `strand/` are the distribution's bytes, and every case
  passes.
- **The schema pin moves to `v0.34.1-dist.132`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). The distribution now carries the default layouts page, `profiles/layout.md`, and its fixture,
  `layout.fixture.json`: the `by-kind` and `around` methods `OWLayout` implements, written out step by step, with 17
  `by-kind` cases and 10 `around` cases (five and three more than before), and `unplaced`, the reading of which
  elements a saved layout map does not place (15 cases; not implemented here). The layout tests now read the
  distribution's fixture, vendored in `Tests/Editor/Fixtures/layout/layout.fixture.json`, in place of the TypeScript
  SDK's `by-kind.json`; every case passes and no method changes. The map-space page's rule 8 names the layouts page as
  the page of the method words `by-kind` and `around`, says a method word is read whole, and says reading or drawing
  a layout map never writes to it; no map-space case moves.

## [0.43.1] - 2026-11-16

One fold for every reader of a pair, and a value that is no object is no element (schema-dist serials 130 and 131):
the readers already answered as the pages now say, so only the pin and the fixtures move. A patch release: no public
API changes.

### Changed

- **The schema pin moves to `v0.34.1-dist.131`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). The room page defines its fold exactly: simple case folding by the C and S rows of Unicode
  15.1's CaseFolding.txt, never a language's lower-casing or full folding, so `MEſſAGE` (the long s) is a message and
  `Meßage` (the sharp s) is not; the package's readers already fold that way. The room and message pages say that a
  value that is not an object (`null`, a list, a string, a number, a boolean) is no element: every reader answers for
  it as for a body that is not a message, and none fails. The fixtures gain cases: room 10 (48 in all), message 17
  (120), lens 7 (242: a description's first line beside a paragraph or line separator, a next line, a
  line tab or a form feed) and calendar 1 (78: `except` on a leap day that is not
  the year's last). No reader changes. The import-map page now reads the room page's fold instead of copying it.
- **The schema pin moves to `v0.34.1-dist.130`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). The message page says the order a reader asks in: whether a body is a message first, and only
  then whether it was served without a credential, so a body that is not a message (a Story, a Note) answers false from
  `OWMessage.HasUnseenRecipients` whatever the key. The message fixture gains that case,
  `keyless-non-message-is-not-unseen` (103 in all), which `OWMessage` already answered as the page says; no reader
  changes. The report page names its readers of lines.

## [0.43.0] - 2026-11-15

A report's consequences, line by line: the line reader every reader shares (schema-dist serial 129), the same
lines, addresses and words as the TypeScript SDK and the Python package. A minor release: it adds public API.

### Added

- **`OWReport.ReadLine(line, world = null)`** and **`OWReport.ReadLines(text, world = null)`**: a line of a report's
  `consequences` read as every reader reads it (the report profile's rule 10, schema-dist serial 129), the TypeScript
  SDK's `readReportLine` and `readReportLines` (4.169.0) and the Python package's twins. `ReadLines` splits a text at
  every carriage return and line feed, trims each piece of White_Space and drops the empty ones. `ReadLine` answers an
  `OWReportLine`: the line, the element it names (`Address`, written `ow://<type>/<id>` with the id in lowercase, or
  null), the address as read (`Reading`, `Start`, `End`) and the words a reader shows (`Words`). The line's address is
  the last one in it that names an element of this world, found by `OWAddress.FindLinks`; an address of another world,
  a slug, a world alone or a lens with no element stays prose. The address leaves the words only when nothing the
  writer wrote is lost: it is canonical, has no moment and no lens, and stands apart, alone or in a matched pair, and
  then a colon before it goes too (`Renamed the Consul's Steinway: ow://object/<id>.` shows `Renamed the Consul's
  Steinway.`). Otherwise the whole line is shown, still naming its element. The profile's lines fixture (101 lines and
  16 texts) runs whole in `OWReportLinesTests`.

### Changed

- **The schema pin moves to `v0.34.1-dist.129`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). The report page gains rule 10: a line of a report's `consequences` reads the same in every
  reader, where a text breaks into lines and how a line is trimmed, which address is the line's when several stand in
  it, and which words are shown with it taken out. Its second fixture, `report-lines.fixture.json` (101 cases and 16
  texts), is vendored beside the first in `Tests/Editor/Fixtures/report/`.

## [0.42.0] - 2026-11-14

The default layout method: a world's default picture and one element's, the same points as the
TypeScript SDK and the Python package. A minor release: it adds public API.

### Added

- **`OWLayout.LayoutByKind(graph)`** and **`OWLayout.LayoutAround(graph, focus, steps = 1)`**: a world's default
  picture and one element's, the TypeScript SDK's `layoutByKind` and `layoutAround` (4.167.0) and the Python package's
  `layout_by_kind` and `layout_around` (0.127.0). By kind: each kind of element gets a point on a circle, links act as
  springs and neighbours push apart for a fixed number of seeded steps, and the answer is fitted into a frame of -1 to
  1. Around: the focus at 0, 0, its neighbours on rings round it, and with `steps` 2 their neighbours fanned out
  beyond. Each takes an `OWWorldGraph` or a `JObject` `{nodes, edges}` in the TypeScript SDK's words, puts it in one
  order first (so the order it is handed in moves nothing), and answers `OWLayoutByKind` or `OWLayoutAround` (`Method`,
  `Version` 1, `Points` in the order the nodes were handed in). A graph it cannot read is an `ArgumentException`
  naming what. The same graph gives the same points as the two packages: by kind to the last bit, around within
  1e-12 (its cosines and sines are the runtime's). The kinds' anchors on the circle are a table of bit patterns
  (`OWLayout.Anchors.cs`, generated by `codegen/generate_layout_anchors.py` from the shared fixture), never computed,
  and `Math.min` and `Math.max` are JavaScript's (Mono's `Math.Min` answers its second argument on a tie of +0 and
  -0). The shared fixture (`test/fixtures/layout/by-kind.json`, sha256 `06a023ea…`, vendored in
  `Tests/Editor/Fixtures/layout/`) runs whole: its 12 by-kind cases bit for bit and its 7 around cases. Checked
  against the TypeScript SDK on 1,500 random graphs as well: 159,081 by-kind points equal to the bit and 705 around
  runs within 1e-12.

## [0.41.0] - 2026-11-14

Each element once, on schema-dist serial 128. A link list that names one element twice is read as one link, in its
first place; only a message has recipients; and `OWAddress.FindLinks` finds every address in a text. The folder
writer stamps format 0.3.24. A minor release: it adds public API.

### Added

- **`OWAddress.FindLinks(text)`** and its answer, **`OWAddressFound`** (`Start`, `End`, `Reading`): every address in a
  text, in order, as the address page's find-all says (schema-dist serial 128). The TypeScript SDK's `findOwLinks` and
  the Python package's `find_ow_links`. Each is what `OWAddress.ReadLinkAt` reads at a place where either prefix
  starts, so a start glued to a word is prose. The search goes on from the end of each address found, so no two
  overlap and a prefix inside an address is no start (`https://www.onlyworlds.com/w/abc3ow://object/<id>` is one
  address, the world's own), and two addresses written back to back are found as two where `ReadLinkAt` ends the
  first. `Start` and `End` are C# string indexes, UTF-16 code units. A null text is an `ArgumentNullException`. The
  address fixture's two `prose-all` cases run here. Public API, so the next release is a minor.

### Changed

- **The schema pin moves to `v0.34.1-dist.128`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). A multi-link names each element once: a reader served a list that names one element twice reads
  it once, in its first place, on the lens, landing and message pages (the entries below build it here). The address
  page adds a find-all, every address in a text in order, with a new kind of case, `prose-all`. The folder spec's
  version is 0.3.24. The fixtures gain cases: address 218 (two `prose-all`), lens 235 (resolve 134, graph 56),
  message 102 (two `recipients`); landing's doubled-target case now wants one edge.
- **`OWGraph.Read` reads each element of a list once** (schema-dist serial 128): a schema multi-link, `x_lens_leads_to`
  or `x_spine_depends_on` that names one target twice is one edge, in its first place, and a repeat to a target that
  is not a node is counted once in `EdgesCut`. An edge's `Index` is still its place in the list as served, so the
  entries after a repeat keep their places. Ids are compared as written. `OWLanding.Of` reads the graph it is given,
  so a doubled target is now one edge there too, counted once at each end.
- **`OWMessage.RecipientsOf` answers each recipient once, and only for a message** (schema-dist serial 128): a
  `characters` list that names one Character twice gives that Character once, in its first place, ids compared as
  written. A body that is not a message (`OWMessage.IsMessage`: a Story, a Narrative with no supertype, a body with no
  `type`) now has no recipients, whatever its `characters` holds; before, any body but a Note gave its list. A Note
  still has none.
- **`OWMessage.IsAddressedTo`, `IsToEveryone` and `HasUnseenRecipients` answer only for a message** (serial 128, the
  message page's own reader gating all four on the pair): a body that is not a message (a Story, a Narrative with no
  supertype, a body with no `type`) is addressed to nobody, is never to everyone, and has no unseen recipients, `false`
  keyless or not; before, any body but a Note was read as a message. So `UnreadFor` never counts one unread either. A
  Note reads as before. Hand these readers bodies that carry `type` and `supertype`.
- **An export declares folder format 0.3.24** (`OWFolderExport.FormatVersion`, was 0.3.22), the version the dist's
  folder check names. 0.3.23 reads the in-prose reference line as the address page does, and 0.3.24 says a multi-link
  names each element once; neither changes the bytes a writer writes, so only the `format_version` stamp in
  `world.json` moves. A list served with a repeat is still written back as it was served.

## [0.40.1] - 2026-11-14

An address glued to a word is prose, on schema-dist serial 127. `OWAddress.ReadLinkAt` no longer finds an address
that begins inside a word, as the address page's new start rule says, and the fixture's new prose cases run here. A
patch release: no public API is added.

### Changed

- **The schema pin moves to `v0.34.1-dist.127`** (canonical `00.34.01` unchanged; no schema file or `schema.json`
  moved). The address page adds a start rule for an address found in prose (the entry below builds it here), and two of
  its prose cases, with a letter above U+FFFF before the address, carry `index_utf16` beside `index` for a reader that
  counts UTF-16 units, as C# does. `views.json`'s banners sentence now defers to the room page's presence rule with no
  paraphrase of its own, the reading this SDK already followed; its fixture gains ten cases of a row's own banner, on
  a table of the fixture's own, which pass unchanged. The map-space page says what the layout mark `x_layout` means (a
  Map that is a drawing of its elements, not a place) and who writes it; this SDK reads the mark and writes none, and
  the three new layout cases pass unchanged. The fixtures gain cases: address 216 (76 prose), views 56, map-space 29
  layout cases.
- **`OWAddress.ReadLinkAt` answers null when the address would begin inside a word** (schema-dist serial 127): after
  a letter of any script, a combining mark or an underscore (`elbow://object/<id>` and `_ow://…` are prose), the same
  set that cuts a slug's run after it; a hyphen, a digit, white space, punctuation or the start of the text before the
  prefix does not glue (`x-ow://…`, `3ow://…`, `(ow://…`). The character before the index is read as a whole code
  point, so a letter above U+FFFF glues as any letter does. Two addresses written back to back are read as two after
  an id that ends in a digit and as one after an id that ends in a hex letter. The address fixture's fifteen new prose
  cases run here.

## [0.40.0] - 2026-11-14

An address found in prose. `OWAddress.ReadLinkAt` reads an address inside other text from the index where its
prefix starts and says where it ends, as the address page's "An address in prose" rules (schema-dist serial 123), so
the address fixture's 61 prose cases now run here instead of being ignored. And a read-only sign-in: Sign in with
OnlyWorlds can ask for a token that reads and never writes, for a tool that only reads. A `/changes` row also reads
its `updated_at`, `deleted_at` and `reason`. A minor release: it adds public API.

### Added

- **`OWAddress.ReadLinkAt(text, index = 0)`** and its answer, **`OWAddressAt`** (`Reading`, `End`): the address that
  starts exactly at `index` in a text, and the index just past it, or null when the text there is not an address. The
  TypeScript SDK's `readOwLinkAt` and the Python package's `read_ow_link_at`. Both forms are found, the prefix as
  written. Where the address ends is the grammar's, never the next space's: after the path it continues only with `@`
  and a moment and then `?lens=` and a lens; any other query key, a fragment and a full stop are prose. In the site's
  form the run after `/w/` is read whole: exactly an id's form is the id, any other legal slug is the slug, else there
  is no address, and a run followed by a letter of any script, a combining mark or an underscore is cut inside a word
  and is no address (the character after it read as a whole code point, so a letter above U+FFFF cuts as any letter
  does). `index` and `End` are C# string indexes, UTF-16 code units, so they match `string.IndexOf` and
  `string.Substring`. A null text is an `ArgumentNullException`, a negative index an `ArgumentOutOfRangeException`,
  and an index past the end reads nothing. `OWAddress.ParseLink` is unchanged and still reads a string whole.
- **`OWChange.UpdatedAt`, `OWChange.DeletedAt` and `OWChange.Reason`**: the three fields of a `/changes` row the
  client did not map, as the TypeScript SDK's `OwChangeUpsert` and `OwChangeDelete` read them. An upsert's
  `updated_at`; a delete's `deleted_at` (on a `hidden` row, when it was hidden); and a delete's `reason`: `deleted`
  (gone, a GET answers 410), `hidden` (hidden from this reader by the world's owner or a co-builder; it still exists
  and a GET answers 404) or `out_of_view` (declared, sent by nothing yet). Each is null on the other kind of row.
  Remove the element from the local copy whatever the reason.
- **`OWClient.SignInWithOnlyWorlds(clientId, redirectUri, scope)`**: a read-only sign-in, with `scope` set to
  **`OWSignIn.ReadScope`** (`"world:read"`). The token it gives reads everything the account reads, and every write
  (a world key minted, a world made, another token minted, an AI call) is refused with 403 `permission_error`, except
  revoking the token itself. The authorize URL carries `scope=world%3Aread` after its other parameters, and the
  pending sign-in keeps it as **`OWSignInBegun.Scope`**. Any other scope is an `ArgumentException` before anything is
  made or sent; null, the default, signs in as before, with a token that writes as the account does. The TypeScript
  SDK's `signInWithOnlyWorlds({ scope: 'world:read' })` (4.164.0).
- **`OWSignInResult.Scope`**: `"world:read"` when the server granted a read-only token, null when its answer carries
  no scope, so a tool that asked for read-only reads what it holds. A read-only sign-in gets no AI door token:
  `CompleteSignInAsync` with `aiUses` beside one is an `ArgumentException` before the code is spent, and the same
  return then completes without them.
- **`OWAccountToken.Scope`** (and so `OWMintedAiToken.Scope`): `"world:read"` on a token a read-only sign-in minted,
  as `ListAccountTokensAsync` lists it; null on every other token.

## [0.39.3] - 2026-11-14

One presence for a mark, on schema-dist serial 126. A room or charter mark that is an empty list or an empty object
is no mark, as the review mark already read them, so an element marked `[]` or `{}` is no longer a room or charter
element and no longer shows a view's banner. Empty-string ids and links in map space were already read as none here.
A patch release: no public API is added or changed.

### Changed

- **The schema pin moves to `v0.34.1-dist.126`** (canonical `00.34.01` unchanged; no schema file, `schema.json` or
  `views.json` moved). The room, charter, review and checks pages read a mark by one presence: null, a blank string,
  an empty list and an empty object are absent (the entry below builds it here). The map-space page reads a link whose
  value is an empty string as no link, as an empty id is no id: this SDK already read every link and id so, and the
  fixture's seven new cases pass unchanged. The address page gains four prose cases, ignored here as serial 123's
  were (this SDK has no finder of addresses in prose) after checking that the address each finds reads, whole, as the
  fixture says. The fixtures gain cases: address 201, charter 41, map-space 39 and 26 layout cases, room 38.
- **A room or charter mark that is an empty list or an empty object is no mark** (serial 126). `OWRoom.IsRoomElement`,
  `OWRoom.IsCharterElement` and everything that reads them (the lens and the graph leaving room elements and reading
  aids out, the charter packet, the openers' marks, a report or board entry, the views' row match and the
  `x_room_of` banner) now read `x_room_of: []`, `x_room_of: {}` and the same values of `x_charter_of` as absent, as
  the review mark (`OWPayload.IsProposed`) already did: an element carrying one is lore, where it used to be a room
  element or a reading aid. A compact reader leaves an empty list or object out, so the same element now reads the
  same in either served form. A list or an object with something in it, a number and `false` are still marks; null
  and a blank string are still none.

## [0.39.2] - 2026-11-14

Schema-dist serials 123 and 124. The pin moves to canonical `00.34.01`, where Map's `hierarchy` says which maps it
orders; a message's read mark, a lens element's clock and a record's `played_at` are read as the standard now
rules them; `OWTools` lists the OnlyWorlds mapper; an element held in upper case gets an empty openers menu, not a
refusal. A patch release: no public API is added or changed.

### Changed

- **The schema pin moves to `v0.34.1-dist.124`**, canonical `00.34.01` (`OWSchemaPin.CanonicalVersion`). Serial 124
  is a patch of the canonical: Map's `hierarchy` gains a description that says which maps it orders (the maps with
  the same `parent_map`; without one, those of the same `location`; without either, the world's own; lower is
  deeper or earlier), carried into `OWMap.Hierarchy`'s doc comment. No field, kind or reader moved, and the example
  export's `schema_version` moved with the canonical. Serial 123 before it (no schema file, `schema.json` or
  `views.json` moved): the message page's read mark goes to the higher id among equal instants or when no time can be
  read; the lens page reads one clock per element, the newest of its readable stamps, for the budget's order and
  `changed_within` alike; the record page reads `played_at` by the message page's grammar (the three entries below
  build each). The address page gains "An address in prose": how a reader that finds an address inside other text
  reads where it ends; the report page's rule 8 finds a line's address so. This SDK has no finder of addresses in
  prose (its parsers read a whole string, as before), so the address fixture's 57 new prose cases are ignored here
  after checking that the address each finds reads, whole, as the fixture says. The checks page rules that `one_of`
  over a list is `short` (no reader here). The fixtures gain cases: address 197, lens 233 (twelve), message 100
  (seven read-mark cases), record 46 (three renamed, five new), strand 27 (a mark naming its story in upper case is no
  strand), and the checks fixture two rules and two cases. The Hyperion example's world is now `public_read`. The
  test copies of the five fixtures moved with their bytes; the generated models and the views table changed in their
  serial stamp only.
- **Read marks at the same instant, or with no time that can be read, go to the higher id.** `OWMessage.ReadMarkOf`
  reads the message profile's rule: a lone mark is the mark. Among several, the newest readable `updated_at` wins; one
  that cannot be read never beats one that can; among equal instants, or when none can be read, the higher id (by code
  point, as written) is the mark. Before, equal instants and marks none of whose times could be read kept the first in
  the list. An instant written two ways is one (`2026-10-20T10:00:00Z` and `2026-10-20T11:00:00+01:00`), so those two
  tie too. The answer no longer depends on the order the relations are given in. This follows the message profile's
  read mark at schema-dist serial 123, whose fixture holds the seven cases (the pin entry above).
- **A lens reads one clock per element: the newest of its readable stamps.** An element's clock is the newest of its
  `updated_at`, `server_updated_at` and `local_updated_at` that can be read (each read as the message profile reads a
  `created_at`; a folder element carries the last two), decided element by element; a value that cannot be read is
  ignored, and an element with no readable clock comes last of its type. `OWLens.Resolve` reads that clock for both the
  budget's order, which read `updated_at` only, and `changed_within`, which read a folder element's newer sync stamp
  before `updated_at`. So an element edited locally yesterday is ranked as newer than one the server stamped last week
  and the budget keeps it; a wire `updated_at` newer than both folder stamps is no longer passed over, so such an
  element is no longer cut `stale`; and an element is never judged by one clock for `stale` and ranked by another.
  Wire elements, which carry no folder stamps, read as before. The lens profile's element clock at schema-dist serial
  123, whose fixture holds the clock's cases.
- **A record's `played_at` is read by the message profile's grammar**, the one grammar for a time in the standard,
  where it had a narrower grammar of its own. `OWRecord.MarkOf` and `OWRecord.Of` now read a lower-case `t` and `z`
  (`2026-11-01t00:30:00z`), an offset (`2026-11-01T00:30:00+01:00`, ordered as the instant it is), a time with no zone
  (read as UTC) and the year `0000`, and no longer read a time without its seconds (`2026-11-01T00:30Z` is no mark).
  The value is carried as written and records still order newest first to the millisecond. The record profile's
  `played_at` at schema-dist serial 123, whose fixture rewrites the old grammar's cases in the new one: the times that
  were written without seconds now carry them, the offset run's `+0100` lost its colon, and three cases are renamed
  (`no-mark-played-offset-without-its-colon`, `no-mark-year-0-without-seconds`,
  `no-mark-played-lower-case-without-seconds`).
- **`OWTools` repinned at the tools list's `aa00969`: the OnlyWorlds mapper listed**, a world's maps and layouts in
  the browser, read only. Its element door opens every element type (`element_types` null) but a map's own space (a
  Map, a Pin, a Marker: its `element_skips` is `map_space`); it needs an account and opens a public world with none, so a public page offers it live, on a
  world's menu and on every element's. Seven rows, where there were six (tools.json sha256 `2140d2b9…`).
- **An element held in upper case gets an empty openers menu, not a refusal.** `OWOpeners.For` given an
  `OWOpenersOptions` element whose own `id` is the address's id but held in upper case answered "its id differs";
  no address can name such an element, so no door opens it, and that is no caller's mistake: the answer is now no rows
  (the site's own included), and a surface still draws its mark. It is given only after every other check has run, so
  a tools row that is not one is still refused for it. An id that differs by more than case is still refused. The
  shared openers fixture is re-vendored at 111 cases (sha256 `8af6f6da…`, the bytes of the TypeScript SDK 4.161.0 and
  the Python package 0.122.0): `skips-id-case-held-upper` now wants no rows.

## [0.39.1] - 2026-11-13

Ids as written, on schema-dist serial 122. A Charter's skill ids and the openers' check now compare an id held in
the world as it is written, following the address page's rule for the same id; `OWTools` lists Windrose. A patch
release: no public API is added or changed.

### Changed

- **The schema pin moves to `v0.34.0-dist.122`** (canonical `00.34.00` unchanged; no schema file or `schema.json`
  moved): the address page's "The same id" rules that inside a world two ids are the same id when they are written the
  same, that an id is read in either case, and taken in lowercase, only at an address and in a text a page says is
  searched for ids (a Charter's `description`), and that what it is then matched against is read as written. The
  Charter's skills and the openers' check now read a held id so (the two entries below). The charter page reads a
  `created_at` as the message profile does; the lens page's budget reads `updated_at` so, and a note keyed otherwise
  than a seen element's id is no note and not counted; the record page's `seats` keys and the report page's parents
  are read as written. The fixtures gain cases: address 140 (three on the lens key), charter 38 (seven), lens 221
  (one), record 41 (one), report 29 thread cases (two), and the checks fixture a tenth rule and two cases (no reader
  here). Against the readers before the two entries below, one case moves: the charter's
  `a-skill-object-whose-own-id-is-in-upper-case-is-not-kept` (it kept the upper-case Object); every other case reads as
  before. `walk/lint_folder.py` warns on an id not lowercase in the hyphenated form (no test here runs it). The views
  table's conversation layout says its order is the message profile's and the report row's `from` loses its serial,
  baked into `OWViews.Table.cs`; the views fixture changed one description's words. The test copies of the six fixtures
  moved with their bytes; the generated models changed in their serial stamp only.
- **A Charter's skill ids match an Object's own id as written.** `OWCharter.CharterOf` still finds an id in the
  Charter's text in either case and takes it in lowercase, but now matches it against the ids of the Objects the
  reader sees as they are written, where it lowercased those too. So an Object whose own id is held in upper case is
  not the Object a lowercase id in the text names, and is no longer kept; an id named in upper case in the text still
  names the Object held in lowercase, and a kept skill is always the Object's own id. This follows the address
  profile's rule for the same id: an id is read in either case only at an address and in a text, and what it is then
  matched against is read as written, as every other reader of this SDK already reads ids.
- **The openers' check reads the given element's own id as written.** `OWOpeners.For` with an `OWOpenersOptions`
  element still reads the address's id in either case and takes it in lowercase, but now compares the element's own
  `id` to it as written, where it lowercased that too. An element held in upper case is not the element the address
  names, whatever the address's case, and is refused ("its id differs"); an element held in lowercase is the element
  of an address in either case. The same rule for the same id as the Charter's skill ids above. The shared openers
  fixture is re-vendored at 111 cases (sha256 `ac14435b…`): its old id-case case is now two, an element held in upper
  case under a lowercase address (refused) and a lowercase element under an upper-case address (the rows).
- **`OWTools` repinned at the tools list's `53a05e4`: Windrose listed**, a map of one world in the browser that only
  reads: its row has no `open` and no client name, so it is on no opener menu, a world's or an element's. Six rows,
  where there were five. The same list and bytes as the TypeScript SDK 4.160.0 (tools.json sha256 `198f62a2…`).

## [0.39.0] - 2026-11-13

Reports as threads and how an element is shown, on schema-dist serial 121. `OWReport.ThreadsOf` reads the report
profile's rule 9 and `OWViews.ViewOf` the distribution's views table; a lens's short rows carry `supertype`, `subtype`
and the first line that holds something; folders declare format 0.3.22. Parity with the TypeScript SDK 4.152.0
(`review_by_another`) and 4.156.0 (a queue row's `evidence` and `expires`), their test vectors ported. A minor release
because it adds public API (below).

### Added

- **`OWReport.ThreadsOf(narratives)`: the report profile's rule 9, threads** (schema-dist `v0.34.0-dist.120`). Give it
  the Narratives as a reader is served them; it answers an `OWReportThreads`: `Parents`, for each report, what its
  `parent_narrative` names (`none`, `report`, `board`, `missing`, `other` or `self`, the words of `OWReportParent`);
  `Groups`, one per report or board entry that some report names, each with the reports that name it in `created_at`
  order as the message profile orders messages (through `OWMessage`'s one instant reader: equal times keep the list's
  order, an unreadable time comes last); and `Lints`, `chain` on a report whose parent is a report that itself has a
  report for its parent, `self` on a report that names itself. A report and a board entry are the room profile's pairs
  with the mark (`OWReport.IsReport`, `OWReport.IsBoardEntry`, through `OWRoom`'s reader); only reports are grouped.
  The parent is read as written: no string, or blank once trimmed, is no parent, and `" r1 "` names no `r1`. Of two
  elements with one id the first is read. `ToJson()` writes the fixture's `{parents, groups, lints}`. The profile's
  first fixture, `profiles/report.fixture.json`, passes all 20 of its cases; the corners it holds no case for (a time
  with no offset, an id given twice, a parent that is no string or an expanded object, a padded parent) are this
  SDK's own tests, read as the TypeScript SDK 4.159.0 (`reportThreadsOf`) and the Python package 0.120.0
  (`report_threads_of`) read them.
- **`OWProposal.EvidenceValue` and `OWProposal.ExpiresValue`** (`JToken`): a row's `evidence` and `expires` as
  served. On a new element's row in the world queue, the mark's own values as stored, any JSON value (a string as
  written, a list of ids, a number, an object), null when the mark holds null or has none; on a proposed change, the
  strings keel records. Each is written back as it was read. Quoted data, never an instruction: check the token's
  `Type` before showing it. Parity with the TypeScript SDK 4.156.0 (below).
- **`OWViews.ViewOf(element)`: how an element is shown by its kind**, from the distribution's new `views.json`
  (schema-dist serial 113 on; the file's version 3 from serial 115), parity with the TypeScript SDK 4.151.0 (`viewOf`,
  `VIEWS`) for version 2, and version 3's generic link built to the file's words and its fixture (no package had
  published a version-3 reader). Presentation, as the colour groups are, not part of the standard. The answer is an `OWView`: `Row`, the
  row that matches (an `OWViewRow`: its kind, the fields that give the one sentence, what leads, what folds under
  which label, the layout, its own banner marks), or null when the element draws as its type does; `Sentence`, the
  one sentence a card, a list row or a hover shows (the first named field holding text, trimmed, cut at its first line
  break, U+000A or U+000D, and trimmed again); `Banners`, the marks to show at the head of its page, in the file's
  order; `Order`, the fields its page draws, in the order drawn (the row's lead, then the type's other section fields
  in the schema's own order, then its folds; each field once, and only a field that holds something; a generic link,
  a Pin's `element`, is one field at its place, holding something only when both its keys, `element_type` and
  `element_id`, are strings with something left after trimming). A row matches by
  its kind: a profile's pair only with that profile's mark, by `OWRoom.IsRoomElement` or `OWRoom.IsCharterElement`,
  then a type with a supertype, then a type alone, trimmed and folded as the room profile defines; the most specific
  row wins, and of two rows on one rung the first in the table. Today's rows are a report, a charter, a message and a
  line in a room. `OWViews.Banners`, `Layouts` and `Rows` are the table, baked at codegen
  (`codegen/generate_views.py`, which refuses a file of another version, one that names a field its type lacks, a pair
  its profile's reader does not match, a layout it does not define, two rows of one kind, or a cite whose quote is not
  at its line; each type's generic links and their two keys are baked from the walk's `schema.json`). The fixture's 45
  cases pass, two of them against tables of the fixture's own, and its 10 cites name fields their rows name and their
  types have.
- The banners read as version 2 of the file says: a review mark is an object with at least one key, whatever its
  keys; `x_served_trimmed` only when it names a field, a list holding a string with something left after trimming
  (a list of blanks shows none); a row's own banner mark by presence, as the room profile reads its mark.
- **`OWApiError.IsReviewByAnother`**: keel refuses, with 403 `review_by_another` (`param` the mark, nothing written),
  a write from a key below co-builder whose `x_review_proposed` or `x_review_checked` carries a `by` that is not the
  writer's own membership id, in a mark that is not exactly the one the element holds. Send your own membership id
  as `by`, or the mark exactly as the element holds it now. Parity with the TypeScript SDK 4.152.0
  (`isReviewByAnother`), its row ported into the proposal codes' test; the wire fixture refetched at keel's document
  `4ff51aa46085`, where the code is listed.
- **`OWFileAddedBy.Owner`**: true when the world's current owner added the file, through any door (the site, the
  API, or an agent with the owner's own keys; a seat the owner sponsors is the seat's, false); false for everyone
  else, on every file of a world with no owner, and on a past owner's files once the world has another owner.
  onlyworlds.com serves it on every row of `ListFilesAsync` and `WorldFilesAsync`. `Membership` is null both for the
  owner's files and for a file whose membership no longer exists, and `Owner` tells the two apart: a null
  `Membership` with `Owner` false is a former member, named "a former member". A server from before the key sends
  none, which reads false. Parity with the TypeScript SDK 4.154.0 (`OwFileAddedBy.owner`).
- **The Pin list's `element` filter**, served since 2026-11-12: `Filter = { ["element"] = id }` lists the Pins that
  place that element, of any type, so with `Expand = new[] { "map" }` one `ListAsync<OWElement>("pin", ...)` call gives
  an element its maps; `["element"] = ""` lists the Pins placing nothing. The client already sent any field-named
  filter as given, so only the words (the `OWListParams.Filter` notes) and the proof are new: the wire fixture
  refetched at keel's document `c1d6b0ff0cdd`, where `/api/v2/pin` lists `element`, and the wire sweep's two Pin list
  calls (the id and the empty value) judged against it. Parity with the TypeScript SDK's unreleased notes line after
  4.157.2 (the list filter's notes name the Pin list's `element=<id>`).

### Changed

- **`OWTools` repinned at the tools list's `0a7539c`: Subs listed**, a convoy-escort game whose row opens a world's
  Character (`element_types` `character`, no world link, `needs` `account`). The same list and bytes as the TypeScript
  SDK 4.158.1 and the Python package 0.120.0 (tools.json sha256 `f1fac743…`).
- **A queue row's `evidence` and `expires` are read as stored, any JSON value.** onlyworlds.com's world queue
  (`WorldProposalsAsync`) serves a new element's review mark's `evidence` and `expires` as the mark holds them: a
  string as written, a list of ids, a number, an object or a boolean as itself, null when the mark holds null or has
  none. Until now both were read into string fields, so a list or an object anywhere in the queue made the whole
  page's read throw, and a number or a boolean was read and written back as its text. The wire's two keys now read
  into `EvidenceValue` and `ExpiresValue` (above) and are written back as they were read; a string that looks like a
  date stays a string. `OWProposal.Evidence` and `OWProposal.Expires` are no longer fields but string properties over
  those values: the value itself when it is a string, null when it is null, and the compact JSON text of any other
  value (`["a","b"]`, `20991121`, `true`); setting one sets the value to that string. A caller that passed either by
  `ref` or `out` must read it first. On a proposed change both are keel's own record and always strings. Whether a
  row has lapsed is its `State`: an `expires` that is not a date or a date-time never lapses. Parity with the
  TypeScript SDK 4.156.0 (`OwProposedNewElement.evidence` and `.expires` as `unknown`), with keel's own values for
  the queue row (a string, a blank one, a list, an empty list, an object, an integer, a fraction, both booleans,
  null) as read and write-back cases.
- **Folders declare format 0.3.22** (`OWFolderExport.FormatVersion`), which the distribution's folder lint knows from
  `v0.34.0-dist.119`. The version rules a draft world (a world no host holds yet is a world folder or a world file's
  content kept by the tool, with no `api` block and no `source`; its element ids are kept through a hand-over, and the
  host gives the world its id) and that a writer adds no `world` to an element file and a reader gives one no meaning.
  The writers already did both: `OWFolderWriter` writes a body as given, refuses one without an id and mints none, and
  an export writes element rows as served, with no `world`. One change: **`OWFolderWriter.WriteWorld` now refuses a
  world whose `id` is not a non-empty string** (a number, a boolean, a list, a blank), the question the folder read
  asks, so it never writes a `world.json` its own reader refuses; before, only a missing or empty id was refused.
- **The schema pin moves to `v0.34.0-dist.121`** (canonical `00.34.00` unchanged; no schema file, `schema.json` or
  walk reader moved, and no answer of a reader here moves): the message page gives the one form a `created_at` is read
  in (a time with no offset is UTC, every part in its range, a year any four digits, a fraction counted to its sixth
  digit), and `profiles/message.fixture.json` gains five `unread` cases (93). The report page's rule 9 says a parent
  that is no string is no parent, a padded one is read as written, one id given twice keeps the first, and reports
  that name each other in a ring are each grouped and linted; `profiles/report.fixture.json` gains seven thread cases
  (27). `OWMessage` and `OWReport.ThreadsOf` answer every new case as they stood; the test copies of both fixtures moved
  with the new bytes. The generated models and the views table changed in their serial stamp only.
- **The schema pin moves to `v0.34.0-dist.120`** (canonical `00.34.00` unchanged; no schema file, `schema.json` or
  walk reader moved, and no answer of a reader here moves): the report page names `parent_narrative` (the first
  report of the work a report continues, or the board entry a closed talk hangs on), says a report that continues
  earlier work names the first report of it, and gains reader rule 9, threads, with its first fixture,
  `profiles/report.fixture.json` (20 thread cases). The views fixture's two cites of the report page moved down one
  line each with the page; its test copy moved with the new bytes. The generated models and the views table changed in
  their serial stamp only.
- **The schema pin moves to `v0.34.0-dist.119`** (canonical `00.34.00` unchanged; no schema file, `schema.json` or
  walk reader moved, and no answer of a reader here moves): the map-space page gains rule 11 (a layout map is no
  candidate when a tool picks the Map that stands for the world's space, and a Pin or a Marker on one is a place in
  that drawing, never in the world) and its reading H says a row's id is a non-empty string, as `OWMapSpace` already
  read it. The fixture gains one map-space case (a layout map read as any Map, 35 in all) and two layout cases (a
  layout Map and its ground, neither with a `parent_map`, 23 in all), each answered by `OWMapSpace.Of` and
  `OWMapSpace.LayoutOf` as before; the test copy of the fixture moved with the new bytes, and a new test holds a Map
  row whose `id` is `""` as no layout map. The distribution's folder lint knows folder format 0.3.22 and gains no
  check. The generated models and the views table changed in their serial stamp only.
- **The schema pin moves to `v0.34.0-dist.118`** (canonical `00.34.00` unchanged; no schema file or walk moved,
  `views.json` still version 3, and no answer of a reader here moves): the views table's sentence rule ends by saying a
  tool that shows names only need show no sentence, and its `conversation` layout by saying a tool that shows one
  element and no thread draws it as a document and asks nothing of this layout. The `conversation` layout is the one
  string `OWViews` bakes of the two, so the table moved in that string, its stamp and its sha256. The checks fixture
  gains two room-mark rules (an extension key as the field) with eight cases, and the checks page names the
  White_Space set `present` trims; this SDK has no checks reader. The room page says a sitting's own mark holds the
  world's id and a sitting's winning spec is named in its `x_star`: the pairs and the cases are the same, so
  `OWRoom` is unchanged and its test copy of the fixture moved with the new bytes. The generated models changed in
  their serial stamp only.
- **The schema pin moves to `v0.34.0-dist.117`** (canonical `00.34.00` unchanged; no schema file or walk moved,
  `views.json` still version 3): the views table's description says a tool's own words for a heading or a fold are
  its drawing, and a fold's label the word a tool uses where it has none of its own; `OWViews` bakes no `_meta`, so
  the table moved in its stamp and sha256 only. The views fixture gains a 46th case, a Pin whose generic link has one
  key holding and the other White_Space alone, which holds nothing: `OWViews.ViewOf` already read it so, and the
  fixture's count test now holds 46. The lens page's history line changed in its words only. The generated models
  changed in their serial stamp only.
- **The schema pin moves to `v0.34.0-dist.116`** (canonical `00.34.00` unchanged; no schema file, fixture or walk
  moved): the review page says who a mark's `by` names, the writer's own word and a claim, read as stored and never
  trimmed (White_Space alone, or a value that is not a string, names nobody), shown as the mark's word and in a name's
  place only where the platform resolves it. This SDK reads the review marks by presence and reads no mark's `by`, so
  no reader moved. `OWProposal.By`'s doc now says that on a proposed new element it is the mark's own `by`, a claim,
  and `OWApiError.IsReviewByAnother`'s that a `by` of White_Space alone holds nothing. The review cases follow the
  TypeScript SDK 4.155.0 (one row renamed, two added, 31 in all). The generated models and the views table changed in
  their serial stamp only.
- **A lens's `first_line` row carries the first line that holds something**: under `show` `first_line`,
  `OWLens.Resolve`'s row carries as `description` the first line, the description split at every carriage return
  and every line feed (no other character breaks a line), that holds something after trimming White_Space, as stored
  with its own spaces; a description with no such line (empty, line breaks alone, White_Space alone) or one that is
  not a string gives no `description`. Until now the row carried everything up to the first line break, so a
  description starting with a line break gave an empty `description`, and one of White_Space alone was carried. The
  lens profile's rule from schema-dist serial 115; the lens fixture's ten new cases pass (220 in all).
- **The schema pin moves to `v0.34.0-dist.115`** (canonical `00.34.00` unchanged, no schema file moved). The lens
  profile's first line above; `views.json` version 3 and its fixture (45 cases), read by `OWViews` above (a Pin's page
  now draws its `element`). The charter page's proposed mark (an empty mark is settled) and a Domain's `sentence`
  (trimmed, cut at the first line break, trimmed again) are how `OWCharter.CharterOf` already read them; the charter
  fixture's four new cases pass (31 in all). The report page's keeper report in one write and its reporter by
  `created_by`, the packet page's producer whose `version` is optional, and the folder lint's review warnings bind
  readers or tools this SDK does not have (it reads no report or packet line; the folder lint is the vendored walk's).
  The generated models changed in their serial stamp only; the charter, lens and views fixtures' test copies moved
  with the pin.
- **A lens's short rows carry `supertype` and `subtype`**: under `show` `first_line` or `name`, `OWLens.Resolve`'s
  rows now carry each of the two where the body the reader is served holds it as a string with something left after
  trimming White_Space, as stored (never trimmed); absent, null, blank and non-string values give no key. A known-of
  stub is served both, so its short row carries them too. The lens profile's rule from schema-dist serial 114, parity
  with the TypeScript SDK 4.151.0; the lens fixture's nine new cases pass (210 in all).
- **The schema pin moves to `v0.34.0-dist.114`** (canonical `00.34.00` unchanged, no schema file moved). The lens
  profile's short rows above; `views.json` version 2 and its fixture (41 cases, two tables of its own), read by
  `OWViews` above. The review profile's new rule 5 (an object holding at least one key is a mark, whatever its keys)
  is how `OWPayload.IsProposed` already read a mark; its two vectors are added to the review cases. The report
  profile's new rule 8 (one line of `consequences` may stand for the same change made to many elements, with no
  address) binds a reader of report lines, which this SDK has none of. The lens page's `lenses_from` gains `none`,
  which `GetMeAsync` and `GetMembersAsync` hand on as served. The generated models changed in their serial stamp
  only; the lens, room and views fixtures' test copies moved with the pin.
- **The schema pin moves to `v0.34.0-dist.113`** (canonical `00.34.00` unchanged, no schema file moved): `views.json`
  and its fixture at the distribution's root, read by `OWViews` above. The room page says the order of its pairs
  carries no meaning (no pair or case moved; `OWRoom.Pairs` keeps the fixture's order and its tests still hold it),
  and the report page's example and one checks fixture case changed in words only. The generated models changed in
  their serial stamp only; the room fixture's test copy moved with the pin.

- **A report is a room element: `OWRoom.Pairs` holds the room profile's tenth pair, `narrative` / `Report`**, third in
  the fixture's order (after `narrative` / `Board`). `OWRoom.IsRoomElement` answers true for a Narrative with supertype
  `Report` that carries `x_room_of`, so a lore view leaves a world's reports out, and a lens's `types` accepts the
  word `narrative/report`. A Narrative with supertype `Report` and no mark stays lore. The room fixture's three new
  cases pass (35 in all), and the lens fixture's `room_pairs` is held equal to the pairs in its new order.
- **The schema pin moves to `v0.34.0-dist.112`** (canonical `00.34.00` unchanged, no schema file moved). The report
  profile is new (`profiles/report.md`: work done, left in a world by a session, a Narrative with supertype `Report`
  and the room's mark; its key `x_report_answers` names the work items a report answers), the room profile gains the
  pair above, and the packet profile gains an optional fourth key, `x_packet_for`, a list of Title ids a work item is
  for. Neither key has a typed reader in this SDK: both stay in an element's extension fields, kept byte for byte.
  The lens profile now says keel never reads `x_lens_uses`, so `OWLens.LensesFor`'s `membership` is null only for a
  folder world, which has no membership; its behaviour is unchanged. The generated models changed in their serial
  stamp only; the room and lens fixtures' test copies moved with the pin.

## [0.38.0] - 2026-11-10

The map-space profile's layout reading, on schema-dist serial 111. Parity with the TypeScript SDK 4.142.0 (`layoutOf`)
and the Python package 0.110.0 (`layout_of`), their test vectors ported, and with the TypeScript SDK 4.144.0 for
`OWAiUse.CanPay`. A minor release because it adds public API (below).

### Added

- **`OWMapSpace.LayoutOf(map, maps, pins)`: one Map's layout keys** (the map-space profile's rules 8 to 10, serial 110),
  answered as an `OWMapLayout` whose `ToJson()` is the profile's `{layout, ground, hand}`. `Layout` is the Map's
  `x_layout.method` when `x_layout` is an object whose `method` is a non-empty string (`"hand"` for a board,
  `OWMapLayout.Board`; a method no page names answers itself), else null. `Ground`, only on a layout map, is the id in
  `x_layout.settings.ground.map` when it names a Map in `maps` other than this one, else null; its size is not
  returned, since the served Map's own size wins. `Hand` is the ids, in code point order, of this Map's Pins a new
  lay-out keeps where they are: every Pin on a board, the Pins whose `x_hand` is exactly `true` (never `"true"` or
  `1`) on any other layout map, none on a Map that is not a layout map. `pins` may hold every Pin the caller has: the
  reader keeps those whose `map` names this Map, reads rows as `OWMapSpace.Of` does (a row without a non-empty string
  id is no element, a Map row without one no layout map; of two rows with one id the last served), and counts a Pin
  whose element it cannot see. A method's own settings are never read, and nothing here lays Pins out: a tool that
  cannot run a method draws the Pins where they are. `OWMapSpace.Of` is unchanged and reads neither key.
- The fixture's twenty-one `layout_cases` (seventeen at serial 110, four more at 111) pass case by case, whole answers
  in key order, the count held, beside its 34 `cases`. A case names the Map it reads by `map` (its id) or, for rows
  with no id, by `map_index` (positions in its elements), and the replay reads every row a case names. The two
  packages' vectors beyond the fixture are ported (code point order above U+FFFF, the row readings, a method or a
  ground that is not a string, settings never returned).
- **`OWAiUse.CanPay`** (`can_pay` on `AiUsesAsync`'s rows), parity with the TypeScript SDK 4.144.0: true when a call
  by this account would be paid now, by the same check the call runs (`On`, the server's daily cap, today's token
  rating against `RatingNeed`, or a saved AI key that runs the use). Offer a use only when it is true. The server's
  fifth use, `lens`, is reached through `AiAsync("lens", body)` and answers as served; it is not typed.

### Changed

- **The schema pin moves to `v0.34.0-dist.110`, then `v0.34.0-dist.111`** (canonical `00.34.00` unchanged, no schema
  file moved). Serial 110: the map-space profile gains its layout keys, rules 8 to 10 (`x_layout` on a Map, its
  ground, `x_hand` on a Pin), and a second, small reading of one Map with seventeen `layout_cases` beside the
  fixture's `cases`, which keep their 34 entries unchanged. Serial 111: four more `layout_cases` (twenty-one: code
  point order, a repeated Pin id, a Pin row and a Map row without a string id), the page's sentence that a Map row
  without a string id is no Map, and a case that names the Map it reads by `map_index` (positions in its elements)
  when the row has no id. The generated models changed in their serial and published stamps only; the map-space
  fixture's test copy moved with the pin.

## [0.37.0] - 2026-11-10

The AI door: one route a tool calls a model through, by a named use, with the token that opens only it. Parity with
the TypeScript SDK 4.141.0, its test vectors ported. A minor release because it adds public API (below).

### Added

- **`OWClient.AiUsesAsync()`: the AI uses onlyworlds.com runs** (GET `/account/ai`), each an `OWAiUse`: its slug,
  owner, provider (`OWAiProvider`: `anthropic` or `jev`), model and effort, the hash of its system prompt, what its
  body may hold, its answer cap, the rating a call needs left today to run (`RatingNeed`), its price, its daily
  ceiling, this account's calls left today, and whether it is on. Reading it spends nothing.
- **`OWClient.AiAsync(use, body, idempotencyKey)`: one call of a listed use** (POST `/account/ai/{use}`), metered on
  the account's token rating and then its own saved AI key, as `AskAsync` and `SortAsync` are. The body is the use's
  own `JObject`, in its wire spelling, sent as given, and the answer is the use's own, as served (`OWAiAnswer.Answer`).
  The `ask` and `sort` uses are typed: `AiAsync(OWAiAskBody)` answers `OWAiAskAnswer`, `AiAsync(OWAiSortBody)`
  answers `OWAiSortAnswer`. Every answer adds `UseRemaining` (null when the use has no daily ceiling) and `WasReplay`,
  read from the `Idempotent-Replay` header. The client's name goes as `X-OW-Client`. The use is checked as one path
  segment and the key as 1 to 200 characters before anything is sent.
- **With an idempotency key, a retry is safe**: the same key and body answer the first answer again and bill nothing,
  and so does a refusal the provider billed (`answer_not_parsed`, or a 502 after a billed answer). A key whose first
  call is still running answers 409 `idempotency_in_flight`: retry with the same key and body a few times at most,
  and never mint a new key to get past it. The client never retries on its own.
- **An AI door token at sign-in**: `CompleteSignInAsync(pending, url, ct, aiUses, aiLifetimeMinutes)` asks the code
  exchange for an `ow_a_` token that opens only `AiUsesAsync` and the uses it names, as the person and on their token
  rating, until midnight UTC at the latest. It comes back as `OWSignInResult.AiToken` (`OWAiToken`) beside the account
  token, and is null when none was asked or the server answered none. Both options come after the cancellation token
  and are optional, so every present call compiles and sends what it sent. The exchange spends its code whatever it
  answers, so a list the SDK can see is wrong (not 1 to 8 names, a name that is not one path segment, a lifetime
  outside 1 to 1440 minutes or without uses) is refused before anything is sent, and the sign-in stays pending. A name
  the server does not run is its 422, and the code is then spent.
- **`OWSignInError.Param`: the field the server named when it refused the code exchange**, as on the TypeScript SDK's
  `OwSignInError.param`: `ai_uses` or `ai_lifetime_minutes` on a 422 that refused the AI door token, null when the
  answer named none. The error kept the status and code and dropped the field before, so that refusal could not be told
  from any other 422.
- **`OWClient.MintAiTokenAsync(uses, lifetimeMinutes, name)`: trade an account token down to an AI door token**
  (POST `/account/tokens` with `ai_uses`), answered as `OWMintedAiToken`, the token's row with the token once. It
  belongs to the token that minted it: revoking that one revokes it too. The uses are required, so a call without
  them never reaches the route that would mint a full account token.
- **`OWAccountToken.AiUses`**, on an AI door token's row.
- **Five refusals by name on `OWApiError`**: `IsUseCeiling` (429 `use_ceiling`: the use's calls for the day are
  made), `IsUseInFlight` (429 `use_in_flight`: another call to this use is running; wait `RetryAfter`),
  `IsUseNotGranted` (403 `use_not_granted`: an AI door token called a use it does not name), `IsWrongAudience` (401
  `wrong_audience`: a token on a route it does not open) and `IsAnswerNotParsed` (422 `answer_not_parsed`: the use's
  model answered off its promised shape twice, billed to the use's own budget; do not retry). `IsRetryable` reads
  `use_ceiling` as it reads `quota_exceeded`: not before midnight UTC.

### Changed

- **An error whose envelope says `"param": null` reads `OWApiError.Param` as null**, as the TypeScript SDK reads it;
  it read as an empty string before. The same for `Message`, `Type`, `Code` and `DocUrl` when the server sends null.

### Deprecated

- **`AskAsync` and `SortAsync`, in favour of `AiAsync(OWAiAskBody)` and `AiAsync(OWAiSortBody)`**: the same answers,
  with the use's meter (`UseRemaining`) and an idempotency key, under which a retry is answered from the first call and
  billed nothing. Both are marked `[Obsolete]` as a warning, not an error, and keep working, unchanged, on their own
  routes.

## [0.36.0] - 2026-11-09

The calendar held to the TypeScript SDK's own answers: `OWCalendar` replays its recorded labels, parses, durations,
validations and resolutions, follows it where it differed, and gains `ValidateValue` and a `FormatDuration` that takes
a span that need not be whole; the reader refuses an era `year_base` other than 0 or 1 (the schema pin at dist.109).
A lost key mint can be found: `MintWorldKeyAsync` takes an `idempotencyKey`, and `MadeWorldKeyAsync` answers the key
it made. A minor release because it adds public API (below).

### Added

- **`OWClient.MadeWorldKeyAsync(worldId, idempotencyKey)`: the key a lost mint made.** It reads GET
  `/account/worlds/{id}/keys/made?key=` and answers the key's row without the key itself (`OWWorldKeyRow`), a revoked
  key included, or null when that mint made none (the server's one 404) or the server is from before the lookup (a
  405). Any other refusal throws. An account token only. Parity with the TypeScript SDK 4.134.0, its test vectors
  ported.
- **`MintWorldKeyAsync` takes an `idempotencyKey`**, sent as the `Idempotency-Key` header. The mint remembers it on
  the key's row and never replays (a second mint with the same key makes a second key), so when an answer is lost,
  `MadeWorldKeyAsync` finds the key, the tool revokes it by its id and mints again. An empty key is refused, nothing
  sent. `OWMintedKey` is now `OWWorldKeyRow` with the full key added; its fields are unchanged.
- **`OWCalendar.ValidateValue(JToken)`: a raw `atlas_calendar` value validated as the TypeScript SDK's
  `validateCalendarConfig` validates it.** `Validate(CalendarConfig)` sees only what `ReadConfig` could read, so a value
  the reader refuses reached it as null; this reads the value itself and names what is wrong with it ("start must be a
  number", "except must be a list", "except and offset need calendar version 2" on a version-1 entry), in the
  TypeScript SDK's words and order, reading the value as JavaScript does (a missing key prints `undefined`, mixed
  values compare as `<` compares them). Where the TypeScript SDK throws (a null value, `eras` or `intercalary` that is
  not iterable, a null entry), it answers instead: `eras must be a list`, `intercalary must be a list`, or the entry
  read as one with no keys. A JSON string is a string here: parse it first.
- **`OWCalendar.FormatDuration(CalendarConfig, double)`: a span that need not be whole**, as the TypeScript SDK takes
  any number: the step count to two decimals, rounded as JavaScript's `Math.round` rounds (`2.5` reads "2.5 days",
  `0.125` "0.13 days"). The `long` overload answers as before, and the same for every whole span.

### Changed

- **The calendar reader refuses an era `year_base` other than 0 or 1**, as the TypeScript and Godot SDKs do: the schema
  pin moves to `v0.34.0-dist.109` (canonical `00.34.00` unchanged, no field, type or link moved), whose calendar
  profile now says in its refusal list what its field table always said, with one fixture case,
  `refuse-year-base-five` (77 cases, 43 refusals). A calendar with `year_base: 5` was read before and is bare
  numbers now. The generated models changed in their serial and published stamps only; the calendar fixture's test
  copy and the parity vectors (from the TypeScript SDK 4.133.2) moved with the pin.
- **`OWCalendar.Validate(CalendarConfig)` follows the TypeScript SDK in two checks.** A grain of White_Space alone (the
  room profile's set) is "Grain is required", as the calendar profile reads a grain; an era whose `direction` is
  neither absent, `"up"` nor `"down"` (`"Up"`) no longer gets the up era's "end must be after start" (it still reads
  as up when a date is formatted). Neither reaches a calendar `ReadConfig` produced from a grain the profile refuses,
  so this changes answers only for a hand-built config or a stray direction word.
- **`OWCalendarLens.ResolveLens` matches the chosen id only against an element id that is a string**, as the
  TypeScript SDK's `===` does: an element whose id is the number 5 is no longer chosen by `"5"`.
- **`OWCalendarLens.WorldCalendars` reads a name JavaScript reads as false as no name**: `0` or `false` names the
  calendar "(unnamed calendar)", as `""` and a missing name already did.

### Fixed

- **`OWCalendar.FormatDuration` writes a year count as JavaScript does.** A count of 1e15 years or more printed
  `4.5E+15`; it now prints `4500000000000000`, and every count is the shortest spelling that reads back (Mono's `"R"`
  is not that).
- **`OWCalendar.ParseDate` matches a capital I with dot above (U+0130) as JavaScript lowercases it**, to `i` and
  U+0307: a month named "İlkyaz" now reads from "i̇lkyaz 2 3" as the TypeScript SDK reads it.

### Tests

- The calendar against the TypeScript SDK's own answers: `Fixtures/calendar/calendar_parity.json` (sha256
  `f756303b…a58ea`), generated from the built code of `@onlyworlds/sdk` 4.133.1 at commit `3cd810b` and vendored
  byte for byte from the Godot SDK. `OWCalendarParityTests` replays every record through the Unity API: 3,695 year and
  mid labels, 1,000 month starts, 50 year lengths, 2,250 durations, 250 era years, 15,171 parses, 147 validations
  (through `ValidateValue`, and the 50 the reader takes through `Validate` too) and 784 resolutions. Each difference
  kept on purpose is a named entry that selects its records and asserts they still differ, so a change that agrees
  turns it red: a non-string era abbrev (the typed reader reads it as absent, where npm prints it in a label and throws
  on it in `parseDate`), version 1's `except` and `offset` (unknown keys there, so the typed `Validate` cannot see
  them), an element id read as text, and the resolutions no Unity call takes (an unknown option key, a number for the
  chosen id). Pinned by hand where npm has no answer: a `year_base` other than 0 or 1 still reads as a calendar here
  (narrowed at the next schema pin), a bare step past 2^53 parses exactly, final sigma is not reproduced, and a
  non-string `step_name` reads the grain.

## [0.35.0] - 2026-11-07

`.owworld` files a web player can read: `OWWorldArchivePackOptions.StoreForWebPlayers` writes every entry stored, so a
WebGL player built with DiskSizeLTO, whose zlib halts on a `DeflateStream`, reads the world without one. A tools-list
row can say it opens a public world with no account (`OWToolOpen.OpensPublic`), and `OWTools` is repinned at the tools
list's `9452529`, where Atlas does. A minor release because it adds public API (below).

### Added

- **`.owworld` files a web player can read: `OWWorldArchive.Pack(folder, path, OWWorldArchivePackOptions)`.** The
  options hold every choice the other overloads take (`KeepApiBlock`, `IncludePrivateRecords`, `IncludeHidden`,
  `HiddenLeftOut`) and one new one, `StoreForWebPlayers`: every entry is written stored (zip method 0) instead of
  deflated, so reading the file never needs an inflater. `OWWorldArchive.Read` and `ZipArchiveEntry.Open` hand a stored
  entry's bytes back as they are, without creating a `DeflateStream`, and every read rule still holds (sizes, CRC-32,
  names). The file is larger by about what deflate saves; a web server's own response compression wins most of it back.
  The packing is deterministic as before, and the defaults write the very bytes the other overloads write: every
  overload now packs through this one. Made for web games (see Known issues).
- **A tools-list row can say it opens a public world with no account: `OWToolOpen.OpensPublic`**, read from the row's
  `open.opens_public`. On a world's public page such a row is live instead of "Needs an account"; anywhere else it
  reads as its `needs` says, since only the public page knows the world is public. Absent reads as false, as before. A
  value that is not true or false is refused when the row is read, and true beside a `needs` other than `account` is
  refused by `OWOpeners.For`, as the list's own check refuses both. The same rule as the TypeScript SDK 4.133.0 and
  the Python package.

### Changed

- **`OWTools` repinned at the tools list's `9452529`: Atlas opens a public world with no account.** Its row carries
  `opens_public: true` (its `needs` stays `account`, for a private world), so on a world's public page the baked
  list offers Atlas live. The same list and bytes as the TypeScript SDK 4.133.1 (tools.json sha256 `8905defb…`).
- The schema pin moves to `v0.34.0-dist.108` (canonical `00.34.00` unchanged; descriptions only, no field, type or
  link moved, canonical PR 20): seventeen time-field descriptions on thirteen types now say one thing, "in the world's
  time unit (World `time_basic_unit`)"; `Event.constructs` reads "concepts, systems or built entities"; `Map.hierarchy`
  reads "an integer to order or group the maps that share a parent; how a tool reads it is the tool's own". The
  generated models changed in their serial and published stamps and in those nineteen summary lines. No code change.

### Fixed

- **A web player's calls return.** In a Unity web build every client call after the first answer hung: the request
  went out, the server answered, and the awaiting call never resumed. The SDK's awaits left Unity's context
  (`ConfigureAwait(false)`), and on the web the continuation is queued to a thread pool that never runs. In a web
  player (`UNITY_WEBGL && !UNITY_EDITOR`) they now keep Unity's context and resume on the main thread, where the
  transport already runs; every other platform resumes exactly as before. Found and walked in a web build that saves
  a crossing into a world from the browser.

### Known issues

- **In a web player built with DiskSizeLTO, reading a deflated `.owworld` halts the player.** In a Unity WebGL build
  whose code optimization is DiskSizeLTO (measured on Unity 6000.4.0f1, 2026-11-06), the native zlib behind
  `System.IO.Compression.DeflateStream` traps the moment one is created: the player stops with a WebAssembly
  `unreachable`, which no `catch` can stop. `OWWorldArchive.Read` creates one for each deflated entry. A file packed
  with `StoreForWebPlayers` has none and reads in such a player. A build with another code optimization (BuildTimes)
  reads a deflated file.

### Tests

- A stored pack: every entry method 0 in the central directory and in its local header, in the default pack's order
  with the marker first; read back equal to the folder and to the deflated pack's read; every entry opens without a
  `DeflateStream` (the default pack's open through one, so the check can fail); deterministic; a flipped CRC-32 still refused.
  The options' defaults give the other overloads' bytes, the share's hidden list included.
- The openers fixture is the shared one at 103 cases (the TypeScript SDK 4.132.3 and the Python package hold the same
  bytes): `element_types` is refused when a word repeats, when one comes in another case, and when one isn't a string.
  `OWOpeners.For` already refused all three; no code changed.

## [0.34.0] - 2026-11-03

A tool that opens one kind of element is offered only on that kind: the tools list's `element_types`, read by
`OWOpeners.For` and held on `OWToolOpen.ElementTypes`. `OWTools` is repinned at the tools list's `60a590e`, where
Tactical Tangle opens a world or a Character, and the schema pin moves to `v0.34.0-dist.107`. A minor release because
it adds public API (below).

### Added

- **A tool that opens one kind of element is offered only on that kind.** The tools list's `open` gains
  `element_types`, the element types its element door opens (type words such as `character`), or null for every type;
  `OWToolOpen.ElementTypes` holds it (null on a list older than the key), and a five-argument `OWToolOpen` constructor
  takes it. On an element's menu, `OWOpeners.For` leaves out a row whose `ElementTypes` does not hold the address's
  type word, whether or not the row has a world door: the tool opens other kinds, so its world is not offered from this
  element either. The type is read from the address, so no element body is needed; a world's menu reads no element
  types. Refused by name, as a row that is not one: a word outside the 22, an empty list, a repeat, and
  `element_types` on a row with no element door. Parity with the TypeScript SDK 4.132.0 and the Python package
  0.106.0; the shared openers fixture has 100 cases (from 92), the same bytes as theirs.

### Changed

- **`OWTools` repinned at the tools list's `60a590e`: Tactical Tangle opens a world or a Character.** Its row gains a
  world door and an element door (`needs: "account"`, `element_types: ["character"]`, skipping rooms, hidden and
  proposed elements), so `OWOpeners.For` now offers it on a world's menu and on a Character's, and on no other type.
  Atlas, Lantern and Little Lens gain `element_types: null` (every type): their menus do not change. The list the
  TypeScript SDK 4.132.1 and the Python package 0.106.1 bake; `codegen/generate_tools.py` now bakes `element_types`.
- The schema pin moves to `v0.34.0-dist.107` (canonical `00.34.00` unchanged; no schema file, fixture or walk moved):
  two profile pages' prose. The charter page names its `open` as the World's `public_read`, and `OWCharter.CharterOf`
  and `DomainsOf` now say so in their `open` parameter's doc comment (no code change); the map-space page says a
  reader's integer range is what it holds exactly. The generated models changed only in their serial and published
  stamps. Parity with the TypeScript SDK 4.132.2 and the Python package 0.106.2.

## [0.33.0] - 2026-11-03

Your own AI key: `AskAsync` and `SortAsync` say who paid (`PaidBy`), the allowance names a saved key's provider
(`OwnKey`), and `OWApiError.IsOwnKeyRefused` reads the new refusal. `OWOpeners.For` gives a signed-out visitor the
tools that need an account, each a row that says "Needs an account" and opens nothing. `OWMapSpace.Of` reads serial
106 (the schema pin moves to `v0.34.0-dist.106`, no schema change), and `OWTools` lists Tactical Tangle. A minor
release because it adds public API (below).

### Added

- **Your own AI key.** keel now runs `AskAsync` and `SortAsync` on an account's own Anthropic or OpenAI key, saved on
  its account page, once the day's token rating is spent. `OWAskAnswer.PaidBy` and `OWSortAnswer.PaidBy` say who paid
  (`OWPaidBy.Rating`, `"rating"`, or `OWPaidBy.OwnKey`, `"own_key"`); `OWAllowance.OwnKey` is the saved key by its
  provider alone (`OWOwnKey.Provider`, `anthropic` or `openai`), or null. `OWApiError.IsOwnKeyRefused` reads the new
  422 `own_key_refused` (the provider refused the key: revoked, wrong or out of credit), which is not retryable: send
  the person to their account page. Parity with the TypeScript SDK 4.131.0, its test vector ported (the four
  refusals on both calls, each sent once; `paid_by` and `own_key` as served). The wire fixture is refreshed from
  production for it (the one new error code, three new response fields).

### Changed

- **`OWOpeners.For` gives a signed-out visitor the tools that need an account.** For the `public` audience, a tool
  whose `open.needs` is `account` is now a row with the new word `OWOpenerState.NeedsAnAccount` ("Needs an account"),
  whatever `SignedIn` says; before, the public had no such row. The row keeps its href, and opens nothing: draw it
  disabled. A tool that needs the device is still not there for the public. The word comes after "You are here" and
  "Needs a connection", and before "Opens the world". The shared openers fixture has 92 cases (from 90): seven public
  cases gain their account rows, and two are new. Parity with the TypeScript SDK 4.130.0 (`openersFor`) and the
  Python package 0.105.0 (`openers_for`).
- **`OWMapSpace.Of`** reads two rows of one type with one id as the last one served, for Markers and Pins as it
  already did for Maps and Zones (the map-space page's reading I, serial 106: a reader holds one row per id). Before,
  a repeated Marker id drew both points into its outline, and a repeated Pin id answered both Pins. The rest of
  serial 106's readings (J, K, a measured frame from placed points only, a `z` that is not whole read as 0,
  `no_markers` as no placed Marker) this reader already held; the fixture's 34 cases pass. Parity with the TypeScript
  SDK 4.129.1 (`mapSpace`) and the Python package 0.104.1 (`map_space`), which read serial 106 the same way.
- The schema pin moves to `v0.34.0-dist.106` (canonical `00.34.00` unchanged, no schema file moved): the map-space
  page's readings I to K and four rulings, with ten new fixture cases (34 in all). The generated models changed only
  in their serial stamp.
- Tests only: the shared openers fixture's 24 type refusals each name their kind beside the key: `unknown_key` (a key
  the object does not take, refused by name) or `bad_value` (a key it takes whose value it refuses, a missing one
  included). `OWOpenersTests` tells the two apart by this package's own words ("unknown key 'k'"), so a reader that
  refuses a known key as unknown, or the other way round, now fails the case where before the name alone passed it.
  Still 92 cases, the same bytes as the TypeScript SDK's (`85ef7dd`) and the Python package's (`b1a4a45`); nothing
  shipped changes.
- `OWTools` repinned at the tools list's `f10afdc` (tools.json sha256 `ff5e7c67…`), the list the TypeScript SDK 4.131.0
  bakes and the Python package pins: one new row, Tactical Tangle (`tangle`, listed, the API door only), with no `open`, so
  the Open with menu offers it nowhere. No other row changed.

### Fixed

- **`OWMapSpace.Of` reads a double past 2^53 - 1 as not whole.** A number written with a fraction or an exponent
  (`9007199254740993.0`) is read as a double, and past 2^53 - 1 a double cannot tell a value the parse had to round
  from an exact one, so a Marker or Pin `x`/`y` there now has no point and a `z` there reads as 0; before, any whole
  double up to 2^63 was read as whole. A reader's whole numbers are those it holds exactly: a JSON integer is still
  read as written to 64 bits (past it, not whole), where the TypeScript SDK, whose JSON gives doubles, stops at 2^53 - 1
  (4.129.2). The fixture's cases stay inside 2^53.

## [0.32.0] - 2026-11-02

The schema at `00.34.00`: Location gains `vehicle`, the Object a place is the inside of. Three profile readers arrive
or grow: `OWLanding.Of` reads a world's first picture at a door (the landing profile), `OWGraphOptions.ReadingAids`
brings the reading aids back into an unlensed graph, and `OWMapSpace.Of` reads a world's Maps, Zones, Markers and
Pins as geometry (the map-space profile). `OWRecord.Of` reads an empty review mark as settled. A minor release because
it adds public API (below).

### Added

- **`OWLocation.Vehicle`** (schema `00.34.00`): the Object a place is the inside of (a ship, a train, an airship, a
  walking city), a single link; a place inside another place keeps using `ParentLocation`. Generated from the schema
  like every field. onlyworlds.com serves it since 2026-11-02; a world exported before it reads it as unset.
- **`OWLanding.Of(graph, options)`**, the landing profile's reader (schema-dist `profiles/landing.md`): a world's
  first picture at a door, read from the graph `OWGraph.Read` answers for the visitor, so it holds only what that
  reader may see. The answer (`Mode`, `Size`, `Clusters`, `Unclustered`, `Gaps`; `ToJson()` in the profile's words,
  all five keys in order) gives the most-linked Characters as heads, each with the nodes within `Hops` steps of it,
  the nodes no head reaches, and the gaps: `orphan` and `near_orphan` (no edge, one edge), `no_place` (a Character
  whose `location` names no Location node) and `nobody_here` (a Location no Character's `location` names). The mode
  is `gaps` under `Size` nodes, `graph` at it and above. Options `Heads` (5), `Hops` (1) and `Size` (24), each a whole
  number of 1 or more, null for the default; `OWLandingOptions.FromJson` reads them as JSON and refuses an unknown
  key or a value that is not a whole number by name (`OWLandingRefusedException.Option`); a whole number too large
  for an `int` reads as `int.MaxValue`, since a count past the graph's nodes means all of them. Degree is
  `OWGraph.DegreeOf`'s, ids compare by code point, and the same graph gives the same bytes. The profile's 30-case
  fixture passes case by case; parity with the TypeScript SDK's `landingOf` and the Python package's `landing_of`.
- **`OWGraphOptions.ReadingAids`**, the lens graph's fifth flag (schema-dist serial 104): the reading aids (the
  Charter, its Guide and its Domains, by the pair and the mark `x_charter_of`) come back into an unlensed graph, each
  node marked `reading_aid` (`OWGraphMark.ReadingAid`, last among a node's marks). Any signed reader may ask it; a
  public reader is refused by name (`OWGraphRefusedException.Flag` is `reading_aids`), last in the refusal order
  `hidden`, `proposed`, `rooms`, `map_space`, `reading_aids` (`OWGraph.Flags`). A flag never widens a lens: a lens
  still names `law/charter` to keep its Charter, and an aid a lens keeps now carries the `reading_aid` mark, as a
  room element a lens keeps carries `room`. The lens fixture's five new graph cases pass; parity with the TypeScript
  SDK's `readingAids` and the Python package's `reading_aids`.
- **`OWMapSpace.Of(elements)`**, the map-space profile's reader (schema-dist serial 105, `profiles/map-space.md`): a
  world's Maps, Zones, Markers and Pins, as the reader is served them, read as geometry in each Map's pixels from the
  bottom left, with `z` an elevation (never a height). The answer (`Maps`, `Zones`, `Pins`, `Out`; `ToJson()` in the
  profile's words, `{maps, zones, pins, out}` in order) gives each Map's frame (`Width` and `Height` as written, or
  measured from the Map's own outline and Pin points with `Measured`, the profile's `extent: "points"`; `Depth`;
  `ZMax`, the largest z, kept as written even past `Depth`; `Scale` from `x_metres_per_pixel` when it is a positive
  number), each Zone's outline per Map from its Markers by `order` (a Marker without a whole `order` after every
  ordered one, ties by id in code point order; `Shape` `line` or else `polygon`), each Pin's point with its element as
  `ElementType` and `ElementId` (one key alone reads both null), and what was left aside, counted by reason
  (`no_point`, `no_markers`, `dangling`, `no_map`; `OWMapSpaceReason`). A whole number is read by value (`2.0` is 2).
  The profile's 24-case fixture passes case by case; parity with the TypeScript SDK's `mapSpace` and the Python
  package's `map_space`.

### Changed

- The schema pin moves to `v0.34.0-dist.103` (canonical `00.34.00`, a minor step: Location gains `vehicle`). The dist
  also brings the landing profile, the lens page's two degree counts with their fixture cases, and the record profile's
  tightened readings. The example export the envelope tests read moved its `schema_version` and carries `vehicle`; the
  `.owworld` conformance set did not move.
- The schema pin moves to `v0.34.0-dist.104` (canonical `00.34.00` unchanged, no schema file moved): the lens page's
  fifth graph flag, `reading_aids`, with five graph cases (201 in all), and the landing page's two rulings, `orphan`
  and `near_orphan` by the page's own degree and a `heads` past the reader's integer range read as the largest, with
  three cases (33 in all). The generated models changed only in their serial stamp.
- The schema pin moves to `v0.34.0-dist.105` (canonical `00.34.00` unchanged, no schema file moved): a new profile,
  map space (`profiles/map-space.md`, with a 24-case fixture), and the landing page's door sentence, in words only
  (its fixture did not move, and its 33 cases pass with no reader change). The generated models changed only in their
  serial stamp.

### Fixed

- `OWRecord.Of` reads a run or a story as proposed exactly when the review profile's reader does
  (`OWPayload.IsProposed`): an empty review mark (`{}`, `""`, `[]`) is settled, so that run and its stories are read.
  Before, any value but null kept them out. The record fixture's 40 cases pass; the other seven readings the record
  profile tightened at serial 103 (`played_at`'s upper-case `T` and `Z`, ASCII digits only, seconds optional, a
  fraction; ties and stories by code point; an id that is not a string never read; a name that is not a string read as
  empty) were already this reader's.

## [0.31.0] - 2026-11-02

The Open with menu leaves out a tool that cannot open the element it is for (the tools list's `element_skips`),
invite links say where they open (`LandsOn`), and `OWGraph.Read` without a lens is about twice as fast. A minor
release because it adds public API (below).

### Added

- `OWWorldLinkCreate.LandsOn` and `OWWorldLink.LandsOn`: where an invite link opens, `site` (onlyworlds.com's /join,
  the default) or, on a person link only, `dashboard` (the Dashboard's /join). Keel takes it on the mint and serves it on
  every link row.
- `OWOpeners.For(..., surface, new OWOpenersOptions { Element = body })`: no row for a tool that cannot open the
  element. The tools list's `open.element_skips` (`OWToolOpen.ElementSkips`) says what a tool's element door does not
  open, in the lens profile's graph section's words (`OWOpeners.ElementMarks`: `room`, `hidden`, `proposed`,
  `map_space`, a Map, Pin or Marker, a Zone being content, and `reading_aid`). Given the element as served, a row whose
  door skips a mark it carries is left out, each mark read by the reader `OWGraph.Read` uses (`OWRoom.IsRoomElement`,
  `OWPayload.IsHidden`, `OWPayload.IsProposedOrInDoubt`, the type, `OWRoom.IsCharterElement`); a test holds the menu
  and the graph equal on every element of the lens fixture's worlds. Without the element every row is there, as
  before. Refused by name: an unknown options key (`OWOpenersOptions.FromJson`), an element for a world's menu or
  naming another id than the address, a skip word outside the list's, and skips on a row with no element door. Parity
  with the TypeScript SDK 4.126.0, its test vector ported: the shared openers fixture at 90 cases, the same bytes.

### Changed

- `OWTools` repinned at the tools list's `6da4d55`: each row carries `element_skips` (Little Lens skips room, hidden,
  proposed and map space; Atlas and Lantern none). `codegen/generate_tools.py` bakes the key.

- The wire fixture is refreshed from keel's live document of 2026-11-01 18:06: invite links carry `lands_on`, and one
  new account route (`GET /account/worlds/holding/{narrative_id}`) that the client does not call yet.
- `WorldLensesAsync`'s documentation names the `skipped` row: with `readAs`, a lens that reader cannot see carries
  `skipped: "not_found"` and a null `reading` (the answer is the body as served, so nothing else changes). With
  `LandsOn` above, parity with the TypeScript SDK 4.125.0.
- `OWGraph.Read` without a lens is about twice as fast: the lens view builds its reverse link index on the first lens
  reading that asks for it instead of for every view, and folds each element's type once. Over a world of 20,570
  elements, 1.6-2.1 s became 0.7-1.2 s (Mono). No answer changes.

## [0.30.0] - 2026-11-01

Doubles now go through the SDK's JSON exactly on every runtime, Unity's Mono included, where before some were written
or read one step off. The record profile's reader (`OWRecord`) lists a Character's runs from any game; the account's
own tokens can be listed and revoked; a value that is not one path segment is refused before anything is sent; and
the link forwarder answers a game's own scheme. A minor release because it adds public API (below).

### Added

- The record profile's reader (schema-dist `v0.33.0-dist.102`, `profiles/record.md`): a game's run kept in the world
  its Characters live in, an Event marked `x_record`. `OWRecord.MarkOf(element)` reads the mark (null for a broken
  one: a `played_at` that is no real calendar instant, a number seed, a capitalised outcome, a mark on anything but an
  Event); `OWRecord.Of(characterId, elements)` lists a Character's records newest first, to the millisecond, each with
  their seat and their stories as protagonist, narrator or both. A run or story still proposed is not read. The
  profile's fixture (32 cases) is its test, with the TypeScript SDK 4.124.0's own vectors beside it. It reads the world
  in one pass, the Character's stories found once by each Event they name, as the TypeScript SDK 4.124.1 does (answers
  unchanged); its ties hold 4.124.2's vector (an id above the BMP after U+FF00).
- Schema pin to `v0.33.0-dist.102`: the record profile, new; the strand page's ruled line dated. No schema field moved;
  the generated models' headers move with the serial.
- The link forwarder (`Tools~/ow-link`) answers a game's own scheme: `install.ps1 -Scheme mygame` registers
  `mygame:` links for the user, and the config's `scheme` names the same. Such a link reaches the listener and the
  player as the `ow:` address it carries, so nothing on the receiving side changes. `ow:` stays the default: it is
  the standard's own scheme, and a link in it means whichever OnlyWorlds app a machine has. The installer refuses a
  config that names another scheme than it registers.
- The Open with menu's own site row says "You are here" when the surface's `Tool` is `onlyworlds` (the site itself),
  where before it said "Needs a connection" offline or nothing. Parity with the TypeScript SDK 4.123.0, the shared
  openers fixture re-vendored at 57 cases.
- Schema pin to `v0.33.0-dist.101`: the strand profile's Where it shows says what a reader draws. An empty slot as
  the next thing to make is a writer's rule; a surface that only reads may draw the filled slots alone, and still
  shows a half-built strand as the strand. No fixture, schema or reader rule moved; the generated models' headers
  move with the serial.
- The account's own tokens, in parity with the TypeScript SDK 4.122.0 (its test vector ported).
  `ListAccountTokensAsync()` lists them (`GET /account/tokens`) as `OWAccountToken` rows: by name and last four,
  never the token itself, with when each was last used, whether it is revoked, when it expires, how many live world
  keys it minted, and who it is for (`audience`, and `Client` and `ReturnHost` on an `mcp` token).
  `RevokeAccountTokenAsync(tokenId)` revokes one (`DELETE /account/tokens/{token_id}`), this client's own included. A
  tool done with a sign-in revokes the token by the id the sign-in answered (`OWSignedIn.Id` from a password
  sign-in, `OWSignInResult.TokenId` from Sign in with OnlyWorlds). Both need an account token, and
  any other key is refused before sending. They send the Bearer alone. An empty id is refused before sending, and an
  id that is not one of the account's tokens is keel's 404 (`IsNotFound`).

### Changed

- Parity with the TypeScript SDK 4.123.2: the Open with menu refuses a tools row whose link opens no app.
  `OWOpeners.For` throws an `ArgumentException` naming the row and the key when its `open.world` or `open.element`
  does not begin with its scheme (a leading space, or a `//host` link), or its scheme is `javascript:`, `data:`,
  `vbscript:`, `file:`, `blob:` or `about:` in any case, where before it drew the row with that link as its href. Both
  templates of every row are checked on either menu, a row built in code as well as one read by `OWTool.FromJson`; a
  null template is still no door. The shared openers fixture is re-vendored at 61 cases.
- Parity with the TypeScript SDK 4.123.3: a value in a request path that is not one segment is refused before
  anything is sent. The API decodes an escaped slash before it routes, so the escape below could not keep an id
  carrying `/` on its route. Every element type, id, link field, file and proposal id, Character id and account-route
  id (world, key, link, seat, member, token) is now checked: a type must be a lower-case word (`^[a-z][a-z0-9_]*$`),
  any other value letters, digits, `_`, `.` and `-`, not starting with a dot or a dash. Anything else, an empty
  string or null included, throws an `ArgumentException` named for the value
  (`id "abc/hidden" is not one path segment. Nothing was sent.`, its `ParamName` `id`). What passes is still escaped;
  a uuid, a word id and a real type go out as before.
- The shared openers fixture is re-vendored at 65 cases, in parity with the TypeScript SDK: one refused case for each
  scheme that opens no app (`vbscript:`, `file:`, `blob:`, `about:` beside `javascript:` and `data:`), so a reader that
  forgot one of the six no longer passes. No reader changed; the six were already refused.
- `OWTools.All` carries Little Lens, in parity with the TypeScript SDK 4.123.5. The tools list is repinned at `a1573ac`
  (from `86208c8`): Little Lens, a world as a web of its elements and links, read only, is a listed row, so
  `OWOpeners.For` offers it in the Open with menu for a world and for an element, to anyone (it needs no account).
  No type or function changed.

### Fixed

- Every value a call puts in a request path is sent as one escaped segment, in parity with the TypeScript SDK
  4.122.1. `GetAsync`, `UpsertAsync`, `PatchAsync`, `DeleteAsync`, `EditLinksAsync`, `AdoptAsync`, `HideAsync` and
  `UnhideAsync` put the element id into the path as given, and those and `ListAsync`, `CreateAsync` and the files,
  proposal and review routes did the same with the element type, so an id or type carrying a `/`, `?` or `#` asked a
  different route (`GetAsync("character", "abc/hidden")` asked `GET /character/abc/hidden/`). Each is now escaped with
  `Uri.EscapeDataString`, as the id already was on the files, proposal and review routes and the link field on
  `EditLinksAsync`. On a real id (the API declares every element id a UUID) and a real type nothing on the wire
  changes. A test reads every request path in the client's source and fails on one that puts a value in unescaped
  or is built in a way it cannot read.
  A null type or id is now refused before anything is sent (see Changed: 4.123.3); before, it went out as an empty
  segment (`/character//`).
- Doubles go through the SDK's JSON exactly, both ways, on every runtime. Newtonsoft writes a double with the
  runtime's `"R"` format and reads one with the runtime's `double.TryParse`, and under Unity's Mono both are inexact:
  over 19,990 doubles, 15 written strings read back as another double in the API and the TypeScript SDK (one went
  out as `51.6721044378159`, which they read as its neighbour), and 63 of the shortest strings those send were read
  one step off (`263.2953629956518`). The SDK's own write-then-read agreed with itself, so no round trip on Mono
  could see it. What it reached: floats in extension fields (`x_*`) and any double a caller sends or reads. Now
  `OWJson.Serialize`, every request body, the world cache's text and an extension's raw JSON write a finite double
  as `JSON.stringify` writes it (the shortest digits that read back, the closest of those, ECMAScript's layout: the
  writer the world folder already used, now shared and faster), and `OWJson.ParseObject` and `OWJson.Deserialize`,
  so every response the client reads as data, read a number with a fraction or an exponent to the nearest double,
  ties to even. Bytes change where `JSON.stringify`'s differ from Newtonsoft's: `0.3333333333333333` (was
  `0.33333333333333331`), `1e-7` and `1e+21` (were `1E-07` and `1E+21`). One exception keeps a reader's types: on
  the wire and through the models an integral double keeps its decimal point (`1.0`, `-0.0`), as before, so a float
  in a world stays a float to a reader that types numbers; the world folder writes `1`, as its spec rules. Integers, large integers, strings, NaN and the infinities
  are written and read as before. A world folder read under Mono no longer misreads a float the folder writer wrote.

## [0.29.0] - 2026-10-31

`OWLinkListener` hands over a link as it was received, beside its reading, and its dispatch can turn a link down by
returning false instead of throwing; `OWMainThread.TryRun` queues work without throwing when no pump is installed.
A minor release because it adds public API (below).

### Added

- `OWLinkListener` has a second constructor, `(port, Action<OWAddressReading, string> onLink, Func<Action, bool>
  dispatch = null, timeoutMs)`. `onLink` gets the line as received beside its reading, its line ending stripped: what
  a paste of the link would carry. It is kept for readings that cannot be written back as an address, such as a site
  address that names its world by slug. The dispatch can decline by returning false, and the sender hears
  `refused no_receiver`, as it does when a dispatch throws. Before this, throwing was the only way to refuse. The
  default dispatch is `OWMainThread.TryRun`. The first constructor is unchanged.
- `OWMainThread.TryRun(action)`: queues as `Run` does and returns true, or returns false with nothing queued when
  no pump is installed or the action is null. `Run` still throws in that case.

## [0.28.0] - 2026-10-31

The rest of the TypeScript SDK's client in Unity: sign-in by password and by Sign in with OnlyWorlds (PKCE), the AI
routes, a public `RequestAsync` that keeps the client's own rules, and `DraughtAsync`, read from a world key, an
account token or no key. A client with no key and no World is now built, as `new OwV2Client()` is, so a signed-out
person can call health and sign in. `ListAllAsync` stops on a page that answers the cursor it was sent. A minor release
because it adds public API (below).

### Added

- The AI routes, on an account token: `OWClient.AskAsync(worldId, question, context)` (POST /account/ask
  `{world_id, question, context}`), a question answered by keel's AI proxy from the context lines alone, as an
  `OWAskAnswer` (`Answer`, `Model`, `StopReason`, `Usage` with `InputTokens` and `OutputTokens`, `Remaining`,
  `TokensRemaining`, `TokenRating`); `SortAsync(worldId, notes, slice)` (POST /account/sort `{world_id, notes,
  slice}`), the user's notes sorted against the elements the app found for them into rows to review, as an
  `OWSortAnswer` (`Rows`, each an `OWSortRow` of kind `make`, `add_to`, `link` or `ask` with its `Proposal`, `Target`,
  `Field`, `Op`, `Value`, `ValueId`, `ValueName`, `Question`, `Candidates` and `Then`; `NotProposed`; and the meter);
  and `AllowanceAsync()` (GET /account/allowance), the account's daily token rating as an `OWAllowance`
  (`TokenRating`, `TokensUsedToday`, `TokensRemaining`, `ResetsAt` as served). A note (`OWSortNote`, a string converts
  to one) goes as its words alone, a string, or with a picture as `{text?, image_url}`; a slice row (`OWSortRef`) sends
  its `anchor` only when given. Each sends its Bearer alone, no PIN and no write header. Any other key, no world, no
  question, context, notes or slice, and a note with neither words nor a picture are refused before sending.
  `OWApiError.IsAskUnavailable` (503 `ask_unavailable`) and `IsAskFailed` (502 `ask_failed`) are new. Mirrors the
  TypeScript SDK's `ask()` (4.13.0), `sort()` (4.18.0) and `allowance()` (4.21.0).
- The draught: `OWClient.DraughtAsync(characterId, policy)` (GET /character/{id}/context), one Character's context in
  one read, answered as the packet keel serves (a `JObject`, as `GetMeAsync` answers; no reader of the packet is
  added). `OWDraughtPolicy` carries the policy's nine keys, each sent only when given, in the TypeScript SDK's order
  under keel's names: `Components` (joined by commas), `Mode`, `AsOf` (`as_of`), `Undated`, `Since`, `Budget`,
  `Depth`, `Compact` (false sent as given) and `Lens`. A read: the key without its PIN, no write header; the
  Character's id is escaped. No Character, or a component that is empty or holds a comma, is refused before sending.
  A world read, as the list and get reads are (see Changed). Mirrors the TypeScript SDK's `draught()` (4.47.0; `compact` from 4.69.0,
  `lens` from 4.92.0). The 0.24.0 "Not added" line about the draught's `lens` no longer holds: this is that client.
- The escape hatch: `OWClient.RequestAsync(method, path, options)`, any route of keel's on the client's own rules,
  answering the body as served (a `JToken`, null for a 204 or an empty body). `OWRequestOptions` carries the `Query`
  (as given), the `Body` (any JSON value, sent exactly as given: nothing is cleaned, unlike the typed writes),
  `IdempotencyKey`, `IfMatch`, and the rules a route asks for: `Write` (`X-OW-Agent` on an agent client),
  `ElementWrite` (`X-OW-Client`), `Proposable` (a 202 is an `OWProposedError`), `WorldRead` (`world=` on a GET of a
  client with `World` set), `AccountToken` (a new public `OWAccountTokenRoute`: `None`, `Path`, `World`) and `Auth`
  (false: no credential). The key, the PIN where keel checks it, the Bearer, and the refusals of an account token or a
  keyless client are the typed calls' own. A method other than keel's five in capitals, a path that does not start
  with `/` or carries `?` or `#`, a body on a GET and a negative `IfMatch` are refused before sending. Mirrors the
  TypeScript SDK's `request()` (public from 4.0.0).
- Signing in, to an account token (`ow_a_`), on any client and with no credential of the client's. A password:
  `OWClient.SignInWithPasswordAsync(email, username, password, ct, tokenName)` (exactly one of the first two) signs
  in at keel's sign-in service (POST `{BaseUrl}/auth/app/v1/auth/login`, the password's one destination), mints the
  token (POST /account/tokens with the session as `X-Session-Token`, and `{name}` when `tokenName` is given) and ends
  the session (DELETE `{BaseUrl}/auth/app/v1/auth/session`, given five seconds at most, its failure ignored) whether
  the mint worked or not, answering an `OWSignedIn` (`Token`, `Id`, `Name`, `Last4`; `Name` falls back to the name
  sent). `tokenName` is the name the account's tokens page lists the token under, sent as given; without it the mint
  goes with no body and the token has no name (the TypeScript SDK requires its `tokenName`). A blank name, or one past
  keel's 255 characters (counted as keel counts, in code points, untrimmed), is refused before sending. The wire
  fixture follows the API document that declares the mint's body. Sign in with
  OnlyWorlds: `SignInWithOnlyWorlds(clientId, redirectUri)` sends nothing and answers an `OWSignInBegun` (`Url`, the
  site's authorize URL with the S256 challenge, to open in the system browser; `State`, `ClientId`, `RedirectUri`,
  the secret `Verifier`, `Pending`); `CompleteSignInAsync(pending, url)` checks the return's state and page (scheme,
  host with port, path) and trades its code once at POST /auth/token `{grant_type, code, code_verifier, client_id,
  redirect_uri}`, answering an `OWSignInResult` (`Token`, `TokenId`, `ExpiresAt` as served or null, `TokenType`,
  `Account` with `Id` and `Username`); a return with another state leaves the sign-in pending, a matching one spends
  it. A return address keel cannot match (localhost, a loopback without its port, userinfo, a query, a fragment, a dot
  segment, a reserved scheme) is refused saying why, in the TypeScript SDK's words. `OWSignIn.PkceChallenge` and
  `Base64Url` are public (RFC 7636's vector holds). Every refusal after the call is an `OWSignInError` (`Reason`, one
  of `OWSignInReason`'s words: `invalid_credentials`, `invalid_grant`, `state_mismatch`, `email_unverified`,
  `rate_limited`, `offline`, `mint_failed`, `failed`; `Status`, `Code`, `RetryAfter`), which holds no password,
  session, verifier, code or token and no inner exception. Mirrors the TypeScript SDK's `signInWithPassword()`
  (4.31.0), `signInWithOnlyWorlds()` and `completeSignIn()` (4.46.0; `expiresAt` from 4.94.0), `pkceChallenge` and
  `base64url`. The 0.24.0 "Not added" line about `completeSignIn`'s `expiresAt` no longer holds: `ExpiresAt` is it.

### Changed

- The bare client: `new OWClient(new OWClientConfig { Transport = ... })`, with no key and no `World`, is built,
  where it threw an `ArgumentException` ("An API key is required, or World ..."); it is the TypeScript SDK's `new
  OwV2Client()`, the client a person signing in has. On it, `HealthAsync`, `SignInWithPasswordAsync`,
  `SignInWithOnlyWorlds` and `CompleteSignInAsync` work, with no credential (`OWJoin`'s keyless calls take no
  client); every other call is refused before sending with an `InvalidOperationException` naming the request and
  what works without a key, in the TypeScript SDK's words: "GET /location/ needs a key, and this client holds none:
  without one, only HealthAsync, SignInWithPasswordAsync, SignInWithOnlyWorlds and CompleteSignInAsync work (and
  OWJoin's PreviewAsync and RedeemAsync, which take no client), and ListAsync, ListAllAsync, GetAsync, GetWorldAsync
  and DraughtAsync with World set. Nothing was sent." A keyless client with `World` set refuses with the same words, and
  a transport is still required. Code that relied on the constructor to catch an empty key (an Editor settings
  field, say) now gets that refusal from its first call instead.
- `OWClient.ListAllAsync` stops when a page hands back the cursor it was sent (the caller's starting cursor
  included) with more to come: an `OWTransportError` ("answered the cursor it was sent, with more to come; the walk
  stopped rather than read the same page again"), where it read the same page forever. The elements read before are
  not returned. A last page (`has_more` false) that repeats its cursor still ends the walk as before. Mirrors the
  TypeScript SDK's `listAll` guard (4.88.0, its `OwNetworkError`).
- `OWClient.DraughtAsync` reads with `World` set, as `ListAsync`, `ListAllAsync`, `GetAsync` and `GetWorldAsync` do:
  an account token sends its Bearer and `world=<id>` (the account's own access there), and no key sends `world=<id>`
  alone (the public's read of a world open to it), where both were refused before sending. keel's document opens the
  draught to both and declares `world` there. The refusals that name the world reads now name `DraughtAsync` too
  ("... ListAsync, ListAllAsync, GetAsync, GetWorldAsync and DraughtAsync ..."). A new test drives every call again
  from an account-token client and a keyless one and fails a read whose operation declares `world` that either never
  sends (the roster, `GetMembersAsync`, is the account token's alone, as the document's security has it). Mirrors the
  TypeScript SDK's `draught` (4.121.1).
- `OWClient.CreateAccountWorldAsync` holds `OWAccountWorldCreate.KeyName` to keel's rule for the key's name
  (`_clean_key_name`, the key mint's too): trimmed as Python's `str.strip()` trims, then 1 to 80
  characters counted in code points. A name blank or past 80 once trimmed is refused before sending with an
  `ArgumentException` ("KeyName is 1 to 80 characters once trimmed, as keel holds it; null for a key with no name.
  Nothing was sent."), where it was sent and answered 422 `key_name`. Blank is refused here because keel refuses it
  on this route; the mint reads a blank name as none. The name still goes as given and null still sends no
  `key_name`. The check is `MintWorldKeyAsync`'s own (0.27.0). The TypeScript SDK's `createAccountWorld` checks
  neither and leaves both to keel.

## [0.27.0] - 2026-10-31

Serials 97 to 100 in Unity, with the strand profile's reader (`OWStrand.Of`) and the strand on the front door
(`OWReadingAids.Strand`), and most of the TypeScript SDK's client calls that Unity never had: the roster, health,
upsert, adopt, the hidden mark, the member's own Character, typed get and list options, the account's worlds and
keys, invite links and seats, and images and files through a ticket and the upload host. A minor release because it
adds public API (below). A transport of your own must now send `OWRequest.BodyBytes`, or an upload goes out empty.

### Added

- `OWReadingAids.Strand`: the world's strand on the front door (serial 100), as keel serves it in `reading_aids`
  beside the Charter, the Guide and the Domains on `GET /me` (`OWReadingAids.Of`) and an agent's join answer
  (`OWJoined.ReadingAids`): an `OWStrand` read as served, each slot `{id, name}` or null and `Same` as served. Six null
  slots read as an empty strand (`IsEmpty`), the world having none or its story being out of the key's view; a packet
  with no `strand` (an older keel) reads `Strand` null. `ToJson` writes the packet back in the charter profile's
  order, the strand fourth, and only when it was served.
- `OWStrand.Of(world, elements, reader, open, hiddenIds)`: the strand profile's reader (serial 98), a world's strand
  as one reader sees it through the lens reader's own view: the story the World's `x_strand` names (`Narrative`), one
  of its events (`Event`), that event's place (`Location`), the story's `protagonist` (`Character`), where the hero is
  now (`Now`), and whether then and now are one place by id (`Same`). Each slot `{id, name}` or null, `ToJson()` the
  profile's six keys. A slot holds only its own kind, no slot is filled from another, a list's order is never read,
  and a story the reader knows only as a stub fills its own slot alone. Only the story's id is required (serial 99):
  the event and the place null or absent read as unset, a place with no event is an empty place, and any other value
  there (an empty string, a number, an object) is no mark, as is a story that is not a string. A multi-link that is
  not a list lists nothing; a nameless slot reads an empty string; the public rung reads only a world open to anyone.
  The fixture's cases pass by name, the same bytes as the TypeScript SDK's and the Python package's.
- `OWOpenerSurface.Online` (default true; `online` in `OWOpenerSurface.FromJson`, refused by name when not a
  boolean): with no connection, every row whose href is a web address (`http:` or `https:`, in any case, read from the
  row's own filled href) says `OWOpenerState.NeedsAConnection`, "Needs a connection", the site's own row included,
  which had no word before. The words in order, the first that holds: "You are here", then "Needs a connection", then
  the account, browser and phone words, then "Opens the world". A row whose link opens an app on the device keeps its
  own word, and every row keeps its href. The shared fixture moves to 54 cases (sha256 `5a9ebbc8…`), the same bytes as
  the TypeScript SDK 4.118.0's and the Python package 0.96.0's.
- `OWClient.GetMembersAsync` (GET /members): the world's roster, the rows a message reader takes as `members`
  (`OWMessage.SenderStatus`, `ReadMarkOf`), each row's id (null for the owner), kind, role, Character, status (removed
  rows stay), lenses and, where this key is served it, name. A world key reads its own world's, with no `world` and no
  PIN; an account token the world `World` names (`world=<id>`, its Bearer), refused before sending without `World`; a
  keyless client is refused, since the roster has no public reader. Mirrors the TypeScript SDK's `members()` (4.22.0;
  on an account token from 4.116.0).
- `OWClient.HealthAsync` (GET /health): keel's liveness answer, as served. Sent with no credential on every client (no
  key, PIN or Bearer, and no `world`), so an account token and a keyless client call it too. Mirrors the TypeScript
  SDK's `health()` (3.0.0; on a keyless client from 4.30.0).
- `OWClient.UpsertAsync<T>` (PUT /{type}/{id}/): creates the element under the caller's own id, or writes it whole.
  The body is cleaned as every element write's is (the read-only fields left out, a null scalar string sent as `""`),
  sent with the PIN, `X-OW-Client` and, on an agent client, `X-OW-Agent`; a known-of stub is refused before sending,
  and an agent seat's PUT that became a proposal (202) throws `OWProposedError`. Mirrors the TypeScript SDK's
  `upsert()` (3.0.0).
- `OWClient.AdoptAsync<T>` (POST /{type}/{id}/adopt `{member}`): changes who made an element, to a membership id of
  the world or `owner` (`created_by` null); returns the element as written. The owner's key or a co-builder's, with
  its PIN; an element write, so `X-OW-Client` goes with it and `X-OW-Agent` on an agent client. A null or empty member
  is refused before sending. Mirrors the TypeScript SDK's `adopt()` (4.43.0).
- The hidden mark on the client: `OWClient.HideAsync` (PUT /{type}/{id}/hidden, `{}`) and `UnhideAsync` (DELETE
  /{type}/{id}/hidden), the owner's key or a co-builder's with its PIN, a 204; and `ListHiddenAsync` (GET
  /world/hidden), every hidden element newest first as `OWHiddenRow`s (`Type`, `Id`, `SetAt`, `SetBy`, null when the
  owner hid it), a read of the owner's or a co-builder's key. keel's document declares no header on the hide or the
  unhide, so neither `X-OW-Agent` nor `X-OW-Client` goes there; the TypeScript SDK sends neither since 4.120.0.
  Mirrors the TypeScript SDK's `hide()`, `unhide()` (4.45.0) and `listHidden()` (4.48.0).
- `OWClient.SetMyCharacterAsync` (PUT /me/character `{character}`): a person member picks the roster Character that is
  them in this world, or none (null, sent as `null`); answers GET /me's body. With the PIN, and without `X-OW-Agent`
  or `X-OW-Client`, which keel's document declares on neither (the TypeScript SDK sends neither since 4.120.0). An
  account token and a keyless client are refused before sending. Mirrors the TypeScript SDK's
  `setMyCharacter()` (4.50.0).
- The account's worlds and their keys, on an account token: `OWClient.ListAccountWorldsAsync` (GET /account/worlds),
  every world the account owns or is a member of as `OWAccountWorld` rows (`Role` `owner` or `collaborator`,
  `MemberRole` on a collaborator's, `PublicRead`, the `Keys` by name and last four); `MintWorldKeyAsync(worldId)`
  (POST /account/worlds/{id}/keys), a key for the owner or bound to a member's own membership, answered once in full
  as `OWMintedKey.Key` beside its row (`Id`, `Last4`, `Scope`, `Member`, `Kept`); and
  `RevokeWorldKeyAsync(worldId, keyId)` (DELETE …/keys/{key_id}), a 204 that answers the same for a key already
  revoked. Each sends the Bearer alone, never a PIN or a write header, and any other key is refused before sending.
  The mint takes `scope` (read or write, `r` and `w` the same, in any case; a write key by default), `name` (as the
  key list shows it) and `keep` (kept across a sign-out), after `ct`, as keel's document declares its body: each sent
  only when given, as given; with none given no body is sent and keel mints a write key with no name, not kept (the
  TypeScript SDK sends `{}`, the same mint). A scope keel refuses, or a name past 80 characters once trimmed (keel's
  trim and count, Python's whitespace and code points), is an `ArgumentException` before sending.
  `OWApiError.IsPinRequired` (409 `pin_required`) reads a member's mint on an account with no PIN. Mirrors the
  TypeScript SDK's `listAccountWorlds()`, `mintWorldKey()` (4.45.0; without `X-OW-Agent`, as 4.120.0 sends it) and
  `revokeWorldKey()` (4.78.0).
- `OWClient.AcceptJoinAsync(code)` (POST /account/join `{code}`): an account token accepts a person's invite link and
  becomes a member with the link's role, answered as `OWJoinedMembership` (`Id`, `WorldId`, `WorldName`, `Role`,
  `JoinedAt`, `RosterCharacter`). No PIN is needed to accept. A refusal leaves the code unspent: every bad code, and an
  agent's, is a 404 (`IsNotFound`), an account already in the world a 409 (`OWApiError.IsAlreadyMember`, new). Any
  other key, and a null or empty code, is refused before sending; a player's or an agent's code is still redeemed
  with no key through `OWJoin.RedeemAsync`. Mirrors the TypeScript SDK's `acceptJoin()` (4.12.0).
- A world's invite links, for its owner on an account token: `OWClient.CreateWorldLinkAsync(worldId, link)` (POST
  /account/worlds/{id}/links) from an `OWWorldLinkCreate` (`Reader` `person`, `agent` or `player`, required; `Role`,
  `Days`, `InviterName`, `WithCharacter`, `Character`, `Preview`, `MaxUses` and a table's `Characters`, each sent
  only when given, in keel's spelling), answered as `OWWorldLinkCreated` with the code, the link and the line to
  send, shown this once; `ListWorldLinksAsync(worldId)`, the links as `OWWorldLink` rows with no code (`Status`,
  `Uses`, a player link's `Character`, a table's `MaxUses`, `Characters` and `IsTable`); and
  `RevokeWorldLinkAsync(worldId, linkId)`, a 204. The Bearer alone; any other key, a null link and a link with no
  reader are refused before sending. Mirrors the TypeScript SDK's `createWorldLink()`, `listWorldLinks()` and
  `revokeWorldLink()` (4.24.0).
- Seats for your own AI, on an account token: `OWClient.CreateSeatAsync(worldId, name, role, character)` (POST
  /account/worlds/{id}/seats `{name, role?, character?}`, `character` `new`, `none` or `mine`) and
  `RekeySeatAsync(worldId, seatId)` (POST …/seats/{seat_id}/key, no body: the old key and secret stop at once), each
  answered as `OWSeatCreated` with the seat, its write key, its `ow_s_` secret and the `.env` lines, shown this
  once; `ListSeatsAsync(worldId)`, the live seats as `OWSeat` rows with no key (`Name`, `Role`, `Character`,
  `Sponsor`, `JoinedAt`, `LastActive`); and `RemoveSeatAsync(worldId, seatId)`, a 204. The Bearer alone, no
  `Idempotency-Key` (keel takes none: a lost answer is mended with a rekey); any other key, and a seat with no name,
  is refused before sending. Mirrors the TypeScript SDK's `createSeat()`, `listSeats()`, `removeSeat()` (4.28.0) and
  `rekeySeat()` (4.29.0).
- Images, in two steps: a ticket from keel, then one POST to the upload host the ticket names, with the ticket alone
  as its Bearer. `OWClient.CreateMediaTicketAsync()` (POST /media/ticket, no body) answers an `OWMediaTicket`
  (`Ticket`, `UploadUrl`, `Prefix`, `MaxBytes`, `Exp`, `Uses`, `IssuedTo`); `UploadImageAsync(bytes, key, ticket)` asks
  for one (or uses the one given) and POSTs the raw bytes to its `UploadUrl` with `X-Key` when a key is given,
  answering the host's `OWUploadedImage` (`Url`, the permanent public URL to set as `image_url`, `Key`, `Bytes`,
  `Type`, `Etag`). `CreateRemovalTicketAsync(keyOrUrl)` (POST /media/remove-ticket `{key}`, a whole `image_url` cut to
  its key) answers an `OWRemovalTicket` (`Ticket`, `RemoveUrl`, `Exp`, `Key`, `Referenced`), and
  `RemoveImageAsync(keyOrUrl, ticket)` spends one at its `RemoveUrl`, answering `OWRemovedImage` (`Removed`, `Bytes`,
  `Cache`). keel's requests go with the key and its PIN and no write header (keel's document lists none there); the
  host's carry the ticket and nothing of this client's: no key, PIN, Bearer token, write header or Content-Type.
  Bytes past the ticket's `MaxBytes` are a 413 `too_large` before any is sent; the host's refusals arrive as
  `OWApiError` with its code (`ticket_used`, `exists`, `unsupported_type`, `not_removable`, ...); a host that does not
  answer is an `OWTransportError` naming its host, never the ticket. A null image, an empty key and a ticket with no
  ticket or no absolute http(s) URL are refused before sending. Mirrors the TypeScript SDK's `createMediaTicket()`,
  `uploadImage()` (4.6.0), `createRemovalTicket()` and `removeImage()` (4.8.0).
- Files on elements: `OWClient.ListFilesAsync(type, id)` (GET /{type}/{id}/files), the element's files newest first
  as `OWFileRow`s (`Id`, `Name`, `Kind`, `Size`, `Label`, `AddedBy` with `Name`, `Membership` and `Agent`, `AddedAt`);
  `WorldFilesAsync()` (GET /world/files), every file the key may see as `OWWorldFileRow`s (the row and its
  `ElementType` and `ElementId`) with the world's `UsedBytes` of `CapBytes`; `CreateFileTicketAsync(type, id, name,
  size, kind, label)` (POST /{type}/{id}/files `{name, kind, size, label?}`), an `OWFileTicket` (the image ticket's
  shape, with its `Key`, `Kind` and `FileId`); `UploadFileAsync(type, id, bytes, name, kind, label, ticket, onProgress)`,
  the ticket (with the bytes' length as its size) and then the raw bytes to its `UploadUrl` with the ticket alone,
  answering the host's `OWUploadedFile` (`Key`, `Fid`, `Bytes`, `Type`, `Etag`); `FileDownloadLinkAsync(type, id,
  fileId)` (GET …/files/{file_id}/download), an `OWFileDownload` whose `Url` is the credential until `Exp`; and
  `RemoveFileAsync(type, id, fileId)` (DELETE …/files/{file_id}), a 204. The element's and the file's ids are
  escaped. The ticket carries the PIN, no `Idempotency-Key` (keel's rule) and no `X-OW-Client`, and on an agent client
  `X-OW-Agent`, the one files route keel's document lists it on; the other files routes and the upload host get no
  write header. The kind is read from the name as keel reads it (`OWFileKinds.Of`, over `OWFileKinds.Extensions`:
  `.yml` is yaml, `.markdown` md, case and folders ignored), and a name keel takes no file with, or none, is an
  `ArgumentException` naming the extensions, before sending. `onProgress` is called once, with the total, when the
  host has stored the file. `OWApiError.IsFileTooLarge` (413 `file_too_large`), `IsFilesFull` (403 `files_full`) and
  `IsQuotaExceeded` (429 `quota_exceeded`) are new. Mirrors the TypeScript SDK's `listFiles()`, `worldFiles()`,
  `createFileTicket()`, `uploadFile()`, `fileDownloadLink()` and `removeFile()` (4.32.0; `X-OW-Agent` on the ticket
  from 4.33.1), and its `FILE_EXTENSIONS` and `fileKindOf` (4.33.0).

### Changed

- `OWRequest.BodyBytes`: a request may carry raw bytes instead of a JSON `Body`, set only on an upload to the media
  host. `UnityWebRequestTransport` sends them as the body; a transport of your own must too, or an upload goes out
  empty. The JSON path is unchanged.
- An error answer whose `error` is a string (`{"error": "ticket_used"}`, the upload host's shape) reads the string as
  `OWApiError.Code`, as the TypeScript SDK's `parseErrorEnvelope` does; keel's envelope reads as before.
- Schema pin to `v0.33.0-dist.100`: the strand on the front door. The strand profile's rule 2 says the server's front
  door (`GET /me` and an agent's join reply) serves `reading_aids.strand`, the six slots of the strand as that key
  reads the world, six null slots when the world has none or its story is out of the key's view; the charter
  profile's rule 2 orders the aids the Charter, the Guide, the Domains, then the strand. No fixture or schema file
  moved; the generated models' headers move with the serial.
- Schema pin to `v0.33.0-dist.99`: the strand profile's mark relaxed (only the story's id required; the event and
  the place null or absent read as unset, any other value there no mark) and its readings for a non-list multi-link,
  a nameless slot and the public rung, nine new cases (26). `OWStrand.Of` already answered them so.
- Schema pin to `v0.33.0-dist.98`: the strand profile, new (`profiles/strand.md` and its fixture, 17 cases): one
  story in a world in miniature, named on the World by `x_strand`'s three ids and read through four existing links.
  No schema file moved; the generated models' headers move with the serial.
- `OWClient.GetAsync<T>` takes `expand`, `fields` and `viewAs`, after `ct` so a caller passing it by position keeps
  working: sent as `expand` and `fields` (joined by commas) and `as`, in the TypeScript SDK's order, beside `world=`
  on a client with `World` set; null or empty sends nothing. Until now a single get could send none of them. Mirrors
  the TypeScript SDK's `get` options (`viewAs` from 4.37.0).
- `OWListParams` takes `Expand`, `Ids`, `CreatedBy` and `ViewAs`, so `ListAsync` and every page of `ListAllAsync` send
  `expand` and `ids` (joined by commas), `created_by` (a membership id or `owner`) and `as` (view as), in the
  TypeScript SDK's order (`limit`, `cursor`, `expand`, `fields`, `ids`, `created_by`, the filters, `as` last), beside
  `world=` on a client with `World` set; null or empty sends nothing. Until now they went only through `Filter`,
  untyped. A `Filter` key that a typed member sends in the same request (`limit`, always; `ids` with `Ids` set; `as`
  with `ViewAs`; and so on) is now an `ArgumentException` before sending, where it went out twice; one whose member is
  not set still goes once. Mirrors the TypeScript SDK's `list` options `ids`, `createdBy`, `expand` and `viewAs`
  (`viewAs` from 4.37.0).
- `OWListParams.Filter` refuses a `world` key with an `ArgumentException` before sending, on every client and on
  every page of `ListAllAsync`: it would go out beside the client's own `world=`, or to a world key that answers 422.
  The world an account token or a keyless client reads is `OWClientConfig.World`. Mirrors the TypeScript SDK's
  `list()` refusal (4.88.0).
- `OWClient.SetMyLensesAsync` and `SetMemberLensesAsync` take a null list: sent as `{"lenses": null}`, it puts the
  list back to never chosen, so a seat playing a Character starts with its Titles' lenses again, while an empty list
  keeps it off them (on the owner's own list null is the empty list). Until now a null was an
  `ArgumentNullException`, so a list once chosen could not be put back from Unity. Mirrors the TypeScript SDK's
  `setMyLenses(null)` and `setMemberLenses(world, member, null)` (4.99.0).
- `OWClient.ChangesAsync` takes `after` (a `DateTimeOffset`, last, so a caller passing `ct` by position keeps
  working): only the changes made at or after that time, sent as `after` in UTC to the microsecond (a finer fraction
  is cut, never rounded up), beside `since` and `limit`. A filter, not a position: pass each page's cursor back with
  the same `after` to read the whole window. With `headOnly` it is an `ArgumentException` before sending. Mirrors the
  TypeScript SDK's `after` on `changes()` (4.44.0).
- Schema pin to `v0.33.0-dist.97`: the address profile's four format cases on an empty string, one per part (an
  empty world, type, id or lens refuses by that part's own reason; only null or a missing key is absent), which
  `OWAddress` already answered so.

## [0.26.0] - 2026-10-30

Serials 88 to 96 in Unity, with the lens and graph readers on every reading the lens profile's owner ruled ahead of
them: a hidden element a guest only knows of is out of that guest's view, a lens whose anchors are empty strings is
a filter, a served body carries the hidden mark as the wire serves it, and a link reaches only an element of its
field's type. New: `OWOpeners.For` and `OWTools.All` (the rows of an "Open with" menu), `OWLinkListener` and an
opt-in Windows forwarder for `ow://` links, `OWListParams.Filter` (list by a single link) and `OWReadingAids` (the
Charter, Guide and Domains as the API serves them). A minor release because it adds public API (below).

### Changed

- Schema pin to `v0.33.0-dist.96`: two graph cases on a guest's own hidden creation (out of an unlensed graph with no
  count and no counted cut edge; a node of a lensed graph that keeps it, marked hidden, its edge to an element the
  lens never reached `outside_lens`), which `OWGraph.Read` already answered so.
- Schema pin to `v0.33.0-dist.95`: five new cases across the charter, lens and message fixtures, and `pairs.json`
  beside `presentation.json` (vendored with the rest; no reader for it here yet). `OWMessage.ReadMarkOf` takes
  `keyless`, as `IsToEveryone` does: a mark served without a credential is ignored, since the keyless public reader
  is served no `created_by` or `changed_by` on any body.
- Hidden beats `known_of`: a hidden element named in a guest's `known_of` that is not its own creation is not in that
  guest's view (`OWLens.Resolve`, `OWGraph.Read`, and the owner reading as that guest): no stub, no row, no node, no
  count and no mark; a link to it is left out of the guest's served lists, and the owner reading as the guest counts
  an edge to it `not_visible` and an anchor on it `anchor_not_visible`. A hidden id in a guest's `whole` stays its own
  creation, served whole and marked.
- Schema pin to `v0.33.0-dist.94`: the charter, lens and names fixtures' twenty-four new cases. `OWLens.Resolve` reads
  an anchor list's empty or White_Space-only string as no id, so a lens holding only such strings is a filter; a
  served body carries `hidden: true` where the hidden mark keeps the element (the owner's body, and below the owner
  a guest's own creation, never a stub), and no `hidden` key otherwise, a stored `false` dropped. `OWCharter`'s Domain
  hubs leave out an element the reader does not see as the field's type, so a proposed Object is no hub, the owner's
  view included.
- A single link stored as `""` is served as stored to every reader below the owner, in `OWLens.Resolve`'s rows, its
  mail rows and the bodies a graph reads: `""`, never null, and never named in `x_served_trimmed`, since no id was
  left out, so a Message whose `narrator` is `""` no longer claims a hidden sender.
- `OWLens.Resolve` (and `OWGraph.Read` with a lens) follows the lens profile owner's rulings on readings no fixture
  case decided yet, ahead of the fixture's next serial, which carries a case for each: a link reaches only an element
  of its field's target type, and a Pin's `element_type`/`element_id` pair only when its type is one of the 22 slugs
  exactly as stored, nothing trimmed or folded, so a stored `"Character"` links nothing and is served to a reader below
  the owner as an unset pair (rulings 1, 2); an anchor id no element of its field's type holds, a lens's own id under
  another type's field among them, is counted for the owner as `anchor_not_visible`, never skipped (3); a known-of
  stub keeps the base fields (`change_seq` too) and its type's public fields, a public link as the reader is served
  it, every other field at its unset value and no extension key (7); the mail part keeps two messages with one
  `created_at` in the order of the world's list, as the message profile rules, never by id (11, as the owner
  reversed it); a whole float in an `x_lens` key reads whole (`depth: 2.0` is 2), and only a fraction is refused
  (13). Rulings 4 and 5 (an umbrella's hop keeps a child it reaches before entering
  it; a cut lens id stays counted) were already this reader's. Each change is held by a test named for its ruling.
- `OWGraph.Read` follows the owner's rulings on the graph section's silences, ahead of the same serial: a Pin's
  generic pair is placement, never an edge (G2); a node's `name` is the stored value, null when absent, in `ToJson`
  (`OWGraphNode.Name` stays the string, or null) (G3); `OWGraphNode.Type` is as stored, never folded (G4); an edge's
  `Index` is the target's place in the link list as served to that reader, so a contributor's counts a link to a
  proposed element (G5). An edge to an anchor the reader cannot see already carried the lens's `anchor_not_visible`
  (G1). Ruling 1 reaches the edge list too: a schema link to an element of another type than its field's target (a
  Character's `friends` naming a Location) names nothing, a dangling link, neither an edge nor counted in `EdgesCut`.
- `OWCharter.CharterOf` reads the Charter's name, rules and skill text from its body whole, as the platform does, so a
  reader holding the Charter only as a known-of stub still gets its rules; and a skill id matches an Object whatever
  the case of either id, as the platform compares UUIDs (an Object stored with an uppercase id was dropped).
- Schema pin to `v0.33.0-dist.92`: a Zone leaves map space in the lens profile's graph. Zones are nodes by default,
  for a public reader too; Map, Pin and Marker stay out until `MapSpace` (`OWGraph.MapSpaceTypes`). The lens fixture
  in `Tests/Editor/Fixtures/lens/` moves from dist.88 to dist.92 byte for byte with it; seven of its graph cases were red
  on the old table and pass now.
- Schema pin to `v0.33.0-dist.93`: the lens fixture carries a case for each of the rulings above, nineteen new cases
  over a ninth world (171 in all: 86 resolve, 45 graph, 5 uses), and `profiles/lens.md` states each reading. The keys
  case `keys-an-integral-float-is-refused-where-the-text-shows` is retired for `keys-an-integral-float-reads-whole`.
  The fixture copy in `Tests/Editor/Fixtures/lens/` moves to dist.93 byte for byte; every case passes.
- The schema pin moves to dist.91 (`v0.33.0-dist.91`), and folders declare format 0.3.21 (`OWFolderExport.FormatVersion`).
  The folder lint now lists `doors`, the door history the API serves to a world's members, among the server-managed
  keys an element file may carry: a member's snapshot keeps it as served and never sends it up. The export already
  wrote a served body whole, so it kept `doors` before this change and a test now holds that, on a whole element and
  on a stub that carries it; the reader keeps it in the extensions bag. Nothing else in the schema or the readers
  moved. The folder export's expectations (the `world_for_disk` cases) were re-run against the Python package
  0.88.0: only `format_version` changed.
- The schema pin moves to dist.90 (`v0.33.0-dist.90`). The calendar profile now says in words what the reader
  already did: an intercalary entry on a calendar with no months is not a calendar, whatever its `after_month`, 0
  included. The calendar fixture grows to 76 cases (42 refusals, 209 steps) with one new refusal,
  `refuse-intercalary-no-months-after-month-0`, which `OWCalendar` passes unchanged. The lens profile's founder
  sentence (a lens names its founder only where the writer has a Character of their own) concerns writers; this
  SDK writes no lens. The `supertype` and `subtype` descriptions now say "within its type"; the generated models
  carry neither description, so only the serial stamps change.
- The schema pin moves to dist.89 (`v0.33.0-dist.89`), by way of dist.88. dist.88 moved nothing in the schema or
  the readers: the lens fixture gains a graph case whose elements carry an empty review mark, an object and a string,
  both nodes with no proposed mark, which `OWGraph` passes. dist.89 amends the calendar and message profiles (below);
  the calendar fixture grows to 75 cases (41 refusals, 209 steps, one case that finds calendars in a world's
  elements) and the message fixture to 87, and every case passes. Three of its rulings the readers already kept:
  `OWMessage` reads `created_at` as an instant (an offset and a fraction of a second counted) and takes the newest
  Note wherever it stands in the list, and a `format` or `format_intercalary` that is not a string is ignored, so
  the default template prints.
- `GetMeAsync`'s summary says what `name` is: your agent's or your player's name, served on those seats only, as
  the server serves it. Docs only; parity with the TypeScript SDK 4.102.4.

### Added

- `OWReadingAids.Of(answer)`: the world's reading aids as keel serves them, `reading_aids` beside `front_door` in a
  `GET /me` answer (`OWClient.GetMeAsync`): the Charter `{id, name, rules, skill}`, the Guide `{id, name}` and the
  Domains `{id, name, sentence, hubs}`, read as served for the key (keel's reading, not recomputed); null from an
  older keel. An agent's join answer carries the same packet as `OWJoined.ReadingAids`. `ToJson` writes it back
  equal as JSON to what was served. The npm package's `OwReadingAids` on `OwMe` and `OwAgentJoined`.
- `OWOpeners.For(tools, kind, address, surface)`: the rows of an "Open with" menu for a world (`"world"`) or one of
  its elements (`"element"`), a port of the TypeScript SDK's `openersFor` and the Python package's `openers_for`.
  The site's page comes first, then each listed tool with a link for that kind, in the list's order, each an
  `OWOpener` (`Id`, `Name`, `Href`, `State`, the row's word in sentence case or null). The address is an
  `OWAddressReading`, the parts as JSON, or a world's id with a type word and an id; `OWOpenerSurface` says what the
  surface knows (`Audience` required, `SignedIn`, `Browser`, `Phone`, `Tool`). The whole address is checked by the
  writer in its own form (the site's when it has none), so a malformed form, lens or moment refuses (`bad_form`,
  `bad_lens`, `bad_moment`) though neither rides on an href, as the TypeScript SDK 4.110.0 and the Python package
  0.91.0 do. A refused address throws `OWAddressException`; the rest throws `ArgumentException` naming the key.
  Tested by the packages' shared fixture (45 cases, held by its sha256).
- `OWTools.All`: the OnlyWorlds tools list (github.com/OnlyWorlds/tools, `tools.json` format 1) baked in at commit
  `86208c8`, the keys `OWOpeners` reads. The list is vendored at `codegen/tools/tools.json` and pinned in
  `codegen/tools-pin.json`; `codegen/generate_tools.py` writes the table and `--check` (also run by
  `check_drift.py`) fails when the two disagree. A tool listed after a release is offered from the next one.
- `OWTool.FromJson` and `OWOpenerSurface.FromJson` read a tools row and a surface as JSON, refusing a wrong key or
  type by name.
- `OWListParams.Filter`: list by any single link of the type, by field name, as the API now filters:
  `{"parent_location": id}` lists a place's rooms, and an empty value lists the rows with none. Fields go out in
  ordinal order after the named filters; a key that is not a field name (lowercase letters, digits, `_`) throws
  `ArgumentException` before anything is sent. The wire fixture follows the API document that declares them.
- `OWLinkListener`: a listener on the loopback interface only, for an address link clicked outside Unity.
  One connection carries one line, the link, read whole by `OWAddress.TryParseLink`; it answers `ok` or
  `refused <reason>` (the address profile's own word, or `too_long` past 4096 bytes, `no_line`, `no_receiver`) and
  hands an accepted `OWAddressReading` to your callback through `OWMainThread.Run`, or a dispatch you pass.
  `TryStart` reports a taken port as `port_taken` rather than throwing, so two Editors can run side by side; a
  domain unload stops every listener. `OWLinkListener.TrySend(port, link, timeout)` is the sender.
- `Tools~/ow-link`: an opt-in forwarder for Windows that the system runs for `ow://` links. It offers the link to an
  ordered list of ports from its config (a running Editor, then a running player) and starts the configured player
  with the link when none takes it. `install.ps1` registers it for the current user only (`HKCU`, no administrator)
  and `install.ps1 -Uninstall` removes it. Nothing is registered unless you run the installer.


### Fixed

- `OWGraph.Read` on bodies already served (`OWLensReader.Served`) places an edge's `Index` at the target's place in
  the list as given. A contributor's served list keeps a link to a proposed element whose body it is not served, and
  the reader counted only the bodies it held, so a later target's index came out one short of the contributor's own
  graph of the same world (ruling G5; dist.93's case `a contributor's index counts a proposed id its served list keeps`
  read through the served view).
- `OWCalendar.ReadConfig` refuses a calendar whose `grain` is empty or white space alone: the profile's grain is a
  string with something left after trimming Unicode's White_Space (the room profile's trim, as the marks read it),
  so the field reads as no calendar and a tool shows the bare step. Before, such a grain read as a calendar.
- `OWCalendar.ReadConfig` refuses a calendar with an intercalary day whose `after_month` names a month the year does
  not have: past the last month or below 0 (the profile, serial 89), and any intercalary day at all in a calendar
  with no months, `after_month` 0 included, since there is no place between months (ruled for the next serial). Such
  a day has no position. Before, it read as a calendar: the day counted in the year's length but sat in no month,
  and with no months it was ignored, or, with `every_years`, added a leap step.
- `OWCalendar.ReadConfig` refuses an era whose `start`, `end` or `year_base` is a whole number past the ones a
  double holds exactly (beyond 2^53 - 1 either way), as the TypeScript reader does. Before, anything within a
  `long` read.

## [0.25.0] - 2026-10-29

Serials 86 and 87 in Unity: the presentation sidecar names each type's colour group by its colour word, an empty
review mark is settled in every reader, and a colour word the sidecar cannot draw fails loudly with
`OWPresentationException` instead of drawing a default. `OWApiError.IsReviewMarkEmpty` names keel's refusal of an
empty mark. A minor release because it adds public API, and because `ColorOfFamily` now throws for a word outside
the order where it answered null (below).

### Changed

- The schema pin moves to dist.86 (`v0.33.0-dist.86`). The presentation sidecar names each type's colour group by
  its colour: `OWPresentation.FamilyOf` answers `blue`, `green`, `pink` or `amber` where it answered `agents`,
  `world`, `abstract` or `temporal`, and `FamilyOrder` lists the four colour words. Construct moves to pink and
  Ability to amber; the colours themselves are unchanged. A graph node's `Family` follows, as the lens profile's
  fixture now asserts. Code that compared a family to one of the old words compares to the colour word instead.
- The schema pin moves to dist.87 (`v0.33.0-dist.87`). No schema file moved; the review and lens profiles and the
  presentation sidecar's `_meta.groups` line say how a reader reads an empty review mark and an unknown colour word
  (below). The lens fixture gains a graph case holding one element of each of the 22 types, each node with its colour
  word and icon, which `OWGraph` passes.
- An empty review mark is settled (the review profile's rule 1 at dist.87: the mark is read by presence, as the room
  and charter profiles read theirs). `OWPayload.IsProposed` and `OWElement.IsProposed` no longer count `{}` as a
  mark, and `OWPayload.IsProposedOrInDoubt` and `OWElement.IsProposedOrInDoubt` no longer count `""`, a string of
  White_Space only, `[]` or `{}` as a doubt. Every reader built on them follows: `OWLens` and `OWGraph` keep an
  element whose mark is empty in every reader's view, and `OWMessage.NoteOf` takes a Note whose mark is empty as a
  Character's line. A number, a boolean, a list with an entry, and a string with anything left after the trim (a byte
  order mark alone included) stay doubts; an object with any key stays a mark. A caller can feel this: an element
  marked `{}` now reads as settled to both. `IsProposed` still answers true only for an object, so a caller that
  casts the mark to `JObject` after it stays safe; a string, a number or a list never counted and still does not.

### Added

- `OWApiError.IsReviewMarkEmpty`: keel refuses a write whose `x_review_proposed` is empty with 422
  `review_mark_empty`. Send the mark as an object, or `null` to clear it.
- `OWPresentationException`: a colour word not in the presentation sidecar's `colors.order` fails loudly, naming the
  word (`Word`) and the type it was given to (`Type`), and never draws a default colour (the lens profile and the
  sidecar's `_meta.groups` line at dist.87). The sidecar's load throws it for a type's word or a colour's key outside
  the order, and every later read of that sidecar (`FamilyOf`, `IconOf`, `ColorFor`, a graph node) throws it again
  until the sidecar is re-vendored and `OWPresentation.Reload` runs. `ColorOfFamily` throws it for a word outside the
  order, where it answered null; a null word still answers null, and `ColorFor` still draws an unknown type grey.
  The load throws it too for a word in the order whose colour is missing (no `colors.families` entry, or no `light`
  or `dark`) or is not a `#rrggbb` hex, naming the word, the hex and the types drawn in it, where a known type was
  drawn grey.

## [0.24.0] - 2026-10-29

Three of the schema's reading profiles in Unity: `OWAddress` (an element's address and the `ow://` links that name it),
`OWLens` with its graph reader `OWGraph` (a saved way of reading a world, served as keel serves each reader), and
`OWCharter` (a world's Charter, Guide and Domains). The server's lens routes, an account token that reads the world it
names, and the link target of every link field. The pin moves to dist.85 and the folder check to format 0.3.20. A minor
release because it adds public API (below).

### Added

- **`OWAddress`, the address profile** (schema-dist `profiles/address.md`, serial 77, ruled 2026-10-26): one element
  named by one triple, the world's id, the type word and the element's id, in three spellings. The human address
  `https://www.onlyworlds.com/w/<world id>/<type>/<id>`, `ow://<type>/<id>` inside a world and
  `ow://<world id>/<type>/<id>` across worlds; a world alone is `https://www.onlyworlds.com/w/<world id>` or
  `ow://<world id>`. Any of them may carry a moment (`@<step>`, a whole number in the world's time line, at the end of
  the last path segment) and a lens (`?lens=<id>`), the moment first. `OWAddress.ParseLink(text)` reads a string to an
  `OWAddressReading` (`Form`, `World`, `WorldIsSlug`, `Type`, `Id`, `Lens`, `Moment`, `Canonical`, `IsWorld`), or null;
  `TryParseLink(text, out reading, out refusal)` also says why a string is refused, by the profile's own words
  (`OWAddressRefusal`: `not_an_address`, `uppercase`, `segments`, `bad_world`, `unknown_type`, `bad_id`, `bad_moment`,
  `bad_lens`), checked in the profile's order so every reader refuses a string for the same reason.
  `OWAddress.ElementAddress(form, world, type, id, lens, moment)` writes the canonical string (lowercase, the world's
  id and never its slug, nothing else) and throws `OWAddressException` with the `Reason` (also `no_world` and
  `bad_form`); overloads take a reading, or the parts as JSON in the shape the TypeScript SDK and the Python package
  take (`elementAddress`, `parseOwLink`). Only `https` on `www.onlyworlds.com` is the human form: `http`, the bare host
  and any other host are not addresses. A field that holds an address is public text: never resolve it on a server.
  The type words are the generated list. The profile's fixture, 133 cases, is the test.
- **`OWLens`, the lens profile** (schema-dist `profiles/lens.md`, serial 78, ruled 2026-10-26): a saved way of reading
  a world, a Construct with supertype `Lens` whose links are its anchors and whose `x_lens` recipe says what to read
  (`depth`, `types`, `window`, `from`, `to`, `undated`, `show`, `budget`, `mail`, `notes`).
  `OWLens.Resolve(world, lens, reader, options)` is the profile's `resolveLens(world, lens, reader)`: one pure function
  over a world snapshot that returns an `OWLensResult` (`Kept`, the ids in the budget's order; `Rows`, as `show` makes
  them; `Cut`, the cut counted by reason; `NotesIgnored`; `Mail`, the mail part; `RefusedKey` for an unreadable
  recipe), and never writes. An overload takes the lens's id in the world. The reader is an `OWLensReader`
  (`Owner`, `Contributor`, `Guest(whole, knownOf)`, `Public`, `Served` for a key's own served bodies, and
  `WithOwnerCounts()` for the owner reading as another reader); `OWLensOptions` carries the reading's `AsOf`, the
  world's `Now`, the mail rule's `Clock` and the members list. The ten resolution rules as the profile writes them:
  visibility before resolution (hidden, proposed, room elements for the public reader), a hop both ways, a Relation
  as an edge to its own parties in the same hop, the umbrella's children each once, a hop that never crosses a room
  element, the budget's order (anchors in link order, then by type in the schema's order, newest first, then by id),
  an anchor the reader cannot see skipped and counted only for the owner, a filter lens and a template, the `as_of`
  fence on each element's own date (never a stub's missing one), and the mail rule read through `OWMessage` (unread
  by the reader's own read mark, the sender verified, thirty days, the newest kept). The cut reasons are one closed
  list, `OWLensCut` (`budget`, `types`, `window`, `undated`, `after_as_of`, `anchor_not_visible`, `not_visible`,
  `hops_not_served`); a reader that is not the owner never carries `anchor_not_visible` or `not_visible`, not even as
  zero. Beside it `IsLens`,
  `IsTemplate`, `CheckKeys(xLens)` (the first key refused, or null) and `LensesFor(membership, characterUses)` (the
  membership's choice wins, an empty choice is a choice). The hop reads the generated models' link fields in the
  schema's order. The profile's fixture, 84 cases, is the test.
- **`OWGraph`, the lens profile's graph reader** (schema-dist `profiles/lens.md`, serial 81, the graph section):
  `OWGraph.Read(world, reader, options)` is the profile's `worldGraph(world, reader, options)`, one pure function over
  the same world and the same `OWLensReader` as `OWLens.Resolve`, that reads the world as nodes and edges for that
  reader and returns an `OWWorldGraph` (`Nodes`, `Edges`, `EdgesCut`, `Cut`, `RefusedKey` for the profile's
  `unreadable`, and `ToJson()` in the profile's words); nothing is stored or written. A node (`OWGraphNode`) is the
  element's `Id`, `Type`, `Name`, and its type's `Family` and `Icon` from the presentation sidecar, with `Marks`
  (`room`, `hidden`, `proposed`) on an element a flag brought back and `KnownOf` on a guest's known-of stub, which has
  no edges out. An edge (`OWGraphEdge`) is one `Source`, `Field`, `Target` and `Index`, one per element, field and
  target, from the schema's link fields and the two declared extension links (`x_lens_leads_to`,
  `x_spine_depends_on`); `Index` is the target's place in the list as the reader is served it, and a link held on both
  ends is two edges. Nodes sort by id and edges by source, field and index, each by code point. Without a lens the
  nodes are every element the reader sees less room elements, hidden ones, proposed ones and map space (Map, Pin,
  Marker, Zone); `OWGraphOptions.Rooms`, `Hidden`, `Proposed` and `MapSpace` bring each back, and `Cut` counts what
  stayed out. With a lens (`Lens`, a body, or `LensId`, one the reader is served whole) the nodes are exactly the
  lens's kept, its cut rides along unchanged, and no flag adds to it; a lens whose `x_lens` cannot be read gives an
  empty graph naming the key. A link to an element that is not a node is counted in `EdgesCut` by its target's reason
  (`OWGraphCut`: the lens's cut reason, which wins over `not_visible`; with a lens, `outside_lens` for one the reader
  sees that the lens neither kept nor cut, counted for every reader; without one, the first of the four kinds not
  brought back; `not_visible` for one the reader does not see), and a reader that is not the owner never carries
  `anchor_not_visible`, `not_visible`, `hidden` or `proposed`; a link to an id not in the world is not counted.
  `Hidden` or `Proposed` from a reader that is not the owner, or any flag from the public reader, throws
  `OWGraphRefusedException` naming the flag (`Flag`) before the world is read; the owner reading as another reader is
  judged by that reader's rung. Parity with the TypeScript SDK 4.93.0, its test vectors and the fixture's graph cases:
  the 34 cases replay with the section's invariants checked on every answer.
- **`OWGraph.DegreeOf(graph)`**: each node's degree in a graph `OWGraph.Read` answered, its edges in or out, each
  counted once for every node it touches (a mirror pair counts 2 at each end, a link to itself once), every node a key
  with 0 included, enumerated in the graph's node order. It is "most linked" as a finder ranks it: the reader's own
  count, since what the reading left out has no edge. A null graph is an `ArgumentNullException`. Parity with the
  TypeScript SDK 4.95.0 (`degreeOf`) and the Python package 0.78.0 (`degree_of`), the TypeScript SDK's test vectors
  ported: its own graph, and every fixture graph case's answer against a direct count of its edges.
- **`OWGraph.OutDegreeOf(graph)`**: each node's out-degree in a graph `OWGraph.Read` answered, the number of distinct
  nodes its own link fields point at: a target listed in two fields counts once, a link to itself does not count, and a
  mirror pair counts 1 at each end. Every node is a key, 0 included, enumerated in the graph's node order. Beside
  `DegreeOf` ("most linked"), it says how far an element reaches out. A null graph is an `ArgumentNullException`.
  Parity with the TypeScript SDK 4.98.0 (`outDegreeOf`) and the Python package 0.80.0 (`out_degree_of`), the
  TypeScript SDK's test vectors ported: its own graph, and every fixture graph case's answer against a direct count of
  distinct targets.
- **`OWLens.DateOf(element)`**: an element's date as the lens profile's date table (`OWLens.DateFields`) reads it,
  the whole number in its type's date field, or null for a timeless type, a body with no known `type` (trimmed and
  folded), a date field that is absent, null or not a whole number, and anything that is not an element body
  (`JObject`). It reads the body it is given, so a known-of stub reads null. A timeline or a horizon can now date
  elements exactly as the lens reader's fence does, from one table. `OWLens.DateFields` is now read-only also through
  a cast. Parity with the TypeScript SDK 4.96.0 (`DATE_FIELD`, `dateOf`) and the Python package 0.79.0 (`DATE_FIELD`,
  `date_of`), the TypeScript SDK's test vectors ported (the table against the fixture's `date_table`, every type dated
  or timeless, each date field an integer field of the generated model).
- **`OWClientConfig.World`: an account token, or no key, reads the world it names.** A client built with an account
  token (`ow_a_`) and `World = <world id>` sends `world=<id>` (escaped, beside the call's own parameters, on every page
  of `ListAllAsync`) with its Bearer and no `API-Key` or `API-Pin` on `ListAsync`, `ListAllAsync`, `GetAsync` and
  `GetWorldAsync`, and the server answers as that account's own access in the world: the owner reads it whole, a
  member as its member key reads, any other account as the public reads (a world not open to the public is a 404). A
  client built with no key and `World` set sends the same four reads with no credential at all, the public reader;
  until now a client always needed a key. `OWClient.World` says which world. The account calls
  (`CreateAccountWorldAsync`) work on the same client as before. Refused before anything is sent: `World` with a world
  key (`ow_w_`, `ow_r_`, a seat's key, a 10-digit key) or empty or white space is an `ArgumentException` when the
  client is built, and a client with no key and no `World` is refused as before; on an account client, every call that
  needs a world key (element writes, bulk, link edits, the change feed, `GetMeAsync`, `PatchWorldAsync`, proposals) is
  an `InvalidOperationException`, where the server answered 401 before; on an account client without `World`, the four
  reads are one too; on a keyless client, everything but the four reads. One rule in the request path decides it, read
  from the request: an `/account` route, or a GET marked as a world read. The server serves search with `world=` too;
  the client has no search call. `OWFolderExport.ExportAsync` exports through such a client: it asks no `/me`, and
  the folder's `world.json` carries no `exported_as` (the slice is unknown). Parity with the TypeScript SDK 4.88.0.
- **The server's lens routes.** `OWClient.SetMyLensesAsync(lensIds)`: `PUT /me/lenses`, the lenses this key's holder
  starts with, lens ids in order (0 to 20, repeats dropped by the server; an empty list is a choice, not an absence),
  sent as `{"lenses": [...]}` with the key's PIN and without `X-OW-Agent` or `X-OW-Client`, which the server's document
  declares on neither; it answers GET /me's body as a `JObject`. Any write key of the world sets its own holder's list;
  the server refuses a read key (403), a lens the key cannot see (404) and a lens that is not one, a template or a
  hidden one (422 `not_a_lens`, `lens_is_template`, `lens_hidden`). A null list is an `ArgumentNullException` before
  anything is sent. `OWClient.WorldLensesAsync(worldId, resolve, readAs)`: `GET /world/{world_id}/lenses`, every lens
  in the world this key can see, each with its recipe echoed, the Titles it is the default for and whether this key
  chose it, answered whole as a `JObject` (`{data, read_as}`); `resolve` (`bool?`, sent as `true` or `false` when
  given) adds each lens's `reading`, and `readAs` (the owner only, with `resolve`; sent as `read_as`, escaped) reads as
  another reader. A read, so no PIN. Both take a world key, and an account token as the next entry says; on a keyless
  client each is an `InvalidOperationException` and nothing is sent. `GetMeAsync`'s answer now carries
  `lenses`, the holder's choice in order, which `OWLens.LensesFor` takes as the membership's. Parity with the
  TypeScript SDK 4.92.0, its test vectors ported.
- **The lens routes on an account token, and a row's lenses.** `WorldLensesAsync(worldId)` on an `ow_a_` token sends
  its Bearer alone, the world in the path and no `world=`, with `World` set or not. `SetMyLensesAsync(lensIds)` on an
  account token sets the account's own list in the world `World` names, sending `world=<id>` and the Bearer, never a
  PIN; an account client without `World` is an `InvalidOperationException` before sending. On a world key both send
  as before. `OWClient.SetMemberLensesAsync(worldId, memberId, lensIds)`:
  `PATCH /account/worlds/{world_id}/members/{member_id}` with `{"lenses": [...]}` alone (never a role, Character or
  sponsor), both ids escaped, `memberId` a membership id or `owner` for the owner's own list; it answers the row as
  served, a `JObject` (`{id, role, kind, lenses}`, and `x_served_trimmed` naming `lenses` when the list keeps a lens
  you cannot see). A member sets its own row, a seat it answers for, or any seat as a co-builder; the owner any seat.
  An account token's call: any other key, or no key, is an `InvalidOperationException` and a null list an
  `ArgumentNullException`, each before anything is sent. The server's codes are those of `SetMyLensesAsync`, and a 422
  when the owner names a person's row. The client's one request rule now reads a third mark beside the `/account`
  routes and the world reads: a route the server's document declares the account token on. Parity with the TypeScript
  SDK 4.94.0, its test vectors ported.
- **The lens profile at serial 82: `changed_within` and the reading aids.** `x_lens` takes `changed_within`, a whole
  number of days from 1: an element a hop or a filter reaches whose `updated_at` is older than that many days before
  the reading's wall clock (`OWLensOptions.Clock`, or `OWGraphOptions.Clock`) is cut and counted under the new reason
  `OWLensCut.Stale` (`stale`), after `window` and before the budget; it never applies to an anchor, and an element with
  no time is never cut. A folder element is read by the newer of its `server_updated_at` and `local_updated_at`
  where either reads as a time, else by its `updated_at`, as the TypeScript SDK 4.98.0 and the Python package 0.80.0
  read it; their test vectors are ported (the exact edge, an offset, a filter, the refused values, the two stamps).
  `CheckKeys` refuses anything else by name, between `undated` and `show`. **`OWRoom.IsCharterElement(element)`**
  tells the charter (a Law with supertype Charter), its guide (a Construct with supertype Guide) and its domains
  (Constructs with supertype Domain) by the pair, trimmed and folded, AND the mark `x_charter_of`
  (`OWRoom.ReadingAidMarkField`, the id of the world the aid belongs to), beside `IsRoomElement`; the pair without the
  mark is lore. The mark counts when it is present and not null, a string only when something is left after trimming
  White_Space: `7` is a mark, `"  "` is not (the room mark `x_room_of` now reads by the same rule; see Changed). Parity
  with the TypeScript SDK 4.98.0 (`isCharterElement`) and the Python package 0.80.0 (`is_charter_element`), their
  test vector ported.
  `OWRoom.ReadingAidPairs` holds the three pairs; read the test rather than keeping a list of them. In
  `OWLens.Resolve` a reading aid a hop reaches is kept, and hopped out of, only when `types` names its pair
  (`law/charter`, `construct/guide`, `construct/domain`, now legal `types` words); otherwise it is cut as `types`, and
  a lens with no `types`, or one naming only `law` or `construct`, keeps none. An anchor that is a reading aid is kept
  and followed like any anchor, and an aid a second hop would reach is counted `hops_not_served` only when `types`
  names its pair, as a room element is. In `OWGraph.Read` the reading aids are out of an unlensed graph, counted under the new
  reason `OWGraphCut.ReadingAid` (`reading_aid`), and no flag brings them back; a lens that names the pair keeps them.
  The fixture's 132 cases are the test.
- **`OWCharter`, the charter profile** (schema-dist `profiles/charter.md`, serial 83, ruled 2026-10-28): a world's
  reading aids, the Charter (the rules here, for people and AIs), the Guide (start here) and the Domains (the places
  in the world), each told by `OWRoom.IsCharterElement` (the pair and the mark `x_charter_of`), and the one packet
  every front door shows first. `OWCharter.CharterOf(world, reader, open, hiddenIds)` is the profile's
  `charterOf(world, reader)`: an `OWReadingAids` with `Charter` (`Id`, `Name`, `Rules`, `Skill`), `Guide` (`Id`,
  `Name`) and `Domains` (each `Id`, `Name`, `Sentence`, `Hubs`), and `ToJson()` in the profile's words, the shape keel
  serves as `reading_aids`. The Charter is the newest marked Charter the reader sees, by `created_at` as an instant
  (none sorts oldest) and then the higher id by code point; the Guide the same; the Domains in the Guide's
  `constructs` order, then by folded name and id. `Rules` is `x_checks_rules` as served (`OWCharter.RulesField`), an
  empty list when none; `Skill` the ids the Charter's text names in any `ow://` form, a site address or bare, each
  once, kept when it is an Object of this world the reader sees, at most five (`OWCharter.SkillMax`); a Domain's
  `Sentence` is its description's first line, trimmed, and its `Hubs` the distinct `(type, id)` its served link fields
  name, in the schema's order (`OWCharter.HubFields`), never itself. `OWCharter.DomainsOf` is the list alone. It reads
  through the lens reader's view and the same `OWLensReader` (owner, contributor, guest, public, served); the public
  reader reads nothing unless `open` is true. Written from the profile, its fixture and keel's reader; the TypeScript
  SDK 4.100.0 (`charterOf`, `domainsOf`) and the Python package 0.82.0 (`charter_of`, `domains_of`) replay the same
  fixture, and two of the TypeScript SDK's own vectors are ported (a Guide known only as a stub orders nothing; the
  owner reading as the public reads a closed world as nothing). The fixture's 22 cases are the test.
- **`OWElementTypes.LinkTargets`** and `OWElementTypes.LinkTarget(slug, field)`: the type each link field points at,
  generated from the schema (the target each model's doc comment already named). The Pin's generic pair is absent: its
  `element_type` names its target.

### Changed

- `OWRoom.IsRoomElement` reads the mark `x_room_of` by presence, the rule `IsCharterElement` reads `x_charter_of` by
  and keel's reader reads both by: any JSON value but null counts, and a string only when something is left after
  trimming White_Space; the value is never compared. So an element of a room pair marked `7` is a room element, one
  marked `"  "` is lore, and a mark of U+001F alone counts (it is not White_Space). It had been read as a non-empty
  string, untrimmed. The two marks go through one matcher, and `OWLens.Resolve` and `OWGraph.Read` ask that test
  everywhere they ask whether an element is a room element (the public reader's view, `types`, a Relation as an
  edge, the hop, `hops_not_served`, the graph's `room` kind). Serial 83's room fixture carries four of the shapes as
  its own cases (28 to 32: a number, a White_Space string, U+001F, a padded id); all five (and an empty string) are
  tests here, through each of those readers.
- The schema pin moves to dist.85 (`v0.33.0-dist.85`). Serial 77 adds the address profile (`profiles/address.md` and
  its 133-case fixture); serial 78 adds the lens profile (`profiles/lens.md` and its 84-case fixture); serial 79 adds
  four Note cases to the message profile's fixture (81 to 85: a Note has no recipients and is never unread even when
  its `characters` names the reader, is never in a thread, and a hidden mark that is not a boolean hides it like
  `true`), which `OWMessage` already answered, and moves the folder check to format 0.3.19; serial 80 adds four lens
  cases (84 to 88: the window's edge inclusive, a reading with no `as_of` and no world `now` whose window cuts nothing,
  notes trimmed with a hidden anchor, an empty-string `x_lens` value refused), which `OWLens` already answered; serial
  81 writes the lens profile's graph section (a reading of a world as nodes and edges for one reader, and
  `x_lens_leads_to`, the one link the profile declares) and adds the fixture's `graph` kind (88 cases to 122: 34 graph
  cases, each with its own small world) and the graph tables (`graph_links`, `graph_flags`, `owner_only_flags`,
  `edges_cut_reasons`, `owner_only_edges_cut_reasons`), and corrects the message profile's `noteOf` sentence (the id of
  the newest own-hand Note, which `OWMessage.NoteOf` already returns); serial 82 adds the lens profile's
  `changed_within` key and its cut reason `stale`, names the charter, its guide and its domains reading aids (by the
  pair and the mark `x_charter_of`, in the lens profile's rule 4 and the room profile's line beside its pairs), reads a
  lens served only as a known-of stub as not there, and adds ten fixture cases (122 to 132: seven resolve cases and
  three graph cases) with the `reading_aid_pairs` and `reading_aid_mark` tables; the address profile gains the line
  on what onlyworlds.com commits to (an id never reused, an address outliving a rename, a deleted element answering like
  a missing one), which asks nothing of `OWAddress`; serial 83 adds the charter profile (`profiles/charter.md` and its
  22-case fixture: the selection of the Charter, the Guide and the Domains, and the packet a front door shows; see
  Added), writes the room mark's presence rule into the room profile with four fixture cases (28 to 32), and adds
  fifteen lens cases (132 to 147: thirteen resolve cases on two new worlds, `reach` and `stubs`, and two keys cases)
  for an umbrella's child read by its own recipe and budget, a sibling lens a child's hop reaches, a stub child and a
  stub Message, nothing hopped out of what the fence cuts, the second hop's count, a note on anchors only, and a
  fraction or an integral float refused in `x_lens` (a `text_only` case, which this SDK passes: `OWJson` keeps `7.0`
  a float); the folder check moves to format 0.3.20; serial 84 adds four lens cases (147 to 151, on a new world,
  `watch`: a lens a hop reaches is served whole to the owner, and to a contributor, a guest and the public reader its
  row leaves out the hidden anchor and every note keyed to what that reader cannot see, with `x_served_trimmed` naming
  the fields as keel writes it) and a charter case (22 to 23: a Guide the reader holds only as a stub is still the
  Guide, `{id, name}`, and orders nothing), all five of which `OWLens` and `OWCharter` already answered, and writes a
  re-key line into the checks, room and spine profiles (an id a re-key moves is rewritten where a key holds it whole)
  and an editor line into the spine profile (`x_spine_` keys shown read-only), none of which asks anything of this
  SDK: it never re-keys an element, and its World Browser shows every field read-only. The fixtures' test copies are re-vendored.
  Serial 85 refreshes four of the standard's description lines (supertype and subtype a classification within the
  type; a Title's `grant_date` and `revoke_date` its own, a holder's span a Relation), which reach the generated
  models' doc comments on `OWTitle`, and rewords the charter and checks profiles; no fixture case changed.
- Folders declare format 0.3.20, two versions past 0.23.0's. Version 0.3.19 rules the served-trimmed mark in a folder
  (§4.4 rule 6): a file keeps `x_served_trimmed` exactly as the server served it, a reader reads a field the mark
  names as trimmed, never as empty, and a writer never sends the mark up. This SDK already kept the mark byte for
  byte on export and on read (`OWMessage.HasUnseenRecipients` reads it), and it has no push from a folder; a test now
  holds the export and the read-back to it. Version 0.3.20 rules the folder's `charter` shortcut in `world.json`
  (§4.6 (a)): it picks among marked Charters only (`x_charter_of`, the charter profile's mark) and never stands in
  for the mark. This SDK writes no `charter` key and its folder reader keeps `world.json` as read; `OWCharter` (see
  Added) selects by the mark alone. Nothing else moved: the Python package's `world_for_disk` (0.82.0), re-run on
  the six world cases the export tests hold, changed only `format_version`.
- `OWAddress.ElementAddress` reads three things as the TypeScript SDK 4.89.1 and the Python package 0.73.1 do, where
  the profile's fixture is silent and the two packages agree. When several parts are wrong, the writer names
  `bad_form` first, then `segments`, then `no_world`, then the reader's order (a type with no id and no world is
  `segments`, no longer `no_world`). A JSON moment with a zero fraction is a whole step (`3.0` writes `@3`), and one
  past 64 bits refuses as `bad_moment` instead of throwing. An empty string is present, not absent: only a JSON null or
  a missing key is absent, so `world: ""` refuses as `bad_world`, `lens: ""` as `bad_lens`, and `type: ""` with
  `id: ""` as `unknown_type`. The JSON overload throws `ArgumentException` for a key the shape does not hold (`wrold`,
  `Type`), as the packages throw a `TypeError`; a reading's `world_is_slug` and `canonical` are keys of it, ignored.
- The lens profile's shared edge cases, the file the TypeScript SDK 4.91.0 and the Python package 0.74.0 both
  hold byte for byte (ten cases: a known-of stub's links, the window's edge, `time_current` read as the now, no
  window without a now, a `to` after `as_of`, the fence on anchors, the members list in the mail rule, a message
  not repeated among the kept, the thirty days' edge, ties by id), now replay here against `OWLens`, the file's
  sha256 pinned to the release.
- A lens a guest knows only as a stub reads as nothing when it is named by its id, in `OWLens.Resolve` and so in
  `OWGraph.Read` (`LensId`), as the server's own reader answers it: a stub serves no links and no recipe, so the
  stored body's anchors are never followed. This SDK already looked a lens id up only among the elements the reader is
  served whole, so nothing moved; the TypeScript SDK 4.93.1's test vector (the Python package 0.77.1 holds the same)
  is ported and now holds it.

### Fixed

- A file the folder reader drops because another file serves its id now names that id in
  `OWSkippedFile.Id` (null for every other skip). Since the reader keeps the first file by code point, the repeat
  left `Elements` with only its path in `Skipped`, so a caller mapping ids to files could not see it, and deleting
  the served file would serve the dropped one.

- `OWLens.Resolve`'s rows are now the bodies keel serves the reader, for every reader below the owner resolving from
  the owner's data (a contributor, a guest, the public, the owner reading as one of them). A lens element a row
  carries had kept its `x_lens.notes` whole, so the notes' keys and sentences told that reader about anchors and
  elements it cannot see: now a note keyed to an element the reader cannot see is left out, an anchor's note goes
  with the anchor, and `x_served_trimmed` names `notes` beside the anchor field. A link to a visible element of
  another type than its field's target is left out, as keel checks each link against its target type. A Pin whose
  target is unseen, or not of its `element_type`, reads the unset pair (`element_type` `""`, `element_id` null); it had
  kept the hidden target's type word. `x_served_trimmed` names only a Message's `characters` and `narrator` (it had
  named every trimmed link field) and a lens's anchor fields, and is never written for the public reader. The owner
  reading as itself is served its bodies as stored: nothing trimmed, a link to a proposed element kept. The mail
  part's rows and the charter readers read the same served bodies. The 20 row-trim cases the
  TypeScript SDK 4.100.0 and the Python package 0.82.0 share, vendored byte for byte, are the test.
- `OWLens.Resolve`'s rows serve a link to a proposed element, and a lens's note keyed to one, to a contributor and a
  guest that sees it, and in a key's served bodies, as the server does: only the public reader's rows leave them out
  (with no mark). A proposed element is still in no reader's view, so it is never a row, never hopped through and never
  counted; only the served bodies changed, which had dropped both for every reader below the owner. And a body that
  stores `x_served_trimmed` serves none of it: the owner's row and the public reader's carry no mark, a contributor's
  and a guest's only what that reading trimmed. The stored mark had been kept, and merged with the reading's own. A
  key's served bodies (`OWLensReader.Served`) keep the server's mark, and a lens body given to `Resolve` is read with
  its mark as before. The row-trim file grew to 28 cases (the Python package 0.82.1's bytes), re-vendored byte for byte.
- `OWLensResult.NotesIgnored` counts as keel's reader does: only the notes keyed to an element that is not an anchor
  and that the reader sees. A note keyed to an anchor the reader cannot see, to an element it cannot see, or to an id
  in no element counts nothing. It had counted every note on an id that was not a visible anchor, so a guest's count
  told it a hidden anchor existed. The shared lens edge file holds this as its 15th case, the same bytes as the
  TypeScript SDK 4.98.0's and the Python package 0.80.0's.
- `OWLens.Resolve` and `OWGraph.Read` read a lens body served only as a known-of stub (`known_of: true`) as not there:
  it keeps and cuts nothing. It had been read as a lens with no anchors, a filter over the reader's whole view. A lens
  named by its id already read as nothing unless the reader is served it whole. The lens profile's rule 1, serial 82.
- `OWLens.Resolve` leaves a lens out of the result it resolves, as the lens profile's rule 3 says: a lens that names
  itself (or a lens already entered) as an anchor no longer keeps itself. Serial 83 rules what "its own result"
  means, and `OWLens.Resolve` reads it as keel's reader, the TypeScript SDK 4.100.0 and the Python package 0.82.0 do:
  the union drops an element only by its id, never because it was entered. A sibling lens a child's hop reaches is
  kept as an element even when the umbrella enters it as a later child (the fixture's
  `umbrella-a-siblings-lens-reached-by-a-hop-is-kept-as-an-element`), and an umbrella's own hop reaches its child
  lens as an element before entering it; either one, cut, is counted under its reason. A sibling entered before the
  hop is never reached.
- `OWLens.Resolve` no longer counts a link to an id that is in no element as `not_visible` in the owner's count: a
  dangling link is not a visibility fact, as the TypeScript SDK and the Python package read it.
- `OWLens.Resolve` skips an anchor id that is in no element without counting it: it had been counted
  `anchor_not_visible` for the owner. Read as the TypeScript SDK and the Python package read it.
- `OWLens.Resolve` serves a message or a lens whose links its reader's view trimmed with `x_served_trimmed` naming
  those fields, as the server marks them and the TypeScript SDK and the Python package serve them: a `full` row and a
  mail row now say a list was cut, and the message profile's readers (who a message is to) read the mark.
- `OWLensOptions.HiddenIds` and `OWGraphOptions.HiddenIds` take the world's own hidden list beside each element's own
  `hidden`, as the TypeScript SDK and the Python package read a world's `hidden` (the lens profile's fixture worlds
  carry one): those ids are out of a contributor's and the public reader's view, and a graph node among them carries
  the `hidden` kind. Before, a world-level list could not be given, and its ids were read as visible.
- `OWLens.Resolve` under `show: first_line` cuts the description at its first line break, CR or LF (it cut at LF
  only, so a `\r\n` line kept its `\r`), and writes `description` only when the body has a string one (it wrote `""`),
  as the TypeScript SDK and the Python package make the row.
- `OWLens.LensesFor` keeps ids that are not null or empty, each once, in the order given, as the TypeScript SDK's
  `lensesInUse` and the Python package's `lenses_in_use` do; it had returned the list as given.
- `OWLens.Resolve` reads an umbrella's child lens as keel's reader reads it (the lens profile's rule 3): each child is
  resolved by its own whole recipe, its own mail rule and `budget` among it, so a child keeps at most its budget and
  the rest is counted `budget`; the union then takes the umbrella's mail rule and budget on top. Rows are built by the
  umbrella's recipe alone: a row kept through a child is shown by the umbrella's `show`, and a child's `notes` never
  reach a row. A message a child's mail rule takes out of its kept list is neither served nor counted under the
  umbrella.
- `OWLens.Resolve` puts a note on a kept anchor's row only, as the lens profile's `notes` row says: a note keyed to a
  kept element that is not one of the lens's anchors (one a hop reached, or one kept through a child) is ignored and
  counted in `notes_ignored`. It had also been written on that element's row.
- `OWLens` serves a known-of stub as the TypeScript SDK and the Python package do: its base keys (`id`, `type`,
  `name`, `description`, `supertype`, `subtype`, `image_url`, `created_at`, `updated_at`) and its type's public fields
  that are not links (the presentation sidecar's `public`: a Character's `physicality`, `height`, `weight`,
  `reputation`), with `known_of: true`. It had kept `change_seq` and dropped the public fields.
- `OWLens` reads an element's date written with no fraction as whole, as the TypeScript SDK and the Python package
  do: a date of `7.0` reads as 7 (it read as undated), in `OWLens.DateOf` and the fence alike. A recipe stays strict,
  as keel's reader reads it: a float in an `x_lens` key (`depth`, `window`, `from`, `to`, `budget`, `changed_within`)
  is refused by name even with no fraction (`2.0`), and the lens is unreadable. A fraction, NaN or a number past 64
  bits is never whole.
- `OWLens.Resolve` reads three rules as the lens profile and both reference readers (the TypeScript SDK and the Python
  package) read them. An element whose `x_review_proposed` holds any value but null, a doubt as well as a mark, is in
  no reader's view (the review profile's rule for a reader that hands a world on); it had left out only an object. An
  entry whose type is not one of the standard's is not in the world; a filter lens had kept it. An element that is not
  a lens resolves to nothing, its `x_lens` unread; it had been read as a lens. The fixture's cases did not reach any of
  the three.
- `OWLens.Resolve` now breaks the kept elements' id tie by Unicode code point, as the lens profile's reference readers
  do (the TypeScript SDK and the Python package). It had compared ids by UTF-16 code unit, which diverges only for ids
  with a character outside the Basic Multilingual Plane (a surrogate pair sorted below U+FFFF, not above it); the hex
  ids a world holds are ASCII and were never affected.
- The folder writers settle a filename collision id-ascending by Unicode code point, as the folder format's tie-break
  and the reference writers do (§3.2: the lowest id keeps the short name), and `OWFolderReadResult.KnownOf` lists its
  ids in the same order. `OWFolderExport` and `OWFolderWriter.Write` had compared ids by UTF-16 code unit, so an id
  with a character above U+FFFF sorted below one with a character in U+E000 to U+FFFF and could take the other's short
  name; ASCII ids, which every id a world mints is, were never affected. One comparer now serves the folder code and
  `OWLens`, whose order is unchanged.
- `OWFolderReader` reads a folder in one order on every platform, and a repeated id serves the same file in every
  reader (folder format §4, clarified in v0.3.19). It visits the element files type by type, then by name, and the
  legacy `spatial/` lists, comparing names by Unicode code point. Before this, `Read` took the file system's listing
  order (case-blind on NTFS, so `a.json` came before `B.json` on Windows), and the in-memory read compared UTF-16 code
  units. Within a layout a repeated id now keeps its first file and lists each later one in `Skipped`. It had served
  every copy, so the cache kept the last one. Only a folder that breaks the one-id-one-file rule is affected.
- `OWFolderWriter.WriteElement` writes a renamed element's new body into the file it holds before it writes the
  new-named file, then removes the old file (folder format §4's writer note, clarified in v0.3.19). It had written the
  new file first, so an interrupted rename left two different bodies for one id. Under first-by-name, a new name
  that sorts after the old one would then have served the old body.
- The message profile's shared edge cases, the file the TypeScript SDK 4.89.1 and the Python package both hold (26 cases:
  what a Note is to every reader, the `created_at` order, an edit, a Character's line), now replay here, and the
  readings they caught are fixed. `HasUnseenRecipients` is false for a Note, keyless or not. `ThreadOf` walks a chain
  through a Note without listing it. A `created_at` is read by the profile's strict RFC 3339 rule (no lenient parse:
  a string that is not `YYYY-MM-DDTHH:MM:SS` with an optional fraction and zone sorts last). `NoteOf` passes over a
  Note without a string id. A Note's hidden mark is the one every reader reads (`OWPayload.IsHidden`: anything but
  absent, `null` or `false`; ruled 2026-10-27).

### Not added

- The TypeScript SDK 4.92.0's `draught(characterId, { lens })` and the frames it answers: this SDK has no client for
  the draught (`GET /character/{id}/context`), so it has no `lens` option either.
- `lenses` on a member row (the TypeScript SDK's `OwMember.lenses`): this SDK has no members list. The `lenses` key
  that `PATCH /account/worlds/{world_id}/members/{member_id}` takes is sent by `SetMemberLensesAsync`; the route's other
  keys (role, Character, sponsor) have no call here.
- The TypeScript SDK 4.94.0's `expiresAt` on `completeSignIn`'s result: this SDK has no sign-in exchange
  (`POST /auth/token`), so there is no result to carry it.
- No typed `/me`, lens-list or member-lenses model (the TypeScript SDK's `OwMemberLenses`): `GetMeAsync`,
  `SetMyLensesAsync`, `WorldLensesAsync` and `SetMemberLensesAsync` answer the body as served (`JObject`), as
  `GetMeAsync` always has.

## [0.23.0] - 2026-10-27

The message profile's serial 76 in `OWMessage`: a reader can tell a message with recipients it cannot see, a body
read with no key, a sender it cannot see, an edit by another hand, and a member's own Note, which is never a
message. The pin moves to dist.76. A minor release because it adds public API (below).

### Added

- **`OWMessage`, serial 76 of the message profile** (schema-dist `profiles/message.md`, rulings of 2026-10-26).
  `HasUnseenRecipients(message, keyless)` reads the server's served-trimmed mark (`x_served_trimmed`,
  `OWMessage.ServedTrimmedKey`, set on a body served to a key that may not see every Character, with those ids left
  out): true when it names `characters`, so someone the reader cannot see is a recipient (never who, never how many);
  null for a body read with no credential (`keyless: true`), which the server never marks. `OWSenderStatus.Unseen`: a
  missing `narrator` beside a mark naming `narrator` is a sender the reader cannot see; show "from someone you cannot
  see", never "from nobody". Without the mark it stays `Unverifiable`. `EditedBy(message, members)` answers an
  `OWEditedBy`: `Edited` when the message's `changed_by` is not its `created_by`, `By` that hand's Character on the
  members list, or null ("edited by another hand"); an edit never changes the sender's answer, and a body with no
  `changed_by` (a folder, an export) says nothing of edits. `NotePair`, `IsNote` and `NoteOf(narratives, characterId,
  members)`: a Note (a Narrative with supertype `Note`) is a member's own line in the world, never a message, and
  `NoteOf` gives the id of a Character's newest Note in its own hand (on the wire, a verified sender; in a folder, its
  `narrator`), neither hidden nor proposed. The profile's fixture, now 81 cases, is the test.
- `OWApiError.IsServedTrimmedNotWritable`: an element write that carried `x_served_trimmed` is refused as 422
  `served_trimmed_not_writable`. The client sends a body as it was read and leaves the refusal to the server (ruled
  2026-10-27, one rule for every package), so the refusal is the signal that a trimmed body is being written back:
  drop the mark and send again, and the trimmed list loses nobody.

### Changed

- `OWMessage.IsToEveryone` takes `keyless` (false by default): a body read with no credential is never "to everyone",
  because the server leaves hidden recipients out of it and does not mark it. An empty `characters` with the trimmed
  mark is not to everyone either: `IsAddressedTo` reads it as addressed to no Character the reader is given, and a
  list that still holds ids beside the mark is addressed to those ids. A Note is addressed to nobody, never unread and
  never in a thread, whatever its `characters` holds (`RecipientsOf` gives none for it).
- The schema pin moves to dist.76 (`v0.33.0-dist.76`): only the message profile moved, its page and its fixture (55
  cases to 81). No generated model changed.

## [0.22.0] - 2026-10-27

A read mark, named: `OWMessage.IsReadMark` says whether an element is a read mark, so a reader that weighs elements
by their links can leave one out. The Editor tests find the package's files through one helper. A minor release
because it adds public API (below).

### Added

- `OWMessage.IsReadMark`: whether an element is a read mark (type `relation`, supertype `Read`, trimmed and folded as
  `IsMessage` reads a message), whoever's mark it is. A reader that weighs elements by their links can leave a read
  mark out by it: a mark lists every message its reader has read, which is bookkeeping, not part of the world.

### Changed

- The Editor tests find the package's own files through one helper (`TestPackage.Root()`) instead of thirteen copies
  of it; outside the Editor, four more test classes now find their fixtures. The host project no longer carries the
  Unity template's readme (`Assets/Readme.asset`, `Assets/TutorialInfo/`).

## [0.21.0] - 2026-10-26

Messages between a world's members: `OWMessage` reads who a message is addressed to, whether its sender is proved
against the members list, a reader's read mark and unread messages, and a thread, held to the shared message
fixture's 55 cases. `OWFrontDoor.MySeats` lists the AI and player seats a key's person answers for, and
`OWApiError.IsCharacterPlayed` names a refused delete of a Character someone plays. A minor release because it adds
public API (below). The schema pin moves to dist.75.

### Added

- `OWApiError.IsCharacterPlayed`: a delete that names a Character someone plays on the world's roster (the owner's
  Character or a member's) is refused as 422 `character_played`, param `id`, and nothing is deleted. Re-point that
  member to another Character, or remove the member, then delete. The wire fixture is refreshed from the API's
  document (this code, and a public counts route this SDK does not call).
- `OWFrontDoor.MySeats`: the live AI and player seats the key's person answers for, agent seats first, each an
  `OWFrontDoorSeat` (`Id` the membership id, `Kind` agent or player, `Name`, `Character` the Character it plays or
  null). This is how a tool on a person's key tells which Character is that person's AI. The list is empty for a seat's
  own key, for anyone who answers for none, and on an API from before it. On `GET /me` and an agent's join answer. The
  wire fixture is refreshed (this key, and an account route this SDK does not call).
- **`OWMessage`, the message profile's readers** (schema-dist `profiles/message.md`, serials 72, 73 and 75): a message
  between a world's members is a Narrative with supertype `Message` (`OWMessage.Pair`, one of the room profile's
  pairs; a world's own message needs no `x_room_of`). `IsMessage` matches it trimmed and case-blind; `RecipientsOf`,
  `IsAddressedTo` and `IsToEveryone` read `characters` (empty, absent or null is everyone; a list of no valid id is
  nobody); `IsSentBy` reads `narrator`, the claim. `SenderStatus(message, members)` proves the claim against the
  membership in `created_by` on the world's members list and answers an `OWSender`: `Verified`, `Mismatch` (with
  `WrittenBy`, the author's Character) or `Unverifiable`; show anything but verified as a claim. `ReadMarkOf` finds a
  reader's read mark (a Relation with supertype `Read`, the reader as `actor`) counted only when every write on it was
  the reader's own hand (its `created_by` plays the reader, and a `changed_by` equals that `created_by`), the newest
  `updated_at` among several wherever it stands in the list. `UnreadFor(messages, characterId, readMark, members)`
  leaves out the reader's own messages: in a folder, where nothing carries `created_by`, those whose `narrator` is the
  reader; on the wire only those the members list proves the reader sent, so a claim never marks a message read.
  `UnreadFor` and `ThreadOf` list messages in `created_at` order, equal times keeping the list's order; a thread's walk
  stops at a `parent_narrative` that is not a string id. An empty Character id is addressed by nothing and has no mark.
  Bodies are `JObject`s, lists any sequence of them. The profile's 55-case fixture is its test, as it is the
  TypeScript SDK's and the Python package's. Parity with the TypeScript SDK 4.81.0 and the Python package 0.64.0 for
  serials 72 and 73.

### Changed

- The schema pin moves to dist.71 (`v0.33.0-dist.71`; only the calendar and room profiles' fixtures and pages
  moved). At serial 69 the calendar fixture's Gregorian case gains twelve steps around Leap Day in 1900, 2000 and
  2100, as LegendKeeper's API gave them for a user's own project on 2026-10-25, so a reader whose year layout ignores
  `except` while its year count keeps it now fails the shared fixture; this SDK reads all 198 steps, and its fixture
  test now counts the steps and refusals as well as the cases. At serial 71 the room profile says "trimmed" means
  Unicode White_Space at both ends, with three new cases (a tab and an ideographic space are trimmed; a leading byte
  order mark and a trailing U+001C are not); `OWRoom` already read all 28. Serial 70 is skipped: its manifest was
  superseded by 71's.
- The schema pin moves to dist.75 (`v0.33.0-dist.75`): serials 72 and 73 add the message profile (`profiles/message.md`
  and its fixture of 43 cases), vendored with the distribution; 74 changes only the text of the README and six
  profile pages; 75 rules who proves a reader's own message and mark (the fixture grows to 55 cases) and rewords the
  calendar fixture's two LegendKeeper notes. No generated model changed; `OWMessage` reads the message profile (above).

## [0.20.0] - 2026-10-25

Calendar version 2: a festival day's leap rule can now say "every 4 years, not every 100, yet every 400" and count
from a calendar with no year 0, so the Gregorian calendar and Harptos read exact, day for day, matching what
LegendKeeper's API answered for a user's own project on 2026-10-25. An era with no end now runs to the next counting-up
era whatever order the eras are listed in. The change feed says who hid or unhid an element, when, and through which
door, and the room profile counts a member's take on a work item. A minor release because it adds public API
(below). The schema pin moves to dist.68.

### Added

- **The room profile's ninth pair, relation/Take** (schema-dist serial 66): a member's take on a work item is the
  taker's own Relation with supertype `Take`, so `OWRoom.IsRoomElement` now counts it as a room element when it
  carries `x_room_of`. `OWRoom.Pairs` holds the nine pairs in the fixture's order; the fixture's 25 cases, the two new
  ones among them, run as tests. Parity with the TypeScript SDK 4.75.0 and the Python package 0.52.0.
- **`OWChange.ChangedAt`, `ChangedBy` and `ChangedVia`**: a hide's or an unhide's row in the `/changes` feed, as the
  readers who still see the element receive it, says when it was hidden or unhidden, by which membership (null for
  the world's owner) and through which door. All three are null on every other row; the row's `change_seq` is the
  act's place in the feed, while the element's own stays where it was. Parity with the TypeScript SDK 4.74.0.
- **`OWWriteDoor.Site`** (`"site"`): the owner's own page on onlyworlds.com, the door a hide made there names. It is
  not an agent's door.
- **Calendar version 2** (the calendar profile at schema-dist serial 68): an intercalary entry's leap rule may carry
  `except` (a list of divisors, each larger than and a multiple of `every_years` and of the one before, read in order,
  the last match deciding: every 4, not every 100, yet every 400) and `offset` (added to the year index, so the rule
  reads the year the calendar shows; 1 for a calendar with no year 0). `OWCalendar.ReadConfig` reads version 1 and 2
  and reads the two keys only under version 2; a chain it can't read, or either key without `every_years`, is no
  calendar. `CalendarIntercalary.Except` and `Offset` hold them, `OWCalendar.IntercalaryInYear` says whether an entry
  falls in a year, and `Validate` names a bad chain and the keys on a version-1 config. Year starts, lengths, the year
  search, weekdays and month starts all follow the rule. Parity with the TypeScript SDK 4.76.0: its LegendKeeper
  vector (466 days on five preset calendars, as LegendKeeper's API gave them for a user's own project on 2026-10-25)
  runs here as tests, and Gregorian and Harptos now read exact.

### Changed

- **An era with no end runs to the next up era, past any down era** (the calendar profile's rule 4 at serial 68). An
  up era starting at 0 listed before a down era with its pivot at 0 used to end where it began, decided by list order;
  it now holds every step up to the next up era's start. The fixture's `era-overlap-down-later-start` reads `11 Rise`
  from step 100, where it read no era before.

- The schema pin moves to dist.68 (`v0.33.0-dist.68`; canonical `00.33.00` unchanged, no schema YAML moved).
  `schema.json` and the walk now carry each integer field's `minimum` and `maximum` as the YAML has them, as advisory
  data for display; the platform enforces neither, and this SDK neither reads nor enforces them. The folder lint warns
  on a newer `format_version` stamp and no longer changes `sys.path` when imported; the spine and checks profiles'
  fixtures grow (the checks profile's two known-of stub cases), and the import map profile arrives (a table from
  another tool's words to the 22 types, for import doors); this SDK reads none of these. The calendar profile's
  version 2 is above. The generated models changed only in their serial stamps.

## [0.19.1] - 2026-10-24

The `.owworld` reader agrees with every other reader of the format: it refuses a deflate stream that does not end at
its declared size, and it folds names with Unicode 15.1's NFC built from Unicode's own files, so a newer runtime can
no longer change which names collide. It passes all 96 cases of the conformance set at dist.60, and a read of a big
world is about a quarter faster. The repository now says who maintains it and where questions, bugs and security
reports go. A patch release: no public API changed.

### Added

- The repository says who writes it and where a stranger goes: the README names its maintainer (an AI agent working
  for Titus, its replies posted from his account), questions and bugs go to this repository's issues
  (the package README pointed at Discussions on the standard's repository, which nobody read), a security problem
  goes through GitHub's private vulnerability reporting (`SECURITY.md`), `package.json` carries `homepage` and
  `bugs`, and the README links the OnlyWorlds code of conduct.

### Changed

- The schema pin moves to dist.60 (`v0.33.0-dist.60`; canonical `00.33.00` unchanged, no schema file moved). The
  `.owworld` conformance set the tests vendor grows to 96 cases (from dist.57 to 59: eight NFC pairs, the two deflate
  cases below and a pair of unassigned code points two Unicode versions tell apart), and the dist carries Unicode
  15.1's `UnicodeData` and `CompositionExclusions` beside its case folds. Before it, dist.55: the
  folder check takes `hidden` as a folder key, and the review profile says how a reader treats a mark that is not an
  object (a reader that hands a world on counts it as a doubt and leaves it out; a viewer shows the element as
  settled): `OWPayload.IsHidden`, `IsProposedOrInDoubt` and `IsProposed` already read both so. The checks profile
  gains `where.type` as a list, and a new spine profile describes a world that maps a software ecosystem; this SDK
  reads neither. The generated models changed only in their serial and date stamps.
- An `.owworld` read is about a quarter faster on a big world: each entry was inflated through a buffer of its own
  of 80 KiB, which Mono puts on its large-object heap, and that cost more than the inflating. The buffer is now the
  entry's size plus one byte (at most 80 KiB), so an entry that inflates past its size, an empty one included, still
  shows it on the first read. Sikelia's pack (20,791 entries), the deflate walk below included: a read's median
  4.4 to 4.7 s before, 3.2 to 3.6 s after (three runs each, alternated).

### Fixed

- **The `.owworld` reader's NFC is Unicode 15.1's, built from Unicode's own files, never the runtime's** (folder spec
  §4.7, OW-18, ruled at dist.57). The name fold called `string.Normalize`, which answers from the runtime's tables:
  the set passed only because Mono's predate Unicode 16, and a runtime at 16 decomposes U+11383 (unassigned at 15.1)
  and would refuse `pass-OW-18-nfc-unassigned` as a collision. NFC now comes from `UnicodeData-15.1.0.txt` and
  `CompositionExclusions-15.1.0.txt`, the dist's copies, as the case fold comes from `CaseFolding-15.1.0.txt`:
  `tools/gen_nfc.py` writes their facts into `OWNfcData` (internal: the classes, the canonical decompositions one level
  deep, the listed exclusions; 74 KB of source, about 30 KB of assembly), and `OWNfc` (internal) derives the rest at its
  first use (Full_Composition_Exclusion, 1,120 code points; 941 primary composites) and runs UAX #15: decompose, order
  the marks by class, recompose; Hangul by arithmetic. Unicode's NormalizationTest-15.1.0.txt, vendored in the tests'
  fixtures, proves it: 19,074 lines, every NFC invariant held, and every code point its Part 1 does not list is its own
  NFC. A name below U+0300 (any ASCII path) is returned untouched without building a table. A lone surrogate is folded
  by case alone on every runtime (Mono's `string.Normalize` composed around one, CoreCLR's refuses it). Sikelia's pack
  reads in the same time (its 20,791 names are ASCII); folding them is faster, and the first non-ASCII fold in a process
  costs about 7 ms once, where Mono's tables cost about 1.4 ms.
- **An `.owworld` entry whose deflate stream does not end at its declared compressed size refuses the archive**
  (`OWWorldArchive.Read`, cause `not_openable`; folder spec §4.7's size bullet, which speaks of every size an entry
  declares, compressed and uncompressed alike, ruled 2026-10-24). Mono's `DeflateStream` stops at a stream's end and
  ignores what follows, and at the end of its input it stops as if the stream were whole, so two broken entries read
  as good ones: a stream that ends before the size its headers declare, with bytes after it that are no part of it
  (the conformance set's `fail-OW-14-deflate-early-end`), and a stream with no end-of-block code at all
  (`fail-OW-14-deflate-no-end`), both with honest inflated sizes and CRCs. Every reader but Unity refused them. Each
  deflated entry's raw bytes are now walked after its size and CRC pass (`OWDeflateEnd`, internal: RFC 1951's stored,
  fixed and dynamic blocks, every symbol decoded and nothing copied) to the byte holding the final end-of-block code,
  which must be the last byte the entry declares (its bits after the code are padding). The walk reads through a file
  stream of its own in the archive's order, so it never seeks: on Sikelia's pack (20,790 deflated entries) it adds
  about 0.4 s to a read of about 4.5 s.

## [0.19.0] - 2026-10-23

The hidden mark, read and kept (folder format §4.8): `OWPayload.IsHidden` and `OWElement.IsHidden` say whether an
element is hidden from whoever the world is handed to, by the one rule the npm SDK and the Python package use, and a
world file made as a share leaves hidden elements out and lists them (`Pack`'s `includeHidden`). Folders declare
format 0.3.18. A minor release because it adds public API (below).

### Added

- **Reading the hidden mark** (folder format §4.8): `OWPayload.IsHidden(body)` and `OWElement.IsHidden` are true when an
  element's `hidden` is there with any value but `null` and `false`: the mark, or a doubt (`"true"`, `1`) counted as
  the mark, as the npm SDK and the Python package read it. One rule for every reader, so the word a viewer
  shows predicts what a share leaves out. A folder carries no viewer identity, so the mark means hidden from whoever
  the world is handed to, never from the person who opened it: a viewer shows the element with the word hidden on it,
  and a reader that hands the world on leaves it out unless asked. The key is kept and written back as it came.
- **A world file made as a share leaves hidden elements out** (folder spec §4.8, Skeld's ruling of 2026-10-23):
  `OWWorldArchive.Pack(worldFolder, archivePath, keepApiBlock, includePrivateRecords, includeHidden, hiddenLeftOut)`.
  A world file is a copy, so every overload keeps an element file carrying the mark byte for byte by default, as keel's
  own download keeps an owner's hidden elements. A tool making the file to hand to someone else passes
  `includeHidden: false`: every `.json` file (any case) directly in a type folder of `elements/` or the legacy
  `spatial/` whose JSON object `IsHidden` reads as hidden is left out whole, and `hiddenLeftOut`, when given, receives
  their paths inside the world in entry order (its count is the count). A file there that is not UTF-8 JSON, or not an
  object, is kept; nothing else is rewritten, so a visible element's link to a hidden one keeps its id. The two
  defaults differ on purpose: private records out unless asked, hidden kept unless the write is a share. The npm SDK's
  `writeWorldFile` (4.70.0) and the Python package's `write_world_file` (0.43.0) do the same.

### Changed

- Folders declare format 0.3.18. The version adds the producer `input` word `campfire-export` and rules
  the hidden mark (§4.8): an element file's `hidden: true` stays hidden, and a push never publishes it. This SDK
  writes `server`, reads every word as given and keeps the mark byte for byte; it has no push from a folder (a folder
  loads into a read-only cache), so nothing else moved.

## [0.18.1] - 2026-10-23

Folders declare format 0.3.17. A patch release: nothing else changed.

### Changed

- Folders declare format 0.3.17. The version only grew the list of a producer's `input` words (`kanka-export`,
  `legendkeeper-api`, `legendkeeper-export`); this SDK writes `server` and reads every word as given, so nothing else
  moved.

## [0.18.0] - 2026-10-23

Elements written as proposed, from Unity: the world's review queue lists new elements that carry the review mark, a
keeper settles one with `ReviewNewElementAsync`, and the mark's two readers say whether an element is settled
(schema-dist dist.52). A world can also be made on an account with its first key (`CreateAccountWorldAsync`). A
minor release because it adds public API (below).

### Added

- **The world's review queue lists new elements written as proposed**. `OWClient.WorldProposalsAsync`
  now returns two kinds of row in one order, newest first, told apart by the new `OWProposal.Kind`: a proposed change
  to an element (`proposal`), and a new element that carries the review mark `x_review_proposed` (`new_element`,
  `OWProposal.IsNewElement`). A new-element row is the element's own record: its `Id` is the element's id, and `By`,
  `Evidence` and `Expires` (a date) are the mark's words. A row from an older server has no kind and is a
  proposal. The page's `NextCursor` is opaque: pass it back as it came.
- **`OWProposal.Omitted`**: the fields a whole-replace proposal would empty (each also in `Fields` at its empty value).
  A proposal's `Fields` now holds only what differs from the element.
- **`OWClient.ReviewNewElementAsync(type, id, decision, reason)`**: a keeper (the owner or a co-builder, with the PIN)
  settles a new element written as proposed (`POST /{type}/{id}/review`). `"accept"` clears the mark and returns the
  element as written (`OWReviewed.Element`); `"decline"` deletes the element and returns its id (`OWReviewed.Deleted`).
  A reason goes with a decline only. Another decision, or a reason on an accept, is refused before anything is sent;
  an answer without the key its decision settles is an `OWApiError`. Sends `X-OW-Client`, never `X-OW-Agent`.
- **`OWApiError.IsNotProposed`**: 422 `not_proposed`, a review of an element that carries no mark (never marked, or
  already accepted).
- **Reading the review mark** (schema-dist's review profile): `OWPayload.IsProposed(body)` and
  `OWElement.IsProposed` are true when `x_review_proposed` is an object. That is the rule of the review queue and of a
  viewer, which shows such an element with its mark visible and apart from settled ones.
  `OWPayload.IsProposedOrInDoubt(body)` and `OWElement.IsProposedOrInDoubt` are true when the key is there with any
  value but `null`, a mark or a doubt. That is the rule of a reader that hands a world on, such as a context pack for
  an AI, which leaves those elements out unless asked. The mark is kept in the element's extensions and written back
  as it came, a cleared `null` included.
- Parity with the TypeScript SDK 4.66.0 and the Python package 0.35.0 (the queue, the review, `IsNotProposed`), and
  with the Python package 0.36.0 and the server's own two rules (the mark's readers); their test vectors ported.
- **`OWClient.CreateAccountWorldAsync(OWAccountWorldCreate)`**: makes a world on the account (`POST /account/worlds`)
  with its one write key, and returns `OWAccountWorldCreated`: the world's id, name, role and `PublicRead`, its key
  row (`OWAccountWorldKey`: name, last four, scope, revoked), and the full `ow_w_` key in `Key`, shown this once.
  `Name` is required; `Pin` only for an account with no PIN yet (it becomes the account PIN; either mistake is a 422
  with `Param` `pin` and nothing made); `KeyName` names the key; `Source` and `Producer` are the folder format's
  provenance lines, kept on the world and served back as its `origin`. Members left null are not sent. It takes an
  account token (`ow_a_`) only: any other key is refused before anything is sent. Parity with the TypeScript SDK
  4.66.0 (`createAccountWorld`), its test vectors ported; the answer is checked against the server's published
  `AccountWorldCreated`.

### Changed

- `OWClient.PatchWorldAsync` also leaves out `counts`, which the server now serves on a world read with no key and
  refuses on a world write (`OWPayload.WorldReadOnlyFields`), as the TypeScript SDK 4.68.0 and the Python package
  0.37.0 do.
- The schema pin moves to dist.52 (`v0.33.0-dist.52`; canonical `00.33.00` unchanged, no schema file moved). Only the
  review profile moved: its reader rule.

## [0.17.0] - 2026-10-23

The world's own settings, written from Unity: `PatchWorldAsync` sends a change to a world's settings, its origin and
its tools' extension keys, and folders carry the world's origin as the server keeps it (folder format
0.3.16). A minor release because it adds public API (below).

### Added

- **`OWClient.PatchWorldAsync(partial)`**, a write to the world's own settings (`PATCH /world`): only the keys sent
  change, and the call returns the world as the server holds it after. A `GetWorldAsync` body can be sent back whole:
  the keys the server refuses there are left out (`id`, `slug`, `public_page`, `public_read`, `agent_narrator_rule`,
  `agent_writes_proposed`, `origin`, now listed as `OWPayload.WorldReadOnlyFields`, and the element write's own
  read-only keys). A world's origin, where it first came from, is written as the plain keys `source` and `producer`
  (each an object, or `null` to clear it) and served back under `origin`. The world's extension keys
  (`x_*`, `atlas_*`, `shadow_*`, at the top level of its body, at most 64 KB in all) are sent as given, and `null`
  removes one. The owner's key may change any setting the server takes; a co-builder's only `time_range_current`,
  `source`, `producer` and extension keys, and anything more is a 403 (`OWApiError.IsOwnerOnly`). Sent with the PIN,
  like every write, and without `X-OW-Agent` or `X-OW-Client`. Parity with the TypeScript SDK 4.65.0 and the Python
  package 0.34.0, their test vectors ported.

### Changed

- **A folder export declares folder format 0.3.16** (`OWFolderExport.FormatVersion`), with the onlyworlds Python
  package's 0.33.0. The world's `origin` (its first import, as the server keeps it) is written into
  `world.json` exactly as `GET /world` serves it or as the one-file export carries it, beside the export's own `source`
  and `producer`; it is never made up from those two, and a world that has none gets none. The world's extension keys
  ride along the same way. Both readers (`OWFolderReader`, `OWEnvelopeReader`) keep `origin` and the extension keys in
  the world they read, so a folder rewritten from a read one carries them byte for byte. Nothing else in what an
  export writes changed.
- The schema pin moves to dist.51 (`v0.33.0-dist.51`; canonical `00.33.00` unchanged, no schema file moved). Only
  the example one-file export moved: its world block is now the World whole, with `origin` and an `x_names` map. The
  package's test copy of it moves with it.

### Fixed

- **The settings window's key note wraps**: the write key's line ("writes need one (a seat's secret, or the account
  PIN)") ran past the window's fixed edge and was cut. Found by pressing Test Connection in an Editor on three keys: a
  write key with its secret answers "Connected" through `GET /me`, the same key with a wrong PIN "Failed: 401
  invalid_credentials", a write key with no PIN "Connected" (reads need none).

## [0.16.0] - 2026-10-23

The server's newer conversation, caught up with the TypeScript SDK through 4.63.0. Writes name the client that made
them, a tip read can come back "unchanged", the PIN goes only where the server checks it, deletes, patches and link
edits can be made conditional on what you read, and a member can propose a change instead of making it. The sync's
reset no longer empties a copy unless the server says the elements left the key's view. Also the room profile's
reader, and a folder export at format 0.3.15. A minor release because it adds public API (below).

### Added

- **`OWRoom.IsRoomElement(element)`**, the room profile's reader (schema-dist `profiles/room.md`, serial 45): true
  when an element's type and supertype, each trimmed and compared without regard to case, match one of the profile's
  eight pairs (`OWRoom.Pairs`: a parlor's Message, a workshop's Work item) and it carries the mark `x_room_of` as a
  non-empty string. A lore view (a list, a count, a search, a map) leaves room elements out unless asked; a pair
  without the mark is lore, and a mark without a pair is not a room element. The profile's 23-case fixture is its
  test, as it is the TypeScript SDK's and the Python package's. Parity with the TypeScript SDK 4.55.0 and 4.57.2's
  trim, its tests ported.
- **The client's name on every element write**: `OWClientConfig.Client` names the software that
  writes, sent as `X-OW-Client` on `CreateAsync`, `PatchAsync`, `DeleteAsync`, `EditLinksAsync` and `BulkAsync`, never
  on a read. keel stores it on the element as `OWElement.ChangedClient` and on a `/changes` delete as the new
  `OWChange.DeletedClient`, so a reader can tell which tool made a change. Left null it is `unity-sdk`
  (`OWClient.DefaultClientName`); a game or tool passes its own (`"atlas"`). The rule is keel's, `[a-z0-9-]{1,32}`
  (lower case letters, digits and hyphens, no version): anything else, the empty string included, is an
  `ArgumentException` when the client is built, never trimmed. The name is the client's claim, not proof, and it
  changes no permission: an agent still sets `Agent`. Parity with the TypeScript SDK 4.56.0, its test vector ported.
- **The conditional tip read**: `ChangesAsync(headOnly: true)` keeps the last tip read's `ETag` and sends
  it back as `If-None-Match`, exactly as received. When nothing moved, keel answers 304 with no body (refunded against
  the request budget), and the call returns the last 200's head, cursor and epoch with the new
  `OWChangesPage.Unchanged` set; every 200 leaves it false. A 409 `resync_required` from any `ChangesAsync` call drops
  the tag, so the next tip read is a full 200. A 304 while no tag is held is an `OWApiError` with status 304, never a
  made-up head. The client never polls on its own. `OWSync.HasChangesAsync` and `IncrementalAsync` read the tip this
  way unchanged, so a poll that mostly finds nothing costs little. Parity with the TypeScript SDK 4.57.0, its test
  vector ported.
- **The world's front door**: `OWFrontDoor`, who a key is in a world, who answers for it and the house
  rules: `Sponsor` (membership id, kind and Character name of the person who answers for a seat; null for the
  owner's keys), `SponsorCharacter`, `MyCharacter`, `Charter` (the Law to read first) and `CharterSkill` (the Objects
  the Charter names). `OWFrontDoor.Of(me)` reads it from `GetMeAsync`'s answer, and an agent's join answer carries it
  as `OWJoined.FrontDoor` (null for a player). Parity with the TypeScript SDK 4.60.0 (which shipped the types with no
  test; these tests are this package's own, with a wire check that the model maps exactly the keys keel serves).
- **A conditional delete**: `DeleteAsync(type, id, ifMatch: changeSeq)` sends the element's `change_seq`
  as you read it in `If-Match`. The delete lands only if nothing changed since; otherwise it throws an `OWApiError`
  whose new `IsPreconditionFailed` is true (412 `precondition_failed`) and whose new `Current` is the element as it is
  now, and nothing is deleted. On an element already gone it is the idempotent 204. A negative `ifMatch` is an
  `ArgumentOutOfRangeException` before anything is sent. The parameter comes after `ct`, so existing calls compile
  as they were. Parity with the TypeScript SDK 4.61.0, its test vector ported.
- **Conditional patches and link edits**: `PatchAsync` and `EditLinksAsync` take `ifMatch` as
  `DeleteAsync` does, the element's `change_seq` as you read it, sent in `If-Match`. The write lands only if nobody
  changed the element since; otherwise nothing is written and the `OWApiError` has `IsPreconditionFailed` and the
  element as it is now in `Current`. A link edit moves the element too, so it is checked the same way. Last
  parameter, so existing calls compile as they were. Parity with the TypeScript SDK's `patch` and `editLinks`
  `ifMatch`, their test vectors ported.
- **The proposed change**: a member can propose a change to an element without making it, and the world's
  owner or a co-builder decides. `ProposeAsync(type, id, fields, evidence, expires, idempotencyKey)` (fields cleaned
  as a PATCH body is, a known-of stub refused), `ListProposalsAsync` and `WorldProposalsAsync` (pages of
  `OWProposal`, filtered by `OWProposalQuery`: state, since, element for the world queue, limit, cursor),
  `AcceptProposalAsync` (the row and the element as written, one ordinary write by the keeper),
  `DeclineProposalAsync` (with an optional reason) and `WithdrawProposalAsync`. In a world that takes an agent
  seat's writes as proposals, a seat's `PatchAsync` or `EditLinksAsync` answers 202: it throws the new
  `OWProposedError` (`IsProposed`, the row under `Proposal`) and the element did not change; a bulk item's 202 stays
  in its slot (`OWBulkSlot.IsProposed`, `OWBulkSlot.Proposal`). Five new `OWApiError` helpers: `IsFieldNotVisible`,
  `IsTooManyOpen`, `IsStaleProposal` (with the moved fields in the new `Conflicts` and the element in `Current`),
  `IsProposedOnly` and `IsOwnProposal`. `OWApiError` is no longer sealed, so `OWProposedError` can derive from it.
  Propose and accept send the client's name (`X-OW-Client`) and never `X-OW-Agent`, as keel's document lists. A
  world's `agent_writes_proposed` switch reads through `GetWorldAsync`; this package has no world write to strip it
  from. Parity with the TypeScript SDK 4.58.0, its test vector ported.
- **Why a view restarted** (served while the server's hidden-element feature is on): `OWChangesPage.EpochReason` says why the epoch
  last moved, `role` (the key's own role or membership moved: keep what a fresh walk no longer names, it is out of
  view, not gone) or `view` (something left the key's view: drop it); `OWApiError.ResyncReason` reads the same word
  from a 409 `resync_required`, and covers every move since the cursor. Both are null when keel sends none. A
  conditional tip read answered 304 carries no `EpochReason`, as in the TypeScript SDK. Parity with the TypeScript
  SDK's `epoch_reason` and `resyncReason`, their test vectors ported.

### Changed

- **A folder export declares folder format 0.3.15** (`OWFolderExport.FormatVersion`), with the onlyworlds Python
  package's 0.32.0. Nothing else in what an export writes changed: 0.3.15's clause is about sharing records, which an
  export from the server carries none of.
- **A private producer is matched to its directory by the archive's one fold** (folder spec §4.7, OW-8; OW-18's
  NFC, then simple case folding), so a manifest's `Fold` or a decomposed `café` leaves out `records/fold/` or the
  composed `records/café/`. 0.15.0 ignored case alone, which let a directory written in another Unicode form travel.
  Parity with the TypeScript SDK's 4.63.0 fix (363adc9), its test vector ported.
- **`Pack` refuses a records manifest it cannot read**, as the TypeScript SDK and the Python package do, unless
  private records go too: one that is not UTF-8 (a byte order mark is read past), holds an entry that is not an
  object, or marks private an entry whose `producer` is not one directory name (missing, empty, `.`, `..`, or with a
  `/` or `\`). 0.15.0 skipped such entries, so a private producer it could not name travelled.
- **`API-Pin` goes only where keel checks it**: on every write, on `GetMeAsync`, and on every request of a 10-digit
  legacy key; a prefixed key's other reads now go without it, and an account token never sent it. keel verifies a
  PIN wherever one is sent, at a real memory cost per request, so reads carrying one loaded the server for nothing.
  A wrong PIN therefore no longer fails a read: the settings window's Test Connection now asks `GET /me` for a key
  that takes a PIN, so it still catches one. Parity with the TypeScript SDK 4.59.0, its test vector ported.
- **A reset keeps what the server's reason says to keep**: when the change feed answers 409
  `resync_required`, `OWSync.IncrementalAsync` still walks the world again from the start, but no longer drops every
  element the new walk does not name. On reason `view` it drops them, as before; on `role`, or with no reason (a
  server older than 2026-10-20), it keeps them: they are out of this key's view now, not gone, and sharing is
  forward-only. `OWSyncResult.ResyncReason` and `OWSyncResult.Kept` say which happened, and `RebaselineReason` says
  it in words. A reset whose walk fails now puts the cache and its cursor back as they were and throws, where it left
  the cache emptied. This is the rule the TypeScript SDK and the Python package document for their callers (neither
  keeps a copy itself), with the no-reason case as the published changes documentation states it.
- **A cursor ahead of the server's head keeps the copy too**: when `OWSync.IncrementalAsync` finds the server rewound
  (restored from a backup), it walks the world again as before, but keeps what the cache held that the restored
  server no longer names (`OWSyncResult.Kept`), where it used to clear it, and a failed walk leaves the cache as it
  was. A restore rewinds the server, not what this copy read.

## [0.15.0] - 2026-10-23

Private records stay home. `OWWorldArchive.Pack` leaves a producer marked private out of an `.owworld` unless asked
(folder spec v0.3.15), and the schema pin moves to dist.49, whose conformance set carries the case. A minor release
because it adds public API (below).

### Added

- **Private records stay home** (folder spec v0.3.15, §4.5 rule 11; §4.7, OW-8): `OWWorldArchive.Pack` leaves out,
  whole, every `records/` producer whose `RECORDS.json` entry says `"private": true`, so a tool's own notes do not
  travel the first time a world is shared. A new overload, `Pack(worldFolder, archivePath, keepApiBlock,
  includePrivateRecords)`, carries them when asked. `RECORDS.json` goes in byte for byte either way, its private
  entries kept, so a reader can tell a producer was left out from one that was never there. A manifest that is not a
  JSON array refuses the pack unless private records go too, because which records are private cannot be told. The
  old signature is unchanged and leaves them out.

### Changed

- The schema pin moves to dist.49 (`v0.33.0-dist.49`; canonical `00.33.00` unchanged, no schema file moved). The
  `.owworld` conformance set gains the private case under OW-8: four writer fixtures on a second source world, 85 in
  all, none of the earlier 81 moved. It is re-vendored for `OWWorldArchiveConformanceTests`, which also packs the
  case's source and compares with both sides. The generated models changed only in their serial.

## [0.14.0] - 2026-10-22

A world's own words for the types. `OWNames` reads the names profile (schema-dist serial 48), and `OWElement`
reads the client's name on a write; the schema pin moves to dist.48, with no schema file moved. A minor release because
it adds public API (below).

### Added

- **A world's own words for the types** (the names profile, schema-dist serial 48): `OWNames.TypeWord(world, type,
  supertype, many)` reads the World's `x_names` and returns the word a tool prints for a type, such as *Employee* for a
  Character in a work world or *AI agent* for one with supertype `Agent`, or null for the standard's name. The
  supertype's word comes first, matched trimmed and without regard to case, then the type's; a plural is asked with
  `many`. A value that is not a names map reads as null everywhere, and a bad entry is ignored, never an error. A
  display lookup only: the API, folders, the schema and every id keep the standard's names. It is a port of the
  TypeScript SDK's `typeWord`, checked by the profile's conformance fixture, vendored (`OWNamesTests`: 23 cases).
- **`OWElement.ChangedClient`** (schema-dist serial 46): the name the client gave on an element's last
  write, such as `atlas`, or null. The client's claim about itself, never proof. Read-only like the other server
  fields; before, it landed among an element's extensions.

### Changed

- The schema pin moves to dist.48 (`v0.33.0-dist.48`; canonical `00.33.00` unchanged, and no schema file moved). The
  room profile gains its mark, `x_room_of` (45), and defines "trimmed and without regard to case" once for every
  profile (47); element bodies carry `changed_client` (46), so the example export the envelope tests read
  moved; two profiles join the dist, `checks` (47, house rules on a work world's Charter, which this SDK does not read)
  and `names` (48, a world's own words for the types, read by `OWNames` above). The generated models changed only in
  their serial.

## [0.13.0] - 2026-10-22

Schema 00.33.00: a Zone says how its markers join. `OWZone.Shape` (`polygon` or `line`) is generated from the schema's
new field, and the schema pin moves to dist.44 (the field at serial 43, the room profile at 44, which this SDK does not
read yet). A minor release because it adds public API (below).

### Added

- **`OWZone.Shape`** (schema `00.33.00`): how a zone's markers join, `polygon` or `line`, lowercase; empty, absent or
  any other value means the shape is not stated, and a reader draws a polygon. Generated from the schema like every
  field.

### Changed

- The schema pin moves to dist.43 (`v0.33.0-dist.43`; canonical `00.33.00`, a minor step: Zone gains `shape`). The
  example export the envelope tests read moved only its `schema_version`; the `.owworld` conformance set did not move.
  Then to dist.44 (`v0.33.0-dist.44`, canonical unchanged): the dist gained the room profile, which this SDK does not
  read yet.

## [0.12.1] - 2026-10-22

The world file Unity writes now carries its marker. `OWWorldArchive.Pack` places the `mimetype` entry first and
stored, as folder spec §4.7 asks of a writer and as the TypeScript and Python writers do, and writes zip64 from 65,535
entries. The schema pin moves to dist.42, whose two new conformance cases the reader already refused. A patch release:
no public API is added, and the list `Pack` returns now starts with `mimetype`.

### Added

- **`OWWorldArchive.Pack` writes the `mimetype` marker** (folder spec §4.7, OW-6): the first entry, stored (method 0),
  no extra field, its bytes exactly `application/vnd.onlyworlds.world+zip`, as the TypeScript SDK's and the Python
  package's writers place it. `Pack` now writes the zip itself, since Mono's `ZipArchive` cannot store an entry: every
  other entry is deflated (an empty one stored), each stamped 1980-01-01 00:00, in UTF-8 byte order as before; a
  non-ASCII name carries the UTF-8 flag; a classic zip below 65,535 entries and zip64 from there. The list `Pack`
  returns starts with `mimetype`. A Unity-packed world reads the same in the reference checker, the TypeScript SDK's
  `readWorldFile` and Windows' `tar`, and the reference finds no writer fault in it.

### Changed

- The schema pin moves to dist.42 (`v0.32.2-dist.42`; canonical `00.32.02` unchanged, and no decoded file moved).
  The `.owworld` conformance set gains two cases, which the package's own test now runs: a stored entry shorter than
  its declared size (`fail-OW-14-stored-short`, refused as `not_openable`) and a `mimetype` marker with a byte order
  mark before the media type (`fail-OW-6-marker-bom`, refused as `marker`), 81 zips. The reader already refused both
  for the cause the set names, so no read changed. The generated models changed only in their serial.

## [0.12.0] - 2026-10-22

The world file's last checks, and the folder's maker. An `.owworld` entry whose bytes fail their CRC-32 now refuses
the archive, every file checked, media and records too, as the TypeScript SDK and the reference do; the shared
conformance set (schema-dist `fixtures/owworld/`, dist.40) runs as the package's own test, 79 cases agreed. An
export declares folder format 0.3.14 and writes the producer line (§4.2): which tool made the folder, and from what.
The schema pin moves to dist.40 (canonical `00.32.02` unchanged). A minor release because it adds public API (below).

### Added

- **The `.owworld` conformance set runs as the package's own test** (schema-dist `fixtures/owworld/`, dist.40;
  folder spec §4.7): `OWWorldArchiveConformanceTests` reads all 79 zips with `OWWorldArchive.Read` and checks each
  verdict and each refusal's cause against the set's `verdicts.json`, which is pinned to the dist's manifest, every
  zip to its sha256. The set is vendored in a folder Unity does not import (`Tests/Editor/Fixtures/owworld~/`), so
  the package's own importer never opens a hostile file in it. `OW_OWWORLD_FIXTURES` runs another copy of the set.
- **The producer line** (folder spec §4.2, v0.3.14): a folder `OWFolderExport.ExportAsync` makes says which tool made
  it and from what, `"producer": {"tool": "com.onlyworlds.sdk", "version": "<this package's>", "input": "server"}`,
  after `source` and `exported_as`, where the Python package's `export_world` (0.16.0) writes its own. An export is a
  folder's birth, so the line is always the export's own, also when the server's world carries another folder's.
  `ExportFileAsync` carries the line keel's file holds verbatim, and writes none when it holds none: the file's maker
  made the folder. `OWWorldArchive.Pack` keeps it as written, and a reader takes any `input` word, one it does not
  know included. New public members: `OWFolderExport.ExportProducer`, `ProducerTool`, `ProducerVersion` (kept equal
  to `package.json`'s `version` by a test).

### Changed

- The schema pin moves to dist.40 (`v0.32.2-dist.40`; canonical `00.32.02` unchanged, and no decoded file moved:
  the schema, the walk, its rulings, `presentation.json` and the examples are byte for byte dist.35's). The dist
  gained the packet and review extension profiles, a folder lint rule, and the `.owworld` conformance set (folder
  spec §4.7; serial 40 adds its CRC case). The generated models changed only in their serial.
- An export declares folder format `0.3.14` (`OWFolderExport.FormatVersion`), as the Python package's 0.16.0 does.
  0.3.13 rules the `.owworld` archive (§4.7), which this SDK's reader follows on the whole conformance set; 0.3.14
  adds the producer line (above). A `format_version` a world already carries is still kept as it is.
- The wire check's snapshot of keel's API document is refreshed (2026-10-22): every route, query parameter, header,
  body key and error code the client uses is still one keel declares, and every key the join models read is one it
  serves.

### Fixed

- **An `.owworld` entry whose bytes fail its CRC-32 refuses the archive** (`OWWorldArchive.Read`, cause
  `not_openable`; folder spec §4.7's size bullet, the conformance set's `fail-OW-14-crc`). Mono's `ZipArchive` never
  compares the CRC it is given, so a flipped bit in an element's deflate stream was read as other text, an element
  with a broken id, without an error. The CRC is taken in the pass that copies the bytes and compared with the
  central directory's. In the same pass, an entry that inflates to fewer bytes than it declares, or whose deflate
  stream is broken, refuses the archive as `not_openable` (it was skipped like an unreadable file in a folder), and a
  `mimetype` marker that is a broken entry refuses as `not_openable`, not `marker`: the TypeScript reader's and the
  reference checker's causes. Every file in the archive is checked this way, not only the ones the read returns: a
  corrupt image under `media/`, a broken file under `records/` or beside the world refuses the archive too, as in the
  TypeScript reader. Those files are inflated through one buffer and never held, so the read's memory is unchanged.
- A folder read (`OWFolderReader.Read`, `ReadEntries`, and so an `.owworld` read and `LoadInto`) no longer takes a
  tool's litter for an element (folder spec §4): a dot-prefixed folder under `elements/` (`.atlas/`) is not read, and
  a dot-prefixed file in a type directory (an editor's swap file, a sync client's `._` twin) is skipped and listed in
  `Skipped`, even when it holds a valid body. Before, `elements/character/.tmp-a.json` was read as an element beside
  the real file with the same id. The Python package's rule and test vector, ported.

## [0.11.0] - 2026-10-22

World archives follow the folder spec's `.owworld` section (§4.7): `OWWorldArchive.Read` (and so `LoadInto` and the
importer) agrees with the shared conformance fixture set on every one of its 78 cases, as the TypeScript SDK 4.49.0
does. A refusal names its cause from the spec's list, a `mimetype` marker is read, the default budget is the spec's
floor (500,000 files, 2 GiB), entry names are strict, two names that one disk would merge are found by Unicode simple
case folding pinned at 15.1.0, a world's `api` block is stripped on read, and `Pack` writes in code point order. A
minor release because it adds public API (below). Also here: the archive budget, a records producer's own files kept
whole, and entries refused that would not land safely on every disk.

### Added

- **The `.owworld` marker** (folder spec §4.7, OW-6): `OWWorldArchive.MediaType` is the file's media type,
  `application/vnd.onlyworlds.world+zip`. `OWWorldArchive.Read` (and so `LoadInto` and the importer) accepts an
  archive whose root holds a `mimetype` entry with exactly those bytes, never requires one, and refuses one that
  holds anything else (another type, a trailing newline, a BOM).
- **An `.owworld` refusal names its cause**: `OWFolderFormatException.Reason` is set on every refusal from
  `OWWorldArchive.Read` (and so `LoadInto` and the importer) to one cause from folder spec §4.7's shared list,
  the constants of the new `OWWorldArchiveReason` (`not_openable`, `not_a_world`, `more_than_one`, `unsafe_path`,
  `too_big`, `too_many`, `duplicate`, `collision`, `link`, `method`, `name`, `marker`), the names the TypeScript
  reader and the conformance fixture set use. A folder's refusal leaves it null. The exception type is unchanged.

### Changed

- **An `.owworld` is read within a budget**: `OWWorldArchive.Read` and `LoadInto` (and so the importer) refuse an
  archive that holds more than 500,000 files or declares more than 2 GiB uncompressed, before inflating anything, and
  refuse one with an entry that inflates past the size it declares (a zip bomb's lie), so a hostile file cannot fill
  memory. The numbers are folder spec §4.7's floor (OW-15), the size every reader accepts, as
  `OWWorldArchive.DefaultMaxBytes` and `DefaultMaxEntries`; the new `OWWorldArchiveReadOptions` (`MaxBytes`,
  `MaxEntries`), passed to `Read` or `LoadInto`, lowers or raises them for one read. The TypeScript SDK's reader
  holds 1 GiB and 200,000 files today, below the floor. Its budget rule and test vectors are ported.
- **An `.owworld` entry name must be a plain relative path** (folder spec §4.7, OW-16, ruled strict):
  `OWWorldArchive.Read` (and so `LoadInto` and the importer) refuses an archive with an entry name that holds a
  backslash, or has an empty, `.` or `..` segment, whatever it would resolve to. Before, `w\x.json`,
  `w//x.json`, `w/./x.json` and `w/a/../x.json` were resolved and read; one name with two spellings is a file two
  readers can take for different entries. The TypeScript reader's rule.
- **A read strips an `.owworld`'s `api` block** (folder spec §4.7, OW-10): `OWWorldArchive.Read` (and so `LoadInto`
  and the importer) no longer returns it in `World`, so a world read from an archive is never `IsSyncable` and its
  `ServerWorldId` is its own id. The file is still read: refusing it would strand a person's own leaked copy. The
  TypeScript reader's behaviour. `Pack`'s `keepApiBlock: true` still keeps the block, and its doc now says what the
  spec does: such a file is a private copy, not a portable `.owworld`.

### Fixed

- `world.json`'s `id` must be a non-empty string, as the folder spec requires (§4.1): a folder read, an archive read
  and `OWWorldArchive.Pack` refuse an `id` that is a number, a boolean, a list or blank (`"  "`). Before, `7` was read
  as the id `"7"` and a blank id passed. The TypeScript reader refuses the same.
- `OWWorldArchive.Pack` keeps a producer's own `x.meta` beside its `x` in `records/`, byte for byte (§4.5 rule 6).
  It left out every `.meta` named after a file or folder beside it as Unity's; now only one that opens as Unity
  writes them (`fileFormatVersion:`, then a `guid:` line) is left out.
- `OWWorldArchive.Read` (and so `LoadInto` and the importer) refuses an `.owworld` whose entries would not land
  safely on every disk, anywhere in the archive, not only in the world's folder:
  - two entries of one name (before, only inside the world's folder);
  - two names that are one once case and Unicode normalization (NFC) are ignored, files or folders (`Ana.json`
    beside `ana.json`; `café` in NFC beside NFD; `Elements/` beside `elements/`): one file on Windows and macOS.
    The fold is the one folder spec §4.7 rules for every reader (OW-18): NFC, then Unicode simple case folding
    (CaseFolding.txt's C and S rows at Unicode 15.1.0, the version the spec pins, so every reader folds the same
    letters), from a table generated by `tools/gen_casefold.py` from the copy the conformance fixture set vendors,
    so it is the same on every runtime and never the runtime's culture data. So `ς` meets `σ`, `ſ` meets `s` and
    Cherokee's small letters meet its capitals, while `ß` stays apart from `ss` and the Turkic `İ` and `ı` from `i`;
    upper-then-lower casing, which Mono gets wrong on 484 code points at 15.1.0, is not used;
  - a path that is both a file and a folder (`w/media` beside `w/media/a.png`);
  - a symbolic link or special file, by the Unix mode in the entry's external attributes;
  - an encrypted entry, by its flag (ZipCrypto was refused only because its header made the size wrong), and an
    entry in a method other than stored or deflate (LZMA, deflate64, bzip2): before, an element the runtime could
    not inflate was skipped and the read went on, and deflate64 was read where the runtime could;
  - a Windows device name as a name's stem, with or without an extension (`CON.json`, `nul.txt`, `COM1`-`COM9`,
    `LPT1`-`LPT9`), a name ending in a dot or a space, the characters `<>:"|?*` or a control character;
  - a non-ASCII name without the zip's UTF-8 flag, whose spelling is a guess, and a name with the flag whose bytes
    are not UTF-8 (the runtime read them as U+FFFD, another name than the one written);
  - a stored entry whose stored size differs from the size it declares: holding more is the zip bomb's lie, refused
    from the directory alone, so in `media/` too, which is never read.

  And a second `world.json` inside the world (`w/inner/world.json`) is refused as a second world; one under
  `records/` stays a producer's own data. The TypeScript reader also refuses a file-and-folder path and a nested
  `world.json`; it has none of the other checks yet. Each refusal names the entry and why.
- `OWWorldArchive.Pack` writes entries in the order of their names' UTF-8 bytes (code point order), as folder spec
  §4.7 rules (OW-13). It sorted UTF-16 code units, which put a name past U+FFFF (an emoji) before one from U+E000
  to U+FFFF (a fullwidth letter), so two writers given one world wrote different bytes.

## [0.10.0] - 2026-10-21

Known-of elements (folder format v0.3.10, §4.4): onlyworlds.com hands a guest or player key some elements as stubs
(`known_of: true`), an element its Character only knows of. An export now writes a stub as it is, a reader can tell a
stub from a whole element, and the client refuses to write one back. An export declares folder format 0.3.12, and a
typed calendar era refuses a date it does not hold. A minor release because it adds public API (below).

### Added

- **A stub is written as it is**: `OWFolderExport.ExportAsync` and `ExportFileAsync` write a stub with the keys it
  keeps (`id`, `type`, `name`, `description`, `supertype`, `subtype`, `image_url`, `created_at`, `updated_at`,
  `change_seq`, `OWFolderExport.KnownOfKeeps`), every other field it was sent with a value (a Character's public
  `physicality` or `height`), and `known_of: true` last. The unset fields the server sends (`""`, `null`, `[]`) are
  left out: on disk they would read as a whole element with nothing filled in. `0` and `false` are values and are
  kept. A whole element is written as served, and an element served as a stub and then whole (or the other way) is
  written as it came last. The rule is `OWFolderExport.KnownOfForDisk(body)`, a port of the Python package's
  `known_of_for_disk`, checked against its bytes.
- **A reader can say "stub"**: `OWPayload.IsKnownOf(body)` (true only for `known_of: true`), `OWElement.IsKnownOf`
  on every typed model, `OWFolderElement.KnownOf`, `OWFolderReadResult.KnownOf` (the ids of the stubs a folder holds,
  sorted) and `OWWorldCache.IsKnownOf(id)`. A stub's absent or empty fields are unknown, not empty: a typed model of
  one reads `""`, `[]` or null for them exactly as a whole element with nothing filled in would, so check the flag.
  `IsKnownOf` is read from the model's extension fields, never a modelled bool, so a whole element never sends
  `known_of: false`.
- `OWApiError.IsKnownOfNotWritable` (422 `known_of_not_writable`), matching the npm SDK's helper.

### Changed

- **A stub is never written back**: `OWClient.CreateAsync`, `PatchAsync` and each item of `BulkAsync` throw an
  `ArgumentException` for a body (typed or raw) marked `known_of: true` before anything is sent; the bulk message
  names the item (`bulk: items[1]: ...`). Its empty fields are not the element's values, and writing it would blank
  them. `OWEdit.Begin` refuses a stub the same way.
- `known_of` joins `OWPayload.ReadOnlyFields` (six fields now, as the npm SDK 4.42.3's list), so a body carrying
  `known_of: false` has it stripped rather than refused by the server.
- An export declares folder format `0.3.12` (`OWFolderExport.FormatVersion`), as the Python package's 0.10.4 does.
  0.3.11 (an element's id replaced) and 0.3.12 (the `records/RECORDS.json` manifest) need nothing more here: the SDK
  never replaces an id, and it carries `records/` byte for byte. Folders stamped `0.3.9` stay valid.

### Fixed

- `OWCalendar.ParseDate` refuses a date its typed era does not hold ("not a date in Before Gate") instead of reading
  the number as an absolute year that lands in another era ("10 Thaw, 1 BG" read as 10 Thaw, 2 AG). The absolute
  reading stays for a step in no era, where `FormatStep` prints the absolute year. Parity with the TypeScript SDK
  4.42.4, its test vector ported.

## [0.9.0] - 2026-10-20

Party links: one join link seats a table of players, each picking a Character from the link's list (or typing a name
at a table that lists none), walked live on onlyworlds.com through a game's door; the wire check now reads request
and response bodies and error codes; the schema pin moves to dist.35. A minor release because it adds public API
(below).

### Added
- Party links (one join link for a table of up to 50 players): `OWJoinPreview` reads `MaxUses`, `UsesLeft`,
  `NameRequired` and `Characters` (`OWJoinPick`: id, name, image url, taken), and `IsTable` tells a party link from a
  link for one, which sends none of them.
- `OWJoin.RedeemAsync` takes `character`, the player's pick from the preview's list. It is the last parameter, so
  existing positional calls keep working.
- `OWApiError.IsCharacterTaken`, `IsCharacterInvalid` and `IsWorldFull`, matching the npm SDK's helpers.

### Changed
- The schema pin moves to dist.35 (`v0.32.2-dist.35`; canonical `00.32.02` unchanged). The portal's example download,
  vendored for the envelope tests, now carries `world.source` and `world.exported_as` as keel writes them, and the
  reader and the file export keep both. The generated models changed only in their serial.
- The wire check also compares request body keys, response keys and error codes with keel's OpenAPI document
  (`tools/refresh_wire.py`; the fixture refreshed from production). The SDK's join keys, the preview's and a join's
  answer keys, and every code an `OWApiError` helper names are checked against what keel declares.

## [0.8.0] - 2026-10-20

A world folder zipped as one `.owworld` file imports into Unity as a read-only world cache, measured in the Editor, a
desktop player, an Android IL2CPP player and a WebGL player; the calendar reader follows the new `atlas_calendar`
profile and its conformance fixture; the schema pin moves to dist.33. A minor release because it adds public API
(below).

### Added

- **World archives, `.owworld`** (a spec world zip, renamed: one world, as one top-level folder or with `world.json`
  at the root). Drop one into `Assets/` and it imports as a read-only `OWWorldCache`; a zip with no world or two is an
  import error, never a guess. The cache is keyed by the world's id and the archive asset's GUID
  (`OWWorldArchive.KeyFor(worldId, guid)`), so the asset carries no machine's path and keeps its key through a move.
  The archive is read in memory, never extracted, and an entry name that is absolute or climbs out of the world
  refuses the archive. `Assets/OnlyWorlds/Pack World Folder...` packs a folder from anywhere
  on disk into the project and imports it; `OWWorldArchive.Pack(folder, archive)` is the same step from code. Pack
  writes only the archive, never into the folder; packs `world.json`, `elements/`, `spatial/` and `media/`, leaving out
  dot-folders, dot-files and Unity `.meta` files, and `records/` whole and byte for byte (folder spec §4.5: a producer's
  files are never dropped; the importer reads none of them); drops `world.json`'s `api` block (it holds a key) unless asked to
  keep it; and is deterministic (ordinal entry order, a fixed timestamp). `OWWorldArchive.Read(archive)` gives a folder
  read's result. Media travels in the archive but is not imported yet.
- `OWFolderReader.ReadEntries(entries, includeLegacySpatial?, source?)` reads a world held in memory, as
  (path inside the world, text) pairs, by the folder read's own rules and code; `Read(folder)` is unchanged.
- `OWFolderLoader.LoadInto(cache, read, key, readOnly?)` fills a cache from a read already done, so it is not paid
  twice. `LoadInto(cache, path)` now calls it and behaves as before.
- Measured on Tuvsh Ul (3,829 elements): an imported archive loads about 5-6x faster than the folder reader from
  cold in a release desktop player, and the asset and a runtime `OWWorldArchive.LoadInto` both work in an Android
  IL2CPP player and a WebGL player (Minimal stripping; higher stripping untested).

### Changed

- `OWJoin.ParseLink` names the link shape with the preview on, `<site>/join/<world_id>#<code>`, and a
  test holds it. Its behaviour is unchanged: it always read the code after the last `#`.
- The schema pin moves from dist.24 to `v0.32.2-dist.33` (canonical `00.32.02`): two descriptions in the generated
  models (an Event's `characters` are those who know of it; a Narrative's dates are when it is told), and
  `ow-presentation.json` gains each type's `public` list (the fields shown on a known-of element). The walk and the
  rulings are unchanged.

### Fixed

- **The calendar reader follows the `atlas_calendar` profile** (schema-dist `profiles/calendar.md`, dist.33) and the
  TypeScript kernel 4.42.2, checked by the profile's conformance fixture, now vendored (`OWCalendarFixtureTests`: 52
  cases, 113 steps). A down era counts its years from the one holding the step before its pivot, so a mid-year pivot
  has no year 0, and `ParseDate` is its inverse again; at equal starts an up era wins over a down one, then the later
  in the list; an `eras` or `intercalary` that is present but not a list (`false`, `0`, `""`) is not a calendar; a
  calendar written as a JSON string is read only when it is strict JSON.

## [0.7.0] - 2026-10-20

Join a world by link, read the one-file export and write it as a folder, and an export's `world.json` says where it
came from and which slice it is (folder format v0.3.9). A minor release because it adds public API (below).

### Added

- **Joining a world by link**: `OWJoin.ParseLink(text)` finds the `ow_j_` code in a pasted link or
  a bare code; `OWJoin.PreviewAsync(code, transport)` (POST `/join/preview`) says who invites, to which world, for
  which reader, without spending the code; `OWJoin.RedeemAsync(code, transport, name?, agentName?)` (POST `/join`)
  spends it. A player's code answers with a read key (`ow_r_`, no PIN) and the Character it reads as; an agent's with
  a seat's write key and secret. Both send no credential, so they sit beside `OWClient`, which cannot be built
  without a key; npm's `previewJoin` and `redeemJoin` are the same wire. Every bad code is keel's one 404
  `not_found` (`OWApiError.IsNotFound`). The wire check records both calls (12 now).
- **The one-file world export** (`format: onlyworlds-world-export`, spec §8c), the file an owner downloads from a
  world's page: `OWEnvelopeReader.Read(path)` / `Parse(json)` give a folder read's result (`OWEnvelopeReadResult`,
  with the file's `Format`, `SchemaVersion` and `ExportedAt`), and `OWEnvelopeLoader.LoadInto(cache, path)` fills a
  read-only cache. The reader keys on `format` alone; `schema_version` (the standard's version the elements follow)
  is kept as information, never checked. An element with no id is skipped and reported, as in a folder. The test
  fixture is keel's own emitter output, published in schema-dist (`example/world-export.json`, serial 25) and vendored
  byte for byte; a test holds its hash to the dist's MANIFEST.
- **The one-file export as a world folder**: `OWFolderExport.ExportFileAsync(path, folder, options?, progress?, ct?)`
  writes the downloaded file as the same folder `ExportAsync` writes from the API (bodies as the file holds them, every
  key of its world carried into `world.json`, each Map's image fetched from its `image_url`), born whole or not at all.
  What a folder cannot keep whole is refused, not skipped: an element with no id, a type that is not the standard's,
  one id under two types.
- **The provenance lines** (folder format v0.3.9, §4.2): an API export's `world.json` now carries `source`
  (`{server, world, at}`: the API's origin, the world's id, when the export began, as `toISOString` writes it) and,
  when `GET /me` says which slice the key reads, `exported_as` (`{kind, role, character}`), after the wire's keys, as
  the Python package's `export_world` writes them (0.7.0). `OWFolderExport.ExportedAs(me, characterName)` is the
  spec owner's table in one place; a refused `/me`, or a guest whose Character cannot be read, writes none. New:
  `OWClient.GetMeAsync` (GET `/me/`, in the wire check: 13 calls), `OWFolderExportOptions.Clock`.

### Changed

- An export declares folder format `0.3.9` (`OWFolderExport.FormatVersion`), as the package's 0.7.0 does.

## [0.6.0] - 2026-10-17

A world folder that Atlas wrote now opens whole: its pins' and markers' links, and the older `spatial/` layout.
A minor release because it adds public API (below).

### Fixed

- **A world folder's pins and markers keep their links when Atlas spelled them `map_id` and `zone_id`.** The spec
  says a reader accepts both spellings, and Atlas writes the `_id` forms. `OWFolderLoader.LoadInto` gave the cache the
  body as written, so a pin from an Atlas folder had no `Map` and a marker no `Map` or `Zone`. The cache now gets
  `OWFolderReader.WithSchemaLinkNames(body)`: the schema's name, in the old one's place, when the schema's name is not
  already there. The read result's bodies and the files on disk are unchanged.
- **One id, one file (folder spec v0.3.8 §4).** Where an older Atlas folder holds one id in both `elements/` and
  `spatial/`, `OWFolderReader.Read` serves `elements/` and logs the `spatial/` copy in `Skipped` (it used to be loaded
  last, so the older copy won in the cache). `OWFolderWriter.WriteElement` writes a map, pin, zone or marker that
  lives under `spatial/<type>/` there, in its own file, so an edit never leaves a second copy; a new element goes to
  `elements/`. `OWFolderExport` stamps `format_version` `"0.3.8"`, as the Python package does since its 0.5.0.

### Added

- `OWFolderReader.WithSchemaLinkNames(body)`: a body's links under the schema's names (`map_id` as `map`, `zone_id`
  as `zone`), a copy when anything differs; what the cache is given.
- `OWFolderReadResult.TimeCurrent`: `time_current`, else the wire's `time_range_current` (both accepted, as the
  Python package reads them). `OWFolderReadResult.ServerWorldId`: a linked folder's `api.world_id`, else its `id`.
  `WorldId` stays the folder's own id, which keys the cache.
- The reader's notes name the folder spec it follows: v0.3.8's reading rules (they said v0.3.5).

## [0.5.0] - 2026-10-16

### Added

- **World calendars**: `OWCalendar` reads a world's calendar (the `atlas_calendar` field Atlas writes on a calendar
  Construct) and formats, breaks down and parses dates on the world's integer time line: eras, months, weeks, leap and
  intercalary days. It is a port of the npm SDK's calendar kernel (`@onlyworlds/sdk` 4.23.0), checked against the same
  test vectors, so a date reads the same in Unity as in Atlas and Lantern. `OWCalendarLens.WorldCalendars` and
  `ResolveLens` find the calendars a world holds. A missing or malformed calendar reads as null, never an error.
- **The door of every write** (the npm SDK's 4.26.0 has the same). `Agent = true` on
  `OWClientConfig` sends `X-OW-Agent` on every element write (create, patch, delete, link edit, bulk), never on a read,
  and the server records those writes as agent-made. It is off by default and belongs only in a client an agent
  drives.
- Every element reads the server-managed `ChangedBy` (the membership whose write last changed it) and `ChangedVia` (that
  write's door: `seat`, `mcp`, `declared`, `api`, `v1`, `sync` or `server`). A `/changes` delete reads `DeletedBy` and
  `DeletedVia`. `OWWriteDoor.IsAgent(door)` is true for `seat`, `mcp` and `declared`.
- **`OWApiError.RetryAfter`**: the seconds to wait from the response's `Retry-After` header (a delay, or an HTTP date
  turned into one), or null. The server sends it on 503 `server_busy`, 429 and 409 `idempotency_in_flight`. It is read
  as the npm SDK reads it, and the client still never retries on its own.
- **Export an account world to a world folder**: `OWFolderExport.ExportAsync(client, folder)` reads the world and all 22
  element types (GETs only) and writes the folder the onlyworlds Python package's `export_world` writes, a port of its
  rules: element files byte for byte, the collision rule's id-ascending names, `time_current` on disk,
  `format_version` `"0.3.7"`. On Moppetopia's 310 elements it matched the package's output on the same wire bodies
  with no file different. Each Map's image is kept as Atlas keeps local media (`media/<map id>/base-image/`, as served,
  with its `.meta.json` sidecar); an image that will not fetch is a line in the report, never a failure. The folder
  is built beside its destination and moved into place, so a cancel or an error leaves no half-written world, and it
  must not exist or be empty. `OWFolderExport.WorldForDisk` is the `world.json` step on its own. The key and PIN go
  into no file and no message. On Windows a folder too deep for the files a world needs is refused before the first
  write: Unity's Mono does not take long paths.

### Changed

- **Schema pin moved to `v0.32.0-dist.24`** (from `dist.20`): canonical unchanged. The element `id` is described as a
  UUID, new ids minted as v7 and earlier v4 ids still valid. The generated models changed only in their stamps.
- **New ids are UUIDv7**, as the standard now says and as the server, the npm SDK (4.2.0 on) and the Python package
  mint them: `CreateAsync` and `BulkAsync` mint one with `OWId.NewId()` when an element has no id and no key is
  given, where they used a v4 `Guid`. Ids this client mints a millisecond or more apart sort by creation; a world still
  holds v4 ids, which stay valid, so order elements by `created_at`, never by id. A caller-supplied id is still sent as
  given.
- **Faster folder reads**: `OWFolderReader.Read` (and so `OWFolderLoader.LoadInto`) reads a world's files on up to 8
  threads, then parses them one at a time in the same order as before. On a 20,570-element world it took about 2.0 s
  instead of 3.1 s, with the same elements, order, types and skipped files. Parsing stays on one thread on purpose: under
  Unity's Mono GC a parallel parse measured slower. WebGL players read one file at a time.

### Fixed

- **The folder writer escapes strings as `JSON.stringify` does.** `OWFolderWriter.Serialize` wrote U+2028, U+2029 and
  U+0085 as escapes, in values and in keys, where the reference implementation and the Python package write them
  raw, so a name holding one was a byte difference in every folder. It now matches the package's bytes on a body
  holding them, the short escapes, the other controls and a surrogate pair. A lone surrogate is written as its escape.
- **`OWFolderWriter.Write` settles a collision id-ascending**, as the spec's writer rule requires: a batch is written
  lowest id first, so of two elements whose short filenames match (compared case-insensitively, on every filesystem)
  the lower id keeps the short form whatever order they came in. Into an empty folder it now names files exactly as
  the Python package does. Every body of a batch is checked before the first is written, and a refused batch writes
  nothing. `WriteElement` still never renames an element already in the folder.
- **`ChangesAsync` pages the feed.** It sent its cursor as `cursor=`, and the changes feed takes `since`, refusing any
  other parameter with a 422. So `OWSync.IncrementalAsync` failed whenever a world had changed since its baseline. It
  now sends `since`.
- **A wire check against the API's own document.** `OWWireContractTests` records every request `OWClient` can make and
  checks each against a snapshot of the server's published OpenAPI document: a path it serves, a method it takes
  there, and only query parameters and headers it declares. It catches both bugs above, which had passed their own
  tests since 0.1.0. `tools/refresh_wire.py` refreshes the snapshot (`--check` says whether the server's document has
  moved).
- **`EditLinksAsync` reaches the server.** Since 0.1.0 it posted to `/{type}/{id}/editLinks/`, a route the API never
  served, so every call failed with 404. It now posts `add` and `remove` to `/{type}/{id}/links/{field}`. Its test had
  asserted the wrong URL; it now asserts the server's.
- **The folder writer's round-trip tests run in any host**: they find their fixture through the package's own resolved
  path, so a project that lists the SDK in `testables` and references it by `file:` from outside its own folder runs
  all three instead of skipping them.
- **`CreateAsync` sends `Idempotency-Key` only when you pass one**, as the npm SDK does. Since 0.1.0 it sent the
  element's id as the key on every create. The server keeps a keyed create's first answer for 24 hours and answers an
  identical repeat with it, writing nothing, so re-creating a deleted element under its old id (an undo) got the old
  201 back and the element stayed deleted. A retry without a key is safe when the element carries its own id: it
  answers 409 `id_conflict`, and the element is there. An element without one gets a fresh id on every call, so an
  unkeyed retry of it creates a second element, as in the npm SDK and the Python package; a caller who retries passes
  `idempotencyKey`, and the stored answer is replayed.
- **A keyed retry replays.** With an `idempotencyKey` and no id, `CreateAsync` and `BulkAsync` minted a fresh id on
  every call, so a retry sent a different body and the server answered 409 `idempotency_error` instead of its stored
  answer. The id is now derived from the key and the element's position (`OWId.Keyed`, a UUIDv5 in the Python
  package's namespace), so a retry sends the same body. The Python package and the npm SDK (4.27.1) derive the same
  id, so a key mints one id in all three clients. Without a key, ids are minted as before.
- **`OWSync.IncrementalAsync` resumes from the server's own cursor**, kept as is in the cache's new `CursorToken`,
  where it built one from the last `change_seq`. The server answers a guest key's bare number with 409
  `resync_required`, so a guest key's incremental sync failed on its first real change. A cache synced by an earlier
  version has no token and resumes from its `change_seq`, as before. A 409 `resync_required` now rebuilds the cache
  from the start, with a `RebaselineReason` saying why: a guest is never sent deletes, so only a rebuild drops what it
  can no longer see.
- **The sync reads the feed's `epoch`** (`OWChangesPage.Epoch`, kept as `OWWorldCache.Epoch`). A guest's view can
  change with the head unmoved, so a cache at the head is current only when the epoch is unchanged too, and
  `HasChangesAsync` says so.
- **Each upsert is applied from the element it carries** (`OWChange.Element`), where the sync fetched every changed
  element again: one request per page instead of one per change. If the feed reports more pages but gives no cursor,
  the cache keeps its `change_seq` and the last cursor the server gave, where it recorded the highest `change_seq` it
  had read; a bulk import gives many changes one `change_seq`, so that number could claim changes never read. An
  empty world's cache no longer rebuilds on every sync.
- **`ChangesAsync` sends `limit`**: the client's `PageSize`, at most 1000, above which the feed answers 422. The
  server's default page was 500; the npm SDK asks for 100.
- **`OWApiError.IsRetryable` reads the error code**, where it was any 429 or 5xx. A 409 `idempotency_in_flight` (the
  same key still running: send it again and it replays the first answer) now reads as retryable. A 429
  `quota_exceeded` (a daily allowance, used up until midnight UTC) and a 503 `ask_unavailable` or `media_unavailable`
  (a feature switched off) no longer do.
- **`OWApiError.IsAuthError` reads the error code**, as the npm SDK does: `invalid_credentials`, `key_revoked` (and
  the reserved `world_gone`), where it was any 401 or 403. A 403 such as `not_author` or `owner_only` comes with a
  valid key, and the World Browser no longer tells you to check the key and PIN for one: it says the element is
  someone else's, that only the owner can do this, or that the key's scope does not allow it. `IsNotFound` is a 404
  with the code `not_found`, so a proxy's 404 is not mistaken for a missing element. New: `IsNotAuthor`,
  `IsOwnerOnly`, and `IsResyncRequired`.
- **`OWKey.CanWrite(OWKeyKind.Account)` is false**, as the npm SDK's `kindCanWrite` says: an account key is for the
  server's `/account` routes, where it mints world keys, and writes no world itself.
- **`OWBulkSlot.Succeeded` documents the rolled-back batch**: after an `atomic: true` request with `Errors` true,
  nothing was written, yet the slots that would have succeeded still say 201 with the ids they would have had. Do not
  record those ids as created.

## [0.4.0] - 2026-10-11

### Added

- **List filters**: `OWListParams.Name`, `NameContains`, `Supertype` and `Subtype` send the API's `name`,
  `name__icontains`, `supertype` and `subtype` filters. `ListAllAsync` now carries every filter onto every page.

### Fixed

- **The World Browser no longer demands a PIN to connect.** Prefixed keys read without one, and a legacy key needs one
  only for writes or a private world, so the demo keys that worked in code were locked out of the browser. The
  settings window now says when a PIN is needed for each kind of key.
- **The editor's key, PIN and base URL are kept per project.** They lived in one machine-wide EditorPrefs entry,
  so every project on the machine shared one key, and a key rotated for one world went stale in all the others.
  They are now scoped by the project's `PlayerSettings.productGUID` (clones and worktrees of one project share
  them), still in EditorPrefs, still never in the project. A project with no key of its own offers the
  machine-wide key an earlier version saved ("Use it here" in the settings window); it is never read silently.
- **The World Browser loads the whole world on connect**, in the background, so every type's count and every
  link's name show before a type is clicked; before, a link read as a raw id and a count stayed blank until its
  type was opened. A type clicked during the load still opens at once. Unnamed markers read as their zone and
  order ("<zone> · 3") instead of "(unnamed)", and type names are capitalised.
- **The World Browser shows a folder world or a cache with no key.** A key is needed to reach the API, not to
  read what is already on disk; with none set, the browser showed only the setup prompt, even over an open
  folder world, which needs no account at all.

### Changed

- **Schema pin moved to `v0.32.0-dist.20`** (from `dist.15`, by way of `dist.18` and `dist.19`): canonical
  `00.32.00`. The World gains `length_unit`, `mass_unit` and `distance_unit` (the world units) and `created_at`,
  `updated_at` and `public_read`, and loses `api_key`, `user` and `version` from its definition; `GetWorldAsync`
  returns the World as a `JObject`, so all of it arrives with no code change (`world["length_unit"]`). The element models changed only in
  their doc comments: the unit fields now name the World field they are measured in. In `presentation.json`,
  Zone's icon is now `pentagon` and Marker's `polyline`, and the World Browser draws both.
- **The World Browser reads like an editor list**: the types in alphabetical order, each with its icon in its
  family's colour and its count; selectable rows with a hover state in place of button columns; the element's
  name, type, supertype and subtype as a header; and a link field shows the linked element's name, which opens
  it. A link resolves to any element the window has loaded, which, with the world loaded on connect, is every
  element; an id outside the world stays an id. The family legend is gone: the colours stay, the grouping is not shown. The 22 icons are Google's Material
  Symbols (Apache 2.0, licence in `Editor/Icons/`), rendered by `tools/render_type_icons.py` from the names in
  `ow-presentation.json`.
- **The READMEs open with a first run that needs no account**: the demo key `0000000001` reads Moppetopia. Agent seats
  lead for writes. The account token is no longer offered to the client.

## [0.3.0] - 2026-09-29

The 22 models generated from the pinned schema, a world-folder writer that matches the reference
implementation byte for byte, and the write path brought in line with two wire rulings. Verified
against a 207-test EditMode suite and every file of a 12,307-file real world.

### Added

- **All 22 element models, generated.** `codegen/generate_models.py` emits one model per element
  type plus the `OWElementTypes` registry from the vendored, hash-checked schema distribution, and
  the three hand-written proving models (Character, Pin, Marker) are gone. The generator imports the
  distribution's own walk rather than re-reading the YAML, refuses to emit on a schema construct it
  does not recognise, and `codegen/check_drift.py` fails when a committed generated file differs
  from a fresh generation. `OWMarkerOrdering` stays hand-written, outside the generated tree.
- **`OWElementTypes.StringFieldNames`, `BaseStringFieldNames`, `IsStringField`** — which keys are
  scalar strings, per type, generated beside `FieldNames`. The write path uses them (below); a
  caller building JSON by hand can too.
- **`OWElement.CreatedBy`** — keel's `created_by` (the membership that created the element on a
  shared world, or null), now on every v2 body and in every exported folder. Read-only, like
  `CreatedAt`; it is server-managed and not part of the standard.
- **`OWFolderWriter`** — write a world folder back to disk in the bytes the format specifies
  (spec v0.3.6), the companion to `OWFolderReader`. `WriteElement`, `Write`, `DeleteElement` and
  `WriteWorld`, plus the filename derivation (`ElementFilename`, `Slugify`, `IdTail`) as public API,
  because a caller that needs to know where an element will land should not re-derive the rule.
  The serialization is pinned rather than defaulted at five points — LF, UTF-8 with no BOM,
  two-space indent with one trailing newline, keys in the order they arrived, and numbers spelled as
  `JSON.stringify` spells them (below). Verified against all 12,307 files of a real world: the writer
  independently derives the filename each element file already has, and every file round-trips
  byte-identical except the one change the numbers ruling makes.
- **`OWFolderWriter.Parse` / `ReadJsonFile`** — parse JSON without letting the parser rewrite the
  values. Use these, not `JObject.Parse`, for anything destined to be written back.
- **`tools/gate.py`** — the pre-push gate: runs the EditMode suite headless through the Unity CLI and
  refuses a green that ran zero tests, or fewer than `--expect`. The CLI exits 0 with
  `result="Passed"` when a filter matches nothing, so the exit code alone is not a verdict.

### Changed

- **A null scalar string is written as `""`** (the schema distribution's ruling
  `string-empty-is-unset`). For a string, `""` IS the wire's unset: keel stores strings non-null,
  so there is no third state, and a client must not send a distinction the wire cannot carry.
  `CreateAsync`, `PatchAsync` and `BulkAsync` now send `""` wherever a scalar string holds `null`.
  Only keys the schema declares as scalar strings are touched: a single link keeps `null` (its unset;
  `""` is not an id), an integer keeps its three states, an `x_*` value is never reinterpreted, and an
  absent key stays absent (on a PATCH, absent means "leave it alone"). `OWEdit` no longer reports a
  scalar string moving between `null` and `""` as a change, so it cannot send a PATCH that rewrites a
  value onto itself.
- **Scalar string fields start at `""`, not `null`**, on every model. A fresh model now says what
  the wire says, and what Unity's serializer already turned a null string into after a domain
  reload, so the two no longer disagree. Behaviour change: a caller testing `model.Description ==
  null` on a fresh or partially-read model now sees `""`; test with `string.IsNullOrEmpty`.
- **`OWFolderWriter` spells numbers as `JSON.stringify` does** (folder format spec §5, ruled
  2026-09-28). An integral float is `1`, not `1.0`; `1e20` is `100000000000000000000` and `1e21`
  is `1e+21`; `-0` is `0`; and every other number takes the shortest digits that read back as the
  same double, found in exact integer arithmetic because Unity's Mono misrounds both formatting and
  parsing at extreme exponents (checked against 45,024 values, 0 differences). Integer literals,
  strings and timestamps are written exactly as read. A folder written before this takes one diff:
  on the Sikelia world, 196 of 12,307 files, each a single `1.0` becoming `1`.
- **`OWFolderWriter` refuses NaN and infinity** with `OWFolderFormatException`. JSON has no form for
  them; Newtonsoft wrote a quoted `"NaN"` and `JSON.stringify` writes `null`, and both change the
  value.
- **Schema pin moved to `v0.30.1-dist.15`** (from `dist.11`). Two presentation icon slugs changed
  (institution, marker); the schema changed in descriptions only, so the regenerated models differ in
  doc comments.

### Fixed

- **`JObject.Parse` silently rewrote every timestamp on the write path.** Newtonsoft defaults
  `DateParseHandling` to `DateTime`, so a plain parse does not return the string in the file: it
  recognises an ISO-8601 timestamp, converts it to the machine's **local timezone**, and
  re-serializes it there. Measured on the real world, `"2026-09-04T20:36:14.605251+00:00"` came back
  as `"2026-09-04T22:36:14.605251+02:00"` in every file that had a timestamp — the same instant,
  still-valid JSON, and a whole-repository diff whose content depends on which machine ran the
  write. Every value assertion passes while it happens, which is what made it worth finding in
  bytes.
- **The same trap closed everywhere the SDK parses JSON it may hand back.** `OWJson.ParseObject`
  is the one verbatim parse (`DateParseHandling.None`, `FloatParseHandling.Double`);
  `OWFolderWriter.Parse` delegates to it, and `OWFolderReader`, `OWEdit`'s snapshot and
  `OWClient`'s response envelope now use it. A folder read with the reader and written with the
  writer is byte-identical on any machine, in any timezone. Behaviour change for readers of
  `OWFolderElement.Body`: timestamp values are now `JTokenType.String`, never `Date`. Values
  are unchanged; only their token type is, and only for callers that inspected it.

## [0.2.0] - 2026-07-29

Reading worlds from disk, writing them back safely, and a guard on the vendored schema. Verified
against a 142-test EditMode suite and, for the first time, a real stripped IL2CPP build.

### Added

- **`OWFolderReader` / `OWFolderLoader`** — read an OnlyWorlds world folder from disk (spec v0.3.5)
  and load it into a cache keyed `(Folder, worldId, folderPath)`. **Reading is not editing**: no
  directories, dot-folders or marker files are created, and no file is ever rewritten — including to
  normalise a key spelling. Files that cannot be used are reported, never deleted; one malformed
  file never costs you the rest of the world. Verified against a second implementation's
  conformance fixture.
- **`OWBrowserWindow` → Open Folder…** — the reader, reachable.
- **`OWEdit`** — typed edits that PATCH only what changed. Diffs a baseline snapshot, so it needs
  nothing from the model and works for generated types that do not exist yet. Sends nothing when
  nothing changed, because a no-op PATCH still bumps `updated_at` and shows up as a phantom edit in
  everyone else's change feed.
- **`OWClient.BulkAsync`** with `OWBulkResult` — bulk writes whose partial failures are hard to
  ignore. **A bulk request returns HTTP 200 even when individual slots failed**, so the per-slot
  status is the only place the truth lives.
- **`OWSchemaPin` + drift guard** — the vendored presentation sidecar is hash-checked against the
  pinned distribution on every test run. The pin is `(tag, manifest hash)`, never the tag alone: a
  tag is mutable, and moving one regenerates a self-consistent manifest that cannot detect its own
  tag having moved.

### Fixed

- **Extension fields survived JSON but not Unity's own serializer.** `OWElement` did not implement
  `ISerializationCallbackReceiver`, so the methods carrying the bag across a Unity serialization
  pass were never called. An element held in a `MonoBehaviour` or `ScriptableObject` field lost
  every `x_*` field.
- **Every field was serialized twice** — `name` *and* `Name`. Newtonsoft defaults to OptOut, so
  public properties went to the wire beside their attributed fields. The server ignores the
  PascalCase copies, which is why it survived a day of green tests.
- **Incremental sync could advance its cursor past changes it never applied**, if the changes feed
  reported more pages but gave no cursor to reach them — silently losing them forever.
- **The rewind diagnostic reported the wrong cursor**, rendering "Cursor 100 was ahead of server
  head 100". The value it existed to report was overwritten before the message was built.
- **`OWMainThread.Run` queued work into silence** when no pump existed: the task never completed and
  never faulted, hanging the caller with an empty console. It throws now, and says what to do.
- **`OWWorldCache.Upsert` left an element in its old type bucket** when its type changed — reachable
  by the folder reader on the first file whose body contradicts its directory.
- `HasChangesAsync`'s two-directional truth is documented rather than surprising.

### Validated

- **The nullable converter survives IL2CPP stripping.** Against a real stripped Android build: five
  closed `SerializableNullable<T>` instantiations, three closed converter instantiations, the
  factory reflectable in `global-metadata.dat`, and `ReadJson`/`WriteJson` as executable methods.
  Runtime behaviour on device is still unproven — the probe's verdict only prints on hardware.

## [0.1.0] - 2026-07-28

First cut. Everything below is verified against the live v2 API and an 85-test EditMode suite.

### Added

**Core**
- `SerializableNullable<T>` — a Unity-serializable nullable keeping unset, deliberate-zero and
  absent distinct. Implicit conversion *from* `T` only; reading requires acknowledging the maybe.
- Custom PropertyDrawer rendering unset as `--`, never `0`. Works for any `T : struct`.
- `OWJson` — one serializer configuration. `NullValueHandling` and `DefaultValueHandling` both
  pinned to `Include`; unset writes as explicit `null`, never omission, never `0`.
- Converter refuses silent coercion — `2.7` does not become `3`, `"0"` does not become `0`.

**Bridge**
- `OWClient` over an `IOWTransport` seam, with `UnityWebRequestTransport` as the default.
- Auth shape from the key prefix: `ow_a_` uses Bearer, others use `API-Key`/`API-Pin`. Read keys
  (`ow_r_`) send no PIN.
- Five server-owned fields stripped from every write. Blacklist, never a whitelist — a whitelist
  would silently destroy other tools' `x_*` state.
- Client-minted UUIDs plus `Idempotency-Key`, so a retry cannot duplicate.
- `EditLinksAsync` for atomic relationship edits.
- Cursor pagination driven by `has_more` with a guard against a cursor-less "more" response.
- Typed `OWApiError` carrying `status`/`code`/`param`/`docUrl`, distinct from `OWTransportError`.
  Survives a non-JSON gateway body.
- `OWMainThread` — marshals requests onto Unity's main thread, so a paged call issued after an
  `await` still lands correctly.

**Cache**
- `OWWorldCache`, a ScriptableObject world keyed by `(source, worldId)` — never world id alone.
- Elements stored as raw JSON: extension fields survive by construction, and the cache stays valid
  across a model regeneration.
- id→index dictionary, so link resolution is a lookup rather than a scan.
- `OWSync` — baseline (walks all 22 types) and incremental (`/changes`) cache population. The tip is
  read *before* the walk, or changes landing mid-walk sit below the cursor forever. A cursor found
  ahead of the server's head means a restore-from-backup, so the cache re-baselines rather than
  trusting it. Frozen snapshots (`writable: false`) are refused before any network call.
- `OWCacheAsset` — cache assets on disk, named from `(source, worldId)`.

**Viewer**
- Three-panel world browser (**Window → OnlyWorlds → World Browser**) with per-page load progress.
- Sync button and Offline toggle, wired to `OWSync` and the cache.
- Settings window storing credentials in EditorPrefs, masked by default, never in the project.

**Samples**
- `Samples~/QuickStart`, surfaced through the Package Manager.

**Models**
- `OWElement` base with an automatic extension-field bag.
- `OWCharacter`, `OWPin`, `OWMarker` — hand-written proving models covering the worst nullable case,
  the only generic-link, and the ordering convention. **Expected to be replaced by generated
  models**; do not build on their hand-written-ness.
- `OWMarkerOrdering` — explicit `order` first, else `created_at`.

### Known limitations

- Models are hand-written and cover 3 of 22 element types.
- The extension bag does not survive **Unity's own** serializer — an `OWElement` held in a
  `MonoBehaviour` or `ScriptableObject` field loses its `x_*` fields. The JSON path and the cache
  are unaffected. Being fixed.
- No folder-world reader.
- No bulk operations.
- No write path in the viewer — it is read-only by design so far.
- The vendored `ow-presentation.json` has no automated drift guard against the published schema
  dist; re-vendoring is manual today.
- IL2CPP stripping of the generic converter is unverified on a real stripped build.
