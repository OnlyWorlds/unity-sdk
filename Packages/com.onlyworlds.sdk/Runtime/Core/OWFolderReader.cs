using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>What a folder read found, including what it could not use.</summary>
    /// <remarks>
    /// A reader that reports only its successes is not reportable. Skipped files are part of the
    /// result, not an aside -- a world that silently loses one element to a malformed file looks
    /// identical to a world that never had it.
    /// </remarks>
    public class OWFolderReadResult
    {
        /// <summary>World metadata as it was on disk.</summary>
        public JObject World;

        /// <summary>Elements found under the normative <c>elements/&lt;type&gt;/</c> layout.</summary>
        public List<OWFolderElement> Elements = new List<OWFolderElement>();

        /// <summary>
        /// Elements found under the dated <c>spatial/{map,pin,zone,marker}/</c> layout.
        /// </summary>
        /// <remarks>
        /// Kept separate on purpose. A reader that covers only <c>elements/</c> conforms; this list
        /// lets a caller decide whether to accept the legacy path rather than having that choice
        /// made silently on its behalf.
        /// </remarks>
        public List<OWFolderElement> LegacyElements = new List<OWFolderElement>();

        /// <summary>Files that were not usable, and why. Never an error on its own.</summary>
        public List<OWSkippedFile> Skipped = new List<OWSkippedFile>();

        public string WorldId => World?["id"]?.ToString();
        public string WorldName => World?["name"]?.ToString();

        /// <summary>
        /// The onlyworlds.com world a linked folder is: <c>api.world_id</c> first, then <c>id</c> (older folders can
        /// differ). Null with neither. <see cref="WorldId"/> stays the folder's own id, which keys the cache.
        /// </summary>
        public string ServerWorldId
        {
            get
            {
                var apiWorld = (World?["api"] as JObject)?["world_id"];
                if (apiWorld != null && apiWorld.Type == JTokenType.String && apiWorld.ToString().Length > 0)
                    return apiWorld.ToString();
                return WorldId;
            }
        }

        /// <summary>
        /// The world's current time: <c>time_current</c>, else the wire's spelling <c>time_range_current</c>. Both are
        /// accepted forever and <c>time_current</c> wins (spec §5, as the Python package reads it). Null when neither is
        /// present; an explicit JSON null comes back as a null token, never as 0.
        /// </summary>
        public JToken TimeCurrent =>
            World == null ? null
            : World.TryGetValue("time_current", out var t) ? t
            : World.TryGetValue("time_range_current", out var w) ? w
            : null;

        /// <summary>
        /// When it is in this world, or null where the world does not say: <see cref="OWCalendarLens.WorldNow"/>
        /// over world.json. A 0 is null here, since it is what a world holds that nobody ever set;
        /// <see cref="TimeCurrent"/> is the key as it stands on disk.
        /// </summary>
        public long? Now => OWCalendarLens.WorldNow(World);

        /// <summary>True when the world declares an api block -- the sync switch.</summary>
        /// <remarks>Absent means local-only, and no sync machinery may attach.</remarks>
        public bool IsSyncable => World?["api"] != null && World["api"].Type != JTokenType.Null;

        /// <summary>
        /// True when the folder declares itself a frozen snapshot.
        /// </summary>
        /// <remarks>
        /// Advisory in the spec, and a label rather than a lock. Never let this be the thing
        /// protecting the bytes: not writing unless asked is a property of the reader, and it has
        /// to hold for the folders that carry no marker at all -- which is nearly all of them.
        /// </remarks>
        public bool DeclaresReadOnly =>
            World?["writable"] != null && World["writable"].Type == JTokenType.Boolean
                                       && !World["writable"].Value<bool>();

        public bool IsSnapshot => World?["snapshot_of"] != null;

        /// <summary>
        /// Ids of the known-of stubs among <see cref="Elements"/> and <see cref="LegacyElements"/> (§4.4,
        /// <c>known_of: true</c>), id-ascending by Unicode code point (<see cref="OWCodePointComparer"/>, as the reference
        /// readers sort): elements this folder knows of but does not hold whole.
        /// </summary>
        /// <remarks>
        /// A stub's absent fields are unknown, not empty: never read them as values or as a deletion, and never
        /// push one. The bodies are as on disk; the reader fills nothing in.
        /// </remarks>
        public List<string> KnownOf
        {
            get
            {
                var ids = Elements.Concat(LegacyElements).Where(e => e.KnownOf).Select(e => e.Id).ToList();
                ids.Sort(OWCodePointComparer.Instance);
                return ids;
            }
        }
    }

    /// <summary>One element as it sits on disk.</summary>
    public struct OWFolderElement
    {
        /// <summary>The element's id, from the body. Identity lives in the body, not the filename.</summary>
        public string Id;

        /// <summary>
        /// Type, taken from the body when it declares one, else inferred from the directory. A declared type is a string
        /// exactly equal to one of the 22 type slugs (folder spec §4.1): <c>"Location"</c>, <c>"widget"</c> or <c>7</c>
        /// declares nothing, so the directory's type is served and the body keeps what it says.
        /// </summary>
        public string Type;

        /// <summary>True when the type came from the directory rather than the body.</summary>
        public bool TypeInferred;

        /// <summary>The element body, verbatim.</summary>
        public JObject Body;

        /// <summary>
        /// Where this element was read from. From <see cref="OWFolderReader.Read(string, bool)"/>, its file's path: the
        /// folder path given, joined with <c>elements/&lt;type&gt;/&lt;file&gt;</c> by the platform's separator, so it is
        /// absolute only when the folder path given is. From <see cref="OWFolderReader.ReadEntries"/> and an
        /// <c>.owworld</c> read (<see cref="OWWorldArchive"/>), its path inside the world, forward slashes
        /// (<c>elements/character/x.json</c>).
        /// </summary>
        public string Path;

        /// <summary>
        /// True for a known-of stub (<c>known_of: true</c>, §4.4): known of, never whole. Its absent fields are
        /// unknown, not empty, and it is never pushed.
        /// </summary>
        public bool KnownOf => OWPayload.IsKnownOf(Body);
    }

    /// <summary>A file the reader could not use.</summary>
    public struct OWSkippedFile
    {
        public string Path;
        public string Reason;
        /// <summary>The id the file carried, when it was dropped because another file serves that id; null otherwise.
        /// A caller that maps ids to files reads it: deleting the served file would serve this one.</summary>
        public string Id;

        /// <summary>
        /// The key of a whole group a world download held and the reader left out, as the file spells it, because it is not
        /// one of the 22 types; null for everything else. Only <see cref="OWEnvelopeReader"/> and
        /// <see cref="OWFolderExport.ExportFileAsync"/> give one.
        /// </summary>
        public string Group;

        /// <summary>With <see cref="Group"/>, how many bodies that group held (0 when it was no list); otherwise 0.</summary>
        public int GroupCount;
    }

    /// <summary>
    /// Reads an OnlyWorlds world folder from disk.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Implements the OW Folder Format spec's reading rules through the version <see cref="OWFolderExport.FormatVersion"/>
    /// declares. Since v0.3.8 those that reach a reader: the world's provenance keys (<c>source</c>, <c>exported_as</c>,
    /// <c>producer</c>, <c>origin</c>: v0.3.9, v0.3.14, v0.3.16) kept as written, a known-of stub read as one (v0.3.10),
    /// <c>records/</c> left to the producers that know it (v0.3.12); the archive is <see cref="OWWorldArchive"/>'s
    /// (v0.3.13); a producer's <c>input</c> word it does not know never refused (v0.3.17, v0.3.18, which only grew the list);
    /// the served-trimmed mark, <c>x_served_trimmed</c>, kept exactly as served and read as trimmed, never as empty (v0.3.19,
    /// §4.4 rule 6; <see cref="OWMessage.HasUnseenRecipients"/> reads it for a message). The rest (v0.3.11, v0.3.15) bind
    /// writers. The rules that shape this code, all of which are easy to
    /// violate by accident:
    /// </para>
    /// <list type="bullet">
    /// <item><b>Opening is not editing.</b> This class only reads. It creates no directories, no
    /// dot-folders, no marker files, and never rewrites a file it opened -- including to
    /// "normalise" a key spelling. Migration is a deliberate act, never a consequence of reading.
    /// A tool that tidies on open produces a dirty repository authored by nobody.</item>
    /// <item><b>Only <c>id</c> is required</b> on an element, and only <c>id</c> + <c>name</c> on
    /// the world. A file without an id is not an element: skip it, leave it alone, report it.</item>
    /// <item><b>One bad file must never take out the world.</b> A truncated file is skipped and
    /// every other element still serves.</item>
    /// <item><b>Never synthesize.</b> No invented timestamps, no placeholder names, no
    /// backfilled types. An empty-string name is a legal name and a different claim from unnamed;
    /// an explicit null means UNSET and is never 0 or "".</item>
    /// <item><b>A missing type directory means no elements of that type</b>, never an error.</item>
    /// <item><b>A tool's litter is never an element</b> (§4): a dot-prefixed folder under <c>elements/</c> (<c>.atlas/</c>)
    /// is never read, and a dot-prefixed file in a type directory (an editor's swap file, a sync client's <c>._</c>
    /// twin) is skipped and reported, whatever it holds.</item>
    /// <item><b>Names are read as written</b> (ruled 2026-11-23), never through the file system, which folds case on
    /// NTFS and APFS: a type folder is the type word in lower case, one of the 22 (<c>elements/Character/</c> is none),
    /// and an element file's extension is <c>.json</c> in lower case (<c>X.JSON</c> is none). A file in a folder that is
    /// no type, or spelled otherwise, is skipped and reported, whatever it holds. An id is compared as written, never as
    /// a UUID: one UUID in capitals in one file and in lower case in another is two elements.</item>
    /// <item><b>A link is not followed</b>, whatever it leads to: a symbolic link, or on Windows also a junction or mount
    /// point (a file OneDrive keeps is none, and is read). One that stands for <c>elements/</c>, <c>spatial/</c>, a
    /// folder in them or a <c>.json</c> file in one is reported, its <see cref="OWSkippedFile.Reason"/> starting
    /// "a link:"; one named <c>world.json</c> is no <c>world.json</c>. The folder path given may itself be a link, or
    /// lie under one. A link put in while the folder is being read is not guarded against.</item>
    /// <item><b>Both spellings are accepted</b>: <c>map</c>/<c>map_id</c>, <c>zone</c>/<c>zone_id</c> (Atlas writes the
    /// <c>_id</c> forms on pins and markers), <c>time_current</c>/<c>time_range_current</c>. The bodies here stay as
    /// written; <see cref="WithSchemaLinkNames"/> is the schema's view, and it is what the cache is given.</item>
    /// </list>
    /// </remarks>
    public static class OWFolderReader
    {
        /// <summary>Types the dated <c>spatial/</c> layout ever held.</summary>
        internal static readonly string[] LegacySpatialTypes = { "map", "pin", "zone", "marker" };

        /// <summary>A dot-prefixed name: a tool's private state or litter, never the world (§4).</summary>
        private static bool IsDotPrefixed(string name) => name.StartsWith(".", StringComparison.Ordinal);

        /// <summary>
        /// Reads a world folder. Never writes, never throws for a malformed element.
        /// </summary>
        /// <param name="folderPath">Directory containing <c>world.json</c>.</param>
        /// <param name="includeLegacySpatial">
        /// Also read the dated <c>spatial/</c> layout into
        /// <see cref="OWFolderReadResult.LegacyElements"/>. A reader that leaves this off is
        /// conforming.
        /// </param>
        /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
        /// <exception cref="OWFolderFormatException">
        /// There is no readable <c>world.json</c> (one that is a link counts as none, and the message says so), or it has
        /// no id (a non-empty string). Or the folder holds
        /// <c>world.json</c>, <c>elements/</c> or <c>spatial/</c> in another case and not as written (<c>Elements/</c>):
        /// its <see cref="OWFolderFormatException.Reason"/> is <see cref="OWWorldArchiveReason.NameCase"/>, whether or
        /// not <paramref name="includeLegacySpatial"/> reads <c>spatial/</c>. Those are the failures that make the whole
        /// folder unreadable -- everything else degrades to a skipped file.
        /// </exception>
        public static OWFolderReadResult Read(string folderPath, bool includeLegacySpatial = true)
        {
            if (string.IsNullOrEmpty(folderPath)) throw new ArgumentNullException(nameof(folderPath));

            if (!Directory.Exists(folderPath))
            {
                throw new DirectoryNotFoundException($"No world folder at '{folderPath}'.");
            }

            // The three fixed names are read as written (§4.8, ruled 2026-11-25): the root is listed and compared, so the
            // lookups below find world.json, elements and spatial only as written, on a disk that folds case too.
            OWFixedNames.RefuseFolder(folderPath);

            var result = new OWFolderReadResult { World = ReadWorldJson(folderPath) };

            // Every file is listed first, in the order ReadEntries visits them: names by code point on every platform
            // (§4), never the file system's listing order (NTFS lists case-blind, ext4 by hash). Names are compared as
            // written, never by the file system's pattern or path lookup, which fold case on NTFS and APFS: a folder's
            // name is taken from its listing, and every file is listed and judged by its own name (NameFault).
            var files = new List<(string path, string type, bool legacy)>();
            ListLayout(Path.Combine(folderPath, "elements"), false, files, result.Skipped);
            if (includeLegacySpatial) ListLayout(Path.Combine(folderPath, "spatial"), true, files, result.Skipped);

            var texts = ReadAllTexts(files);
            Assemble(result, files, texts);
            return result;
        }

        /// <summary>
        /// Lists one layout's files (<c>elements/</c>, or <c>spatial/</c> when <paramref name="legacy"/>) in visit order.
        /// A link, for the layout's folder, a folder in it or a file, goes to <paramref name="skipped"/> instead
        /// (<see cref="OWDiskLink"/>): nothing behind it is listed.
        /// </summary>
        private static void ListLayout(
            string root, bool legacy, List<(string path, string type, bool legacy)> files, List<OWSkippedFile> skipped)
        {
            if (OWDiskLink.Is(root))
            {
                skipped.Add(LinkAt(root));
                return;
            }

            if (!Directory.Exists(root)) return;

            // Some systems list a link that leads nowhere as a file: one in a type folder's place is named as any link is.
            var types = legacy ? LegacySpatialTypes : OWElementTypes.Slugs;
            var links = OWDiskLink.In(root);
            var typeLinks = links.Where(name => Array.IndexOf(types, name) >= 0).Select(name => Path.Combine(root, name));
            var dirs = ByName(Directory.GetDirectories(root).Union(typeLinks).ToArray())
                .Where(d => !IsDotPrefixed(Path.GetFileName(d))).ToList();
            foreach (var dir in dirs)
            {
                if (links.Contains(Path.GetFileName(dir)))
                {
                    skipped.Add(LinkAt(dir));
                    continue;
                }

                var inside = OWDiskLink.In(dir);
                foreach (var file in ByName(JsonFilesIn(dir, inside)))
                {
                    if (inside.Contains(Path.GetFileName(file))) skipped.Add(LinkAt(file));
                    else files.Add((file, Path.GetFileName(dir), legacy));
                }
            }
        }

        private static OWSkippedFile LinkAt(string path) => new OWSkippedFile { Path = path, Reason = OWDiskLink.Reason };

        /// <summary>
        /// Why a file is not read for its name, or null when its name is an element file's (the folder format's rulings
        /// of 2026-11-23: names are read as written). <paramref name="folder"/> is the type folder's name as written,
        /// <paramref name="name"/> the file's.
        /// </summary>
        /// <remarks>
        /// A type folder is the type word in lower case, one of the 22 (under <c>spatial/</c>, one of the four it held);
        /// <c>elements/Character/</c> is no type folder. An element file's extension is <c>.json</c> in lower case;
        /// <c>X.JSON</c> is no element file. Both are skipped and listed, whatever they hold, and on a case-blind disk too.
        /// </remarks>
        private static string NameFault(string folder, string name, bool legacy)
        {
            var isType = legacy
                ? Array.IndexOf(LegacySpatialTypes, folder) >= 0
                : Array.IndexOf(OWElementTypes.Slugs, folder) >= 0;
            if (!isType) return NoTypeFolderReason;
            if (!IsDotPrefixed(name) && !name.EndsWith(".json", StringComparison.Ordinal)) return ExtensionReason;
            return null;
        }

        /// <summary>A skipped file's reason: it sits in a folder that is no type folder (ruled 2026-11-23).</summary>
        internal const string NoTypeFolderReason =
            "in a folder that is no type: a type folder is the type word in lower case, one of the 22";

        /// <summary>A skipped file's reason: its extension is <c>.json</c> in another spelling (ruled 2026-11-23).</summary>
        internal const string ExtensionReason = "the extension is not .json in lower case: not read";

        /// <summary>
        /// The files in a directory whose names end <c>.json</c> in any spelling: the ones a reader reads, and the ones it
        /// skips by name and says so. Listed whole and filtered here, never by the file system's pattern, which folds
        /// case on one platform and not on another. The directory's <paramref name="links"/> with such a name are among
        /// them, one to a folder too, to be named and not read.
        /// </summary>
        private static string[] JsonFilesIn(string directory, HashSet<string> links)
            => Directory.GetFiles(directory).Union(links.Select(name => Path.Combine(directory, name)))
                .Where(f => Path.GetFileName(f).EndsWith(".json", StringComparison.OrdinalIgnoreCase)).ToArray();

        /// <summary>
        /// Reads a world held in memory: each file's path inside the world and its text. The folder read without the
        /// folder, for a world that arrives as a zip, a download or a test.
        /// </summary>
        /// <param name="entries">
        /// Path (relative to the world, <c>/</c> or <c>\</c>) to text. A null text is a file that could not be read,
        /// and is skipped as the folder form skips one. Paths the folder form would not list are ignored; one it lists
        /// and skips for its name (in a folder that is no type, an extension spelled otherwise) is skipped here too.
        /// </param>
        /// <param name="includeLegacySpatial">As <see cref="Read(string, bool)"/>.</param>
        /// <param name="source">Names the world in error messages (an archive's path, say). Never stored.</param>
        /// <returns>
        /// The same result <see cref="Read(string, bool)"/> gives for a folder holding these files, with each
        /// element's and skipped file's <c>Path</c> the entry's path, forward slashes.
        /// </returns>
        /// <remarks>
        /// <para>
        /// The same rules as the folder form, by the same code: one <c>world.json</c> at the root, files directly in
        /// <c>elements/&lt;type&gt;/</c> and (when asked) <c>spatial/{map,pin,zone,marker}/</c> ending
        /// <c>.json</c>, every element parsed and every spelling kept as the folder form keeps it, and an id in both
        /// layouts served from <c>elements/</c>. Names match as written (case-sensitive), in both forms and on every disk.
        /// </para>
        /// <para>
        /// Order: folders and files by code point, <c>spatial/</c> after <c>elements/</c>; the folder form visits the same
        /// order.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentException">Two entries with the same path.</exception>
        /// <exception cref="OWFolderFormatException">
        /// No <c>world.json</c>, it is not JSON, or it has no id (a non-empty string). Or a first-level name is
        /// <c>world.json</c>, <c>elements</c> or <c>spatial</c> in another case and the name itself is absent: its
        /// <see cref="OWFolderFormatException.Reason"/> is <see cref="OWWorldArchiveReason.NameCase"/>.
        /// </exception>
        public static OWFolderReadResult ReadEntries(
            IEnumerable<KeyValuePair<string, string>> entries, bool includeLegacySpatial = true, string source = null)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            var where = string.IsNullOrEmpty(source) ? "(entries)" : source;

            var byPath = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                var path = (entry.Key ?? string.Empty).Replace('\\', '/');
                if (byPath.ContainsKey(path)) throw new ArgumentException($"Two entries named '{path}' in {where}.", nameof(entries));
                byPath.Add(path, entry.Value);
            }

            OWFixedNames.RefusePaths(byPath.Keys, where);
            if (!byPath.TryGetValue("world.json", out var worldText))
                throw new OWFolderFormatException($"No world.json in '{where}'.");

            var result = new OWFolderReadResult { World = ParseWorldJson(worldText, where) };

            var elements = new List<(string path, string type)>();
            var legacy = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var path in byPath.Keys)
            {
                // Every name ending .json in any spelling, directly in a folder of the layout: the ones read, and the ones
                // skipped by name and said so (NameFault), as the folder form lists them.
                var parts = path.Split('/');
                if (parts.Length != 3 || parts[1].Length == 0 || IsDotPrefixed(parts[1])
                    || !parts[2].EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;

                if (parts[0] == "elements")
                {
                    elements.Add((path, parts[1]));
                }
                else if (includeLegacySpatial && parts[0] == "spatial")
                {
                    if (!legacy.TryGetValue(parts[1], out var list)) legacy[parts[1]] = list = new List<string>();
                    list.Add(path);
                }
            }

            // The folder form visits elements/ folder by folder, then spatial/ the same way. Names compare by code point
            // on every platform (§4, v0.3.21), never UTF-16 order, which differs above U+FFFF.
            elements.Sort((a, b) =>
            {
                var byType = OWCodePointComparer.Instance.Compare(a.type, b.type);
                return byType != 0 ? byType : OWCodePointComparer.Instance.Compare(a.path, b.path);
            });

            var files = elements.Select(e => (e.path, e.type, false)).ToList();
            var legacyFolders = legacy.Keys.ToList();
            legacyFolders.Sort(OWCodePointComparer.Instance);
            foreach (var folder in legacyFolders)
            {
                var list = legacy[folder];
                list.Sort(OWCodePointComparer.Instance);
                files.AddRange(list.Select(p => (p, folder, true)));
            }

            Assemble(result, files, files.Select(f => byPath[f.Item1]).ToArray());
            return result;
        }

        /// <summary>
        /// Parses every listed file into the result, then serves an id found in both layouts from <c>elements/</c>.
        /// Shared by the folder and the in-memory form, so the two cannot drift apart.
        /// </summary>
        private static void Assemble(
            OWFolderReadResult result, List<(string path, string type, bool legacy)> files, IReadOnlyList<string> texts)
        {
            for (var i = 0; i < files.Count; i++)
            {
                var (path, type, legacy) = files[i];
                var fault = NameFault(type, Path.GetFileName(path), legacy);
                if (fault != null)
                {
                    // Not read, whatever it holds: its name is no element file's. Left on disk, as every skipped file is.
                    result.Skipped.Add(new OWSkippedFile { Path = path, Reason = fault });
                    continue;
                }

                ReadElement(path, texts[i], type, legacy ? result.LegacyElements : result.Elements, result.Skipped);
            }

            // §4 (clarified in v0.3.19): within a layout a repeated id keeps the first file in visit order, the later
            // ones logged and never served, so one folder serves the same body in every reader.
            KeepFirst(result.Elements, result.Skipped);
            KeepFirst(result.LegacyElements, result.Skipped);

            // §4 (v0.3.8, one id, one file): an id in both layouts is served from elements/, and the spatial/ copy is
            // logged, never deleted (it is not ours to tidy).
            if (result.LegacyElements.Count > 0)
            {
                var current = new HashSet<string>(result.Elements.Select(e => e.Id), StringComparer.Ordinal);
                foreach (var e in result.LegacyElements)
                {
                    if (current.Contains(e.Id))
                        result.Skipped.Add(new OWSkippedFile { Path = e.Path, Reason = "same id as a file in elements/, which is served", Id = e.Id });
                }
                result.LegacyElements.RemoveAll(e => current.Contains(e.Id));
            }
        }

        /// <summary>Paths in one directory, ordered by their names' code points.</summary>
        private static string[] ByName(string[] paths)
        {
            Array.Sort(paths, (a, b) => OWCodePointComparer.Instance.Compare(Path.GetFileName(a), Path.GetFileName(b)));
            return paths;
        }

        /// <summary>Keeps each id's first element, in list order, and moves the later ones to the skipped list.</summary>
        private static void KeepFirst(List<OWFolderElement> elements, List<OWSkippedFile> skipped)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            elements.RemoveAll(e =>
            {
                if (seen.Add(e.Id)) return false;
                skipped.Add(new OWSkippedFile { Path = e.Path, Reason = "same id as an earlier file, which is served", Id = e.Id });
                return true;
            });
        }

        /// <summary>The disk spellings a folder may use for a schema link, and the schema's name for each.</summary>
        private static readonly (string disk, string schema)[] LinkSpellings = { ("map_id", "map"), ("zone_id", "zone") };

        /// <summary>
        /// A body with its links under the schema's names: <c>map_id</c> read as <c>map</c>, <c>zone_id</c> as
        /// <c>zone</c>, each in its own place, when the schema's name is not already there (it wins when both are).
        /// Returns <paramref name="body"/> itself when nothing differs, else a copy: the body read from disk is
        /// never changed, so opening is still not editing.
        /// </summary>
        public static JObject WithSchemaLinkNames(JObject body)
        {
            if (body == null) return null;

            JObject copy = null;
            foreach (var (disk, schema) in LinkSpellings)
            {
                if (!body.ContainsKey(disk) || body.ContainsKey(schema)) continue;

                copy ??= (JObject)body.DeepClone();
                var old = copy.Property(disk);
                old.AddBeforeSelf(new JProperty(schema, old.Value));
                old.Remove();
            }

            return copy ?? body;
        }

        /// <summary>Most readers at once. Past 8 the disk, not the threads, sets the pace.</summary>
        private const int ReadThreads = 8;

        /// <summary>
        /// Each file's text, by index; null where the read failed. The reads run on up to
        /// <see cref="ReadThreads"/> threads; parsing stays on the caller's thread.
        /// </summary>
        /// <remarks>
        /// Reading is half of a big world's open: 18,716 files one at a time took 1.3-1.5 s (Windrose,
        /// 2026-09-30). Parsing is not parallelised on purpose: under Unity's Mono GC a parallel parse
        /// measured 2-6x slower than one thread, because every parser allocates into the same heap.
        /// A WebGL player has no threads, so it reads one at a time.
        /// </remarks>
        private static string[] ReadAllTexts(List<(string path, string type, bool legacy)> files)
        {
            var texts = new string[files.Count];
            // A file skipped for its name is never opened.
            string ReadOne(int i)
                => NameFault(files[i].type, Path.GetFileName(files[i].path), files[i].legacy) == null ? TryReadText(files[i].path) : null;
#if UNITY_WEBGL && !UNITY_EDITOR
            for (var i = 0; i < files.Count; i++) texts[i] = ReadOne(i);
#else
            System.Threading.Tasks.Parallel.For(0, files.Count,
                new System.Threading.Tasks.ParallelOptions
                {
                    MaxDegreeOfParallelism = Math.Max(1, Math.Min(ReadThreads, Environment.ProcessorCount)),
                },
                i => texts[i] = ReadOne(i));
#endif
            return texts;
        }

        private static string TryReadText(string path)
        {
            try { return File.ReadAllText(OWDiskPath.ToOpen(path)); }
            catch (Exception) { return null; }
        }

        private static JObject ReadWorldJson(string folderPath)
        {
            var path = Path.Combine(folderPath, "world.json");

            if (OWDiskLink.Is(path))
            {
                throw new OWFolderFormatException(
                    $"No world.json in '{folderPath}': the one there is a link, which is not followed. Put the file itself there.");
            }

            if (!File.Exists(path))
            {
                throw new OWFolderFormatException($"No world.json in '{folderPath}'.");
            }

            string text;
            try
            {
                text = File.ReadAllText(OWDiskPath.ToOpen(path));
            }
            catch (Exception e)
            {
                throw new OWFolderFormatException($"world.json in '{folderPath}' is not valid JSON.", e);
            }

            return ParseWorldJson(text, folderPath);
        }

        /// <summary>world.json's text to its object, refusing one that is not JSON or has no id.</summary>
        /// <param name="where">The folder (or source) named in the message.</param>
        private static JObject ParseWorldJson(string text, string where)
        {
            JObject world;
            try
            {
                if (text == null) throw new IOException("world.json could not be read.");
                world = OWFolderWriter.Parse(text);
            }
            catch (OWNumberOutOfRangeException e)
            {
                throw new OWFolderFormatException(null, $"world.json in '{where}' is refused, {NumberOutOfRangeReason(e)}.", e,
                    OWWorldFault.NumberOutOfRange);
            }
            catch (OWTooDeepException e)
            {
                throw new OWFolderFormatException(null, $"world.json in '{where}' is refused, {TooDeepReason}.", e, OWWorldFault.TooDeep);
            }
            catch (OWContentAfterValueException e)
            {
                throw new OWFolderFormatException(null, $"world.json in '{where}' is refused, {ContentAfterValueReason(e)}.", e,
                    OWWorldFault.NotJson);
            }
            catch (Exception e)
            {
                throw new OWFolderFormatException(null, $"world.json in '{where}' is not valid JSON.", e,
                    text == null || IsJson(text) ? null : OWWorldFault.NotJson);
            }

            if (WorldIdOf(world) == null)
            {
                throw new OWFolderFormatException(
                    $"world.json in '{where}' has no id (a non-empty string). Id and name are the only required "
                    + "keys, and a world without an id cannot be keyed or compared.");
            }

            return world;
        }

        /// <summary>
        /// True when <paramref name="text"/> is JSON of another kind than an object (an array, a string): a
        /// <c>world.json</c> that reads but is no world, so no <see cref="OWFolderFormatException.WorldFault"/>.
        /// </summary>
        private static bool IsJson(string text)
        {
            try { OWJson.ParseToken(text); return true; }
            catch (Exception) { return false; }
        }

        /// <summary>
        /// world.json's id when it is one: a string that is not blank. Null for no id, a blank one, or one of any
        /// other JSON type.
        /// </summary>
        /// <remarks>
        /// The spec requires "<c>id</c> (non-empty string)" (folder spec §4.1), and the TypeScript reader refuses
        /// the rest (<c>world-file.ts</c>'s <c>parseWorld</c>: a string, not blank once trimmed). Read as text,
        /// <c>7</c> would key the world as <c>"7"</c> and <c>"  "</c> as a blank, and neither is an id another tool
        /// keys the same world by. The folder read, the archive read and the archive's pack all ask this one question.
        /// </remarks>
        /// <summary>
        /// A skipped file's reason, and a refused file's words, for a number the reader cannot hold: the name first, so a
        /// caller can match it, then where it sits.
        /// </summary>
        /// <summary>A skipped file's reason, and a refused file's words, for a text nested past the depth (OW-25).</summary>
        internal static readonly string TooDeepReason = $"{OWJson.TooDeep}: {TooDeepWords}";

        /// <summary>
        /// A world file's refusal of its <c>world.json</c> nested past the depth, in words alone: the code is the refusal's
        /// <see cref="OWFolderFormatException.WorldFault"/> (the TypeScript SDK 4.212.3's world file says it so). The pack
        /// refuses such a <c>world.json</c> in the same words.
        /// </summary>
        internal static string TooDeepWorldJson(string where) => $"world.json in '{where}' is {TooDeepWords}.";

        private static string TooDeepWords
            => $"nested more than {OWJson.MaxDepth.ToString(System.Globalization.CultureInfo.InvariantCulture)} deep";

        internal static string NumberOutOfRangeReason(OWNumberOutOfRangeException e)
            => $"{OWJson.NumberOutOfRange}: holds a number too large for this reader to hold, at '{e.Path}'";

        /// <summary>
        /// A skipped file's reason, and a refused file's words, for a text with content after its one JSON value (folder
        /// spec §4.8): the words first, then where the content starts.
        /// </summary>
        internal static string ContentAfterValueReason(OWContentAfterValueException e)
            => $"{OWContentAfterValueException.Words}, at line {e.LineNumber}, position {e.LinePosition}: a file holds one "
               + "JSON value and nothing after it but whitespace";

        internal static string WorldIdOf(JObject world)
        {
            var id = world?["id"];
            if (id == null || id.Type != JTokenType.String) return null;
            var text = (string)id;
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        /// <summary>
        /// The type a body declares, or null when it declares none. A declared type is a string exactly equal to one of
        /// the 22 type slugs (folder spec §4.1, ruled 2026-11-22): anything else in <c>type</c> (an unknown word, another
        /// case such as <c>"Location"</c>, a space around it, a number, <c>true</c>, a list, an object, null) declares
        /// nothing, and the reader fills the type from the directory.
        /// </summary>
        internal static string DeclaredType(JObject body)
        {
            var token = body?["type"];
            if (token == null || token.Type != JTokenType.String) return null;
            var text = (string)token;
            return Array.IndexOf(OWElementTypes.Slugs, text) >= 0 ? text : null;
        }

        /// <summary>
        /// An element file's id: a string and not an empty one, else null, and the file is no element (the schema
        /// distribution README's "Handing a world on", rule 2). The number 7 is not the element <c>"7"</c>.
        /// </summary>
        internal static string ElementIdOf(JObject body)
        {
            var id = body?["id"];
            if (id == null || id.Type != JTokenType.String) return null;
            var text = (string)id;
            return text.Length == 0 ? null : text;
        }

        private static void ReadElement(
            string file, string text, string typeFromDirectory,
            List<OWFolderElement> into, List<OWSkippedFile> skipped)
        {
            if (IsDotPrefixed(Path.GetFileName(file)))
            {
                // §4: a tool's litter, never an element, even with a valid body and a real element's id.
                skipped.Add(new OWSkippedFile { Path = file, Reason = "a dot-prefixed file: a tool's litter, not an element" });
                return;
            }

            JObject body;
            try
            {
                if (text == null) throw new IOException($"'{file}' could not be read.");
                body = OWFolderWriter.Parse(text);
            }
            catch (OWNumberOutOfRangeException e)
            {
                // JSON, but holding a number no reader here holds: skipped by its name (the TypeScript SDK's and the Python
                // package's word), never as "unparseable", and left on disk like any file skipped.
                skipped.Add(new OWSkippedFile { Path = file, Reason = NumberOutOfRangeReason(e) });
                return;
            }
            catch (OWTooDeepException)
            {
                // An object or array nested past the depth (OW-25): skipped by its name, as the TypeScript SDK and the
                // Python package skip it, and left on disk like any file skipped.
                skipped.Add(new OWSkippedFile { Path = file, Reason = TooDeepReason });
                return;
            }
            catch (OWContentAfterValueException e)
            {
                // A second value, a comment or a stray character after the object (§4.8): read by no reader, since the
                // first object alone may be visible where its writer meant it hidden. Skipped by name, left on disk.
                skipped.Add(new OWSkippedFile { Path = file, Reason = ContentAfterValueReason(e) });
                return;
            }
            catch (Exception)
            {
                // Unreadable, truncated, empty, or not JSON at all. Skip it, LEAVE IT ON DISK, and
                // keep serving everything else -- one malformed file taking out the whole world is
                // a real failure mode, not a hypothetical.
                skipped.Add(new OWSkippedFile { Path = file, Reason = "unparseable JSON" });
                return;
            }

            var id = ElementIdOf(body);
            if (id == null)
            {
                // Identity lives in the body. A file without an id is not an element -- and it
                // is emphatically not ours to rename, backfill or delete.
                var token = body["id"];
                var none = token == null || token.Type == JTokenType.Null || token.Type == JTokenType.String;
                skipped.Add(new OWSkippedFile { Path = file, Reason = none ? "no id in body" : "the id in the body is not a text" });
                return;
            }

            // The body wins over the directory when it declares a type: a file may legitimately
            // sit in the wrong folder, and the declaration is the stronger claim. Fill from the
            // directory when the body declares none (§4.1), and never write the inference back.
            var declared = DeclaredType(body);
            var inferred = declared == null;

            into.Add(new OWFolderElement
            {
                Id = id,
                Type = inferred ? typeFromDirectory : declared,
                TypeInferred = inferred,
                Body = body,
                Path = file,
            });
        }
    }

    /// <summary>Loads a folder world into a cache.</summary>
    public static class OWFolderLoader
    {
        /// <summary>
        /// Reads a world folder and fills a cache with it.
        /// </summary>
        /// <param name="cache">Cache to fill. Its contents are replaced.</param>
        /// <param name="folderPath">Directory containing <c>world.json</c>.</param>
        /// <param name="includeLegacySpatial">Also load the dated <c>spatial/</c> layout.</param>
        /// <returns>The read result, including everything that was skipped.</returns>
        /// <remarks>
        /// <para>
        /// The cache is keyed <c>(Folder, worldId, folderPath)</c>, which is the whole reason the
        /// key carries a source: two snapshots of the same world -- chapter 1 and chapter 12 --
        /// share a world id, and a world-id-keyed store opens the wrong one with a correct-looking
        /// UI and no warning. Demonstrated live in Atlas before either of us had built on it.
        /// </para>
        /// <para>
        /// A folder that declares <c>writable: false</c> produces a read-only cache, so a later
        /// sync refuses rather than overwriting a capture. The refusal is the belt; the flag is
        /// only the label on it.
        /// </para>
        /// </remarks>
        public static OWFolderReadResult LoadInto(
            OWWorldCache cache, string folderPath, bool includeLegacySpatial = true)
        {
            if (cache == null) throw new ArgumentNullException(nameof(cache));

            var read = OWFolderReader.Read(folderPath, includeLegacySpatial);

            return LoadInto(cache, read, OWWorldKey.FromFolder(read.WorldId, folderPath));
        }

        /// <summary>
        /// Fills a cache from a read that has already been done, so a caller that needed the read
        /// for something else (an archive, a report) does not pay for it twice.
        /// </summary>
        /// <param name="cache">Cache to fill. Its contents are replaced.</param>
        /// <param name="read">A folder read's result. Its legacy elements are loaded when it holds any.</param>
        /// <param name="key">
        /// The cache's identity. The caller chooses it because the read does not know where it came
        /// from: <see cref="LoadInto(OWWorldCache, string, bool)"/> passes
        /// <c>OWWorldKey.FromFolder(worldId, folderPath)</c>; an imported archive passes a key whose
        /// origin is its asset's GUID (<c>OWWorldArchive.KeyFor</c>), never a machine's absolute path.
        /// </param>
        /// <param name="readOnly">
        /// Null: the folder's own <c>writable: false</c> decides, as the path form does. True: read-only
        /// whatever the folder says (a capture, such as an archive or a download).
        /// </param>
        /// <returns><paramref name="read"/>, so the call reads like the path form.</returns>
        public static OWFolderReadResult LoadInto(
            OWWorldCache cache, OWFolderReadResult read, OWWorldKey key, bool? readOnly = null)
        {
            if (cache == null) throw new ArgumentNullException(nameof(cache));
            if (read == null) throw new ArgumentNullException(nameof(read));

            cache.Initialize(
                key,
                read.WorldName,
                readOnly: readOnly ?? read.DeclaresReadOnly);

            cache.Clear();

            foreach (var element in read.Elements)
            {
                cache.Upsert(element.Id, element.Type,
                    OWJson.Write(OWFolderReader.WithSchemaLinkNames(element.Body)));
            }

            // The reader already dropped (and logged) a spatial/ copy of an id elements/ holds (§4, v0.3.8).
            foreach (var element in read.LegacyElements)
            {
                cache.Upsert(element.Id, element.Type,
                    OWJson.Write(OWFolderReader.WithSchemaLinkNames(element.Body)));
            }

            return read;
        }
    }

    /// <summary>
    /// The three fixed names of a world, <c>world.json</c>, <c>elements</c> and <c>spatial</c>, read as written (folder
    /// spec §4.8, ruled 2026-11-25): one question, asked of a listing, by the folder reader, the in-memory read, the world
    /// file's reader, the pack and the writer alike.
    /// </summary>
    /// <remarks>
    /// The file system is never asked for a fixed name, since NTFS and APFS serve <c>Elements/</c> to a lookup of
    /// <c>elements</c> and ext4 serves nothing. A level that holds one of the names in another case and not the name
    /// itself is refused (<see cref="OWWorldArchiveReason.NameCase"/>), never read as empty. One that holds both (only a
    /// disk that keeps case can) reads the name as written and leaves the other unread. Names are compared by OW-18's fold
    /// (NFC, then simple case folding, Unicode 15.1), the one every reader uses, so <c>ſpatial</c> is <c>spatial</c> in
    /// another case.
    /// </remarks>
    internal static class OWFixedNames
    {
        internal const string WorldFile = "world.json";
        internal const string Elements = "elements";
        internal const string Spatial = "spatial";

        /// <summary>The three, in the order a refusal names them.</summary>
        internal static readonly string[] All = { WorldFile, Elements, Spatial };

        /// <summary>
        /// Why a level of names holding <paramref name="names"/> is refused for one of <paramref name="wanted"/>, or null:
        /// a wanted name absent as written while one or more of the names is it in another case. The reason names both
        /// spellings.
        /// </summary>
        internal static string Fault(IEnumerable<string> names, IEnumerable<string> wanted)
        {
            var held = new HashSet<string>(names, StringComparer.Ordinal);
            foreach (var name in wanted)
            {
                if (held.Contains(name)) continue;
                var key = OWWorldArchive.Fold(name);
                var others = held.Where(n => OWWorldArchive.Fold(n) == key).ToList();
                if (others.Count == 0) continue;
                others.Sort(OWCodePointComparer.Instance);
                return $"holds '{string.Join("', '", others)}' and no '{name}': the name is read as written, so "
                       + $"'{others[0]}' is not {name}, and the world would read without it (folder spec §4.8); rename it '{name}'";
            }

            return null;
        }

        /// <summary>
        /// Refuses a folder on disk whose root holds a fixed name in another case and not as written. Lists the root
        /// (files and folders, as written); never asks the file system for a name.
        /// </summary>
        /// <exception cref="OWFolderFormatException">Its reason <see cref="OWWorldArchiveReason.NameCase"/>.</exception>
        internal static void RefuseFolder(string folder)
        {
            var fault = Fault(Directory.GetFileSystemEntries(folder).Select(Path.GetFileName), All);
            if (fault != null)
                throw new OWFolderFormatException(OWWorldArchiveReason.NameCase, $"The world folder '{folder}' {fault}.");
        }

        /// <summary>
        /// Refuses a world held as paths (forward slashes, relative to the world) whose first level holds a fixed name in
        /// another case and not as written.
        /// </summary>
        /// <exception cref="OWFolderFormatException">Its reason <see cref="OWWorldArchiveReason.NameCase"/>.</exception>
        internal static void RefusePaths(IEnumerable<string> paths, string where)
        {
            var fault = Fault(paths.Select(p => p.Split('/')[0]), All);
            if (fault != null)
                throw new OWFolderFormatException(OWWorldArchiveReason.NameCase, $"The world in '{where}' {fault}.");
        }
    }

    /// <summary>The folder itself is unreadable -- not merely one element within it.</summary>
    public class OWFolderFormatException : Exception
    {
        public OWFolderFormatException(string message) : base(message) { }
        public OWFolderFormatException(string message, Exception inner) : base(message, inner) { }

        /// <summary>An archive's refusal, with its cause (one of <see cref="OWWorldArchiveReason"/>).</summary>
        internal OWFolderFormatException(string reason, string message, Exception inner = null) : base(message, inner)
        {
            Reason = reason;
        }

        /// <summary>A refusal of a <c>world.json</c> that is there and cannot be read, with what is wrong with it.</summary>
        internal OWFolderFormatException(string reason, string message, Exception inner, string worldFault) : base(message, inner)
        {
            Reason = reason;
            WorldFault = worldFault;
        }

        /// <summary>
        /// Why an <c>.owworld</c> was refused, by the cause's name in folder spec §4.7's shared list (the values of
        /// <see cref="OWWorldArchiveReason"/>, such as <c>"unsafe_path"</c> or <c>"collision"</c>).
        /// <see cref="OWWorldArchive.Read"/> and <c>LoadInto</c> always set it. A folder's refusal, a pack's and a
        /// write's set it only for <see cref="OWWorldArchiveReason.NameCase"/> (a fixed name in another case; for a pack
        /// that leaves private records out, the records' manifest too), and a
        /// pack's also for <see cref="OWWorldArchiveReason.NotAWorld"/> on a <c>world.json</c> nested past the depth and
        /// for <c>unsafe_path</c>, <c>name</c> or <c>collision</c> on a name the reader would refuse (as the TypeScript
        /// SDK's <c>writeWorldFile</c> refuses them), and are null otherwise.
        /// </summary>
        public string Reason { get; }

        /// <summary>
        /// For a <c>world.json</c> that is there but cannot be read, what is wrong with it, in the folder read report's
        /// words (one of <see cref="OWWorldFault"/>): <c>too_deep</c>, <c>not_json</c> or <c>number_out_of_range</c>.
        /// An archive's <see cref="OWWorldArchiveReason.NotAWorld"/> carries it (the TypeScript SDK's
        /// <c>OwWorldFileError.worldFault</c>), and so does a folder's refusal of its <c>world.json</c>, and a pack's of
        /// one nested past the depth (<c>too_deep</c>, beside <c>not_a_world</c>, as npm's <c>writeWorldFile</c> refuses
        /// it). Null on every other refusal: no <c>world.json</c>, one that is JSON but no object, one with no id. A tool
        /// reads this, never the message.
        /// </summary>
        public string WorldFault { get; }
    }
}
