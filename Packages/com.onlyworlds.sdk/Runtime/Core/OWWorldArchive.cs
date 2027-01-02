using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.IO.Compression;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace OnlyWorlds.Sdk
{
    /// <summary>The budget <see cref="OWWorldArchive.Read"/> holds an archive to, as the TypeScript reader's are.</summary>
    /// <remarks>
    /// An archive someone sent is untrusted input, and an importer opens it unasked: past either limit it is refused
    /// before anything is inflated. The defaults are folder spec §4.7's floor, the size every reader accepts; lower
    /// them to hold less, or raise them for one read of a world known to be larger.
    /// </remarks>
    public sealed class OWWorldArchiveReadOptions
    {
        /// <summary>
        /// The most bytes the archive's files may hold uncompressed, all files counted, by their declared sizes.
        /// <see cref="OWWorldArchive.DefaultMaxBytes"/> (2 GiB) by default.
        /// </summary>
        public long MaxBytes = OWWorldArchive.DefaultMaxBytes;

        /// <summary>
        /// The most files the archive may hold, directories not counted. <see cref="OWWorldArchive.DefaultMaxEntries"/>
        /// (500,000) by default.
        /// </summary>
        public int MaxEntries = OWWorldArchive.DefaultMaxEntries;
    }

    /// <summary>
    /// How <see cref="OWWorldArchive.Pack(string, string, OWWorldArchivePackOptions)"/> writes an archive: what goes in, and
    /// whether its entries are compressed. The defaults pack as every other overload does.
    /// </summary>
    public sealed class OWWorldArchivePackOptions
    {
        /// <summary>
        /// Keep <c>world.json</c>'s <c>api</c> block: a private copy, not a portable <c>.owworld</c>. Off by default
        /// (see <see cref="OWWorldArchive.Pack(string, string, bool)"/>). A share (<see cref="IncludeHidden"/> off) is for
        /// somebody else and never carries the block, which holds a key: it is left out there whatever this says.
        /// </summary>
        public bool KeepApiBlock;

        /// <summary>
        /// Carry the producers <c>records/RECORDS.json</c> marks private (folder spec §4.5 rule 11). Off by default (see
        /// <see cref="OWWorldArchive.Pack(string, string, bool, bool)"/>).
        /// </summary>
        public bool IncludePrivateRecords;

        /// <summary>
        /// Carry element files marked hidden (folder spec §4.8). On by default: a world file is a copy. A share, a file made
        /// for somebody else, passes <c>false</c>, and then carries only what the schema distribution's README says under
        /// "Handing a world on": no hidden element, no file that is no element, one file of an id, and of <c>media/</c>
        /// only what something in the share names (see <see cref="OWWorldArchive.Pack(string, string, bool, bool, bool, ICollection{string}, ICollection{string})"/>).
        /// </summary>
        public bool IncludeHidden = true;

        /// <summary>When given, receives the paths inside the world of the element files left out for the hidden mark.</summary>
        public ICollection<string> HiddenLeftOut;

        /// <summary>
        /// When given, receives the paths inside the world of the files under <c>elements/</c> and <c>spatial/</c> a share
        /// left out because the folder reader would not serve them as an element, whatever the reason, or because another
        /// file holds the same id (folder spec §4.8): counted apart from <see cref="HiddenLeftOut"/>. Nothing is added when <see cref="IncludeHidden"/> is on.
        /// </summary>
        public ICollection<string> UnreadLeftOut;

        /// <summary>
        /// When given, receives the paths inside the world (forward slashes, code point order) of the files under
        /// <c>media/</c> a share left out because nothing that travels names them: neither by a file's path, standing in a
        /// text of <c>world.json</c> or of an element the share carries, nor as the picture of a Map it carries
        /// (<c>image_media_id</c>). A picture you wanted in the share: write its path into the element it belongs to.
        /// Nothing is added when <see cref="IncludeHidden"/> is on: a copy carries all of <c>media/</c>.
        /// </summary>
        public ICollection<string> MediaLeftOut;

        /// <summary>
        /// Carry the author fields of every file under <c>elements/</c> and <c>spatial/</c>: <c>created_by</c>,
        /// <c>changed_by</c>, <c>changed_via</c>, <c>changed_client</c>, <c>doors</c> and <c>came_in</c>, which record which
        /// member and which tool wrote an element (a membership id, a door) and by which way it came into the world it was
        /// read from, and mean nothing to someone the world is handed to. Off by default: a world file is a file handed on
        /// (folder spec §4.2), so each file there that is one JSON object and holds any of the six at its top level is
        /// rewritten without them, in the folder's own form (<see cref="OWFolderWriter.Serialize"/>: two-space indent, a
        /// trailing newline, the other keys in their order), and <c>world.json</c> loses its own <c>came_in</c>, the
        /// numbers a visitor is served, and no other key. Pass <c>true</c> for a byte copy of your own folder.
        /// </summary>
        /// <remarks>
        /// <para>
        /// "One JSON object" is read as the TypeScript SDK reads a file it did not write: strict UTF-8 (a byte order mark
        /// read past), one value by JSON's own grammar and nothing after it but white space, every number one a double
        /// holds. A file that is not, an array, a file holding none of the six, a <c>world.json</c> with no <c>came_in</c>
        /// and every file under <c>media/</c> and <c>records/</c> travel byte for byte. Only top-level keys go: an
        /// <c>x_</c> value that holds one of the names is the extension's, and stays.
        /// </para>
        /// <para>
        /// A rewrite never writes a value the file does not hold, nor one JavaScript would write differently: a file is
        /// rewritten only when every number in it is written back as <c>JSON.stringify</c> writes it after
        /// <c>JSON.parse</c>. So a file holding an integer past 2^53 that JavaScript would round
        /// (<c>12345678901234567891</c>) keeps its bytes, the six included, as a number no double holds
        /// (<c>1e400</c>) does, and so does a file holding the escape of a lone surrogate (<c>"\ud800"</c>), which
        /// Newtonsoft reads as U+FFFD. Newtonsoft's reader stops at 64 levels of nesting, so a file nested deeper keeps
        /// its bytes too, where the TypeScript SDK reads to 200.
        /// </para>
        /// </remarks>
        public bool IncludeAuthorFields;

        /// <summary>
        /// When given, receives the paths inside the world (forward slashes, code point order) of the element files written
        /// without their author fields, never <c>world.json</c>; its count is the count. Nothing is added when
        /// <see cref="IncludeAuthorFields"/> is on. In a share (<see cref="IncludeHidden"/> off) only files it carries
        /// are counted.
        /// </summary>
        public ICollection<string> AuthorFieldsLeftOut;

        /// <summary>
        /// Write every entry stored (zip method 0), none deflated, so the archive can be read by a player that cannot
        /// inflate. Off by default.
        /// </summary>
        /// <remarks>
        /// <para>
        /// For a web game. In a WebGL player built with the DiskSizeLTO code optimization (Unity 6000.4.0f1), the native
        /// zlib behind <see cref="System.IO.Compression.DeflateStream"/> traps the moment one is created: the player halts
        /// with a wasm <c>unreachable</c>, which no <c>catch</c> stops. A stored entry is read as the bytes it holds, so
        /// <see cref="OWWorldArchive.Read"/> and <see cref="System.IO.Compression.ZipArchiveEntry.Open"/> never create a
        /// <see cref="System.IO.Compression.DeflateStream"/> for one, and the same checks run (its size, its CRC-32, every
        /// rule on names).
        /// </para>
        /// <para>
        /// The file is larger, by about what deflate would have saved. A web server's own compression (gzip or Brotli on
        /// the response) wins most of it back on the wire. The archive is a valid <c>.owworld</c> either way: a reader
        /// accepts stored and deflated entries alike (folder spec §4.7), and the packing is as deterministic as the
        /// default's, the same folder giving the same bytes.
        /// </para>
        /// </remarks>
        public bool StoreForWebPlayers;
    }

    /// <summary>
    /// Why <see cref="OWWorldArchive.Read"/> refused an archive: the values of
    /// <see cref="OWFolderFormatException.Reason"/>, one cause from folder spec §4.7's shared list.
    /// </summary>
    /// <remarks>
    /// The names are the spec's, the same the TypeScript reader and the conformance fixture set use, so a refusal can
    /// be compared across readers ("a reader that refuses for a different cause fails the case"). The exception's
    /// message says which entry and why, in words.
    /// </remarks>
    public static class OWWorldArchiveReason
    {
        /// <summary>Not a zip, or a zip that cannot be read (its central directory cannot be walked; spanned).</summary>
        public const string NotOpenable = "not_openable";

        /// <summary>No <c>world.json</c> at the root or in one top-level folder, or one that is not a world.</summary>
        public const string NotAWorld = "not_a_world";

        /// <summary>More than one world: two top-level worlds, or a second <c>world.json</c> inside the world.</summary>
        public const string MoreThanOne = "more_than_one";

        /// <summary>An entry name that is not a plain relative path, or a path both a file and a folder.</summary>
        public const string UnsafePath = "unsafe_path";

        /// <summary>Past the budget's bytes, declared or inflated.</summary>
        public const string TooBig = "too_big";

        /// <summary>Past the budget's file count.</summary>
        public const string TooMany = "too_many";

        /// <summary>Two entries of one name.</summary>
        public const string Duplicate = "duplicate";

        /// <summary>Two names that are one after NFC then simple case folding.</summary>
        public const string Collision = "collision";

        /// <summary>
        /// In an archive, a symbolic link or another special file, by its Unix mode. Of a folder, a symbolic link, or on
        /// Windows a junction or mount point, where <see cref="OWWorldArchive.Pack(string, string, bool)"/> would carry a
        /// file or folder or <see cref="OWFolderWriter"/> would write one.
        /// </summary>
        public const string Link = "link";

        /// <summary>An encrypted entry, or one compressed with a method other than stored or deflate.</summary>
        public const string Method = "method";

        /// <summary>A name that would not land on every disk, or a non-ASCII name without the UTF-8 flag.</summary>
        public const string Name = "name";

        /// <summary>A <c>mimetype</c> marker that holds other bytes than <see cref="OWWorldArchive.MediaType"/>.</summary>
        public const string Marker = "marker";

        /// <summary>
        /// <c>world.json</c>, <c>elements/</c> or <c>spatial/</c> held in another case (<c>World.JSON</c>,
        /// <c>Elements/</c>) and not as written: those three names are read as written, so the world would read as
        /// empty, and on a disk that ignores case a writer's <c>elements/</c> would land inside <c>Elements/</c>
        /// (folder spec §4.8, ruled 2026-11-25). A folder's refusal carries it too, and so do a pack and a write. A pack
        /// alone also refuses <c>records/RECORDS.json</c> held in another case and not as written, unless private records
        /// are asked for: under its own name nothing says which records are private. A read of such a world reads on.
        /// </summary>
        public const string NameCase = "name_case";
    }

    /// <summary>
    /// What is wrong with a <c>world.json</c> that is there but cannot be read: the values of
    /// <see cref="OWFolderFormatException.WorldFault"/>, the folder read report's words (the TypeScript SDK's
    /// <c>OwFolderWorldFault</c>).
    /// </summary>
    public static class OWWorldFault
    {
        /// <summary>Nested more than <see cref="OWJson.MaxDepth"/> deep.</summary>
        public const string TooDeep = OWJson.TooDeep;

        /// <summary>Not JSON: broken, or something after its one value.</summary>
        public const string NotJson = "not_json";

        /// <summary>It holds a number too large for a double, which no answer could carry as written.</summary>
        public const string NumberOutOfRange = OWJson.NumberOutOfRange;
    }

    /// <summary>
    /// A world folder as one file: the spec's world zip, named <c>.owworld</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The folder format names its one-file form: "one world per zip, as one top-level folder; readers also accept
    /// <c>world.json</c> at the root". An <c>.owworld</c> is exactly that zip, renamed, so Unity can give it an
    /// importer of its own without claiming every <c>.zip</c> in a project. One file is one declared input: Unity
    /// re-imports it when it changes, and nothing is ever written into a folder another tool owns (a world folder
    /// dropped into <c>Assets/</c> would get a <c>.meta</c> beside every file, making Unity a second writer of it).
    /// </para>
    /// <para>
    /// Everything here is a plain static over files, so it is testable without the Editor; the importer and the menu
    /// are thin shells over it. It lives in the runtime assembly because the zip API is part of .NET Standard 2.1 and
    /// needs no new reference, so a desktop player can open an <c>.owworld</c> the same way.
    /// </para>
    /// <para>
    /// <b>The rule: what an archive holds.</b> Exactly <c>world.json</c>, <c>elements/</c>, <c>spatial/</c>,
    /// <c>media/</c> and <c>records/</c>, the world data the folder format names (<c>spatial/</c> being its dated
    /// layout, which most real worlds still use; <c>records/</c> its non-element world data, folder spec §4.5). An
    /// allowlist, because a world folder in a repository carries more than the world: a README, a
    /// <c>.gitignore</c>, a tool's dot-directory. Inside the content folders every dot-folder and dot-file (a tool's
    /// private state) and every Unity <c>.meta</c> is left out too. <c>records/</c> travels whole and byte for byte
    /// (§4.5 rules 1 and 6: a tool that does not know a producer never drops its files), dot-files included; only
    /// Unity's own <c>.meta</c> beside a file is left out there. The importer reads none of it: records are never
    /// elements (rule 4). One exception, rule 11: a producer whose manifest entry says <c>"private": true</c> is left
    /// out whole unless the caller asks for it, and <c>RECORDS.json</c> still goes in byte for byte (folder spec §4.7,
    /// OW-8).
    /// </para>
    /// <para>
    /// <b>The rule: no key travels.</b> <c>world.json</c>'s <c>api</c> block is dropped unless the caller asks to keep
    /// it (a private copy, not a portable <c>.owworld</c>). That block holds an API key, and an archive is made to be
    /// shared: committed with a project, sent, shipped in a build. Nothing else in <c>world.json</c> changes. A read
    /// strips the block from whatever archive it meets and never returns it (folder spec §4.7, OW-10). A share never
    /// carries it, also when the caller asks.
    /// </para>
    /// <para>
    /// <b>The rule: who wrote it does not travel.</b> The six author fields (<c>created_by</c>, <c>changed_by</c>,
    /// <c>changed_via</c>, <c>changed_client</c>, <c>doors</c>, <c>came_in</c>: which member and which tool wrote an
    /// element, and by which way it came in) are left out of every file under <c>elements/</c> and <c>spatial/</c> that is
    /// one JSON object, and <c>came_in</c> out of <c>world.json</c>, unless the caller asks for a byte copy
    /// (<see cref="OWWorldArchivePackOptions.IncludeAuthorFields"/>): an archive is a file handed on (folder spec §4.2). Such a file is rewritten in the folder's own form; every other file keeps its bytes.
    /// </para>
    /// <para>
    /// <b>Known gap, media.</b> <see cref="Pack"/> carries <c>media/</c> (it is world content), but
    /// <see cref="Read"/> leaves it in the archive: the cache holds elements only, so an imported world has no media
    /// yet. The archive keeps it for the day the cache, or a sibling asset, does.
    /// </para>
    /// </remarks>
    public static class OWWorldArchive
    {
        /// <summary>The file extension, without its dot.</summary>
        public const string Extension = "owworld";

        /// <summary>
        /// The <c>.owworld</c> media type, the bytes of the marker entry (folder spec §4.7, OW-6): ASCII, no newline.
        /// </summary>
        /// <remarks>
        /// A reader never requires the marker (every file made before §4.7 has none), and refuses one that holds
        /// other bytes. The type is in the <c>vnd.</c> tree; its registration with IANA is a separate act.
        /// </remarks>
        public const string MediaType = "application/vnd.onlyworlds.world+zip";

        /// <summary>The marker entry's name, at the archive's root: EPUB's shape, the media type as the whole file.</summary>
        internal const string MarkerEntry = "mimetype";

        private static readonly byte[] MediaTypeBytes = Encoding.ASCII.GetBytes(MediaType);

        /// <summary>
        /// The time stamped on every entry: the zip format's own epoch, 1980-01-01 00:00.
        /// </summary>
        /// <remarks>
        /// A file's mtime is not part of a world. Stamping it would make the same world pack to different bytes on
        /// every checkout (git sets mtimes to the checkout time), which is noise in version control and a needless
        /// re-import. The offset is irrelevant: a zip stores the clock reading, and this one reads the same anywhere.
        /// </remarks>
        public static readonly DateTimeOffset EntryTime = new DateTimeOffset(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private const string WorldFile = "world.json";

        /// <summary>The folders an archive holds beside <c>world.json</c> (the class's first rule).</summary>
        internal static readonly string[] ContentFolders = { "elements", "spatial", "media" };

        /// <summary>Non-element world data (folder spec §4.5): packed whole, never read by the importer.</summary>
        internal const string RecordsFolder = "records";

        /// <summary>
        /// The most an archive's files may hold uncompressed, by default: 2 GiB, the spec's floor.
        /// <see cref="Read"/> refuses past it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Folder spec §4.7 (OW-15): "the floor every reader accepts is 500,000 entries and 2 GiB", which means zip64
        /// on read (a classic zip holds at most 65,535 entries; <see cref="Read"/> reads zip64). A smaller default
        /// would refuse a file every other reader opens. Sikelia today is 25 MB in 20,570 files.
        /// </para>
        /// <para>
        /// <see cref="OWWorldArchiveReadOptions"/> sets another budget for one read: lower, for a caller that wants
        /// less held in memory, or higher, for a world known to be larger. A media file is inflated only to check its
        /// CRC-32, through one buffer, and never held, so only an archive whose elements reach the budget costs that
        /// much memory.
        /// </para>
        /// </remarks>
        public const long DefaultMaxBytes = 2L << 30;

        /// <summary>
        /// The most files an archive may hold, by default: 500,000, the spec's floor (folder spec §4.7, OW-15; see
        /// <see cref="DefaultMaxBytes"/>).
        /// </summary>
        public const int DefaultMaxEntries = 500_000;

        // -- Pack ---------------------------------------------------------------

        /// <summary>
        /// Packs a world folder into an <c>.owworld</c>. Writes only the archive; never touches the folder.
        /// </summary>
        /// <param name="worldFolder">Directory containing <c>world.json</c>.</param>
        /// <param name="archivePath">The archive to write. Replaced if it exists. Must not be inside the folder.</param>
        /// <param name="keepApiBlock">
        /// Keep <c>world.json</c>'s <c>api</c> block: a private copy, for the caller's own machine, and <b>not a
        /// portable <c>.owworld</c></b> (folder spec §4.7, OW-10: a writer never emits the block). Off by default:
        /// that block holds an API key, and an archive is a copy made to be shared -- committed, sent, shipped. A
        /// <c>world.json</c> with no <c>api</c> block goes in byte for byte; one that loses it is re-emitted in the
        /// format's own bytes. <see cref="Read"/> strips the block from any archive, this one included.
        /// </param>
        /// <returns>The entry names written, in order.</returns>
        /// <remarks>
        /// <para>
        /// Inside the archive the world sits in one top-level folder named after <paramref name="worldFolder"/>, so
        /// extracting it by hand gives back a recognisable folder. Every dot-folder and dot-file is left out (a
        /// tool's private state: <c>.atlas/</c>, <c>.git/</c>, <c>.ow/</c>), and so is every Unity <c>.meta</c>
        /// (present when the folder sits under <c>Assets/</c>, and never the world's); <c>records/</c> goes in whole
        /// but for its private producers (see the class's first rule, and the overload that asks for them).
        /// </para>
        /// <para>
        /// Deterministic: entries in the order of their names' UTF-8 bytes (code point order, folder spec §4.7,
        /// OW-13), each stamped <see cref="EntryTime"/>, so the same folder packs to the same bytes whatever the file
        /// system's listing order or the files' mtimes. Same bytes across runtimes is not claimed: the deflate stream
        /// is the runtime's zlib.
        /// </para>
        /// <para>
        /// The first entry is the <c>mimetype</c> marker (folder spec §4.7, OW-6): <see cref="MediaType"/>'s bytes,
        /// stored (method 0), with no extra field, the EPUB shape. Every other entry is deflated, an empty one stored
        /// (or every entry stored, for a player that cannot inflate: <see cref="OWWorldArchivePackOptions.StoreForWebPlayers"/>). The zip is written
        /// here rather than by <see cref="ZipArchive"/>, because Mono's writes
        /// <see cref="CompressionLevel.NoCompression"/> as deflate (method 8) and so cannot store the marker. A
        /// classic zip, and zip64 from 65,535 entries or past 4 GiB, as §4.7 asks of a writer; a non-ASCII name
        /// carries the UTF-8 flag (bit 11).
        /// </para>
        /// </remarks>
        /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
        /// <exception cref="OWFolderFormatException">
        /// No readable <c>world.json</c>, or no id (a non-empty string) in it; or a <c>records/RECORDS.json</c> that
        /// cannot be read (not UTF-8 JSON, not an array of objects, a private entry whose producer is not one
        /// directory name), so which producers are private cannot be told; or the folder holds <c>world.json</c>,
        /// <c>elements/</c> or <c>spatial/</c> in another case and not as written, which its reader refuses
        /// (<see cref="OWWorldArchiveReason.NameCase"/>); or <c>records/</c> holds its manifest in another case
        /// (<c>records.json</c>) and no <c>RECORDS.json</c>, the same cause; or a <c>world.json</c> nested past 200 levels, refused in
        /// words with <see cref="OWWorldArchiveReason.NotAWorld"/> and <see cref="OWFolderFormatException.WorldFault"/>
        /// <c>too_deep</c>, as the TypeScript SDK's <c>writeWorldFile</c> refuses it; or an entry name the reader would
        /// refuse (folder spec §4.7's writer rules: an unsafe path, a name some disk cannot hold, two names one after the
        /// fold, a file and a folder at one path, a top folder named <c>mimetype</c> in any case), with the reader's
        /// cause in <see cref="OWFolderFormatException.Reason"/>; or a file or folder the archive would carry that is a
        /// link (<see cref="OWWorldArchiveReason.Link"/>, the path named), since the archive holds the folder and not what
        /// a link leads to; <paramref name="worldFolder"/> itself may be one: nothing is written.
        /// </exception>
        /// <exception cref="ArgumentException"><paramref name="archivePath"/> is inside the folder.</exception>
        public static List<string> Pack(string worldFolder, string archivePath, bool keepApiBlock = false)
            => Pack(worldFolder, archivePath, keepApiBlock, includePrivateRecords: false);

        /// <summary>
        /// Packs a world folder into an <c>.owworld</c>, saying whether private records go too.
        /// </summary>
        /// <param name="worldFolder">Directory containing <c>world.json</c>.</param>
        /// <param name="archivePath">The archive to write. Replaced if it exists. Must not be inside the folder.</param>
        /// <param name="keepApiBlock">As the other overload: a private copy that keeps <c>world.json</c>'s <c>api</c> block.</param>
        /// <param name="includePrivateRecords">
        /// Carry the producers <c>records/RECORDS.json</c> marks <c>"private": true</c> (folder spec §4.5 rule 11).
        /// Off by default: an export, a share or a snapshot leaves them out, so a tool's own notes do not travel the
        /// first time a world is shared. Either way a private producer's directory goes whole or not at all, and the
        /// manifest goes in byte for byte, its private entries kept: a reader learns a producer was left out, not
        /// that it was never there. On, the manifest is not read.
        /// </param>
        /// <returns>The entry names written, in order.</returns>
        /// <remarks>
        /// A producer is matched to its directory ignoring case, so a manifest that says <c>fold</c> leaves out
        /// <c>Fold/</c> on a file system that tells them apart: the side a mistake should fall on.
        /// </remarks>
        /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
        /// <exception cref="OWFolderFormatException">
        /// No readable <c>world.json</c>, or no id in it; or, leaving private records out, a <c>records/RECORDS.json</c>
        /// that cannot be read or is held in another case (see the other overload).
        /// </exception>
        /// <exception cref="ArgumentException"><paramref name="archivePath"/> is inside the folder.</exception>
        public static List<string> Pack(string worldFolder, string archivePath, bool keepApiBlock,
            bool includePrivateRecords)
            => Pack(worldFolder, archivePath, keepApiBlock, includePrivateRecords, includeHidden: true);

        /// <summary>
        /// Packs a world folder into an <c>.owworld</c>, saying whether private records go too and whether the file is a
        /// share.
        /// </summary>
        /// <param name="worldFolder">Directory containing <c>world.json</c>.</param>
        /// <param name="archivePath">The archive to write. Replaced if it exists. Must not be inside the folder.</param>
        /// <param name="keepApiBlock">
        /// As the first overload, for a copy. A share (<paramref name="includeHidden"/> off) never carries the block,
        /// whatever this says.
        /// </param>
        /// <param name="includePrivateRecords">As the overload above.</param>
        /// <param name="includeHidden">
        /// Carry element files marked hidden (folder spec §4.8). On by default in every overload: a world file is a copy,
        /// as the server's own download keeps an owner's hidden elements, and a file is also how a person moves or backs up their
        /// own world. A tool that makes the file to hand to someone else passes <c>false</c>, and then nothing under
        /// <c>elements/</c> or the legacy <c>spatial/</c> travels but a file the folder reader serves as an element with
        /// no mark. A served element carrying a mark or a doubt (<see cref="OWPayload.IsHidden"/>) is left out whole and
        /// counted hidden. Every other file there is left out whole and counted apart (<paramref name="unreadLeftOut"/>):
        /// one the writer cannot read as an element, for any reason (not UTF-8, not JSON, not one JSON value, cut short,
        /// nested too deep, a number the parser refuses, not an object, no id or one that is not a text), one no reader
        /// serves (a <c>notes.txt</c>, a file in a deeper folder, a folder that is not one of the types), and, where several
        /// files hold one id, every one but the file a reader serves, or all of them when any is hidden. Of <c>media/</c> a
        /// share carries only what something in it names (<see cref="OWWorldArchivePackOptions.MediaLeftOut"/>);
        /// <c>records/</c> is not read for it. A copy carries every such file byte for
        /// byte. Nothing else is rewritten for the share: a visible element's link to a hidden one keeps its id (the
        /// author fields are left out either way, <see cref="OWWorldArchivePackOptions.IncludeAuthorFields"/>).
        /// </param>
        /// <param name="hiddenLeftOut">
        /// When given, receives the paths inside the world (forward slashes, code point order) of the element files left
        /// out for the mark; its count is the count. Nothing is added when <paramref name="includeHidden"/> is on.
        /// </param>
        /// <param name="unreadLeftOut">
        /// When given, receives the paths inside the world (forward slashes, code point order) of the files under
        /// <c>elements/</c> and <c>spatial/</c> left out because the folder reader would not serve them as an element, or
        /// because another file holds the same id; its count is the unread count, apart from the hidden one. Nothing is added when <paramref name="includeHidden"/>
        /// is on.
        /// </param>
        /// <returns>The entry names written, in order.</returns>
        /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
        /// <exception cref="OWFolderFormatException">As the overload above.</exception>
        /// <exception cref="ArgumentException"><paramref name="archivePath"/> is inside the folder.</exception>
        public static List<string> Pack(string worldFolder, string archivePath, bool keepApiBlock,
            bool includePrivateRecords, bool includeHidden, ICollection<string> hiddenLeftOut = null,
            ICollection<string> unreadLeftOut = null)
            => Pack(worldFolder, archivePath, new OWWorldArchivePackOptions
            {
                KeepApiBlock = keepApiBlock,
                IncludePrivateRecords = includePrivateRecords,
                IncludeHidden = includeHidden,
                HiddenLeftOut = hiddenLeftOut,
                UnreadLeftOut = unreadLeftOut,
            });

        /// <summary>
        /// Packs a world folder into an <c>.owworld</c>, every choice in one options object: the other overloads' choices,
        /// and whether the entries are stored for a player that cannot inflate
        /// (<see cref="OWWorldArchivePackOptions.StoreForWebPlayers"/>).
        /// </summary>
        /// <param name="worldFolder">Directory containing <c>world.json</c>.</param>
        /// <param name="archivePath">The archive to write. Replaced if it exists. Must not be inside the folder.</param>
        /// <param name="options">The choices. Null packs as <see cref="Pack(string, string, bool)"/> does by default.</param>
        /// <returns>The entry names written, in order.</returns>
        /// <remarks>
        /// With the defaults the bytes are the other overloads' own: every one of them packs through this one. Stored or
        /// not, the entries, their order, the marker first and every stamp are the same; only each entry's method, and so
        /// its data and sizes, differ.
        /// </remarks>
        /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
        /// <exception cref="OWFolderFormatException">As <see cref="Pack(string, string, bool, bool)"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="archivePath"/> is inside the folder.</exception>
        public static List<string> Pack(string worldFolder, string archivePath, OWWorldArchivePackOptions options)
        {
            options = options ?? new OWWorldArchivePackOptions();
            var includeHidden = options.IncludeHidden;
            var keepApiBlock = options.KeepApiBlock && includeHidden; // a share never carries the key (the README, "Handing a world on")
            var hiddenLeftOut = options.HiddenLeftOut;
            var unreadLeftOut = options.UnreadLeftOut;
            var deflate = !options.StoreForWebPlayers;

            if (string.IsNullOrEmpty(worldFolder)) throw new ArgumentNullException(nameof(worldFolder));
            if (string.IsNullOrEmpty(archivePath)) throw new ArgumentNullException(nameof(archivePath));

            var root = FullDirectory(worldFolder);
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException($"No world folder at '{worldFolder}'.");

            var archive = Path.GetFullPath(archivePath);
            if (IsUnder(archive, root))
            {
                throw new ArgumentException(
                    $"The archive '{archivePath}' would be written inside the world folder it packs. Pack writes "
                    + "only the archive, never into the folder.", nameof(archivePath));
            }

            // §4.8 (ruled 2026-11-25): a folder its own reader refuses is never packed, so the file system's fold never
            // turns Elements/ into elements/ in the archive (NTFS, APFS), nor packs a world without it (ext4).
            OWFixedNames.RefuseFolder(root);
            var worldBytes = WorldJsonBytes(root, keepApiBlock);
            if (!options.IncludeAuthorFields) worldBytes = Without(WorldWays, worldBytes) ?? worldBytes;
            // What is judged is what is written: the bytes of each file read to decide what travels, so one hidden or saved
            // meanwhile never leaves with what it held at a second read.
            var judged = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            var plan = PackPlan(root, options.IncludePrivateRecords, judged);
            if (!includeHidden)
            {
                var reads = ReadForShare(root, plan, worldBytes, judged);
                plan.RemoveAll(entry =>
                {
                    switch (reads[entry.relative])
                    {
                        case ShareRead.Hidden:
                            hiddenLeftOut?.Add(entry.relative);
                            return true;
                        case ShareRead.Unread:
                            unreadLeftOut?.Add(entry.relative);
                            return true;
                        case ShareRead.Unnamed:
                            options.MediaLeftOut?.Add(entry.relative);
                            return true;
                        default:
                            return false;
                    }
                });
            }

            var top = Path.GetFileName(root);
            if (string.IsNullOrEmpty(top)) top = "world";

            // Folder spec §4.7: a writer never emits a file its reader refuses for a name (OW-16 to OW-19, OW-22), so the
            // names about to be written go through the reader's own checks first, and nothing is written on a fault.
            var entryNames = new List<string>(plan.Count + 1) { MarkerEntry };
            entryNames.AddRange(plan.Select(entry => top + "/" + entry.relative));
            var nameFault = EntryNamesFault(entryNames, out var nameReason);
            if (nameFault != null) throw new OWFolderFormatException(nameReason, nameFault);

            var dir = Path.GetDirectoryName(archive);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var written = new List<string>(plan.Count + 1);
            using (var stream = new FileStream(OWDiskPath.ToOpen(archive), FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var zip = new ZipWriter(stream);
                zip.Add(MarkerEntry, MediaTypeBytes, deflate: false);
                written.Add(MarkerEntry);

                foreach (var (relative, source) in plan)
                {
                    var name = top + "/" + relative;
                    if (relative == WorldFile) judged[relative] = worldBytes;
                    if (!judged.TryGetValue(relative, out var bytes)) bytes = File.ReadAllBytes(OWDiskPath.ToOpen(source));
                    if (!options.IncludeAuthorFields && IsUnderElementFolders(relative))
                    {
                        var bare = Without(OWElementTypes.AuthorFields, bytes);
                        if (bare != null)
                        {
                            bytes = bare;
                            options.AuthorFieldsLeftOut?.Add(relative);
                        }
                    }

                    zip.Add(name, bytes, deflate);
                    written.Add(name);
                }

                zip.Finish();
            }

            return written;
        }

        /// <summary>
        /// A zip writer for <see cref="Pack"/>: each entry's bytes whole, so its sizes and CRC-32 go in its local header
        /// (no data descriptor), every entry stamped <see cref="EntryTime"/>, no extra field below zip64's limits.
        /// </summary>
        /// <remarks>
        /// The layout is APPNOTE 6.3.10's: local header and data per entry, then the central directory, then the end
        /// record; the zip64 end record and its locator before it when the entry count reaches 65,535 or the directory
        /// starts or ends past 4 GiB, and a zip64 extra field on an entry whose size or offset reaches 4 GiB. Version
        /// made by is MS-DOS (host 0), so no Unix mode is claimed for any entry.
        /// </remarks>
        internal sealed class ZipWriter
        {
            private const uint Max32 = 0xFFFFFFFFu;
            private const ushort DosTime = 0;                          // 00:00:00
            private const ushort DosDate = (0 << 9) | (1 << 5) | 1;    // 1980-01-01
            private const ushort Utf8Flag = 1 << 11;

            private readonly Stream _out;
            private readonly List<Entry> _entries = new List<Entry>();
            private long _offset;

            private sealed class Entry
            {
                public byte[] Name;
                public ushort Flags;
                public ushort Method;
                public uint Crc;
                public long Compressed;
                public long Size;
                public long Offset;
            }

            public ZipWriter(Stream output) => _out = output;

            public void Add(string name, byte[] bytes, bool deflate)
            {
                deflate &= bytes.Length > 0; // an empty file is stored: no deflate stream to depend on
                var entry = new Entry
                {
                    Name = Encoding.UTF8.GetBytes(name),
                    Method = (ushort)(deflate ? 8 : 0),
                    Crc = ~Crc32Update(Crc32Start, bytes, bytes.Length),
                    Size = bytes.Length,
                    Offset = _offset,
                };
                if (entry.Name.Length != name.Length) entry.Flags = Utf8Flag; // more bytes than units: not ASCII

                var data = bytes;
                if (deflate)
                {
                    using (var packed = new MemoryStream())
                    {
                        using (var deflater = new DeflateStream(packed, CompressionLevel.Optimal, leaveOpen: true))
                            deflater.Write(bytes, 0, bytes.Length);
                        data = packed.ToArray();
                    }
                }

                entry.Compressed = data.Length;

                var big = entry.Size >= Max32 || entry.Compressed >= Max32;
                var header = new BinaryWriter(new MemoryStream(), Encoding.UTF8);
                header.Write(0x04034b50u);
                header.Write((ushort)(big ? 45 : 20));
                header.Write(entry.Flags);
                header.Write(entry.Method);
                header.Write(DosTime);
                header.Write(DosDate);
                header.Write(entry.Crc);
                header.Write(big ? Max32 : (uint)entry.Compressed);
                header.Write(big ? Max32 : (uint)entry.Size);
                header.Write((ushort)entry.Name.Length);
                header.Write((ushort)(big ? 20 : 0));
                header.Write(entry.Name);
                if (big)
                {
                    header.Write((ushort)0x0001);
                    header.Write((ushort)16);
                    header.Write(entry.Size);
                    header.Write(entry.Compressed);
                }

                Emit(header);
                _out.Write(data, 0, data.Length);
                _offset += data.Length;
                _entries.Add(entry);
            }

            public void Finish()
            {
                var start = _offset;
                foreach (var entry in _entries)
                {
                    var extra = new List<long>();
                    if (entry.Size >= Max32) extra.Add(entry.Size);
                    if (entry.Compressed >= Max32) extra.Add(entry.Compressed);
                    if (entry.Offset >= Max32) extra.Add(entry.Offset);

                    var record = new BinaryWriter(new MemoryStream(), Encoding.UTF8);
                    record.Write(0x02014b50u);
                    record.Write((ushort)(extra.Count > 0 ? 45 : 20)); // made by: MS-DOS host, this version
                    record.Write((ushort)(extra.Count > 0 ? 45 : 20));
                    record.Write(entry.Flags);
                    record.Write(entry.Method);
                    record.Write(DosTime);
                    record.Write(DosDate);
                    record.Write(entry.Crc);
                    record.Write(entry.Compressed >= Max32 ? Max32 : (uint)entry.Compressed);
                    record.Write(entry.Size >= Max32 ? Max32 : (uint)entry.Size);
                    record.Write((ushort)entry.Name.Length);
                    record.Write((ushort)(extra.Count == 0 ? 0 : 4 + 8 * extra.Count));
                    record.Write((ushort)0); // comment
                    record.Write((ushort)0); // disk
                    record.Write((ushort)0); // internal attributes
                    record.Write(0u);        // external attributes
                    record.Write(entry.Offset >= Max32 ? Max32 : (uint)entry.Offset);
                    record.Write(entry.Name);
                    if (extra.Count > 0)
                    {
                        record.Write((ushort)0x0001);
                        record.Write((ushort)(8 * extra.Count));
                        foreach (var value in extra) record.Write(value);
                    }

                    Emit(record);
                }

                var size = _offset - start;
                var count = _entries.Count;
                var zip64 = count >= 0xFFFF || start >= Max32 || size >= Max32 || _offset >= Max32;
                var end = new BinaryWriter(new MemoryStream(), Encoding.UTF8);
                if (zip64)
                {
                    var record = _offset;
                    end.Write(0x06064b50u);
                    end.Write(44L);           // the record's size after this field
                    end.Write((ushort)45);
                    end.Write((ushort)45);
                    end.Write(0u);            // this disk
                    end.Write(0u);            // the directory's disk
                    end.Write((long)count);
                    end.Write((long)count);
                    end.Write(size);
                    end.Write(start);

                    end.Write(0x07064b50u);
                    end.Write(0u);            // the zip64 end record's disk
                    end.Write(record);
                    end.Write(1u);            // disks
                }

                end.Write(0x06054b50u);
                end.Write((ushort)0);
                end.Write((ushort)0);
                end.Write((ushort)Math.Min(count, 0xFFFF));
                end.Write((ushort)Math.Min(count, 0xFFFF));
                end.Write(size >= Max32 ? Max32 : (uint)size);
                end.Write(start >= Max32 ? Max32 : (uint)start);
                end.Write((ushort)0); // comment
                Emit(end);
                _out.Flush();
            }

            private void Emit(BinaryWriter writer)
            {
                writer.Flush();
                var buffer = (MemoryStream)writer.BaseStream;
                _out.Write(buffer.GetBuffer(), 0, (int)buffer.Length);
                _offset += buffer.Length;
            }
        }

        /// <summary>
        /// What <see cref="Pack"/> would write: each file's path inside the world (forward slashes) and on disk, in
        /// code point order. Reads directory listings, and <c>records/RECORDS.json</c> unless private records go too; its
        /// bytes go to <paramref name="judged"/>, when given, by its path inside the world.
        /// </summary>
        internal static List<(string relative, string source)> PackPlan(string worldFolder,
            bool includePrivateRecords = false, Dictionary<string, byte[]> judged = null)
        {
            var root = FullDirectory(worldFolder);
            var plan = new List<(string relative, string source)> { (WorldFile, Path.Combine(root, WorldFile)) };

            foreach (var folder in ContentFolders)
            {
                var dir = Path.Combine(root, folder);
                RefuseLink(dir, folder);
                if (Directory.Exists(dir)) Collect(dir, folder, plan);
            }

            var records = Path.Combine(root, RecordsFolder);
            RefuseLink(records, RecordsFolder);
            if (Directory.Exists(records))
            {
                var links = OWDiskLink.In(records);
                RefuseLink(links, RecordsManifest, RecordsFolder);
                var leftOut = includePrivateRecords ? null : PrivateProducers(records, links, judged);
                foreach (var file in Directory.GetFiles(records))
                {
                    var name = Path.GetFileName(file);
                    if (IsOsJunk(name)) continue;
                    RefuseLink(links, name, RecordsFolder); // before IsUnityMeta, which opens it
                    if (!IsUnityMeta(records, name)) plan.Add((RecordsFolder + "/" + name, file));
                }

                foreach (var sub in Directory.GetDirectories(records))
                {
                    var name = Path.GetFileName(sub);
                    if (IsOsJunk(name)) continue;
                    if (leftOut != null && leftOut.Contains(Fold(name))) continue;
                    RefuseLink(links, name, RecordsFolder);
                    CollectRecords(sub, RecordsFolder + "/" + name, plan);
                }
            }

            // By code point, never the file system's order: NTFS lists case-insensitively, ext4 in hash order, and
            // the archive's bytes must not depend on which one packed it.
            plan.Sort((a, b) => CompareByCodePoint(a.relative, b.relative));
            return plan;
        }

        /// <summary>
        /// Refuses a pack where a file or folder it carries is a link: the archive holds the folder, not what a link leads
        /// to (<see cref="OWDiskLink"/>). Never asked of a name the pack leaves out, and never of the folder a caller gives.
        /// </summary>
        /// <exception cref="OWFolderFormatException">Its reason <see cref="OWWorldArchiveReason.Link"/>; nothing is written.</exception>
        private static void RefuseLink(string path, string relative)
        {
            if (OWDiskLink.Is(path)) throw IsLink(relative);
        }

        /// <summary>The same of a name in a folder listed, whose <paramref name="links"/> are known.</summary>
        private static void RefuseLink(HashSet<string> links, string name, string relativeFolder)
        {
            if (links.Contains(name)) throw IsLink(relativeFolder + "/" + name);
        }

        private static OWFolderFormatException IsLink(string relative)
            => new OWFolderFormatException(OWWorldArchiveReason.Link,
                $"'{relative}' in the folder is a link; the archive holds files only.");

        /// <summary>What a share's read of a planned file found (folder spec §4.8).</summary>
        internal enum ShareRead
        {
            /// <summary><c>world.json</c>, a file under <c>records/</c>, or one under <c>media/</c> that something in the share names: a share carries it.</summary>
            NotAnElementFile,

            /// <summary>Served by the folder reader as an element, no mark found: a share carries it.</summary>
            Visible,

            /// <summary>Served as an element carrying the mark or a doubt: a share leaves it out, counted as hidden.</summary>
            Hidden,

            /// <summary>Under the two folders and not served as an element, or one of several files of an id: left out, counted apart.</summary>
            Unread,

            /// <summary>Under <c>media/</c>, and nothing that travels names it: left out, counted apart.</summary>
            Unnamed,
        }

        /// <summary>
        /// A share's read of every planned file, by the four rules of the schema distribution README's "Handing a world on"
        /// (folder spec §4.8): under <c>elements/</c> and <c>spatial/</c> nothing travels but a file the package's folder
        /// reader serves as an element and that carries no mark (<see cref="ShareRead.Visible"/>); a served element with the
        /// mark or a doubt is <see cref="ShareRead.Hidden"/>; everything else there is <see cref="ShareRead.Unread"/>, a
        /// refusal never an absence. Under <c>media/</c> a file travels only when something that travels names it
        /// (<see cref="ShareRead.Unnamed"/> otherwise). <c>world.json</c> and <c>records/</c> always travel, and what a
        /// record names is not looked for.
        /// </summary>
        /// <remarks>
        /// <para>
        /// "Served" is the folder reader's own verdict, by its own code (<see cref="OWFolderReader.ReadEntries"/>, the
        /// legacy layout included) over the bytes decoded strictly as UTF-8 and holding one JSON value by JSON's own
        /// grammar: so no id, an empty id, one that is not a text, a text that is not one JSON value, a number the reader
        /// cannot hold and a byte that is not UTF-8 are all unread. Only a <c>.json</c> file directly in a folder named for
        /// one of the 22 types (<see cref="OWElementTypes.Slugs"/>) under <c>elements/</c>, or one of the four legacy ones
        /// under <c>spatial/</c>, is offered to it: a <c>notes.txt</c>, a file in a deeper folder (a hidden element's file
        /// moved into <c>old/</c> by hand), a file directly in the layout folder, a folder no type names and a name spelled
        /// <c>.JSON</c> (which the archive reader never serves) are unread.
        /// </para>
        /// <para>
        /// Of several files of one id the one the reader serves travels, and the others are unread. As soon as one of them
        /// is hidden none travels, wherever they sit and whichever comes first: the share cannot say which file's mark is
        /// the element's. All of them are then unread.
        /// </para>
        /// <para>
        /// Each file is read once. The bytes of every one read here, an element file or the note of a Map's picture, go to
        /// <paramref name="judged"/>, and the pack writes those; <paramref name="worldBytes"/> is <c>world.json</c> as it
        /// travels. A picture or a record is not read here: nothing in it is judged.
        /// </para>
        /// </remarks>
        private static Dictionary<string, ShareRead> ReadForShare(string root, List<(string relative, string source)> plan,
            byte[] worldBytes, Dictionary<string, byte[]> judged)
        {
            var reads = new Dictionary<string, ShareRead>(StringComparer.Ordinal);
            var texts = new Dictionary<string, string>(StringComparer.Ordinal);
            var media = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (relative, source) in plan)
            {
                var parts = relative.Split('/');
                if (parts[0] == "media")
                {
                    media[relative] = source;
                    reads[relative] = ShareRead.Unnamed; // until something that travels names it
                    continue;
                }

                if (parts[0] != "elements" && parts[0] != "spatial")
                {
                    reads[relative] = ShareRead.NotAnElementFile;
                    continue;
                }

                reads[relative] = ShareRead.Unread; // until the folder reader serves it as an element
                if (!IsElementPlace(parts)) continue;
                var text = StrictText(ReadOnce(relative, source, judged));
                texts[relative] = text != null && IsOneJsonValue(text) ? text : null;
            }

            texts[WorldFile] = WorldText(worldBytes);
            var read = OWFolderReader.ReadEntries(texts, includeLegacySpatial: true, source: root);
            var served = read.Elements.Concat(read.LegacyElements).ToList();

            // A file the reader passes over for its id alone is named with that id; it is read here for its own mark.
            var several = new HashSet<string>(StringComparer.Ordinal);
            var hidden = new HashSet<string>(served.Where(e => OWPayload.IsHidden(e.Body)).Select(e => e.Id), StringComparer.Ordinal);
            foreach (var other in read.Skipped.Where(s => s.Id != null))
            {
                several.Add(other.Id);
                if (OWPayload.IsHidden(OWFolderWriter.Parse(texts[other.Path]))) hidden.Add(other.Id);
            }

            var stay = new List<OWFolderElement>();
            foreach (var element in served)
            {
                if (!hidden.Contains(element.Id))
                {
                    reads[element.Path] = ShareRead.Visible;
                    stay.Add(element);
                }
                else if (!several.Contains(element.Id))
                {
                    reads[element.Path] = ShareRead.Hidden;
                }
            }

            if (media.Count == 0) return reads;
            var named = MediaNamedIn(new[] { read.World }.Concat(stay.Select(e => e.Body)), media.Keys);
            named.UnionWith(MapPictures(stay, media, judged));
            foreach (var path in named) reads[path] = ShareRead.NotAnElementFile;
            return reads;
        }

        // -- What of media/ a share carries ------------------------------------

        private const string MediaPrefix = "media/";

        /// <summary>The note beside a picture <c>&lt;id&gt;</c> is <c>&lt;id&gt;.meta.json</c>, whose <c>filename</c> is the picture's.</summary>
        private const string NoteSuffix = ".meta.json";

        /// <summary>
        /// Those of <paramref name="paths"/>, each under <c>media/</c>, that stand anywhere in a string value of the
        /// <paramref name="bodies"/>, however deep it sits; never in a key.
        /// </summary>
        /// <remarks>
        /// A text is read percent-decoded, which leaves every path in it that holds no percent sign itself, and as written
        /// for the paths that hold one. Each reading names its own files, and at each place a reading says <c>media/</c> it
        /// names one, the longest that fits there: <c>media/gate.png.jpg</c> does not name <c>media/gate.png</c>.
        /// </remarks>
        private static HashSet<string> MediaNamedIn(IEnumerable<JObject> bodies, ICollection<string> paths)
        {
            var named = new HashSet<string>(StringComparer.Ordinal);
            var decoded = new PathFinder(paths);
            var asWritten = new PathFinder(paths.Where(p => p.IndexOf('%') >= 0));
            var stack = new Stack<JToken>(bodies);
            while (stack.Count > 0)
            {
                var token = stack.Pop();
                if (token is JContainer container)
                {
                    foreach (var child in container.Children()) stack.Push(child);
                }
                else if (token.Type == JTokenType.String)
                {
                    var text = (string)token;
                    if (text.IndexOf('%') < 0)
                    {
                        decoded.AddNamedIn(text, named);
                        continue;
                    }

                    decoded.AddNamedIn(PercentDecoded(text), named);
                    asWritten.AddNamedIn(text, named);
                }
            }

            return named;
        }

        /// <summary>
        /// Finds, at each place a text says <c>media/</c>, the longest of its paths that fits there, by a search among the
        /// sorted paths: the work grows with the texts, never with texts times paths.
        /// </summary>
        private sealed class PathFinder
        {
            private readonly string[] _order;
            private readonly int[] _shorter; // each path's longest beginning that is a path too, or -1
            private readonly int _longest;

            public PathFinder(IEnumerable<string> paths)
            {
                _order = paths.ToArray();
                Array.Sort(_order, StringComparer.Ordinal);
                _shorter = new int[_order.Length];
                for (var i = 0; i < _order.Length; i++)
                {
                    _longest = Math.Max(_longest, _order[i].Length);
                    var before = i - 1;
                    while (before >= 0 && !_order[i].StartsWith(_order[before], StringComparison.Ordinal)) before = _shorter[before];
                    _shorter[i] = before;
                }
            }

            public void AddNamedIn(string text, HashSet<string> named)
            {
                if (_order.Length == 0) return;
                for (var at = text.IndexOf(MediaPrefix, StringComparison.Ordinal); at >= 0;
                     at = text.IndexOf(MediaPrefix, at + 1, StringComparison.Ordinal))
                {
                    // The last path that does not sort after the text from here, or the first that fits among its beginnings.
                    int low = 0, high = _order.Length;
                    while (low < high)
                    {
                        var mid = (low + high) / 2;
                        if (string.CompareOrdinal(_order[mid], 0, text, at, _longest) <= 0) low = mid + 1;
                        else high = mid;
                    }

                    var near = low - 1;
                    while (near >= 0 && string.CompareOrdinal(text, at, _order[near], 0, _order[near].Length) != 0) near = _shorter[near];
                    if (near >= 0) named.Add(_order[near]);
                }
            }
        }

        /// <summary>
        /// A text with its percent escapes read as UTF-8. A percent sign that begins no escape stays as it is, and bytes that
        /// are not UTF-8 become U+FFFD.
        /// </summary>
        private static string PercentDecoded(string text)
        {
            var made = new StringBuilder(text.Length);
            var run = new List<byte>();
            for (var i = 0; i < text.Length;)
            {
                if (text[i] == '%' && i + 2 < text.Length && Uri.IsHexDigit(text[i + 1]) && Uri.IsHexDigit(text[i + 2]))
                {
                    run.Add((byte)(Uri.FromHex(text[i + 1]) * 16 + Uri.FromHex(text[i + 2])));
                    i += 3;
                    continue;
                }

                if (run.Count > 0) made.Append(Encoding.UTF8.GetString(run.ToArray()));
                run.Clear();
                made.Append(text[i++]);
            }

            if (run.Count > 0) made.Append(Encoding.UTF8.GetString(run.ToArray()));
            return made.ToString();
        }

        /// <summary>
        /// The pictures the Maps among <paramref name="stay"/> hold by id (<c>image_media_id</c>), each with its note, the
        /// two together or neither. Names nothing: an id two or more notes have, a note that is not one JSON object, a
        /// <c>filename</c> that is no text or holds <c>/</c>, a backslash or <c>..</c>, and one no carried file beside the
        /// note has.
        /// </summary>
        private static HashSet<string> MapPictures(List<OWFolderElement> stay, Dictionary<string, string> media,
            Dictionary<string, byte[]> judged)
        {
            var notes = media.Keys.Where(path => path.EndsWith(NoteSuffix, StringComparison.Ordinal))
                .ToLookup(path => path.Substring(path.LastIndexOf('/') + 1, path.Length - path.LastIndexOf('/') - 1 - NoteSuffix.Length),
                    StringComparer.Ordinal);
            var named = new HashSet<string>(StringComparer.Ordinal);
            var ids = stay.Where(e => e.Type == "map").Select(e => e.Body[OWPayload.ImageMediaId])
                .Where(id => id != null && id.Type == JTokenType.String).Select(id => (string)id);
            foreach (var id in ids.Distinct(StringComparer.Ordinal))
            {
                var found = notes[id].ToList();
                if (found.Count != 1) continue;

                var filename = OneJsonObject(StrictText(ReadOnce(found[0], media[found[0]], judged)))?["filename"];
                if (filename == null || filename.Type != JTokenType.String) continue;
                var name = (string)filename;
                if (name.IndexOf('/') >= 0 || name.IndexOf('\\') >= 0 || name.Contains("..")) continue;
                var picture = found[0].Substring(0, found[0].LastIndexOf('/') + 1) + name;
                if (!media.ContainsKey(picture)) continue;
                named.Add(found[0]);
                named.Add(picture);
            }

            return named;
        }

        /// <summary>The one JSON object a text is, by JSON's own grammar, or null: no JSON, another value, or one the reader refuses.</summary>
        private static JObject OneJsonObject(string text)
        {
            if (text == null || !IsOneJsonValue(text)) return null;
            try
            {
                return OWFolderWriter.Parse(text);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return null; // not an object, or a number the reader cannot hold
            }
        }

        /// <summary>
        /// A path a folder reader serves an element from: a <c>.json</c> file (as written) directly in a folder of
        /// <c>elements/</c> named for one of the 22 types, or of <c>spatial/</c> named for one of the four legacy ones.
        /// </summary>
        private static bool IsElementPlace(string[] parts)
            => parts.Length == 3 && parts[2].EndsWith(".json", StringComparison.Ordinal)
               && (parts[0] == "elements" ? Array.IndexOf(OWElementTypes.Slugs, parts[1]) >= 0
                   : Array.IndexOf(OWFolderReader.LegacySpatialTypes, parts[1]) >= 0);

        /// <summary>
        /// A file's bytes, kept in <paramref name="judged"/> for the writing; null when it cannot be read, which the folder
        /// reader takes as a file it could not read.
        /// </summary>
        private static byte[] ReadOnce(string relative, string source, Dictionary<string, byte[]> judged)
        {
            try
            {
                return judged[relative] = File.ReadAllBytes(OWDiskPath.ToOpen(source));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Bytes decoded strictly as UTF-8, a byte order mark read past; null when there are none or they are not UTF-8.</summary>
        private static string StrictText(byte[] bytes)
        {
            if (bytes == null) return null;
            try
            {
                var text = StrictUtf8.GetString(bytes);
                return text.Length > 0 && text[0] == '﻿' ? text.Substring(1) : text;
            }
            catch (ArgumentException)
            {
                return null; // DecoderFallbackException: not UTF-8
            }
        }

        // -- Author fields ----------------------------------------------------

        /// <summary>
        /// What of <c>world.json</c> goes with the elements' author fields (<see cref="OWElementTypes.AuthorFields"/>,
        /// <see cref="OWWorldArchivePackOptions.IncludeAuthorFields"/>): how many elements came in by which way, which a
        /// server tells a visitor of the world that was read and which says nothing of the copy. No other key: an author
        /// field's name is no field of a World, so a <c>created_by</c> there is its writer's own and stays.
        /// </summary>
        private static readonly string[] WorldWays = { "came_in" };

        /// <summary>The deepest nesting the TypeScript SDK reads (its <c>OUTSIDE_JSON_MAX_DEPTH</c>): an object or array at the top is 1.</summary>
        private const int OutsideJsonMaxDepth = OWJson.MaxDepth;

        /// <summary>Whether a path inside the world sits under <c>elements/</c> or the legacy <c>spatial/</c>, as written.</summary>
        private static bool IsUnderElementFolders(string relative)
            => relative.StartsWith("elements/", StringComparison.Ordinal) || relative.StartsWith("spatial/", StringComparison.Ordinal);

        /// <summary>
        /// A file without the <paramref name="fields"/> it holds, in the folder's own form
        /// (<see cref="OWFolderWriter.Serialize"/>, UTF-8 with no byte order mark), or null when its bytes travel as they
        /// are: it holds none of them at its top level, or it is not one JSON object as the TypeScript SDK reads a file
        /// it did not write (<c>parseOutsideJson</c>), or a rewrite would write a number other than the one
        /// <c>JSON.stringify</c> writes for it.
        /// </summary>
        /// <remarks>
        /// <para>
        /// "One JSON object": strict UTF-8 with a byte order mark read past, then JSON's own grammar
        /// (<see cref="IsOneJsonValue"/>), since Newtonsoft also reads comments, single quotes, bare names, trailing
        /// commas, <c>NaN</c>, a leading zero and a raw control character inside a string, none of which
        /// <c>JSON.parse</c> takes; then <see cref="OWFolderWriter.Parse"/>, which reads every double exactly and refuses
        /// a number no double holds (<see cref="OWNumberOutOfRangeException"/>). Newtonsoft's reader stops at 64 levels
        /// of nesting where the TypeScript SDK reads to 200: a file between the two keeps its bytes here (an open
        /// difference, kept as it is).
        /// </para>
        /// <para>
        /// Numbers: a double is read exactly and written as <c>JSON.stringify</c> writes it, so it never stops a
        /// rewrite. An integer is kept as an integer by the reader and written as read, where JavaScript reads it as a
        /// double: past 2^53 the two can differ (<c>12345678901234567891</c>, which JavaScript writes
        /// <c>12345678901234567000</c>). A file holding such an integer keeps its bytes, so this writer never writes a
        /// value the file does not hold, nor one the TypeScript SDK would write differently.
        /// </para>
        /// <para>
        /// Strings: a <c>\u</c> escape of a lone surrogate (<c>"\ud800x"</c>) is read by Newtonsoft as U+FFFD, where
        /// <c>JSON.parse</c> keeps it and the TypeScript SDK writes it back escaped; a file holding one keeps its bytes
        /// (<see cref="HoldsLoneSurrogateEscape"/>).
        /// </para>
        /// <para>
        /// A key the file gives twice keeps its first place and its last value, as <c>JSON.parse</c> reads it. Keys keep
        /// the order they came in, an integer-like key too (where <c>JSON.stringify</c> would put it first).
        /// </para>
        /// </remarks>
        private static byte[] Without(string[] fields, byte[] bytes)
        {
            var text = StrictText(bytes);
            var doc = OneJsonObject(text);
            if (doc == null || HoldsLoneSurrogateEscape(text)) return null;

            var present = fields.Where(field => doc.Property(field) != null).ToList();
            if (present.Count == 0 || !EveryNumberAsJavaScriptWritesIt(doc)) return null;

            foreach (var field in present) doc.Remove(field);
            return new UTF8Encoding(false).GetBytes(OWFolderWriter.Serialize(doc));
        }

        /// <summary>
        /// Whether every integer in <paramref name="token"/> is written back as <c>JSON.stringify</c> writes it after
        /// <c>JSON.parse</c>: its text is the ECMAScript spelling of the nearest double (<see cref="OWJsNumber"/>).
        /// Doubles are not looked at: the reader reads them exactly, and the writer spells them as ECMAScript does.
        /// </summary>
        private static bool EveryNumberAsJavaScriptWritesIt(JToken token)
        {
            var stack = new Stack<JToken>();
            stack.Push(token);
            while (stack.Count > 0)
            {
                var item = stack.Pop();
                if (item is JContainer container)
                {
                    foreach (var child in container.Children()) stack.Push(child);
                }
                else if (item.Type == JTokenType.Integer)
                {
                    var value = ((JValue)item).Value;
                    var text = value is BigInteger big
                        ? big.ToString(CultureInfo.InvariantCulture)
                        : Convert.ToString(value, CultureInfo.InvariantCulture);
                    if (!OWJsNumber.TryParse(text, 0, text.Length, out var asDouble) || OWJsNumber.Format(asDouble) != text)
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Whether <paramref name="text"/> is one JSON value by RFC 8259's grammar, with nothing after it but JSON's
        /// white space (space, tab, LF, CR), nested at most <see cref="OutsideJsonMaxDepth"/> deep: what
        /// <c>JSON.parse</c> reads, and the TypeScript SDK's line on depth. No value is built.
        /// </summary>
        internal static bool IsOneJsonValue(string text)
        {
            var i = 0;
            var tooDeep = false;
            SkipJsonWhite(text, ref i);
            if (!JsonValueAt(text, ref i, 1, ref tooDeep)) return false;
            SkipJsonWhite(text, ref i);
            return i == text.Length;
        }

        /// <summary>
        /// Whether <paramref name="text"/>, read from its start, nests an object or array past
        /// <see cref="OutsideJsonMaxDepth"/> before any fault of RFC 8259's grammar: the refusal a reader names
        /// <see cref="OWJson.TooDeep"/>. A text that breaks the grammar first is not too deep but not JSON.
        /// </summary>
        internal static bool IsTooDeep(string text)
        {
            if (text == null) return false;
            var i = 0;
            var tooDeep = false;
            SkipJsonWhite(text, ref i);
            JsonValueAt(text, ref i, 1, ref tooDeep);
            return tooDeep;
        }

        private static void SkipJsonWhite(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
        }

        /// <summary>One value from <paramref name="i"/>; <paramref name="depth"/> is the depth an object or array here would have.</summary>
        private static bool JsonValueAt(string s, ref int i, int depth, ref bool tooDeep)
        {
            if (i >= s.Length) return false;
            switch (s[i])
            {
                case '{':
                case '[':
                {
                    if (depth > OutsideJsonMaxDepth)
                    {
                        tooDeep = true;
                        return false;
                    }

                    var close = s[i] == '{' ? '}' : ']';
                    var isObject = close == '}';
                    i++;
                    SkipJsonWhite(s, ref i);
                    if (i < s.Length && s[i] == close)
                    {
                        i++;
                        return true;
                    }

                    while (true)
                    {
                        if (isObject)
                        {
                            if (i >= s.Length || s[i] != '"' || !JsonStringAt(s, ref i)) return false;
                            SkipJsonWhite(s, ref i);
                            if (i >= s.Length || s[i] != ':') return false;
                            i++;
                            SkipJsonWhite(s, ref i);
                        }

                        if (!JsonValueAt(s, ref i, depth + 1, ref tooDeep)) return false;
                        SkipJsonWhite(s, ref i);
                        if (i >= s.Length) return false;
                        if (s[i] == close)
                        {
                            i++;
                            return true;
                        }

                        if (s[i] != ',') return false;
                        i++;
                        SkipJsonWhite(s, ref i);
                    }
                }
                case '"':
                    return JsonStringAt(s, ref i);
                case 't':
                    return JsonWordAt(s, ref i, "true");
                case 'f':
                    return JsonWordAt(s, ref i, "false");
                case 'n':
                    return JsonWordAt(s, ref i, "null");
                default:
                    return JsonNumberAt(s, ref i);
            }
        }

        private static bool JsonWordAt(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) return false;
            i += word.Length;
            return true;
        }

        /// <summary>A string from its opening quote: no raw character below U+0020, and only JSON's escapes.</summary>
        private static bool JsonStringAt(string s, ref int i)
        {
            i++;
            while (i < s.Length)
            {
                var c = s[i++];
                if (c == '"') return true;
                if (c < ' ') return false;
                if (c != '\\') continue;
                if (i >= s.Length) return false;
                var e = s[i++];
                if (e == 'u')
                {
                    if (i + 4 > s.Length) return false;
                    for (var k = 0; k < 4; k++, i++)
                        if (!Uri.IsHexDigit(s[i])) return false;
                }
                else if (e != '"' && e != '\\' && e != '/' && e != 'b' && e != 'f' && e != 'n' && e != 'r' && e != 't')
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>A number: <c>-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?</c>.</summary>
        private static bool JsonNumberAt(string s, ref int i)
        {
            if (i < s.Length && s[i] == '-') i++;
            if (i >= s.Length) return false;
            if (s[i] == '0') i++;
            else if (s[i] >= '1' && s[i] <= '9') SkipDigits(s, ref i);
            else return false;

            if (i < s.Length && s[i] == '.')
            {
                i++;
                if (!SkipDigits(s, ref i)) return false;
            }

            if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
            {
                i++;
                if (i < s.Length && (s[i] == '+' || s[i] == '-')) i++;
                if (!SkipDigits(s, ref i)) return false;
            }

            return true;
        }

        /// <summary>Past a run of ASCII digits; false when there was none.</summary>
        private static bool SkipDigits(string s, ref int i)
        {
            var start = i;
            while (i < s.Length && s[i] >= '0' && s[i] <= '9') i++;
            return i > start;
        }

        /// <summary>
        /// Whether a string in <paramref name="s"/> (one JSON value, <see cref="IsOneJsonValue"/>) holds a <c>\u</c>
        /// escape of a surrogate that is not one half of an escaped pair (<c>"\ud800x"</c>). Newtonsoft reads a lone high
        /// one as U+FFFD, where <c>JSON.parse</c> keeps it, so a rewrite would write a string the file does not hold.
        /// </summary>
        private static bool HoldsLoneSurrogateEscape(string s)
        {
            var inString = false;
            var pendingHigh = false; // the string's last character was an escaped high surrogate
            for (var i = 0; i < s.Length; i++)
            {
                var c = s[i];
                if (!inString)
                {
                    if (c == '"') inString = true;
                    continue;
                }

                if (c == '\\' && s[i + 1] == 'u')
                {
                    var unit = int.Parse(s.Substring(i + 2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
                    i += 5;
                    if (unit >= 0xDC00 && unit <= 0xDFFF)
                    {
                        if (!pendingHigh) return true;
                        pendingHigh = false;
                        continue;
                    }

                    if (pendingHigh) return true;
                    pendingHigh = unit >= 0xD800 && unit <= 0xDBFF;
                    continue;
                }

                if (pendingHigh) return true;
                if (c == '\\') i++; // a two-character escape: its second character is no quote
                else if (c == '"') inString = false;
            }

            return pendingHigh;
        }

        /// <summary>
        /// Orders two names by code point, which is the order of their UTF-8 bytes (folder spec §4.7, OW-13), where
        /// <see cref="string.CompareOrdinal(string, string)"/> orders UTF-16 code units.
        /// </summary>
        /// <remarks>
        /// The two differ only where a surrogate (a code point past U+FFFF, such as an emoji) meets a unit from
        /// U+E000 to U+FFFF (a fullwidth letter, a private-use character): UTF-16 puts the surrogate first, code point
        /// order puts it last. Shifting the surrogates above that range and that range down below them gives code
        /// point order unit by unit, with no decoding.
        /// </remarks>
        private static int CompareByCodePoint(string a, string b)
        {
            var shared = Math.Min(a.Length, b.Length);
            for (var i = 0; i < shared; i++)
            {
                if (a[i] != b[i]) return InCodePointOrder(a[i]) - InCodePointOrder(b[i]);
            }

            return a.Length - b.Length;
        }

        private static int InCodePointOrder(char unit)
            => unit < 0xD800 ? unit : unit >= 0xE000 ? unit - 0x800 : unit + 0x2000;

        private static void Collect(string dir, string relative, List<(string relative, string source)> into)
        {
            var links = OWDiskLink.In(dir);
            foreach (var file in Directory.GetFiles(dir))
            {
                var name = Path.GetFileName(file);
                if (IsToolLitter(name) || IsOsJunk(name) || name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                RefuseLink(links, name, relative);
                into.Add((relative + "/" + name, file));
            }

            foreach (var sub in Directory.GetDirectories(dir))
            {
                var name = Path.GetFileName(sub);
                if (IsToolLitter(name) || IsOsJunk(name)) continue;
                RefuseLink(links, name, relative);
                Collect(sub, relative + "/" + name, into);
            }
        }

        /// <summary>
        /// <c>records/</c> whole: a producer's files are its own, dot-files and its own <c>.meta</c> files included
        /// (§4.5 rule 6). Only Unity's <c>.meta</c> for a file or folder beside it is left out, since Unity writes it,
        /// not a producer (<see cref="IsUnityMeta"/> tells the two apart), and the operating system's three names
        /// (<see cref="IsOsJunk"/>, OW-4).
        /// </summary>
        private static void CollectRecords(string dir, string relative, List<(string relative, string source)> into)
        {
            var links = OWDiskLink.In(dir);
            foreach (var file in Directory.GetFiles(dir))
            {
                var name = Path.GetFileName(file);
                if (IsOsJunk(name)) continue;
                RefuseLink(links, name, relative); // before IsUnityMeta, which opens it
                if (IsUnityMeta(dir, name)) continue;
                into.Add((relative + "/" + name, file));
            }

            foreach (var sub in Directory.GetDirectories(dir))
            {
                var name = Path.GetFileName(sub);
                if (IsOsJunk(name)) continue;
                RefuseLink(links, name, relative);
                CollectRecords(sub, relative + "/" + name, into);
            }
        }

        /// <summary>
        /// The producers <c>records/RECORDS.json</c> marks <c>"private": true</c> (§4.5 rule 11), each by OW-18's
        /// <see cref="Fold"/>, which is how a directory is matched to its entry (§4.7, OW-8): <c>Fold</c> names
        /// <c>fold/</c>, and a decomposed <c>é</c> the composed one.
        /// </summary>
        /// <remarks>
        /// No manifest means no private producer: a world from before rule 11 packs as it always did. A manifest in another
        /// case (<c>records.json</c>, by the same fold) is not none: with no <c>RECORDS.json</c> beside it the pack is
        /// refused (<see cref="OWWorldArchiveReason.NameCase"/>), since nothing read under its own name says what is
        /// private. The listing answers, never a lookup, which NTFS and APFS serve in any case and ext4 does not; a name
        /// deeper down is a producer's own file. A manifest the
        /// writer cannot read refuses the pack and leaves nothing out by guess, since leaving a producer's notes in by
        /// mistake is the harm the rule is for: one that is not UTF-8 JSON (a byte order mark is read past), not an
        /// array of objects, or marks private an entry whose <c>producer</c> is not one directory name. An entry whose
        /// <c>private</c> is anything but the boolean <c>true</c> marks nothing.
        /// </remarks>
        private static HashSet<string> PrivateProducers(string recordsDir, HashSet<string> links,
            Dictionary<string, byte[]> judged)
        {
            var producers = new HashSet<string>(StringComparer.Ordinal);
            var held = new HashSet<string>(Directory.GetFiles(recordsDir).Select(Path.GetFileName), StringComparer.Ordinal);
            held.UnionWith(links);
            if (!held.Contains(RecordsManifest))
            {
                var key = Fold(RecordsManifest);
                var others = held.Where(name => Fold(name) == key).ToList();
                if (others.Count == 0) return producers;
                others.Sort(OWCodePointComparer.Instance);
                throw new OWFolderFormatException(OWWorldArchiveReason.NameCase,
                    $"{RecordsFolder}/{others[0]} has to be called {RecordsManifest}: under its own name nothing says which "
                    + "records are private. Rename it, or ask for the private records too.");
            }

            var path = Path.Combine(recordsDir, RecordsManifest);

            JArray manifest;
            try
            {
                var bytes = File.ReadAllBytes(OWDiskPath.ToOpen(path));
                if (judged != null) judged[RecordsFolder + "/" + RecordsManifest] = bytes;
                var text = StrictUtf8.GetString(bytes);
                manifest = OWJson.ParseToken(text.Length > 0 && text[0] == (char)0xFEFF ? text.Substring(1) : text) as JArray;
            }
            catch (Exception e)
            {
                throw new OWFolderFormatException(
                    $"{RecordsFolder}/{RecordsManifest} in '{recordsDir}' is not valid JSON, so which records are "
                    + "private cannot be told; fix it, or pack with includePrivateRecords.", e);
            }

            if (manifest == null)
            {
                throw new OWFolderFormatException(
                    $"{RecordsFolder}/{RecordsManifest} in '{recordsDir}' is not a JSON array (folder spec §4.5 rule 3), "
                    + "so which records are private cannot be told; fix it, or pack with includePrivateRecords.");
            }

            foreach (var token in manifest)
            {
                if (!(token is JObject entry))
                {
                    throw new OWFolderFormatException(
                        $"{RecordsFolder}/{RecordsManifest} in '{recordsDir}' holds an entry that is not an object, so "
                        + "which records are private cannot be told; fix it, or pack with includePrivateRecords.");
                }

                if (!(entry["private"] is JValue mark && mark.Type == JTokenType.Boolean && (bool)mark)) continue;

                var name = entry["producer"] is JValue value && value.Type == JTokenType.String ? (string)value : null;
                if (string.IsNullOrEmpty(name) || name == "." || name == ".." || name.IndexOfAny(PathSeparators) >= 0)
                {
                    throw new OWFolderFormatException(
                        $"{RecordsFolder}/{RecordsManifest} in '{recordsDir}' marks private an entry whose producer "
                        + $"({entry["producer"]?.ToString(Newtonsoft.Json.Formatting.None) ?? "none"}) is not one directory name, so "
                        + "which records are private cannot be told; fix it, or pack with includePrivateRecords.");
                }

                producers.Add(Fold(name));
            }

            return producers;
        }

        private static readonly char[] PathSeparators = { '/', '\\' };

        /// <summary>The records manifest at the root of <c>records/</c> (folder spec §4.5 rule 3).</summary>
        private const string RecordsManifest = "RECORDS.json";

        /// <summary>
        /// Unity's own <c>.meta</c>: named after a file or folder beside it, and opening as Unity opens every one it
        /// writes, <c>fileFormatVersion: N</c> then <c>guid: </c> and 32 lowercase hex digits.
        /// </summary>
        /// <remarks>
        /// The name alone is not enough: a producer may keep its own <c>x.meta</c> beside its own <c>x</c> in
        /// <c>records/</c>, and that file travels byte for byte (§4.5 rule 6a). The content tells the two apart
        /// exactly: Unity writes those two lines first in every <c>.meta</c>, for a file or a folder, and no producer
        /// opens a file with Unity's version line and a GUID by accident. Where the folder sits cannot tell them
        /// apart: a world under <c>Assets/</c> holds both kinds side by side, and Unity writes <c>.meta</c> files
        /// under <c>Packages/</c> too. Only the opening bytes are read; a line may end in CRLF (a git checkout's).
        /// </remarks>
        private static bool IsUnityMeta(string dir, string name)
        {
            if (!name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) return false;
            var owner = Path.Combine(dir, name.Substring(0, name.Length - 5));
            if (!File.Exists(owner) && !Directory.Exists(owner)) return false;

            var head = new byte[UnityMetaHeadBytes];
            var count = 0;
            using (var stream = File.OpenRead(OWDiskPath.ToOpen(Path.Combine(dir, name))))
            {
                int read;
                while (count < head.Length && (read = stream.Read(head, count, head.Length - count)) > 0) count += read;
            }

            return UnityMetaHead.IsMatch(Encoding.ASCII.GetString(head, 0, count));
        }

        /// <summary>The two lines that open every <c>.meta</c> Unity writes.</summary>
        private static readonly Regex UnityMetaHead =
            new Regex(@"\AfileFormatVersion: [0-9]+\r?\nguid: [0-9a-f]{32}\r?(\n|\z)", RegexOptions.CultureInvariant);

        /// <summary>Enough bytes for those two lines (about 60), and few enough to read a large file's start only.</summary>
        private const int UnityMetaHeadBytes = 128;

        /// <summary>A dot-prefixed name: a tool's private state or litter, never the world (spec, Rules for Tools).</summary>
        private static bool IsToolLitter(string name) => name.StartsWith(".", StringComparison.Ordinal);

        /// <summary>
        /// The three names an operating system writes into a folder (folder spec OW-4): "a path with a segment that is
        /// exactly <c>__MACOSX</c>, <c>.DS_Store</c> or <c>Thumbs.db</c>, compared as written with no folding, is written
        /// by an operating system into any folder a person opens or zips, never by a producer and never by a person. A
        /// READER ignores it at any depth, <c>records/</c> and <c>media/</c> included, and accepts the file; a WRITER
        /// never emits it, in a world file or a folder. Every other file keeps what it had."
        /// </summary>
        private static readonly HashSet<string> OsJunkNames =
            new HashSet<string>(StringComparer.Ordinal) { "__MACOSX", ".DS_Store", "Thumbs.db" };

        /// <summary>
        /// Whether one path segment, a file's name or a folder's, is one of <see cref="OsJunkNames"/>, as written: a
        /// writer leaves it out, and a folder so named with everything under it.
        /// </summary>
        internal static bool IsOsJunk(string name) => name != null && OsJunkNames.Contains(name);

        /// <summary>
        /// Whether a path sits under a folder whose name starts with a dot, at any depth (its last segment, the file, not
        /// counted). The names are already plain paths (OW-16 refused a <c>.</c> or <c>..</c> segment).
        /// </summary>
        private static bool UnderADotFolder(string relative)
        {
            var parts = relative.Split('/');
            for (var i = 0; i < parts.Length - 1; i++)
                if (IsToolLitter(parts[i])) return true;
            return false;
        }

        /// <summary><c>world.json</c>'s bytes as text, as <see cref="File.ReadAllText(string)"/> reads a file: its byte order mark decides, else UTF-8.</summary>
        private static string WorldText(byte[] bytes)
        {
            using (var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
                return reader.ReadToEnd();
        }

        private static byte[] WorldJsonBytes(string root, bool keepApiBlock)
        {
            var path = Path.Combine(root, WorldFile);
            RefuseLink(path, WorldFile);
            if (!File.Exists(path)) throw new OWFolderFormatException($"No world.json in '{root}'.");

            var bytes = File.ReadAllBytes(OWDiskPath.ToOpen(path));
            JObject world;
            try
            {
                world = OWFolderWriter.Parse(WorldText(bytes));
            }
            catch (OWContentAfterValueException e)
            {
                throw new OWFolderFormatException($"world.json in '{root}' is refused, {OWFolderReader.ContentAfterValueReason(e)}.", e);
            }
            catch (OWTooDeepException e)
            {
                // As the TypeScript SDK's writeWorldFile refuses it (4.212.3): the words of the world file's refusal, the
                // code the field. Valid JSON all the same, so never "not valid JSON".
                throw new OWFolderFormatException(OWWorldArchiveReason.NotAWorld, OWFolderReader.TooDeepWorldJson(root), e,
                    OWWorldFault.TooDeep);
            }
            catch (Exception e)
            {
                throw new OWFolderFormatException($"world.json in '{root}' is not valid JSON.", e);
            }

            if (OWFolderReader.WorldIdOf(world) == null)
            {
                throw new OWFolderFormatException(
                    $"world.json in '{root}' has no id (a non-empty string), so it cannot be packed as a world.");
            }

            if (keepApiBlock || world.Property(ApiBlock) == null) return bytes;

            world.Remove(ApiBlock);
            return new UTF8Encoding(false).GetBytes(OWFolderWriter.Serialize(world));
        }

        /// <summary>
        /// A default file name for a folder's archive: <c>&lt;world name slug&gt;.owworld</c>, else the id's tail.
        /// </summary>
        /// <exception cref="OWFolderFormatException">No readable <c>world.json</c>, or no id (a non-empty string) in it; or a
        /// fixed name in another case (<see cref="OWWorldArchiveReason.NameCase"/>); or a <c>world.json</c> that is a link
        /// (<see cref="OWWorldArchiveReason.Link"/>).</exception>
        public static string DefaultArchiveName(string worldFolder)
        {
            var root = FullDirectory(worldFolder);
            if (Directory.Exists(root)) OWFixedNames.RefuseFolder(root);
            var path = Path.Combine(root, WorldFile);
            RefuseLink(path, WorldFile);
            if (!File.Exists(path)) throw new OWFolderFormatException($"No world.json in '{root}'.");

            JObject world;
            try { world = OWFolderWriter.ReadJsonFile(path); }
            catch (Exception e) { throw new OWFolderFormatException($"world.json in '{root}' is not valid JSON.", e); }

            var id = OWFolderReader.WorldIdOf(world);
            if (id == null) throw new OWFolderFormatException($"world.json in '{root}' has no id (a non-empty string).");

            var slug = OWFolderWriter.Slugify(world["name"]?.ToString() ?? string.Empty);
            return (string.IsNullOrEmpty(slug) ? OWFolderWriter.IdTail(id) : slug) + "." + Extension;
        }

        // -- Read ---------------------------------------------------------------

        /// <summary>
        /// Where the world sits in an archive: <c>""</c> for <c>world.json</c> at the root, else <c>"name/"</c>, the
        /// one top-level folder holding it.
        /// </summary>
        /// <param name="entryNames">Every entry name in the archive.</param>
        /// <exception cref="OWFolderFormatException">
        /// No world (its <see cref="OWFolderFormatException.Reason"/> <c>not_a_world</c>), or more than one
        /// (<c>more_than_one</c>). Never a guess: a zip with two worlds in it opened as one of them is the wrong world
        /// with a correct-looking UI, the failure the cache's key exists to prevent. No world, but a <c>world.json</c> in
        /// another case where one would sit (<c>World.JSON</c>): <c>name_case</c>.
        /// </exception>
        /// <remarks>
        /// Only <c>world.json</c> directly at the root or directly in a top-level folder counts; a top-level
        /// dot-folder is a tool's, never a world. Anything else beside the world (a README) is ignored.
        /// </remarks>
        public static string FindWorldRoot(IEnumerable<string> entryNames)
        {
            if (entryNames == null) throw new ArgumentNullException(nameof(entryNames));

            var roots = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var raw in entryNames)
            {
                var name = NormalizeEntry(raw);
                if (name == WorldFile)
                {
                    roots.Add(string.Empty);
                    continue;
                }

                var parts = name.Split('/');
                // records/ is a world's own data, never a second world (a producer may keep a world.json there).
                if (parts.Length == 2 && parts[1] == WorldFile && parts[0].Length > 0 && !IsToolLitter(parts[0])
                    && parts[0] != RecordsFolder)
                    roots.Add(parts[0] + "/");
            }

            if (roots.Count == 1) return roots.Min;

            if (roots.Count == 0)
            {
                // §4.8 (ruled 2026-11-25): world.json in another case, where a world would sit, is said as its cause.
                var cased = entryNames.Select(NormalizeEntry).Where(n =>
                {
                    var parts = n.Split('/');
                    return (parts.Length == 1 || (parts.Length == 2 && parts[0].Length > 0 && !IsToolLitter(parts[0])
                                                  && parts[0] != RecordsFolder))
                           && OWFixedNames.Fault(new[] { parts[parts.Length - 1] }, new[] { WorldFile }) != null;
                }).ToList();
                if (cased.Count > 0)
                {
                    cased.Sort(OWCodePointComparer.Instance);
                    throw new OWFolderFormatException(OWWorldArchiveReason.NameCase,
                        $"The archive holds '{string.Join("', '", cased)}' and no world.json: the name is read as written "
                        + "(folder spec §4.8), so it holds no world as it is; rename it 'world.json'.");
                }

                throw new OWFolderFormatException(OWWorldArchiveReason.NotAWorld,
                    "No world.json in the archive. An .owworld holds one world: world.json at its root, or one "
                    + "top-level folder holding world.json.");
            }

            var named = string.Join(", ", roots.Select(r => r.Length == 0 ? "(root)" : r.TrimEnd('/')));
            throw new OWFolderFormatException(OWWorldArchiveReason.MoreThanOne,
                $"The archive holds {roots.Count} worlds ({named}). One world per archive: pack each on its own.");
        }

        /// <summary>
        /// Reads an <c>.owworld</c> in memory: unzips the world's <c>world.json</c>, <c>elements/</c> and
        /// <c>spatial/</c> entries and reads them with <see cref="OWFolderReader.ReadEntries"/>, by the folder read's
        /// own rules and code. Writes nothing anywhere.
        /// </summary>
        /// <param name="archivePath">The archive on disk.</param>
        /// <param name="includeLegacySpatial">As <see cref="OWFolderReader.Read(string, bool)"/>: also read <c>spatial/</c>.</param>
        /// <param name="options">
        /// The budget the archive is held to. Null uses the defaults, <see cref="DefaultMaxBytes"/> and
        /// <see cref="DefaultMaxEntries"/>.
        /// </param>
        /// <returns>
        /// The folder read's result, with each element's and skipped file's <c>Path</c> its path inside the world
        /// (<c>elements/character/x.json</c>, forward slashes). Its <c>World</c> never carries an <c>api</c> block:
        /// one in the archive is stripped (folder spec §4.7, OW-10), so the result is never
        /// <see cref="OWFolderReadResult.IsSyncable"/>.
        /// </returns>
        /// <remarks>
        /// <para>
        /// In memory because extracting to disk was nearly the whole cost: Tuvsh Ul's 3,832 entries took 5.5-8 s
        /// through a temp folder, against 0.33 s to unzip in memory (harness, 2026-10-20). <c>media/</c> and
        /// <c>records/</c> are not returned (nothing reads them yet), but every file in the archive is checked against
        /// its size and CRC-32, as the TypeScript reader checks them: a corrupt image refuses the archive.
        /// </para>
        /// <para>
        /// Every entry name is checked before anything is read, and must be a plain relative path, <c>/</c>-separated
        /// (folder spec §4.7, OW-16, strict): one that is absolute (<c>/x</c>, <c>C:/x</c>), holds a backslash, or has
        /// an empty, <c>.</c> or <c>..</c> segment refuses the whole archive, whatever it would resolve to
        /// (<c>w/a/../b.json</c> too), and so does a second entry of one name. An archive someone sent is untrusted
        /// input, and an importer runs on it unasked: nothing is written, but a hostile name must not become an
        /// element's path, and one name must not have two spellings.
        /// </para>
        /// <para>
        /// So is its size held to a budget before anything is inflated: more files than
        /// <see cref="OWWorldArchiveReadOptions.MaxEntries"/>, or more bytes declared than
        /// <see cref="OWWorldArchiveReadOptions.MaxBytes"/>, refuses the archive from its directory alone. A declared
        /// size can lie (a zip bomb is a small file that inflates to gigabytes), so each entry is inflated at most to
        /// the size it declares, and one that holds more refuses the archive there: what is held in memory never
        /// passes the budget. The TypeScript reader's rule; the default numbers are the spec's floor. An entry that is
        /// read must also hold exactly the bytes it declares and match its CRC-32 (OW-14), or the archive is refused
        /// (<c>not_openable</c>), never read as other text; so must every other file in the archive, which is checked
        /// through one buffer and never held.
        /// </para>
        /// <para>
        /// And every entry must be one that lands safely on any disk, anywhere in the archive, not only in the world:
        /// no two entries of one name, and no two names that are one once case and Unicode normalization (NFC) are
        /// ignored (one file on Windows and macOS); no path both a file and a folder; no symbolic link or special file
        /// (by the Unix mode in the external attributes); nothing encrypted, and only stored or deflated entries (an
        /// entry in another method is refused, never skipped); no Windows device name (<c>CON</c>, <c>nul.txt</c>,
        /// <c>COM1</c>...), trailing dot or space, <c>&lt;&gt;:"|?*</c> or control character in a name; and no
        /// non-ASCII name without the zip's UTF-8 flag. Inside the world, a second <c>world.json</c> anywhere but
        /// under <c>records/</c> or under a dot-folder (a tool's <c>.atlas/</c>, at any depth) is a second world.
        /// </para>
        /// <para>
        /// A <c>mimetype</c> entry at the archive's root is the marker (OW-6): never required, and when present it
        /// must hold exactly <see cref="MediaType"/>, or the archive is refused. Its shape (first, stored) is a
        /// writer's rule, not checked here.
        /// </para>
        /// </remarks>
        /// <exception cref="FileNotFoundException">The archive does not exist.</exception>
        /// <exception cref="OWFolderFormatException">
        /// Its <see cref="OWFolderFormatException.Reason"/> names the cause (<see cref="OWWorldArchiveReason"/>). Not a
        /// zip; an entry name that is not a plain relative path, or is repeated, colliding or unsafe; a path both a
        /// file and a folder, a link, an encrypted entry or one in a method other than stored or deflate; past the
        /// budget, or an entry inflating past its declared size; an entry that is broken, short or fails its CRC-32,
        /// or whose deflate stream does not end at the compressed size it declares;
        /// a marker holding other bytes; no world or more than
        /// one in it, a nested one included; or the world's own <c>world.json</c> is unreadable; or the world holds
        /// <c>world.json</c>, <c>elements/</c> or <c>spatial/</c> in another case and not as written (<c>name_case</c>).
        /// </exception>
        public static OWFolderReadResult Read(
            string archivePath, bool includeLegacySpatial = true, OWWorldArchiveReadOptions options = null)
        {
            var budget = options ?? new OWWorldArchiveReadOptions();
            if (string.IsNullOrEmpty(archivePath)) throw new ArgumentNullException(nameof(archivePath));
            if (!File.Exists(archivePath)) throw new FileNotFoundException($"No archive at '{archivePath}'.", archivePath);

            var stream = File.OpenRead(OWDiskPath.ToOpen(archivePath));
            ZipArchive zip;
            try
            {
                zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
            }
            catch (InvalidDataException e)
            {
                stream.Dispose();
                throw new OWFolderFormatException(OWWorldArchiveReason.NotOpenable,
                    $"'{archivePath}' is not a zip archive.", e);
            }

            // The deflate walk (EndsWhereItDeclares) reads each entry's raw bytes through a stream of its own: entries
            // are walked in the archive's order, so it reads on from where the last one ended, never seeking, where on
            // the zip's own stream every entry would cost two seeks and the reads after them (measured on Sikelia).
            using (zip)
            using (var raw = new FileStream(OWDiskPath.ToOpen(archivePath), FileMode.Open, FileAccess.Read, FileShare.Read, RawBufferSize))
            {
                // What ZipArchiveEntry leaves out (a name's raw bytes and flags, the method, a Unix mode) is read from
                // the central directory by hand, one record per entry, in the same order. The zip reads its own first.
                var entryCount = zip.Entries.Count;
                var directory = ReadCentralDirectory(stream);
                if (directory == null || directory.Count != entryCount)
                {
                    throw new OWFolderFormatException(OWWorldArchiveReason.NotOpenable,
                        $"'{archivePath}' has a central directory that cannot be walked entry by entry; refusing the archive.");
                }

                // Every name and the budget are checked against the archive first, before the world is even found
                // and before one byte is inflated: the central directory gives each entry's name and declared size.
                var named = new List<(ZipArchiveEntry entry, string path, DirectoryRecord record)>(zip.Entries.Count);
                var names = new HashSet<string>(StringComparer.Ordinal);
                var filePaths = new HashSet<string>(StringComparer.Ordinal);
                var folderPaths = new HashSet<string>(StringComparer.Ordinal);
                var folded = new Dictionary<string, string>(StringComparer.Ordinal);
                var spelled = new HashSet<string>(StringComparer.Ordinal);
                var files = 0;
                long declared = 0;
                for (var i = 0; i < zip.Entries.Count; i++)
                {
                    var entry = zip.Entries[i];
                    var written = entry.FullName ?? string.Empty;
                    var isFolder = written.EndsWith("/", StringComparison.Ordinal);
                    var path = isFolder ? written.Substring(0, written.Length - 1) : written;

                    var fault = PathFault(path);
                    if (fault != null) throw Hostile(OWWorldArchiveReason.UnsafePath, entry.FullName, fault);

                    CheckEntry(directory[i], entry.FullName, path);

                    // A stored entry holds its bytes as they are, so its stored size is its size: one that holds more
                    // than it declares lies as a zip bomb does (OW-14), found here without reading it.
                    if (directory[i].Method == MethodStored && entry.CompressedLength != entry.Length)
                    {
                        throw Hostile(
                            entry.CompressedLength > entry.Length ? OWWorldArchiveReason.TooBig : OWWorldArchiveReason.NotOpenable,
                            entry.FullName, $"is stored and declares {entry.Length} bytes but holds {entry.CompressedLength}");
                    }

                    if (!names.Add(isFolder ? path + "/" : path))
                        throw Hostile(OWWorldArchiveReason.Duplicate, entry.FullName, $"is a second entry named '{path}'");
                    var collision = CollisionFault(path, folded, spelled);
                    if (collision != null) throw Hostile(OWWorldArchiveReason.Collision, entry.FullName, collision);
                    AddFolders(path, isFolder, folderPaths);
                    if (!isFolder) filePaths.Add(path);

                    if (isFolder) continue;

                    if (++files > budget.MaxEntries)
                    {
                        throw PastBudget(OWWorldArchiveReason.TooMany, archivePath,
                            $"holds more than {budget.MaxEntries} files", nameof(budget.MaxEntries));
                    }

                    // Compared by what is left, never by adding: two declared sizes can overflow a long (and a zip64
                    // size past long's range reads negative).
                    if (entry.Length < 0 || entry.Length > budget.MaxBytes - declared)
                    {
                        throw PastBudget(OWWorldArchiveReason.TooBig, archivePath,
                            $"declares more than {budget.MaxBytes} bytes uncompressed", nameof(budget.MaxBytes));
                    }

                    declared += entry.Length;
                    named.Add((entry, path, directory[i]));
                }

                // A path that is a file and also a folder of another path cannot both land on a disk.
                foreach (var folder in folderPaths)
                {
                    if (filePaths.Contains(folder))
                    {
                        throw new OWFolderFormatException(OWWorldArchiveReason.UnsafePath,
                            $"The archive's path '{folder}' is both a file and a folder; refusing the archive.");
                    }
                }

                // The marker (OW-6) is never required, but one that is there must say exactly what the file is.
                foreach (var (entry, path, record) in named)
                {
                    if (path == MarkerEntry && !HoldsTheMediaType(raw, entry, record))
                    {
                        throw Hostile(OWWorldArchiveReason.Marker, entry.FullName,
                            $"is the marker but does not hold exactly '{MediaType}' (ASCII, no newline)");
                    }
                }

                var root = FindWorldRoot(named.Select(n => n.path));

                // Then the world's own entries: every name is already a plain path, so its place is its name.
                foreach (var (entry, path, _) in named)
                {
                    if (!path.StartsWith(root, StringComparison.Ordinal)) continue;
                    var relative = path.Substring(root.Length);

                    // records/ is a producer's own data, which may hold a world.json; and a dot-folder is never a world,
                    // wherever it sits (§4.7 OW-5, ruled 2026-11-24: a tool's abbey/.atlas/world.json, ..atlas/ too).
                    // Anywhere else it is a second world. Only this check skips them: every other one reads their entries.
                    if (relative != WorldFile && relative.EndsWith("/" + WorldFile, StringComparison.Ordinal)
                        && !relative.StartsWith(RecordsFolder + "/", StringComparison.Ordinal)
                        && !UnderADotFolder(relative))
                    {
                        throw new OWFolderFormatException(OWWorldArchiveReason.MoreThanOne,
                            $"The archive holds a second world.json inside its world, at '{entry.FullName}'. One world "
                            + "per archive: inside a world, a world.json belongs only under records/; refusing the archive.");
                    }
                }

                // §4.8 (ruled 2026-11-25): world.json, elements/ and spatial/ are read as written, and one held in
                // another case without the name itself refuses the archive, never reads as an empty world (OW-18 refuses
                // the two side by side; this, the one alone). Before one byte is inflated, as the reference checker orders it.
                OWFixedNames.RefusePaths(named.Where(n => n.path.StartsWith(root, StringComparison.Ordinal))
                    .Select(n => n.path.Substring(root.Length)), archivePath);

                // Every name and the shape are settled before one byte of content is inflated, as the TypeScript reader
                // orders it, so an archive with two faults is refused for the same one by every reader.
                // Every file is checked against its headers, in the archive's order; only the world's read entries are
                // kept. The rest (media/, records/, what sits beside the world) are inflated through one buffer and let
                // go: a corrupt image refuses the archive as a corrupt element does (§4.7: "an entry whose bytes fail its
                // CRC"), and holding them costs no memory.
                var entries = new List<KeyValuePair<string, string>>();
                foreach (var (entry, path, record) in named)
                {
                    if (path == MarkerEntry) continue; // checked above
                    var relative = path.StartsWith(root, StringComparison.Ordinal) ? path.Substring(root.Length) : null;
                    if (relative == null || !IsRead(relative, includeLegacySpatial))
                    {
                        Inflate(raw, entry, record, keep: false);
                        continue;
                    }

                    entries.Add(new KeyValuePair<string, string>(relative, ReadText(raw, entry, record)));
                }

                OWFolderReadResult read;
                try
                {
                    read = OWFolderReader.ReadEntries(entries, includeLegacySpatial, archivePath);
                }
                catch (OWFolderFormatException e) when (e.Reason != OWWorldArchiveReason.NameCase)
                {
                    // The folder read refuses only the world's own world.json: unparseable, not an object, no id. (A
                    // fixed name in another case is refused above; one from the read would keep its own cause.) Too deep, the
                    // world file says it in words alone, the code being WorldFault (the TypeScript SDK 4.212.3); the folder
                    // reader's refusal keeps its too_deep mark, as npm's folder route keeps it.
                    var message = e.WorldFault == OWWorldFault.TooDeep ? OWFolderReader.TooDeepWorldJson(archivePath) : e.Message;
                    throw new OWFolderFormatException(OWWorldArchiveReason.NotAWorld, message, e, e.WorldFault);
                }

                // OW-10: an archive is a copy made to be shared, so an api block in it is a key in the wrong place.
                // It is stripped and never returned (so the world reads as unlinked), and the file is still read.
                read.World?.Remove(ApiBlock);
                return read;
            }
        }

        /// <summary><c>world.json</c>'s key holding a linked folder's API key: never written to an archive, never read from one.</summary>
        private const string ApiBlock = "api";

        /// <summary>
        /// True when the marker entry holds exactly <see cref="MediaType"/>'s bytes. Its declared size is compared
        /// first, so a marker of another length is never inflated.
        /// </summary>
        /// <exception cref="OWFolderFormatException">The marker is a broken entry, as <see cref="Inflate"/> refuses one.</exception>
        private static bool HoldsTheMediaType(Stream archive, ZipArchiveEntry entry, DirectoryRecord record)
        {
            if (entry.Length != MediaTypeBytes.Length) return false;
            return Inflate(archive, entry, record).ToArray().SequenceEqual(MediaTypeBytes);
        }

        /// <summary>True for the paths the folder reader looks at: world.json, elements/, spatial/.</summary>
        private static bool IsRead(string relative, bool includeLegacySpatial)
            => relative == WorldFile
               || relative.StartsWith("elements/", StringComparison.Ordinal)
               || (includeLegacySpatial && relative.StartsWith("spatial/", StringComparison.Ordinal));

        /// <summary>An entry's text as <c>File.ReadAllText</c> reads a file (UTF-8, BOM honoured).</summary>
        /// <exception cref="OWFolderFormatException">The entry is broken or lies about its size (<see cref="Inflate"/>).</exception>
        private static string ReadText(Stream archive, ZipArchiveEntry entry, DirectoryRecord record)
        {
            using (var reader = new StreamReader(Inflate(archive, entry, record))) return reader.ReadToEnd();
        }

        /// <summary>
        /// An entry's bytes, inflated at most to the size it declares and checked against its headers: every byte is
        /// the one the zip was made with, or the archive is refused.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The declared sizes were held to the budget before any entry was opened, so stopping each entry at its own
        /// keeps the whole read inside the budget, whatever the runtime's inflater does with a size that lies.
        /// </para>
        /// <para>
        /// Folder spec §4.7 (OW-14): an entry whose bytes fail its CRC refuses the archive. Mono's
        /// <see cref="ZipArchive"/> never compares the CRC-32 it is given, so a flipped bit in a deflate stream reads
        /// as other text (an element with a broken id) with no error at all. The CRC is taken here in the same pass that
        /// copies the bytes, one table lookup a byte, and compared with the central directory's.
        /// </para>
        /// <para>
        /// The size bullet speaks of the compressed size too (ruled 2026-10-24): a deflated entry's stream must end in
        /// the last byte of the compressed size it declares. Mono's inflater stops at a stream's end and ignores what
        /// follows, and at the end of its input it stops as if the stream were whole, so neither a stream ending early
        /// nor one that never ends is an error to it. <see cref="EndsWhereItDeclares"/> walks the raw bytes to find
        /// the end, once the bytes have passed every check above.
        /// </para>
        /// </remarks>
        /// <exception cref="OWFolderFormatException">
        /// <c>too_big</c> when it inflates past the size it declares; <c>not_openable</c> when its deflate stream is
        /// broken, when it holds fewer bytes than it declares, when its bytes fail its CRC-32, or when its deflate
        /// stream does not end in the last byte of its declared compressed size. A broken entry is never skipped as an
        /// unreadable file would be in a folder: it is a broken archive, and the TypeScript reader and the reference
        /// checker refuse it.
        /// </exception>
        /// <param name="archive">The archive's file, read in entry order for the entry's raw bytes (<see cref="EndsWhereItDeclares"/>).</param>
        /// <param name="entry">The entry.</param>
        /// <param name="record">Its central-directory record, for the CRC-32 and the local header.</param>
        /// <param name="keep">False checks the entry and keeps nothing: the result is null.</param>
        private static MemoryStream Inflate(Stream archive, ZipArchiveEntry entry, DirectoryRecord record, bool keep = true)
        {
            var held = keep ? new MemoryStream() : null;

            // Sized to the entry, one byte past it so the first read already shows an entry that inflates past its
            // size (an empty one too): most entries are a few hundred bytes, and an 80 KiB buffer for each, on Mono's
            // large-object heap, cost more than the inflating (Sikelia's 20,790 entries, measured 2026-10-24).
            var buffer = new byte[(int)Math.Min(81920, entry.Length + 1)];
            var crc = Crc32Start;
            long total = 0;
            try
            {
                using (var input = record.Method == MethodStored && record.LocalHeader >= 0
                           ? StoredBytes(archive, entry, record)
                           : entry.Open())
                {
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (read > entry.Length - total)
                            throw Hostile(OWWorldArchiveReason.TooBig, entry.FullName, $"inflates past the {entry.Length} bytes it declares");
                        crc = Crc32Update(crc, buffer, read);
                        held?.Write(buffer, 0, read);
                        total += read;
                    }
                }
            }
            catch (OWFolderFormatException)
            {
                throw;
            }
            catch (Exception e)
            {
                throw new OWFolderFormatException(OWWorldArchiveReason.NotOpenable,
                    $"The archive's entry '{entry.FullName}' cannot be inflated ({e.GetType().Name}: {e.Message}); refusing the archive.", e);
            }

            if (total != entry.Length)
            {
                throw Hostile(OWWorldArchiveReason.NotOpenable, entry.FullName,
                    $"holds {total} bytes and declares {entry.Length}");
            }

            var actual = ~crc;
            if (actual != record.Crc32)
            {
                throw Hostile(OWWorldArchiveReason.NotOpenable, entry.FullName,
                    $"fails its CRC-32 (its bytes give {actual:x8}, its header says {record.Crc32:x8})");
            }

            if (record.Method == MethodDeflate) EndsWhereItDeclares(archive, entry, record);

            if (held != null) held.Position = 0;
            return held;
        }

        /// <summary>
        /// Refuses a deflated entry whose stream does not end in the last byte of the compressed size it declares
        /// (folder spec §4.7's size bullet, OW-14): one that ends before it, with bytes after its end that are no part
        /// of it, and one that never ends inside it. The bits after the end in that last byte are padding.
        /// </summary>
        /// <exception cref="OWFolderFormatException"><c>not_openable</c>.</exception>
        /// <param name="raw">The archive's file, read in entry order: positioned where the last walk ended, it is not sought.</param>
        private static void EndsWhereItDeclares(Stream raw, ZipArchiveEntry entry, DirectoryRecord record)
        {
            var declared = entry.CompressedLength;
            long used;
            try
            {
                // The zip has opened this local header already (its signature checked), so only its lengths are read,
                // and the name and extra field are read through rather than sought past.
                if (record.LocalHeader < 0) throw new InvalidDataException("its local header cannot be found");
                if (raw.Position != record.LocalHeader) raw.Seek(record.LocalHeader, SeekOrigin.Begin);
                var header = ReadExactly(raw, LocalHeaderSize);
                ReadExactly(raw, U16(header, 26) + U16(header, 28));
                used = OWDeflateEnd.Measure(raw, declared);
            }
            catch (Exception e) when (e is InvalidDataException || e is IOException)
            {
                throw new OWFolderFormatException(OWWorldArchiveReason.NotOpenable,
                    $"The archive's entry '{entry.FullName}' cannot be read to the {declared} compressed bytes it declares "
                    + $"({e.Message}); refusing the archive.", e);
            }

            if (used != declared)
            {
                throw Hostile(OWWorldArchiveReason.NotOpenable, entry.FullName,
                    $"has a deflate stream that ends {declared - used} bytes before the {declared} compressed bytes it declares");
            }
        }

        private const int LocalHeaderSize = 30;

        /// <summary>A local file header's signature, "PK\x03\x04" read little-endian.</summary>
        private const uint LocalHeaderSignature = 0x04034b50;

        /// <summary>
        /// A stored entry's bytes, read from the archive's own stream at the data its local header leads to: the
        /// signature checked as <see cref="ZipArchiveEntry.Open"/> checks it, the name and extra field read through.
        /// </summary>
        /// <remarks>
        /// <see cref="ZipArchiveEntry.Open"/> seeks the zip's stream back to each entry's local header, and that seek
        /// was most of the content pass in a browser (0.33 to 0.66 s of Sikelia's 20,930 entries in Windrose's web player,
        /// measured 2026-12-09). Entries are read in the archive's order, so this stream is already where the next
        /// local header starts and reads on without seeking. The window ends at the entry's declared size; a file that
        /// ends sooner reads short, and <see cref="Inflate"/> refuses the entry for holding fewer bytes than it declares.
        /// </remarks>
        /// <exception cref="InvalidDataException">The local header's signature is wrong.</exception>
        /// <exception cref="EndOfStreamException">The file ends inside the local header.</exception>
        private static Stream StoredBytes(Stream raw, ZipArchiveEntry entry, DirectoryRecord record)
        {
            if (raw.Position != record.LocalHeader) raw.Seek(record.LocalHeader, SeekOrigin.Begin);
            var header = ReadExactly(raw, LocalHeaderSize);
            if (U32(header, 0) != LocalHeaderSignature)
                throw new InvalidDataException("its local header does not start with the local header signature");
            ReadExactly(raw, U16(header, 26) + U16(header, 28));
            return new Window(raw, entry.Length);
        }

        /// <summary>A read-only view of the next <c>length</c> bytes of a stream, left open when disposed.</summary>
        private sealed class Window : Stream
        {
            private readonly Stream _inner;
            private long _left;

            public Window(Stream inner, long length)
            {
                _inner = inner;
                _left = length;
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                if (_left <= 0) return 0;
                var read = _inner.Read(buffer, offset, (int)Math.Min(count, _left));
                _left -= read;
                return read;
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        /// <summary>The walk's stream's buffer: most entries are a few hundred bytes, so one read holds many.</summary>
        private const int RawBufferSize = 1 << 16;

        // -- CRC-32 (the zip format's: IEEE 802.3, reflected, polynomial 0xEDB88320) --------

        private const uint Crc32Start = 0xFFFFFFFFu;

        private static readonly uint[] Crc32Table = MakeCrc32Table();

        private static uint[] MakeCrc32Table()
        {
            var table = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                var c = n;
                for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                table[n] = c;
            }

            return table;
        }

        /// <summary>Runs <paramref name="crc"/> over <paramref name="count"/> bytes; start at <see cref="Crc32Start"/>, finish with <c>~</c>.</summary>
        private static uint Crc32Update(uint crc, byte[] bytes, int count)
        {
            for (var i = 0; i < count; i++) crc = Crc32Table[(crc ^ bytes[i]) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        private static OWFolderFormatException PastBudget(string reason, string archivePath, string what, string option)
            => new OWFolderFormatException(reason,
                $"'{archivePath}' {what}, past the reader's budget (OWWorldArchiveReadOptions.{option}); "
                + "refusing the archive.");

        private static OWFolderFormatException Hostile(string reason, string entryName, string why)
            => new OWFolderFormatException(reason, $"The archive's entry '{entryName}' {why}; refusing the archive.");

        /// <summary>A lone half of a surrogate pair in a name, in the TypeScript SDK's words (4.227.1), for both name checks.</summary>
        private const string SurrogateWords = "is not well-formed Unicode: it holds half of a surrogate pair";

        /// <summary>
        /// Why one segment (one file or folder name) would not land on every disk, by the reader's own name check
        /// (<see cref="NameFault"/>, OW-22), in the TypeScript SDK's words (its <c>segmentFault</c>), naming no segment,
        /// or null: <c>is not well-formed Unicode: it holds half of a surrogate pair</c>, <c>holds a reserved or control
        /// character</c>, <c>ends in a dot or a space</c>, or <c>is a Windows device name</c>. The folder writer asks it of
        /// <c>&lt;id&gt;.json</c> for every element id (folder spec §3.2), so a folder that writes always packs.
        /// </summary>
        internal static string SegmentFault(string segment)
        {
            switch (SegmentFaultOf(segment, out _))
            {
                case SegmentFaultKind.Surrogate:
                    return SurrogateWords;
                case SegmentFaultKind.Control:
                case SegmentFaultKind.Refused:
                    return "holds a reserved or control character";
                case SegmentFaultKind.Ending:
                    return "ends in a dot or a space";
                case SegmentFaultKind.Device:
                    return "is a Windows device name";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Why a world file holding <paramref name="entryNames"/> (each as a writer writes it: the marker, then every
        /// file under its top folder, no folder entries) would be refused for a name by this package's reader, in words
        /// ending "nothing was written", or null; the cause in <paramref name="reason"/>.
        /// </summary>
        /// <remarks>
        /// The reader's own checks, in its order (folder spec §4.7, whose fixture marks every such file
        /// <c>writer: refuse</c>): <see cref="PathFault"/> (<c>unsafe_path</c>, OW-16), <see cref="NameFault"/>
        /// (<c>name</c>, OW-22), a name given twice (<c>unsafe_path</c>, the TypeScript SDK's
        /// <c>writeWorldFile</c>'s cause, where a reader answers <c>duplicate</c>, OW-17), two names or folders that
        /// are one after <see cref="Fold"/> (<c>collision</c>, OW-18) and a path that is a file and a folder
        /// (<c>unsafe_path</c>, OW-19). A top folder named <c>mimetype</c> is a file and a folder beside the marker, and
        /// <c>MimeType</c> one name with it, as the TypeScript SDK refuses them.
        /// </remarks>
        internal static string EntryNamesFault(IEnumerable<string> entryNames, out string reason)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var folders = new HashSet<string>(StringComparer.Ordinal);
            var folded = new Dictionary<string, string>(StringComparer.Ordinal);
            var spelled = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in entryNames)
            {
                string fault;
                if ((fault = PathFault(name)) != null) reason = OWWorldArchiveReason.UnsafePath;
                else if ((fault = NameFault(name)) != null) reason = OWWorldArchiveReason.Name;
                else if (!names.Add(name)) (reason, fault) = (OWWorldArchiveReason.UnsafePath, "is listed twice");
                else if ((fault = CollisionFault(name, folded, spelled)) != null) reason = OWWorldArchiveReason.Collision;
                else reason = null;
                if (fault != null) return $"The world file's entry '{name}' {fault}; nothing was written.";
                AddFolders(name, false, folders);
            }

            foreach (var folder in folders)
            {
                if (!names.Contains(folder)) continue;
                reason = OWWorldArchiveReason.UnsafePath;
                return $"The world file's path '{folder}' would be both a file and a folder; nothing was written.";
            }

            reason = null;
            return null;
        }

        /// <summary>
        /// Why an entry's name (a folder's without its one trailing <c>/</c>) is not a plain relative path, or null:
        /// a backslash, a root (<c>/x</c>, <c>//server/x</c>), a drive (<c>C:x</c>), or an empty, <c>.</c> or
        /// <c>..</c> segment.
        /// </summary>
        /// <remarks>
        /// Strict, as folder spec §4.7 rules OW-16 ("whatever they would resolve to"): <c>w/a/../b.json</c> and
        /// <c>w\b.json</c> refuse the archive though they would land inside it. Resolving them is a second spelling of
        /// one name, and readers that resolve differently disagree on which file an entry is.
        /// </remarks>
        private static string PathFault(string name)
        {
            if (name.IndexOf('\\') >= 0) return "holds a backslash; a zip's only separator is '/'";
            if (name.StartsWith("/", StringComparison.Ordinal) || (name.Length > 1 && name[1] == ':'))
                return "is absolute (a root, a server or a drive)";

            foreach (var segment in name.Split('/'))
            {
                if (segment.Length == 0 || segment == "." || segment == "..")
                    return "has an empty, '.' or '..' segment; an entry name is a plain relative path, whatever it would resolve to";
            }

            return null;
        }

        // -- What an entry may be ------------------------------------------------

        /// <summary>
        /// One entry's own refusals, from its central-directory record: a link or a special file, encryption, a method
        /// other than stored or deflate, and a name that would not land safely on every disk.
        /// </summary>
        /// <param name="record">The entry's central-directory record.</param>
        /// <param name="entryName">The name as written, for the message.</param>
        /// <param name="path">The name with <c>/</c> separators and no trailing slash.</param>
        private static void CheckEntry(DirectoryRecord record, string entryName, string path)
        {
            // A Unix mode sits in the external attributes' high 16 bits; none (0), a file or a folder is all a world holds.
            var kind = (record.ExternalAttributes >> 16) & UnixTypeMask;
            if (kind == UnixSymlink) throw Hostile(OWWorldArchiveReason.Link, entryName, "is a symbolic link");
            if (kind != 0 && kind != UnixFile && kind != UnixFolder)
            {
                throw Hostile(OWWorldArchiveReason.Link, entryName,
                    $"is a special file (Unix type {Convert.ToString(kind, 8)}), neither a file nor a folder");
            }

            // Bit 0 is encryption (ZipCrypto, or AES as method 99), bit 6 strong encryption.
            if ((record.Flags & 0x0041) != 0)
                throw Hostile(OWWorldArchiveReason.Method, entryName, "is encrypted; an .owworld is never encrypted");

            if (record.Method != MethodStored && record.Method != MethodDeflate)
            {
                throw Hostile(OWWorldArchiveReason.Method, entryName,
                    $"is compressed with method {record.Method}; an .owworld holds only stored (0) and deflated (8) entries");
            }

            // Without bit 11 a name's bytes are in a code page the zip does not name: past ASCII, its spelling is a guess.
            if (record.NonAscii && (record.Flags & 0x0800) == 0)
            {
                throw Hostile(OWWorldArchiveReason.Name, entryName,
                    "has a name that is not ASCII and lacks the zip's UTF-8 flag, so its spelling is a guess");
            }

            // With bit 11 the bytes must be UTF-8; the runtime would read bad ones as U+FFFD, another name than written.
            if (record.NotUtf8 && (record.Flags & 0x0800) != 0)
            {
                throw Hostile(OWWorldArchiveReason.Name, entryName,
                    "has the zip's UTF-8 flag but a name whose bytes are not UTF-8, so its spelling is a guess");
            }

            var fault = NameFault(path);
            if (fault != null) throw Hostile(OWWorldArchiveReason.Name, entryName, fault);
        }

        /// <summary>
        /// Why a name would not land on every disk (Windows the strictest), or null: per segment, a reserved device
        /// name with or without an extension, a trailing dot or space, a character Windows refuses or a control
        /// character (general category Cc: U+0000 to U+001F and U+007F to U+009F, as the TypeScript SDK's
        /// <c>\p{Cc}</c> and the Godot and Unreal SDKs read it).
        /// </summary>
        /// <remarks>
        /// Runs after <see cref="PathFault"/>, so every segment is a name: none is empty, <c>.</c> or <c>..</c>.
        /// </remarks>
        private static string NameFault(string path)
        {
            foreach (var segment in path.Split('/'))
            {
                switch (SegmentFaultOf(segment, out var c))
                {
                    case SegmentFaultKind.Surrogate:
                        return SurrogateWords;
                    case SegmentFaultKind.Control:
                        return $"holds a control character (U+{(int)c:X4}), which no disk takes in a name";
                    case SegmentFaultKind.Refused:
                        return $"holds the character '{c}', which Windows refuses in a name";
                    case SegmentFaultKind.Ending:
                        return $"has a name ending in a {(c == '.' ? "dot" : "space")} ('{segment}'), which Windows drops";
                    case SegmentFaultKind.Device:
                        return $"has the Windows reserved name '{segment.Split('.')[0]}' ('{segment}'), a device on Windows "
                               + "whatever its extension";
                }
            }

            return null;
        }

        /// <summary>What OW-22 refuses in one segment, the one check behind <see cref="NameFault"/> and <see cref="SegmentFault"/>.</summary>
        private enum SegmentFaultKind
        {
            None,
            Surrogate,
            Control,
            Refused,
            Ending,
            Device,
        }

        /// <summary>
        /// The first thing OW-22 refuses in one segment, in this order: half of a surrogate pair, alone (that half, in
        /// <paramref name="found"/>), a control character or one Windows refuses (the
        /// first such character, in <paramref name="found"/>), a trailing dot or space (that character), a device name
        /// before the first dot, in any case.
        /// </summary>
        private static SegmentFaultKind SegmentFaultOf(string segment, out char found)
        {
            // Half of a surrogate pair, alone: a name that is not well-formed Unicode, which no archive name (UTF-8) can
            // carry; written out it would become another name (U+FFFD). First, as the TypeScript SDK asks it.
            for (var i = 0; i < segment.Length; i++)
            {
                if (char.IsHighSurrogate(segment[i]) && i + 1 < segment.Length && char.IsLowSurrogate(segment[i + 1])) i++;
                else if (char.IsSurrogate(segment[i]))
                {
                    found = segment[i];
                    return SegmentFaultKind.Surrogate;
                }
            }

            found = '\0';
            foreach (var c in segment)
            {
                found = c;
                if (c < 0x20 || (c >= 0x7F && c <= 0x9F)) return SegmentFaultKind.Control;
                if (WindowsRefused.IndexOf(c) >= 0) return SegmentFaultKind.Refused;
            }

            found = '\0';
            if (segment.Length == 0) return SegmentFaultKind.None;
            var last = segment[segment.Length - 1];
            if (last == '.' || last == ' ')
            {
                found = last;
                return SegmentFaultKind.Ending;
            }

            return WindowsDevices.Contains(segment.Split('.')[0]) ? SegmentFaultKind.Device : SegmentFaultKind.None;
        }

        /// <summary>The characters Windows refuses in a name (control characters aside).</summary>
        private const string WindowsRefused = "<>:\"|?*";

        /// <summary>Windows device names: reserved as a name's stem, whatever the extension and case.</summary>
        private static readonly HashSet<string> WindowsDevices = new HashSet<string>(
            new[] { "CON", "PRN", "AUX", "NUL" }
                .Concat(Enumerable.Range(1, 9).Select(n => "COM" + n))
                .Concat(Enumerable.Range(1, 9).Select(n => "LPT" + n)),
            StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Why a path (or any folder above it) is another one once case and Unicode normalization are ignored, one file on
        /// Windows and on macOS, or null. <paramref name="folded"/> maps each fold to the first spelling; the reader and
        /// <see cref="EntryNamesFault"/> both ask it. <paramref name="spelled"/> holds every spelling already asked
        /// about and passed: it folds to the same key as before, which already maps to it, so it is not folded again
        /// (a world's folders are a prefix of every path under them, so most folds were repeats).
        /// </summary>
        private static string CollisionFault(string path, Dictionary<string, string> folded, HashSet<string> spelled)
        {
            var at = 0;
            while (at >= 0)
            {
                at = path.IndexOf('/', at + 1);
                var prefix = at < 0 ? path : path.Substring(0, at);
                if (!spelled.Add(prefix)) continue;
                var key = Fold(prefix);
                if (!folded.TryGetValue(key, out var first))
                {
                    folded.Add(key, prefix);
                }
                else if (!string.Equals(first, prefix, StringComparison.Ordinal))
                {
                    return $"names '{prefix}', which is '{first}' once case and Unicode normalization are ignored (one name on "
                           + "Windows and macOS)";
                }
            }

            return null;
        }

        /// <summary>
        /// One fold for a name, the one every reader uses (folder spec §4.7, OW-18): Unicode NFC, then simple case
        /// folding, both at Unicode 15.1 and both from Unicode's own files (<see cref="OWNfc"/>,
        /// <see cref="OWCaseFold"/>), so <c>ς</c> meets <c>σ</c>, <c>ſ</c> meets <c>s</c>, <c>ß</c> stays apart from
        /// <c>ss</c>, and a code point Unicode assigned after 15.1 stays itself, on every runtime.
        /// </summary>
        internal static string Fold(string name)
        {
            try
            {
                name = OWNfc.Normalize(name);
            }
            catch (ArgumentException)
            {
                // Not valid UTF-16 (a lone surrogate): folded by case alone.
            }

            return OWCaseFold.Fold(name);
        }

        /// <summary>Adds every folder above <paramref name="path"/>, and the path itself when it is a folder.</summary>
        private static void AddFolders(string path, bool isFolder, HashSet<string> into)
        {
            if (isFolder) into.Add(path);
            for (var at = path.IndexOf('/'); at >= 0; at = path.IndexOf('/', at + 1)) into.Add(path.Substring(0, at));
        }

        private const int UnixTypeMask = 0xF000;
        private const int UnixFile = 0x8000;
        private const int UnixFolder = 0x4000;
        private const int UnixSymlink = 0xA000;
        private const int MethodStored = 0;
        private const int MethodDeflate = 8;

        // -- The central directory ------------------------------------------------

        /// <summary>One entry's central-directory record: the fields <see cref="ZipArchiveEntry"/> does not expose.</summary>
        private sealed class DirectoryRecord
        {
            public int Flags;
            public int Method;
            public uint ExternalAttributes;

            /// <summary>The CRC-32 of the entry's bytes, as the central directory records it.</summary>
            public uint Crc32;

            /// <summary>Where the entry's local header starts in the file (its zip64 form when the record carries one); -1 when unknown.</summary>
            public long LocalHeader = -1;

            /// <summary>A name byte past 0x7F.</summary>
            public bool NonAscii;

            /// <summary>The name's bytes are not well-formed UTF-8 (checked only when they are not ASCII).</summary>
            public bool NotUtf8;
        }

        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        /// <summary>
        /// The archive's central directory, one record per entry in its own order (the order
        /// <see cref="ZipArchive.Entries"/> keeps); null when it cannot be walked. Reads the end records and the
        /// directory only, never an entry's data.
        /// </summary>
        /// <remarks>
        /// .NET Standard 2.1's <see cref="ZipArchiveEntry"/> has no flags, method or raw name, and its
        /// <c>IsEncrypted</c> came later, so the records are read here: the end of central directory record (found
        /// from the file's end, as <see cref="ZipArchive"/> finds it), its zip64 form when a zip64 locator precedes
        /// it, then each <c>PK\1\2</c> record's fixed fields and name.
        /// </remarks>
        private static List<DirectoryRecord> ReadCentralDirectory(Stream stream)
        {
            try
            {
                var length = stream.Length;
                if (length < EndRecordSize) return null;

                var tailLength = (int)Math.Min(length, EndRecordSize + ushort.MaxValue + Zip64LocatorSize);
                var tail = ReadAt(stream, length - tailLength, tailLength);
                var end = -1;
                for (var i = tailLength - EndRecordSize; i >= 0; i--)
                {
                    if (U32(tail, i) == 0x06054b50) { end = i; break; }
                }

                if (end < 0) return null;

                long count = U16(tail, end + 10);
                long size = U32(tail, end + 12);
                long offset = U32(tail, end + 16);

                if (end >= Zip64LocatorSize && U32(tail, end - Zip64LocatorSize) == 0x07064b50)
                {
                    var at = (long)U64(tail, end - Zip64LocatorSize + 8);
                    if (at < 0 || at > length - Zip64EndRecordSize) return null;
                    var record = ReadAt(stream, at, Zip64EndRecordSize);
                    if (U32(record, 0) != 0x06064b50) return null;
                    count = (long)U64(record, 32);
                    size = (long)U64(record, 40);
                    offset = (long)U64(record, 48);
                }

                if (count < 0 || size < 0 || offset < 0 || size > length || offset > length - size) return null;
                if (size > int.MaxValue || count > size / DirectoryRecordSize) return null;

                var directory = ReadAt(stream, offset, (int)size);
                var records = new List<DirectoryRecord>((int)count);
                var pos = 0;
                for (long n = 0; n < count; n++)
                {
                    if (pos > directory.Length - DirectoryRecordSize || U32(directory, pos) != 0x02014b50) return null;

                    var nameLength = U16(directory, pos + 28);
                    var next = (long)pos + DirectoryRecordSize + nameLength + U16(directory, pos + 30) + U16(directory, pos + 32);
                    if (next > directory.Length) return null;

                    var nonAscii = false;
                    for (var b = pos + DirectoryRecordSize; b < pos + DirectoryRecordSize + nameLength; b++)
                    {
                        if (directory[b] > 0x7F) { nonAscii = true; break; }
                    }

                    var notUtf8 = false;
                    if (nonAscii)
                    {
                        try { StrictUtf8.GetString(directory, pos + DirectoryRecordSize, nameLength); }
                        catch (ArgumentException) { notUtf8 = true; } // DecoderFallbackException is one
                    }

                    records.Add(new DirectoryRecord
                    {
                        Flags = U16(directory, pos + 8),
                        Method = U16(directory, pos + 10),
                        ExternalAttributes = U32(directory, pos + 38),
                        Crc32 = U32(directory, pos + 16),
                        LocalHeader = LocalHeaderOf(directory, pos, nameLength),
                        NonAscii = nonAscii,
                        NotUtf8 = notUtf8,
                    });
                    pos = (int)next;
                }

                return records;
            }
            catch (IOException)
            {
                return null;
            }
        }

        /// <summary>
        /// A central record's local-header offset (field 42), or its zip64 form: when the field is <c>0xFFFFFFFF</c>
        /// the zip64 extra field (tag 1) holds it, after the uncompressed and compressed sizes when those fields are
        /// <c>0xFFFFFFFF</c> too (APPNOTE 4.5.3), as <see cref="ZipArchive"/> reads it. -1 when it cannot be found.
        /// </summary>
        private static long LocalHeaderOf(byte[] directory, int pos, int nameLength)
        {
            long offset = U32(directory, pos + 42);
            if (offset != uint.MaxValue) return offset;

            var skip = (U32(directory, pos + 24) == uint.MaxValue ? 8 : 0) + (U32(directory, pos + 20) == uint.MaxValue ? 8 : 0);
            var at = pos + DirectoryRecordSize + nameLength;
            var end = at + U16(directory, pos + 30);
            while (at + 4 <= end)
            {
                var tag = U16(directory, at);
                var size = U16(directory, at + 2);
                if (at + 4 + size > end) return -1;
                if (tag == 1) return size >= skip + 8 ? (long)U64(directory, at + 4 + skip) : -1;
                at += 4 + size;
            }

            return -1;
        }

        private const int EndRecordSize = 22;
        private const int Zip64LocatorSize = 20;
        private const int Zip64EndRecordSize = 56;
        private const int DirectoryRecordSize = 46;

        /// <summary><paramref name="count"/> bytes from <paramref name="offset"/>; an <see cref="IOException"/> when the file is shorter.</summary>
        private static byte[] ReadAt(Stream stream, long offset, int count)
        {
            stream.Seek(offset, SeekOrigin.Begin);
            return ReadExactly(stream, count);
        }

        /// <summary>The next <paramref name="count"/> bytes; an <see cref="EndOfStreamException"/> when the file is shorter.</summary>
        private static byte[] ReadExactly(Stream stream, int count)
        {
            var bytes = new byte[count];
            var held = 0;
            while (held < count)
            {
                var read = stream.Read(bytes, held, count - held);
                if (read <= 0) throw new EndOfStreamException();
                held += read;
            }

            return bytes;
        }

        // Little-endian, as the zip format is, whatever the machine.
        private static int U16(byte[] b, int at) => b[at] | (b[at + 1] << 8);

        private static uint U32(byte[] b, int at) => (uint)(b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24));

        private static ulong U64(byte[] b, int at) => U32(b, at) | ((ulong)U32(b, at + 4) << 32);

        // -- Load ---------------------------------------------------------------

        /// <summary>Prefix of an archive key's origin: the asset's GUID follows it.</summary>
        public const string GuidOriginPrefix = "guid:";

        /// <summary>
        /// The cache key for an archive in a project: <c>(Folder, worldId, "guid:&lt;asset guid&gt;")</c>. Pure: the
        /// importer looks the GUID up, this only shapes and checks it.
        /// </summary>
        /// <param name="worldId">The world's own id (<c>world.json</c>'s <c>id</c>).</param>
        /// <param name="assetGuid">Unity's GUID for the archive asset: 32 hex digits, any case (kept lowercase).</param>
        /// <remarks>
        /// A folder world is keyed by its folder's absolute path, which is right for a folder opened in place and
        /// wrong for an asset: serialized into the cache, it would commit one machine's <c>C:\Users\...</c> into the
        /// project, and a teammate's import would key the same world differently. The asset's GUID lives in the
        /// committed <c>.meta</c>, so it is the same on every clone, it survives a move or a rename (a path would go
        /// stale until a re-import), and it still tells two archives of one world apart, which is what the key's
        /// origin is for.
        /// </remarks>
        /// <exception cref="ArgumentException">
        /// Not 32 hex digits, or all zeros (Unity's empty GUID). A path is refused here, so none can reach the key.
        /// </exception>
        public static OWWorldKey KeyFor(string worldId, string assetGuid)
            => OWWorldKey.FromFolder(worldId, GuidOrigin(assetGuid));

        /// <summary>
        /// Reads an archive and fills a cache with it, read-only, keyed by <see cref="KeyFor"/>.
        /// </summary>
        /// <param name="cache">Cache to fill. Its contents are replaced.</param>
        /// <param name="archivePath">The archive on disk (any path; it is read, never stored).</param>
        /// <param name="assetGuid">The archive asset's GUID: the key's origin.</param>
        /// <param name="includeLegacySpatial">Also load the dated <c>spatial/</c> layout. On by default.</param>
        /// <param name="options">As <see cref="Read"/>: the budget. Null uses the defaults.</param>
        /// <remarks>
        /// Always read-only, whatever the world declares: an archive is a capture, with nothing to write back to.
        /// The importer's whole body is this call.
        /// </remarks>
        public static OWFolderReadResult LoadInto(
            OWWorldCache cache, string archivePath, string assetGuid, bool includeLegacySpatial = true,
            OWWorldArchiveReadOptions options = null)
        {
            if (cache == null) throw new ArgumentNullException(nameof(cache));
            var origin = GuidOrigin(assetGuid);

            var read = Read(archivePath, includeLegacySpatial, options);
            return OWFolderLoader.LoadInto(cache, read, OWWorldKey.FromFolder(read.WorldId, origin), readOnly: true);
        }

        private static string GuidOrigin(string assetGuid)
        {
            if (assetGuid == null || assetGuid.Length != 32 || !assetGuid.All(Uri.IsHexDigit) || assetGuid.All(c => c == '0'))
            {
                throw new ArgumentException(
                    $"'{assetGuid}' is not an asset GUID (32 hex digits). An archive's key carries its asset's GUID, "
                    + "never a path.", nameof(assetGuid));
            }

            return GuidOriginPrefix + assetGuid.ToLowerInvariant();
        }

        // -- Paths --------------------------------------------------------------

        private static string NormalizeEntry(string name) => (name ?? string.Empty).Replace('\\', '/');

        private static string FullDirectory(string path)
            => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        /// <summary>True when <paramref name="path"/> is strictly inside <paramref name="root"/> (a full path).</summary>
        /// <remarks>Case-insensitive, so it refuses rather than misses on a case-insensitive file system.</remarks>
        private static bool IsUnder(string path, string root)
            => path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
               || path.StartsWith(root + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
