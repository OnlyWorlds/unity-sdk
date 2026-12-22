# AGENTS.md: the OnlyWorlds Unity SDK

For an AI working in a Unity project that uses this package. Paths here are inside this package folder.

## What it is

Your [OnlyWorlds](https://www.onlyworlds.com) world, its characters, locations and laws, as objects in your Unity game.
It reads and writes worlds through the OnlyWorlds API, with typed C# models for all 22 element types and a world cache
you can browse in the Editor (**Window → OnlyWorlds → World Browser**). A world can also be a folder of JSON files on
disk, which the package reads and writes with no account. Package `com.onlyworlds.sdk`, Unity 6000.0 or later,
namespace `OnlyWorlds.Sdk`. Install: `openupm add com.onlyworlds.sdk`, or in the Package Manager **+ → Add package from
git URL** with `https://github.com/OnlyWorlds/unity-sdk.git?path=/Packages/com.onlyworlds.sdk`.

## Try it with no account

The demo key `0000000001` reads Moppetopia, a public sample world, read-only:

```csharp
var client = new OWClient(new OWClientConfig {
    ApiKey    = "0000000001", // demo key: Moppetopia, read-only
    Transport = new UnityWebRequestTransport(),
});
var world = await client.GetWorldAsync();   // world["name"] is "Moppetopia"
```

`README.md`, section First run, has the whole script: it logs `Moppetopia`, then `Admiral Fluffington`.

## Where to read next

1. `README.md` here, by section: Install, First run, Your own world (which key does what), Signing a player in,
   What's in it (every part and its class), and Things that will bite you (read it before writing code).
2. The Unity page: https://docs.onlyworlds.com/docs/development/unity
3. Games: https://docs.onlyworlds.com/docs/development/games (bake a world in, read it live, write back)
4. The docs' index for AI agents: https://docs.onlyworlds.com/llms.txt (Markdown copies of the pages, by topic)

## What not to invent

- **The 22 element types and their fields are fixed by the OnlyWorlds standard.** Never add a type or a field. The
  models are generated into `Runtime/Models/Generated/`: do not edit them; `OWSchemaPin` names the schema release they
  come from. Your own data goes in an extension field (`x_yourgame_*`), which the package carries through unchanged.
- **A link field names a relation and the type it points at**: a Character's `birthplace` holds one Location's id. A
  single link is an id or `null`; a list of links is an array of ids. Change a list with `EditLinksAsync`: a PATCH of
  the array replaces the whole list.
- **Only `name` is required.** A string's unset is `""`, never `null`; a nullable integer's unset is not `0`.
- **PATCH replaces each field it receives.** Send only what changed (`OWEdit.Begin`, then `CommitAsync`).
- **Fixtures pin reading and writing**, under `Tests/Editor/Fixtures/`: `owworld~/` (`.owworld` files a reader must
  accept or refuse, with `verdicts.json`), `folder-write/` and `file-names/` (the bytes and file names a world folder
  is written with), `wire/keel-wire.json` (the API's own description, which every request is checked against).
- **Never put a real key or PIN in a repository, a scene or a serialized field**: it travels inside the build. A game
  reads a public world with no key (`World`, its id, in `OWClientConfig`), as the public sees it. If it ships with a key,
  that is a read key (`ow_r_`), and one its owner made also reads the elements they hid. Read write credentials at run
  time. An AI that writes takes an agent seat of its own (https://docs.onlyworlds.com/docs/development/agents) and sets `Agent = true` on `OWClientConfig`.

## Where changes are

- `CHANGELOG.md` here: what each version changed.
- Stability: https://docs.onlyworlds.com/docs/development/api/stability (a patch fixes, a minor adds; no public name is
  removed or renamed before 1.0, and a name that will go is marked deprecated first).
