namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// What published schema distribution this package's vendored files came from.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The pin is <b>(tag, manifest hash)</b>, never the tag alone. A tag is mutable: moving one
    /// regenerates a self-consistent MANIFEST, so the manifest cannot detect its own tag having
    /// moved. Recording the manifest's own sha256 here -- outside the artifact it describes -- is
    /// what makes the pin falsifiable. This is the <c>go.sum</c> pattern, and the CVE class it
    /// exists to prevent has had tens of thousands of victims.
    /// </para>
    /// <para>
    /// Verify the fetched MANIFEST against <see cref="ManifestSha256"/> BEFORE trusting anything
    /// listed inside it, then verify each vendored file against its entry. Trust flows in one
    /// direction: pin -> manifest -> file. A file that matches its manifest entry proves nothing
    /// if the manifest itself was never checked.
    /// </para>
    /// <para>
    /// Re-vendoring is a deliberate act: replace the file, update these constants, and let the
    /// tests tell you whether the two agree. If a test fails after a re-vendor, the answer is
    /// never to edit the expected hash until it passes.
    /// </para>
    /// </remarks>
    public static class OWSchemaPin
    {
        /// <summary>The published distribution these files came from.</summary>
        public const string Repository = "https://github.com/OnlyWorlds/schema-dist";

        /// <summary>Canonical schema version, as the dist's own VERSION file reports it.</summary>
        public const string CanonicalVersion = "00.34.02";

        /// <summary>Distribution serial within that canonical version.</summary>
        public const int DistSerial = 183;

        /// <summary>Tag form of the pin. Mutable -- never trust it alone.</summary>
        public const string Tag = "v0.34.2-dist.183";

        /// <summary>
        /// sha256 of the pinned MANIFEST.json itself. The immutable half of the pin.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Re-pinned 6 -> 11 across one morning (2026-07-29). Serials 7-9 changed only
        /// <c>rulings.yaml</c>; 11 is the first canonical bump (<c>00.30.00</c> -> <c>00.30.01</c>).
        /// <c>presentation.json</c> was <b>byte-identical across every one of them</b>. That is
        /// exactly what this two-level pin exists to express: the vendored FILE was never stale,
        /// only the distribution around it moved. A pin that could not tell those apart would have
        /// cried wolf four times before lunch; that re-pin stayed green and only the manifest hash
        /// needed updating.
        /// </para>
        /// <para>
        /// <b>11 -> 15 (2026-09-18) is the first re-pin where the sidecar DID move</b>, so the
        /// other half of the pin earned its keep for the first time: two icon slugs changed
        /// (<c>institution</c> <c>business</c> -> <c>account_balance</c>, <c>marker</c>
        /// <c>place</c> -> <c>location_on</c>, both onto the Material Symbols SVG set), and
        /// <see cref="PresentationSha256"/> moved with them. The schema itself gained one
        /// <c>minimum: 0</c> (<c>ability.potency</c>), six description corrections and two YAML
        /// de-indents that lifted a <c>description</c> out of an <c>items:</c> block, where the
        /// walk could not see it. <c>schema_walk.py</c> is byte-identical 11 -> 15: the decoder
        /// did not move, so nothing was re-interpreted.
        /// </para>
        /// <para>
        /// <b>15 -> 18 (2026-10-09)</b>: canonical <c>00.31.00</c>, the world units. The three new fields
        /// (<c>length_unit</c>, <c>mass_unit</c>, <c>distance_unit</c>) are on the World, which this SDK reads as
        /// a <c>JObject</c>, so they arrive with no model change. The element models changed only in
        /// prose: the eight unit descriptions now name the World field they mean. <c>presentation.json</c>
        /// is byte-identical again, so <see cref="PresentationSha256"/> did not move.
        /// </para>
        /// <para>
        /// <b>18 -> 19 (2026-10-10)</b>: canonical unchanged. The sidecar moved again: <c>zone</c>
        /// <c>architecture</c> -> <c>pentagon</c>, <c>marker</c> <c>location_on</c> -> <c>polyline</c>, so the
        /// World Browser's two icons were re-rendered. The dist grew to 69 files (<c>schema.json</c>, the
        /// decoded schema for engines; <c>example/hyperion</c>, a public example world folder), and
        /// <c>schema_walk.py</c> and <c>rulings.yaml</c> were rewritten in public words with a new
        /// <c>decode_schema</c>. The generated models changed only in their serial and date stamps, and
        /// every ruling id this SDK cites still exists.
        /// </para>
        /// <para>
        /// <b>19 -> 20 (2026-10-11)</b>: canonical <c>00.32.00</c>, the World definition trued (<c>created_at</c>,
        /// <c>updated_at</c>, <c>public_read</c> in; <c>api_key</c>, <c>user</c>, <c>version</c> out). The walk gained
        /// one scalar kind, <c>scalar_bool</c>, whose only field is <c>world.public_read</c>: the World is read as a
        /// <c>JObject</c> here, so nothing is generated from it. <c>presentation.json</c> is byte-identical.
        /// </para>
        /// <para>
        /// <b>20 -> 24 (2026-10-16)</b>: canonical unchanged. One schema line moved: the element <c>id</c>'s
        /// description now says a UUID, new ids minted as uuidv7 and earlier uuidv4 ids valid (serial 23). The
        /// dist gained <c>walk/lint_folder.py</c>, the folder check (serials 21, 22, 24; 24 knows
        /// <c>changed_by</c> and <c>changed_via</c> as server-set keys). <c>schema_walk.py</c> and
        /// <c>rulings.yaml</c> are byte-identical, and so is <c>presentation.json</c>; the generated models
        /// changed only in their serial and date stamps.
        /// </para>
        /// <para>
        /// <b>24 -> 33 (2026-10-20)</b>: canonical <c>00.32.02</c>, two descriptions sharpened (an Event's
        /// <c>characters</c> are those who know of it: present, aware or involved; a Narrative's dates are when it is
        /// told). The dist gained <c>profiles/</c>, the first extension profiles (<c>identity.md</c>,
        /// <c>calendar.md</c>) and the calendar's conformance fixture (<c>calendar.fixture.json</c>, vendored for
        /// <c>OWCalendarFixtureTests</c>). <c>presentation.json</c> moved for the first time since 15: each type gained
        /// a <c>public</c> list, the fields the platform shows on a known-of element. <c>schema_walk.py</c> and
        /// <c>rulings.yaml</c> are byte-identical.
        /// </para>
        /// <para>
        /// <b>33 -> 35 (2026-10-20)</b>: canonical unchanged. <c>example/world-export.json</c>, the portal's download,
        /// carries the provenance lines (<c>world.source</c>, <c>world.exported_as</c>), vendored for
        /// <c>OWEnvelopeReaderTests</c>; <c>walk/lint_folder.py</c> reads known-of stubs and never reads
        /// <c>records/</c> (34). <c>presentation.json</c>, <c>schema_walk.py</c> and <c>rulings.yaml</c> are
        /// byte-identical; the generated models changed only in their serial.
        /// </para>
        /// <para>
        /// <b>35 -> 39 (2026-10-22)</b>: canonical unchanged, and no decoded file moved: the schema YAMLs,
        /// <c>schema.json</c>, <c>schema_walk.py</c>, <c>rulings.yaml</c>, <c>presentation.json</c> and the examples are
        /// byte-identical. The dist gained two extension profiles, <c>packet.md</c> (36) and <c>review.md</c> (37); the
        /// folder lint flags an <c>api</c> block in a git-tracked <c>world.json</c> (38); and <c>fixtures/owworld/</c>,
        /// the <c>.owworld</c> conformance set of folder spec 4.7 (39), vendored for
        /// <c>OWWorldArchiveConformanceTests</c>. The generated models changed only in their serial and date stamps.
        /// </para>
        /// <para>
        /// <b>39 -> 40 (2026-10-22)</b>: canonical unchanged, no decoded file moved. The conformance set gained
        /// <c>fail-OW-14-crc</c> (an entry whose bytes fail its CRC refuses the archive, cause <c>not_openable</c>; folder
        /// spec 4.7's size bullet), with its <c>verdicts.json</c> entry and generator lines: 79 zips. The generated models
        /// changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>40 -> 42 (2026-10-22)</b>: canonical unchanged, no decoded file moved. The conformance set gained
        /// <c>fail-OW-14-stored-short</c> (a stored entry shorter than its declared size, <c>not_openable</c>; serial 41)
        /// and <c>fail-OW-6-marker-bom</c> (a <c>mimetype</c> marker with a byte order mark before the media type,
        /// <c>marker</c>; serial 42), with their <c>verdicts.json</c> entries and generator lines: 81 zips. The reader
        /// already refused both for the cause the set names. The generated models changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>42 -> 43 (2026-10-22)</b>: canonical <c>00.33.00</c>, a MINOR step. Zone gains <c>shape</c>, a string in
        /// Scope (polygon or line, lowercase; empty, absent or any other value means not stated; Titus's word,
        /// 2026-10-22). <c>OWZone.Shape</c> is generated from it. The example export moved only its
        /// <c>schema_version</c>; the conformance set did not move. <c>presentation.json</c> is byte-identical.
        /// </para>
        /// <para>
        /// <b>43 -> 44 (2026-10-22)</b>: canonical unchanged, no decoded file moved. The dist gained the room profile
        /// (<c>profiles/room.md</c>, <c>room.fixture.json</c>: which elements are a room's lines and work items), which
        /// this SDK does not read yet. The generated models changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>44 -> 48 (2026-10-22)</b>: canonical unchanged, no schema file moved. The room profile gained its mark,
        /// <c>x_room_of</c> (45: the pair and the mark together make a room element), and defines "trimmed and without
        /// regard to case" once for every profile (47). Element bodies carry <c>changed_client</c> beside
        /// <c>changed_by</c> and <c>changed_via</c> (46): the example export and the folder lint's body keys
        /// say so, and the export is re-vendored for <c>OWEnvelopeReaderTests</c>. Two profiles joined: <c>checks</c>
        /// (47, <c>x_checks_rules</c> on a work world's Charter), which this SDK does not read, and <c>names</c> (48,
        /// <c>x_names</c> on the World, a world's own words for the types), read by <see cref="OWNames"/>, its fixture
        /// vendored for <c>OWNamesTests</c>. <c>presentation.json</c>, <c>schema_walk.py</c> and
        /// <c>rulings.yaml</c> are byte-identical; the generated models changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>48 -> 49 (2026-10-22)</b>: canonical unchanged, no schema file moved. The conformance set gains the private
        /// case under OW-8 (folder spec v0.3.15, §4.5 rule 11): four writer fixtures on a second source, the base world
        /// plus a producer marked private, and <c>verdicts.json</c>'s <c>sources</c>; none of the 81 zips moved (85 now).
        /// The set is re-vendored for <c>OWWorldArchiveConformanceTests</c>, whose <c>Pack</c> case now runs. The
        /// generated models changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>49 -> 51 (2026-10-23)</b>: canonical unchanged, no schema file moved. Only <c>example/world-export.json</c>
        /// moved: its world block is now the World whole, every key GET /world serves (50), and carries <c>origin</c> (the
        /// world's first import: <c>source</c> and <c>producer</c> as the importing tool gave them) and a top-level
        /// <c>x_names</c> map, the World's extension store (51; folder spec v0.3.16). The export is re-vendored for
        /// <c>OWEnvelopeReaderTests</c>. The generated models changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>51 -> 52 (2026-10-23)</b>: canonical unchanged, no schema file moved. Only <c>profiles/review.md</c> moved: the
        /// reader rule. A reader that hands a world on leaves elements whose <c>x_review_proposed</c> is an
        /// object out unless asked, counts them and labels a kept one "proposed, not yet reviewed"; a reader that shows
        /// a world to its people shows the mark. The SDK parses no profile file; the generated models changed only in
        /// their serial stamp.
        /// </para>
        /// <para>
        /// <b>52 -> 55 (2026-10-24)</b>: canonical unchanged, no schema file moved. The folder lint takes <c>hidden</c> as a
        /// folder key, true or false (53; folder format §4.8, which <see cref="OWPayload.IsHidden"/> already reads). The
        /// review profile's rule 4 says what a reader does with a malformed mark (53): a reader that hands a world on treats
        /// it as a doubt, a reader that shows a world to its people shows the element as settled, the queue reads an object
        /// only; <see cref="OWPayload.IsProposedOrInDoubt"/> and <see cref="OWPayload.IsProposed"/> already read it so. The
        /// checks profile's list case and reader rules 6 to 8 (54), and the spine profile (55, <c>profiles/spine.md</c>,
        /// <c>spine.fixture.json</c>: a world that maps a software ecosystem), which this SDK does not read.
        /// <c>presentation.json</c>, <c>schema_walk.py</c> and <c>rulings.yaml</c> are byte-identical; the generated models
        /// changed only in their serial and date stamps.
        /// </para>
        /// <para>
        /// <b>55 -> 58 (2026-10-24)</b>: canonical unchanged, no schema file moved. The <c>.owworld</c> set grows to 96
        /// cases: Unicode 15.1's <c>UnicodeData</c> and <c>CompositionExclusions</c> beside the case folds, so a reader builds
        /// OW-18's NFC from them (57), eight NFC pairs (57), and three cases of 58: a deflate stream that ends before its
        /// declared compressed size, one that never ends, and an unassigned pair two NFCs tell apart. The spine profile
        /// gains its seat and projection sentences; the dist carries a LICENSE and SECURITY of the publisher's.
        /// <c>presentation.json</c> is byte-identical. <b>59</b> is text only: the set's rules, the profile pages and the
        /// folder lint say when a rule was ruled, not where; the zips are byte for byte, <c>verdicts.json</c> moved.
        /// <b>60</b> moves only the spine profile's page (eight readings and the <c>x_spine_retires</c> key), which this SDK
        /// does not read.
        /// </para>
        /// <para>
        /// <b>102 -> 103 (2026-11-02)</b>: canonical <c>00.34.00</c>, a MINOR step. Location gains <c>vehicle</c>, a
        /// single link to an Object (the Object the place is the inside of: a ship, a train, a walking city);
        /// <c>OWLocation.Vehicle</c> is generated from it. The dist gained the landing profile (<c>profiles/landing.md</c>,
        /// <c>landing.fixture.json</c>, 30 cases), the lens page's two degree counts and their fixture kind (196 cases),
        /// and the record profile's seven readings (40 cases). The example export moved its <c>schema_version</c> and
        /// carries <c>vehicle</c> on its two Locations; the conformance set did not move. <c>presentation.json</c> is
        /// byte-identical.
        /// </para>
        /// <para>
        /// <b>103 -> 104 (2026-11-02)</b>: canonical unchanged, no schema file moved. Two profile pages and their fixtures:
        /// the lens page's fifth graph flag, <c>reading_aids</c> (the charter, its guide and its domains back into an
        /// unlensed graph, each marked <c>reading_aid</c>, and an aid a lens keeps marked too; five graph cases, 201 in
        /// all), and the landing page's two rulings (<c>orphan</c> and <c>near_orphan</c> by the page's own degree, a
        /// <c>heads</c> past the reader's integer range read as the largest; three cases, 33 in all).
        /// <c>presentation.json</c> is byte-identical; the generated models changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>104 -> 105 (2026-11-02)</b>: canonical unchanged, no schema file moved. A new profile, map space
        /// (<c>profiles/map-space.md</c>, <c>map-space.fixture.json</c>, 24 cases): how a world's Maps, Zones (outlines
        /// from their Markers), Pins and what is left out are read. The landing page's door sentence moved in words
        /// only (its fixture did not). <c>presentation.json</c> is byte-identical; the generated models changed only
        /// in their serial stamp.
        /// </para>
        /// <para>
        /// <b>105 -> 106 (2026-11-02)</b>: canonical unchanged, no schema file moved. The map-space page's readings I to
        /// K (two rows of one type with one id read as the last served, for every type; reading A reaches Pins; type and
        /// shape words read case-exactly), a measured frame from placed points only, a non-whole <c>z</c> as 0,
        /// <c>no_markers</c> as no placed Marker, and a whole number past the reader's own integer range read as not
        /// whole. Its fixture grows from 24 cases to 34. <c>presentation.json</c> is byte-identical; the generated
        /// models changed only in their serial stamp.
        /// </para>
        /// <para>
        /// <b>106 -> 107 (2026-11-03)</b>: canonical unchanged, no schema file, fixture or walk moved. Two profile
        /// pages' prose: the charter page names its <c>open</c> as the World's <c>public_read</c>, and the map-space page
        /// says a reader's integer range is what it holds exactly (a reader whose JSON numbers are doubles holds whole
        /// numbers to 2^53). <c>presentation.json</c> is byte-identical; the generated models changed only in their
        /// serial and published stamps.
        /// </para>
        /// <para>
        /// <b>107 -> 108 (2026-11-04)</b>: canonical unchanged, descriptions only: no field, type or link moved
        /// (canonical PR 20). The time fields say one thing, "in the world's time unit (World <c>time_basic_unit</c>)"
        /// (seventeen descriptions on thirteen types); <c>Event.constructs</c> reads "concepts,
        /// systems or built entities"; <c>Map.hierarchy</c> reads "an integer to order or group the maps that share a
        /// parent; how a tool reads it is the tool's own". <c>presentation.json</c>, <c>schema_walk.py</c> and
        /// <c>rulings.yaml</c> are byte-identical; the generated models changed in their serial and published stamps and
        /// in those summary lines.
        /// </para>
        /// <para>
        /// <b>108 -> 109 (2026-11-07)</b>: canonical unchanged, no field, type or link moved. The calendar profile's
        /// refusal list says an era's <c>year_base</c> is refused when it is "present and not 0 or 1", as its field
        /// table always said, and its fixture gains <c>refuse-year-base-five</c> (77 cases, 43 refusals); the calendar
        /// reader narrows to match. The generated models changed in their serial and published stamps only.
        /// </para>
        /// <para>
        /// <b>109 -> 110 (2026-11-10)</b>: canonical unchanged, no schema file moved. The map-space profile gains its
        /// layout keys, rules 8 to 10 (<c>x_layout</c> on a Map, its ground, <c>x_hand</c> on a Pin), and a second
        /// reading of one Map, <c>layoutOf</c>, with seventeen <c>layout_cases</c> beside the fixture's 34 unchanged
        /// <c>cases</c>. <c>presentation.json</c> is byte-identical; the generated models
        /// changed in their serial and published stamps only.
        /// </para>
        /// <para>
        /// <b>110 -> 111 (2026-11-10)</b>: canonical unchanged, no schema file moved. Four more <c>layout_cases</c>
        /// (twenty-one: code point order, a repeated Pin id, a Pin row and a Map row without a string id), the page's
        /// sentence that reading H holds for the Map row, and a case shape that names the Map read by <c>map_index</c>
        /// (positions in <c>elements</c>) when it has no id. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>111 -> 112 (2026-11-10)</b>: canonical unchanged, no schema file moved. The report profile is new
        /// (<c>profiles/report.md</c>: a Narrative with supertype <c>Report</c> and the room's mark, and its key
        /// <c>x_report_answers</c>), the room profile gains its tenth pair, <c>narrative</c> / <c>Report</c>, with three
        /// fixture cases (35 in all) and the lens fixture's <c>room_pairs</c> with it; the packet profile gains an
        /// optional fourth key, <c>x_packet_for</c> (a list of Title ids). Sentences made true on the spine, lens,
        /// review and map-space pages. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>112 -> 113 (2026-11-10)</b>: canonical unchanged, no schema file moved. Two presentation files are new at
        /// the root, <c>views.json</c> (how a report, a charter, a message and a room's line are shown) and its fixture;
        /// <see cref="OWViews"/> reads them (the table baked by <c>codegen/generate_views.py</c>). The room page says its pairs' order carries no meaning (no
        /// pair or case moved); the report page's example and one checks case's description changed in words only. The
        /// generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>113 -> 114 (2026-11-10)</b>: canonical unchanged, no schema file moved. A lens's short rows
        /// (<c>first_line</c>, <c>name</c>) carry <c>supertype</c> and <c>subtype</c> where the served body holds them
        /// (nine lens fixture cases, 210 in all); <c>views.json</c> is version 2 (the order a page draws its fields in,
        /// the tie and banner readings stated) with a fixture of 41 cases and two tables of its own, read by
        /// <see cref="OWViews"/>. The review page's rule 5 (an object holding a key is a mark whatever its keys), the
        /// report page's rule 8 (a <c>consequences</c> line may have no address), the lens page's <c>lenses_from</c>
        /// <c>none</c>, and the room fixture's note that a serial never reorders the pairs are words a reader here
        /// already met or does not read. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>114 -> 115 (2026-11-11)</b>: canonical unchanged, no schema file moved. A lens's <c>first_line</c> row
        /// carries the first line that holds something after trimming White_Space, as stored, and no
        /// <c>description</c> when none does (ten lens fixture cases, 220 in all); <c>views.json</c> is version 3 (a
        /// generic link, a Pin's <c>element</c>, is one field of the drawing order, read by its two keys) with a
        /// fixture of 45 cases, read by <see cref="OWViews"/>. The charter page's empty mark (settled) and a Domain's
        /// sentence (trimmed, cut, trimmed again; four charter fixture cases, 31 in all) are how
        /// <see cref="OWCharter"/> already read; the report page's keeper report in one write and its reporter by
        /// <c>created_by</c>, the packet page's optional producer <c>version</c>, and the folder lint's review
        /// warnings are words a reader here does not read. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>115 -> 116 (2026-11-11)</b>: canonical unchanged, no schema file, fixture or walk moved; one profile page's
        /// prose. The review page says who a mark's <c>by</c> names: the writer's own word, a claim, read as stored and
        /// never trimmed (White_Space alone, or a value that is not a string, names nobody), shown as the mark's word
        /// and in a name's place only when the platform resolves it. Nothing here reads a mark's <c>by</c>: the review
        /// marks are read by presence (<see cref="OWPayload.IsProposed"/>); <see cref="OWProposal.By"/> and
        /// <see cref="OWApiError.IsReviewByAnother"/> say the page's words in their docs. The generated models and the
        /// views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>116 -> 117 (2026-11-11)</b>: canonical unchanged, no schema file or walk moved; <c>views.json</c> stays
        /// version 3. Its <c>_meta.what</c> now says a tool's own words for a heading or a fold are its drawing, a
        /// fold's label the word a tool uses where it has none of its own, and which fields are drawn, in what order,
        /// open or folded, the row's; <c>_meta</c> is not baked, so the views table moved in its stamp and sha256
        /// only. The views fixture gains a 46th case: a Pin's generic link with one key holding and the other
        /// White_Space alone holds nothing (<see cref="OWViews.ViewOf"/> already trims both keys). The lens page's
        /// history line changed in its words only. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>117 -> 118 (2026-11-11)</b>: canonical unchanged, no schema file or walk moved; <c>views.json</c> stays
        /// version 3. Two sentences in it gain a clause and nothing a reader answers moves: the sentence rule ends by
        /// saying a tool that shows names only need show no sentence, and the <c>conversation</c> layout ends by
        /// saying a tool that shows one element and no thread draws it as a document. The <c>conversation</c> layout
        /// is baked, so the views table moved in its stamp, its sha256 and that one string. The checks fixture gains
        /// rules 7 and 8, the room-mark rules (an extension key as the field, eight cases; 9 rules, 27 cases in all),
        /// and the checks page names the White_Space set <c>present</c> trims; this SDK has no checks reader. The room
        /// page says a sitting's own mark holds the world's id and a sitting's winning spec is named in its
        /// <c>x_star</c>, and its fixture's note says the first; the pairs and cases are the same, so
        /// <see cref="OWRoom"/> is unchanged and its test copy moved with the fixture's sha256. The generated models
        /// changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>118 -> 119 (2026-11-12)</b>: canonical unchanged, no schema file, <c>schema.json</c> or walk reader moved,
        /// and no reader's answer moves. The map-space page gains rule 11 (a layout map is no candidate when a tool
        /// picks the Map for a world's space, and a Pin or a Marker on one is never a place in the world) and says
        /// reading H's id is a non-empty string; its fixture gains one map-space case (a layout map read as any Map,
        /// 35 in all) and two layout cases (a layout Map and its ground, neither with a <c>parent_map</c>, 23 in all).
        /// <see cref="OWMapSpace"/> answers all of them unchanged; its test copy moved with the fixture's sha256. The
        /// folder lint's version is 0.3.22 and it gains no check. The generated models and the views table changed in
        /// their serial stamp only.
        /// </para>
        /// <para>
        /// <b>119 -> 120 (2026-11-13)</b>: canonical unchanged, no schema file, <c>schema.json</c> or walk reader moved,
        /// and no reader's answer moves. The report page gains a <c>parent_narrative</c> row, a paragraph on a report
        /// that continues earlier work (it names the first report of that work), a sentence on a closed talk's report
        /// that keeps its board entry, rule 9 (threads: a reader groups reports by <c>parent_narrative</c> as written,
        /// a report's thread or a board entry's talks, in the message profile's <c>created_at</c> order, with a lint for
        /// a chain and for a report that names itself) and its first fixture, <c>profiles/report.fixture.json</c>, 20
        /// thread cases. The views fixture's two cites of the report page moved down one line each. The generated
        /// models and the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>120 -> 121 (2026-11-13)</b>: canonical unchanged, no schema file, <c>schema.json</c> or walk reader moved,
        /// and no reader's answer moves. The message page gives the one form a <c>created_at</c> is read in (a time with
        /// no offset is UTC, every part in its range, a year any four digits, a fraction to its sixth digit), and its
        /// fixture gains five <c>unread</c> cases (93 in all). The report page's rule 9 says a parent that is no string
        /// is no parent, a padded one is read as written, one id given twice keeps the first, and reports that name each
        /// other in a ring are each grouped and linted; its fixture gains seven thread cases (27 in all). The generated
        /// models and the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>121 -> 122 (2026-11-13)</b>: canonical unchanged, no schema file or <c>schema.json</c> moved. The address
        /// page's "The same id": inside a world two ids are the same id when they are written the same; an id is read in
        /// either case, and taken in lowercase, only at an address and in a text a page says is searched for ids (the
        /// Charter's <c>description</c>), and what it is then matched against is read as written. The charter, lens,
        /// record and report pages read their ids so; the checks page's <c>one_of</c> and the review mark's <c>by</c> keep
        /// readings of their own; the identity and spine pages compare ids as written. Six fixtures gained cases: address
        /// 140, charter 38, lens 221, record 41, report 29, and the checks fixture a tenth rule and two cases. <c>walk/lint_folder.py</c> warns on an id not
        /// lowercase in the hyphenated form. The views table's conversation layout now says its order is the message
        /// profile's, and the report row's <c>from</c> lost its serial; the views fixture changed one description's words.
        /// The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>122 -> 123 (2026-11-13)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. The message page's read mark: a lone mark is the mark; among several the newest readable
        /// <c>updated_at</c> wins, one that cannot be read never beats one that can, and among equal instants, or when
        /// none can be read, the higher id (code point, as written). The lens page's element clock: the newest of its
        /// readable <c>updated_at</c>, <c>server_updated_at</c> and <c>local_updated_at</c>, read by the budget's order
        /// and by <c>changed_within</c> alike, an element with none last of its type. The record page reads
        /// <c>played_at</c> by the message page's grammar (seconds required; a lower-case <c>t</c> and <c>z</c>, an
        /// offset and no zone read). The address page's "An address in prose" (a finder's rules; this SDK has no finder
        /// of addresses in prose), with the report page's rule 8 pointing to it; the checks page's <c>one_of</c> over a
        /// list is <c>short</c>. Fixtures: address 197 (57 prose cases), lens 233, message 100, record 46 (three
        /// renamed, four changed), strand 27, checks two rules and two cases. The Hyperion example's world gained
        /// <c>public_read</c> and a format version. The generated models and the views table changed in their serial
        /// stamp only.
        /// </para>
        /// <para>
        /// <b>123 -> 124 (2026-11-13)</b>: canonical <c>00.34.01</c>, a PATCH step: Map's <c>hierarchy</c> gains a
        /// description that says which maps it orders (those with the same <c>parent_map</c>; without one, those of the
        /// same <c>location</c>; without either, the world's own; lower is deeper or earlier). No field, kind or reader
        /// moved. The example export's <c>schema_version</c> moved with the canonical (the envelope test's copy stays
        /// dist.103's, pinned by its own sha256). The generated models changed in their version stamp and
        /// <c>OWMap.Hierarchy</c>'s doc comment only, the views table in its serial stamp.
        /// </para>
        /// <para>
        /// <b>124 -> 126 (2026-11-14)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. One presence: a mark read by presence (the room mark <c>x_room_of</c>, the charter mark
        /// <c>x_charter_of</c>, the review mark, the checks page's <c>present</c>) reads null, a blank string, an empty
        /// list and an empty object as absent, since a compact reader leaves the last two out (<see cref="OWRoom"/>'s
        /// mark reads them so; the review mark already did). The map-space page reads an empty-string link as no link, as an empty id is no id (a pin: this
        /// SDK already read so). The address page gains prose cases (this SDK has no finder of addresses in prose).
        /// Fixtures: address 201 (61 prose cases), charter 41, map-space 39 cases and 26 layout cases, room 38, checks
        /// one case. The generated models and the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>126 -> 127 (2026-11-14)</b>: canonical unchanged, no schema file or <c>schema.json</c> moved. The address
        /// page's start rule: an address in prose begins only at the start of the text or after a character (one code
        /// point back) that is not a letter of any script, a combining mark or an underscore. The two prose cases with a
        /// letter above U+FFFF before the address carry <c>index_utf16</c> beside <c>index</c>, the key a reader that
        /// indexes by UTF-16 units (C#) reads. <c>views.json</c>'s <c>banners</c> sentence now defers to the room page's
        /// presence rule with no paraphrase of its own (the reading this SDK already followed); its fixture gains a
        /// table and ten banner cases. The map-space page says what the layout mark means (the Map is a drawing of its
        /// elements) and who writes it (rule 12, three layout cases; this SDK writes no <c>x_layout</c>). Fixtures:
        /// address 216 (76 prose cases), views 56, map-space 29 layout cases; checks three cases and spine one, which
        /// this SDK does not read. The generated models changed in their serial stamp only, the views table in its
        /// serial stamp and the file's sha256.
        /// </para>
        /// <para>
        /// <b>127 -> 128 (2026-11-14)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. A multi-link names each element once: a reader served a list that names one element twice reads it
        /// once, in its first place (the graph reader draws one edge per target per source and field and cuts a
        /// repeat to a hidden target once; a lens anchor is met once). A message's recipients are each Character once,
        /// in the order of the first place, and only a message has any. The address page gains the find-all
        /// (<c>prose-all</c>: every address in a text, in order). The folder spec's version is 0.3.24 (0.3.23 and
        /// 0.3.24 change no writer's bytes). Fixtures: address 218 (two <c>prose-all</c> cases), landing one case,
        /// lens 235 (resolve 134, graph 56), message 102 (two <c>recipients</c> cases); spine one case, which this SDK
        /// does not read. The generated models and the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>128 -> 129 (2026-11-15)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. The report page gains rule 10: a line of a report's <c>consequences</c> reads the same in every
        /// reader (where a text breaks into lines and how a line is trimmed, which address is the line's, and which
        /// words are shown with it taken out), and its second fixture, <c>report-lines.fixture.json</c> (101 cases and
        /// 16 texts). The generated models and the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>129 -> 130 (2026-11-15)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. The message page: a body that is not a message answers false from the unseen-recipients reading
        /// whatever the key, since a reader asks whether a body is a message before it asks for the key; one more case
        /// in its fixture (<c>keyless-non-message-is-not-unseen</c>, 103 in all), which <see cref="OWMessage"/> already
        /// answered. The report page names its readers of lines. The generated models and the views table changed in
        /// their serial stamp only.
        /// </para>
        /// <para>
        /// <b>130 -> 131 (2026-11-15)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. The room page defines its fold exactly: simple case folding by the C and S rows of CaseFolding.txt at
        /// Unicode 15.1, never a language's lower-casing or full folding (which <see cref="OWCaseFold"/> already does),
        /// and a value that is not an object is no room element, read as false without failing. The message page says
        /// the same of every reader. The import-map page reads the room page's fold instead of copying it. The fixtures
        /// gain cases: room 10 (48 in all), message 17 (120), lens 7 (242), calendar 1 (78). The generated models and
        /// the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>131 -> 132 (2026-11-16)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. The default layouts page, <c>profiles/layout.md</c>, and its fixture, <c>layout.fixture.json</c>, are
        /// new: the <c>by-kind</c> and <c>around</c> methods <see cref="OWLayout"/> implements, written out step by step,
        /// and <c>unplaced</c>, the reading of which elements a saved layout map does not place, which this SDK does not
        /// implement. The fixture holds the methods' cases (17 <c>by-kind</c>, 10 <c>around</c>, 15 <c>unplaced</c>); the
        /// layout tests now read it in place of the TypeScript SDK's copy, and every <c>by-kind</c> and <c>around</c> case
        /// passes unchanged. Map-space rule 8 names the page, says a method word is read whole, and says that reading or
        /// drawing a layout map never writes to it. The generated models and the views table changed in their serial
        /// stamp only.
        /// </para>
        /// <para>
        /// <b>132 -> 133 (2026-11-16)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. The charter and strand packets say what type each element is: the Charter, the Guide, each Domain,
        /// each hub and each filled strand slot carry <c>type</c> beside <c>id</c>, the kind's own word, singular and
        /// lowercase, whatever spelling the element's type is stored in. A hub is an element of the kind its link field
        /// links to, so an id of another kind, or of no element, names no hub. Every type compared to a kind is trimmed
        /// and folded the room profile's way. The fixtures gain cases: charter 6 (47 in all), strand 2 (29, on 26
        /// worlds). The generated models and the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>133 -> 134 (2026-11-17)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. No reader trims a strand member: one of white space alone is a string that names no element, so its
        /// slot is empty, and the empty string in any of the three members, <c>narrative</c> too, is no mark. The strand
        /// fixture gains 13 cases (42 in all, on 39 worlds). The checks page's specimen is one world's own house rules,
        /// a specimen of the form and not a set to adopt (no rule or case moved); the lens page says a lens is read for
        /// its reader, never for the Character whose draught it is read beside. The generated models and the views
        /// table changed in their serial and published stamps only.
        /// </para>
        /// <para>
        /// <b>134 -> 136 (2026-11-19)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. Serial 135: a line in the room that names an Object in its <c>objects</c> or a Construct in its
        /// <c>constructs</c> is in the talk on that element, and a report is shown with the talk on each Object or
        /// Construct it links (room <c>talk_cases</c> 13, report <c>talk_cases</c> 6); in a world where
        /// <c>charterOf</c> finds a Charter for the reader, an Object or a Construct served whole whose subtype, trimmed
        /// and folded, is <c>in design</c> or <c>locked</c> is a design part (charter <c>design_cases</c> 13); a
        /// Charter the hidden mark keeps from a reader is not that reader's. Serial 136: the packet page's fourth
        /// state, <c>standing</c>, its optional <c>x_packet_from</c> and its first fixture, read since by
        /// <see cref="OWPacket"/> (state cases 11, asker cases 14 at serial 138). No existing case or answer moved. The generated models and the views table changed in their serial
        /// and published stamps only.
        /// </para>
        /// <para>
        /// <b>136 -> 139 (2026-11-19)</b>: canonical unchanged, no schema file, <c>schema.json</c> or <c>views.json</c>
        /// moved. Serial 137: a third default layout, <c>by-links-3d</c>, with its own fixture and directions table,
        /// which this SDK does not lay out; a member of <c>placed</c> that is no non-empty string names no element
        /// (layout <c>unplaced</c> 17); map-space reads a whole-number width, height or depth as written (cases 43,
        /// <c>layout_cases</c> 32). Serial 138: the hidden mark keeps an element from every reader but a keeper (the
        /// owner or a co-builder) and the one who made it, so a contributor reads its own hidden creation whole, and a
        /// new reader rung, <c>co-builder</c>, reads the whole world as the owner does with none of the owner's counts
        /// (lens 246 cases, report <c>talk_cases</c> 9, charter <c>design_cases</c> 16). Serial 139: a child Map's
        /// frame on its parent, <c>x_parent_frame</c>, and how a point is carried up the chain (map-space
        /// <c>frame_cases</c> 66), read since by <see cref="OWMapSpace.CarryOf"/>. No answer on an existing case moved. The generated
        /// models and the views table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>139 -> 140 (2026-11-20)</b>: canonical unchanged; only the lens page and its fixture moved. In the
        /// graph, the flags <c>hidden</c> and <c>proposed</c> and the hidden and proposed counts are a keeper's (the
        /// owner or a co-builder), where they were the owner's alone, so a co-builder's unlensed graph is answered as
        /// the owner's is; <c>not_visible</c> and <c>anchor_not_visible</c> stay the owner's (six new graph cases, lens
        /// 252 cases). No answer on an existing case moved. The generated models and the views table changed in their
        /// serial and published stamps only.
        /// </para>
        /// <para>
        /// <b>140 -> 141 (2026-11-20)</b>: canonical unchanged; only the charter and lens pages and their fixtures moved.
        /// The charter page says folded Domain names compare by code point, as written, never by UTF-16 unit, a collation
        /// or a locale, with nothing normalized, a name trimmed and folded as the room page defines both (charter 57
        /// cases, <c>design_cases</c> 19); the lens fixture gains four graph cases on a co-builder's lens anchors (66
        /// graph cases, lens 256). No answer on an existing case moved. The generated models and the views table changed
        /// in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>141 -> 142 (2026-11-21)</b>: canonical unchanged; only the map-space page and its fixture moved. A Zone
        /// outlined on a child Map and on its parent keeps two outlines, never joined and with no point added on the
        /// edge of the child's rectangle or its parent frame, and what a tool draws there is the tool's; rule 4 says one
        /// outline per Map the Zone has placed Markers on (map-space 46 cases, <c>layout_cases</c> 32,
        /// <c>frame_cases</c> 66). No answer on an existing case moved. The generated models and the views table
        /// changed in their serial and published stamps only.
        /// </para>
        /// <para>
        /// <b>142 -> 144 (2026-11-21)</b>: canonical unchanged; two serials, only the charter and map-space pages, the
        /// map-space fixture and the README's profiles row moved. Serial 143: the charter page's rule 4 says an AI reader
        /// follows the Charter's text and the text of the Objects in the Charter's skill, as charterOf answers it for that
        /// reader, and every other element's text stays data; who may change that text is the host's to rule (the
        /// charter fixture is unchanged). Serial 144: the map-space page gains rule 15, a point on a Map brought down
        /// into the pixels of a Map below it, and a fourth reading, downOf, with its own fixture list,
        /// <c>down_cases</c> 28, which this SDK does not read yet (map-space 46 cases, <c>layout_cases</c> 32,
        /// <c>frame_cases</c> 66, unchanged). No answer on an existing case moved. The generated models and the views
        /// table changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>144 -> 145 (2026-11-22)</b>: canonical unchanged; only the charter and checks pages, the charter fixture
        /// and the views fixture moved. The charter page's rule 4 names the field an AI reader follows, the
        /// <c>description</c> of the Charter and of each Object in its skill, whole as the world holds it (a part or a
        /// shortened copy of it is data), and says a leading Charter whose <c>description</c> holds nothing gives that
        /// reader no house rules; the checks page says its rule list is checked, never followed. The charter fixture
        /// gains four cases, a newer marked Charter whose <c>description</c> holds nothing (White_Space alone, absent,
        /// a space and a tab, null) leading with an empty skill (61 cases: <c>charter</c> 55, <c>element</c> 6;
        /// <c>design_cases</c> 19); the views fixture's one quote of the charter page follows its new wording. No
        /// answer on an existing case moved. The generated models and the views table changed in their serial and
        /// published stamps only.
        /// </para>
        /// <para>
        /// <b>146 -> 147 (2026-11-25)</b>: canonical unchanged. The calendar page names the World's <c>x_calendar</c>,
        /// the id of the element whose calendar speaks, with twelve <c>world-names-</c> cases (91 cases, 256 steps); the
        /// address page gains eleven cases (230: 109 parse, 83 prose); the <c>.owworld</c> set reaches 111 with the fold's
        /// two cases; <c>fixtures/file-names.fixture.json</c> is new (38 cases). No answer on an existing case moved.
        /// </para>
        /// <para>
        /// <b>147 -> 148 (2026-11-26)</b>: canonical unchanged. The folder format is 0.3.25: an element file with an
        /// object or array more than 200 levels deep is left out, <c>too_deep</c>, counted in the text as each opens (a
        /// bracket in a string opens nothing), and a <c>world.json</c> that deep refuses the world, <c>not_a_world</c>. The
        /// <c>.owworld</c> set reaches 120 with OW-25's nine cases. No answer on an existing case moved.
        /// </para>
        /// <para>
        /// <b>148 -> 149 (2026-11-27)</b>: canonical unchanged; only <c>profiles/calendar.md</c> and its fixture move. A
        /// calendar past a size bound (256 eras, 64 months, a week of 64 steps and 64 names, 16 entries in
        /// <c>intercalary</c>, an <c>except</c> of 8, templates and names of 256 code points) or whose longest year is
        /// longer than 2^53 - 1 is not a calendar, and a date whose step, year index plus an offset, or shown year lies
        /// outside the safe integers is a plain number. The fixture reaches 191 cases; the 91 earlier ones unchanged.
        /// </para>
        /// <para>
        /// <b>149 -> 150 (2026-11-30)</b>: canonical unchanged. The folder format is 0.3.26, for writers: a new element's
        /// id is checked as <c>&lt;id&gt;.json</c> whatever its name, two ids whose file names fold to one are refused,
        /// and the id's tail is its last eight code points. Three case files for writers in
        /// <c>fixtures/folder-writer/</c>. A folder stamped 0.3.25 is read as before.
        /// </para>
        /// <para>
        /// <b>150 -> 151 (2026-12-05)</b>: canonical unchanged; what a line in a world's room hangs on. The message
        /// profile's thread lists messages only: a board entry as the root is not in its own thread, and a report under
        /// the root is walked through and left out (two new thread cases, one new addressed case). The room fixture gains
        /// <c>hang_cases</c>, read by no reader here yet; its 13 <c>talk_cases</c> answer as before. Two quotes in
        /// <c>views.fixture.json</c> follow the message page's new line 16.
        /// </para>
        /// <para>
        /// <b>151 -> 152 (2026-12-06)</b>: canonical unchanged, no schema file moved. The Markdown profile is new
        /// (<c>profiles/markdown.md</c> and its fixture: a world folder as a vault of notes for Obsidian, and back),
        /// read by no reader here. The report page's docs link and the README's links move to docs.onlyworlds.com;
        /// the report page's lines that <c>views.fixture.json</c> cites are unchanged. The generated models changed in
        /// their serial stamp only.
        /// </para>
        /// <para>
        /// <b>152 -> 153 (2026-12-06)</b>: canonical unchanged, no schema file moved. New: <c>server_fields.json</c> (the
        /// nine keys the server adds to an element it serves, the three marks, the three extension prefixes) and
        /// <c>fixtures/folder-reader/own-fields.cases.json</c> (14 bodies and the keys of each that are its own fields), the
        /// rule the README states under "Reading schema.json". <c>walk/lint_folder.py</c> names folder format 0.3.27 (the own-fields
        /// rule; the check gained none, and lists all nine server keys in its docstring); <see cref="OWFolderExport.FormatVersion"/>
        /// moves to 0.3.27 with it, as the Python package's does from 0.164.0. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>153 -> 154 (2026-12-07)</b>: canonical unchanged, no schema file moved. The two ids holding half of a surrogate
        /// pair leave <c>fixtures/folder-writer/unsafe-ids.cases.json</c> (now 24 refused and 7 written: <c>abc</c> + U+FFFD and
        /// <c>abc</c> + an emoji are written) for <c>fixtures/folder-writer/lone-surrogate-ids.cases.json</c> (2 refused), kept
        /// apart because a JSON reader may refuse that file or change such an id; this package's reader turns the half into
        /// U+FFFD, so its test builds the two ids in C#. <c>walk/lint_folder.py</c> names folder format 0.3.28 (a world file's
        /// name check refuses a name that is not well-formed Unicode, which the writer's id check already enforced; the lint
        /// gained no check); <see cref="OWFolderExport.FormatVersion"/> moves to 0.3.28 with it. The README lists the
        /// <c>scalar_bool</c> kind and the marks the lint passes; <c>profiles/markdown.md</c> is reworded. The generated models
        /// changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>154 -> 155 (2026-12-07)</b>: canonical unchanged, no schema file moved. <c>server_fields.json</c> gains a fourth
        /// list, <c>sent_back</c>, holding <c>left_out_seal</c>: an opaque string in a copy of an element served to a reader
        /// who is not served all of the world, which a write made from that copy sends back (version still 1). It is not a
        /// field of the world, and <c>fixtures/folder-reader/own-fields.cases.json</c> gains a 15th case saying so, which
        /// <see cref="OWElementTypes.IsOwnField"/> already passed. <c>walk/lint_folder.py</c> names folder format 0.3.29 (an
        /// element file keeps the key byte for byte with that copy's values; the lint passes it when it is a string that is
        /// not empty); <see cref="OWFolderExport.FormatVersion"/> moves to 0.3.29 with it. The reader, the writer, the export
        /// and a write's cleaned body already keep the key as they keep any key they do not know. The platform does not serve
        /// it yet. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>155 -> 156 (2026-12-09)</b>: canonical unchanged, no schema file moved. The folder writer's shared cases
        /// grow: <c>fixtures/folder-writer/unsafe-ids.cases.json</c> to 39 refused and 16 written (the device names are the
        /// 22 alone, so <c>com0</c>, <c>lpt0</c> and <c>com</c> with a superscript digit are written),
        /// <c>case-collide.cases.json</c> to 21 and 12 (of three or more still one name once folded, the first two by code
        /// point are named), and <c>one-id-twice.cases.json</c> is new (3 and 5: an id given twice in one type is one
        /// element, as it was last given; an id given under two or more types is written under none of them), read from the
        /// vendored tree in place of the copy the tests held. <c>walk/lint_folder.py</c> names folder format 0.3.30 and
        /// gains no check; <see cref="OWFolderExport.FormatVersion"/> moves to 0.3.30 with it. <c>profiles/layout.md</c>
        /// gains a block naming who reads it. The writer passes every row as it stood. The generated models changed in
        /// their serial stamp only.
        /// </para>
        /// <para>
        /// <b>156 -> 157 (2026-12-10)</b>: canonical unchanged, no schema file moved, prose only. The README says the platform
        /// now serves <c>left_out_seal</c> (it went on in production that day), and <c>profiles/report.md</c> no longer says a
        /// keeper may move an element's maker (the platform stopped moving one). <see cref="OWEdit{T}.BuildPatch"/> carries
        /// the read's seal from this release on. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>157 -> 158 (2026-12-11)</b>: canonical unchanged, no schema file moved. <c>walk/rulings.yaml</c> gains
        /// <c>extension-null-is-unset</c>: an extension key that holds null says what the key left out says, unset; a reader
        /// reads the two alike, a writer may keep the null or leave the key out, and a comparer of two folders counts them
        /// equal. Only null folds: an empty string, list or object holds a value, and a null inside a value is data. Its
        /// cases are <c>fixtures/folder-reader/null-extension-key.cases.json</c> (one pair of world folders, four pairs of
        /// bodies); <see cref="OWElement.Extensions"/> leaves such a key out from this release on, and the element still
        /// writes it back as read. <c>server_fields.json</c> gains a fifth list, <c>derived</c>, holding <c>date_labels</c>: a key a door
        /// computes each time it serves a body (the platform's MCP server, never the REST API this client reads), stored
        /// nowhere and never carried by a write (version still 1). It is not a field of the world, and
        /// <c>fixtures/folder-reader/own-fields.cases.json</c> gains a 16th case saying so, which
        /// <see cref="OWElementTypes.IsOwnField"/> already passed. <c>walk/lint_folder.py</c> names folder format 0.3.31 (it
        /// passes <c>date_labels</c> when it is an object and gains no check for the null);
        /// <see cref="OWFolderExport.FormatVersion"/> moves to 0.3.31 with it. The generated models changed in their serial
        /// stamp only.
        /// </para>
        /// <para>
        /// <b>158 -> 159 (2026-12-12)</b>: canonical unchanged, no schema file, profile or fixture moved; folder format still
        /// 0.3.31. A new presentation file, <c>phrases.json</c>, gives a short phrase for each end of a link field (<c>out</c> read
        /// from the element that holds it, <c>back</c> from the element it names, <c>side</c> the one a line shows when it has room
        /// for one), 32 link fields of 13 types; the README lists it under Contents. This package does not read it. The
        /// generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>159 -> 160 (2026-12-14)</b>: canonical unchanged, no schema file, profile or fixture moved; folder format still
        /// 0.3.31. One row of <c>phrases.json</c> changes: <c>narrative.protagonist</c>'s <c>back</c> phrase, read from the
        /// Character, is now "protagonist of" (it was "protagonist"), so a line reads "protagonist of" and then the Narrative's
        /// name. This package does not read that file. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>160 -> 161 (2026-12-14)</b>: canonical unchanged, no schema file moved. <c>walk/rulings.yaml</c> gains
        /// <c>multi-link-order-is-value</c>: a multi-link's order is part of its value, so a list that holds the same ids in
        /// another order is another value; a writer writes the entries in the order it holds them, and a tool that decides
        /// whether a list has changed compares it place by place. Its cases are
        /// <c>fixtures/folder-reader/multi-link-order.cases.json</c> (one pair of world folders, two pairs of bodies), which
        /// <see cref="OWEdit{T}"/> already passed: it compares a list place by place, so a reorder alone is sent.
        /// <c>walk/lint_folder.py</c> names folder format 0.3.32 for that sentence (it gains no check);
        /// <see cref="OWFolderExport.FormatVersion"/> moves to 0.3.32 with it. <c>profiles/address.fixture.json</c> holds
        /// eight more cases, 238: a lone type word is matched as written (<c>ow://Event</c> refuses as <c>bad_world</c>), and
        /// a read at or past the end of a text answers none; <see cref="OWAddress"/> already answered all of them.
        /// <c>phrases.json</c> gains two rows for Location's market fields; <c>profiles/calendar.md</c> cuts a sentence. The
        /// generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>161 -> 162 (2026-12-14)</b>: canonical unchanged, no schema file, ruling or folder-reader fixture moved; folder
        /// format still 0.3.32. The README says a mark is not an extension, whatever its prefix: <c>x_served_trimmed</c>
        /// stays in a file as it was served, and no write carries it (the platform refuses one that does, naming the
        /// key). This package's folder writer keeps the mark as served. <c>profiles/message.md</c> says
        /// what the platform keeps of a trimmed list sent back, and <c>profiles/markdown.md</c> and its fixture (seven new
        /// cases) hold a Markdown reader that sends field by field to the same rule; this package reads neither. The
        /// generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>162 -> 163 (2026-12-14)</b>: canonical unchanged, no schema file, ruling or folder-reader fixture moved; folder
        /// format still 0.3.32. <c>profiles/message.md</c> gains rule 6: the room mark changes nothing in the addressing,
        /// sender, unread and thread rules, so a message that carries <c>x_room_of</c> is read by them exactly as one without
        /// it; <c>profiles/room.md</c> gains rule 7, the same from the room's side. <c>profiles/message.fixture.json</c> holds
        /// eight room-mark cases, 131 in all (addressed 14, unread 31), which <see cref="OWMessage"/> already answered; the
        /// test copy in <c>Tests/Editor/Fixtures/message/</c> is the dist's bytes again. The README now says a tool leaves
        /// <c>x_served_trimmed</c> out of what it sends to the platform, which refuses a write that carries it, naming the
        /// key: this package's element writes do (<c>OWPayload.ReadOnlyFields</c>). The generated models changed in their
        /// serial stamp only.
        /// </para>
        /// <para>
        /// <b>163 -> 164 (2026-12-15)</b>: canonical unchanged, no schema file, ruling or folder-reader fixture moved; folder
        /// format still 0.3.32. <c>profiles/calendar.md</c> now says that <c>{era}</c> prints the era's <c>abbrev</c>, or its
        /// <c>name</c> when the <c>abbrev</c> is absent; that an era's <c>direction</c> is down only when it is the string
        /// <c>down</c> and its <c>restart</c> off only when it is <c>false</c>, any other value reading as the key absent; and
        /// that an <c>abbrev</c> or a <c>step_name</c> that is not a string is ignored and counts toward no size bound.
        /// <c>profiles/calendar.fixture.json</c> holds 17 new cases, 208 in all (112 calendars with 441 steps, 96
        /// refusals); <see cref="OWCalendar"/> reads every one as written once an open era ends at the next era that is not
        /// down (this release's fix). The test copy in <c>Tests/Editor/Fixtures/calendar/</c> is the dist's bytes again.
        /// The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>164 -> 165 (2026-12-15)</b>: canonical unchanged, no schema file, ruling or folder-reader fixture moved; folder
        /// format still 0.3.32. <c>profiles/calendar.md</c> rewrites its steps 4 and 5 as the cases already held them: an
        /// <c>up</c> era holds the steps from its <c>start</c> up to its <c>end</c>, which is not in it, and a <c>down</c>
        /// era the steps below its pivot down to its <c>end</c>, which is; an <c>up</c> era without <c>end</c> runs to the
        /// next <c>up</c> era in order of <c>start</c>, not the list's order; and a line closes up around an empty token in
        /// three passes (the token and the white space beside it with at most one <c>,</c> <c>;</c> or <c>·</c> a side, then
        /// a run of white space to one space, then white space and those marks cut from both ends, on every line).
        /// <c>profiles/calendar.fixture.json</c> holds 13 new cases, 221 in all (125 calendars with 464 steps, 96
        /// refusals); <see cref="OWCalendar"/> reads every one as written. The test copy in
        /// <c>Tests/Editor/Fixtures/calendar/</c> is the dist's bytes again. The generated models changed in their serial
        /// stamp only.
        /// </para>
        /// <para>
        /// <b>165 -> 166 (2026-12-17)</b>: canonical unchanged, no schema file moved; folder format 0.3.33
        /// (<see cref="OWFolderExport.FormatVersion"/> moves with it). The README and a new ruling,
        /// <c>text-may-hold-markdown</c>, say a string field's text may hold CommonMark, shown as it is or drawn, never as
        /// raw HTML and never with a fetched image; four cases hold how a drawn paragraph reads. This package hands a text
        /// over as it is and draws none, so it runs none of them. <c>profiles/identity.md</c> lets a Construct that carries
        /// a calendar hold an <c>x_identity_key</c>, so two worlds' dates can be told comparable, with a new fixture of 29
        /// cases; nothing here reads that key or compares two worlds' dates. <c>profiles/charter.md</c> rule 4 says no text
        /// in a world rules an AI's connection to it, which <see cref="OWCharter"/>'s remarks pass on. The generated models
        /// changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>166 -> 168 (2026-12-18)</b>: canonical unchanged, no schema file moved; folder format still 0.3.33. Serial 167
        /// says what a reader that draws Markdown never draws (raw HTML, an image the text names, a link to an address
        /// outside <c>http</c>, <c>https</c> and <c>ow://</c>), with 22 cases; this package draws none, so it was not pinned
        /// on its own. Serial 168 gives a saved <c>by-links-3d</c> Map one key, <c>x_layout.settings.origin</c>, where the
        /// method's 0 lies on the Map, so its Pins can be handed back as <c>held</c>; nothing here saves or reads back such
        /// a Map, so the 23 <c>saved_maps</c> rows are not run. <c>profiles/layout-by-links-3d.fixture.json</c> holds one
        /// case more, 117, which <see cref="OWLayout"/> already answered as written; the test copy in
        /// <c>Tests/Editor/Fixtures/layout/</c> is the dist's bytes again. The generated models changed in their serial
        /// stamp only.
        /// </para>
        /// <para>
        /// <b>168 -> 169 (2026-12-20)</b>: canonical unchanged, no schema file moved; folder format 0.3.34
        /// (<see cref="OWFolderExport.FormatVersion"/> moves with it): a writer never emits a path with a segment that is
        /// exactly <c>__MACOSX</c>, <c>.DS_Store</c> or <c>Thumbs.db</c>, at any depth, which the writer and the export
        /// already left out (0.69.2). The world file set holds three new OW-4 cases, 123 generated in all, and a new source,
        /// <c>junk</c>: a reader case whose <c>left_out.junk</c> lists four such names inside <c>records/</c> and
        /// <c>media/</c>, which the reader holds none of, and the source's two writer cases, which this package's writer
        /// meets; the test copy in <c>Tests/Editor/Fixtures/owworld~/</c> is the dist's bytes again.
        /// <c>profiles/layout-by-links-3d.fixture.json</c> gains one <c>saved_maps</c> row, which nothing here runs; its
        /// test copy is the dist's bytes again. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>169 -> 170 (2026-12-21)</b>: canonical unchanged, no schema file moved. <c>presentation.json</c> draws
        /// Institution in the pink group and Trait in the blue one, so <see cref="OWPresentation.GroupOf"/> and
        /// <see cref="OWPresentation.ColorFor"/> answer them so; the four groups' colours stay. The layouts keep their order,
        /// which <see cref="OWLayout"/> reads from the layout fixture's own groups. <c>profiles/lens.fixture.json</c> follows
        /// in two nodes of its graph cases; the test copy is the dist's bytes again. The generated models changed in their
        /// serial stamp only.
        /// </para>
        /// <para>
        /// <b>170 -> 171 (2026-12-22)</b>: canonical unchanged, no schema file moved; folder format still 0.3.34.
        /// <c>phrases.json</c> gives every link field its words, 215 rows where it had 37, and <c>profiles/markdown.md</c> lets a
        /// link carry its note's whole path; nothing here reads either. <c>profiles/record.md</c> says a run's <c>version</c> and
        /// <c>seed</c> fix the engine's dice and not what a setup or a person chose, as <see cref="OWRecordMark.Version"/> now
        /// does; its fixture holds one case more, 47, which <see cref="OWRecord"/> already answered as written, and the test copy
        /// is the dist's bytes again. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>171 -> 172 (2026-12-24)</b>: canonical unchanged, no schema file moved. <c>profiles/room.md</c> and
        /// <c>profiles/message.md</c> give <c>x_room_of</c> the word <c>letter</c>, for a message between members sent
        /// outside any room: a room element like the others, and unread like any message. Each fixture holds one case more
        /// (49 and 132), which <see cref="OWRoom"/> and <see cref="OWMessage"/> already answered as written; whether such a
        /// message is a line of a room's talk is not ruled. <c>profiles/family.md</c> and its fixture are new, who is whose
        /// parent and sibling, and nothing here reads them. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>172 -> 173 (2026-12-24)</b>: canonical unchanged, no schema file moved. <c>profiles/room.md</c> rules what 172
        /// left open: a message whose <c>x_room_of</c> is the word <c>letter</c>, as written, is no line in the room and so
        /// in no talk, and <see cref="OWRoom.TalksOf"/> answers nothing for it. The room fixture holds 52 cases, 17
        /// <c>talk_cases</c> and 30 <c>hang_cases</c>, the last read by no reader here. <c>profiles/reveal.md</c> and its
        /// fixture are new, what a reader partway through a book has met, and nothing here reads them.
        /// <c>profiles/review.md</c> shortens a quote and changes no reading. The generated models changed in their serial
        /// stamp only.
        /// </para>
        /// <para>
        /// <b>173 -> 174 (2026-12-25)</b>: canonical unchanged, no schema file moved. <c>profiles/calendar.md</c> says when a
        /// world has a now: a 0, the standard's default, says nothing. <see cref="OWCalendarLens.WorldNow"/> reads it so,
        /// and a lens with a <c>Now</c> of 0 no longer cuts what is dated after 0. The calendar fixture gains 16
        /// <c>world_now_cases</c>, the lens fixture three resolve cases. <c>profiles/location-ties.md</c> and its fixture are new,
        /// who lives at a Location, who holds it and who works there, and nothing here reads them. The generated models
        /// changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>174 -> 176 (2026-12-26)</b>: canonical unchanged, no schema file moved. Serial 175: <c>profiles/strand.md</c>
        /// gives a world's strand a second form, a strand of three (a story or an Event, a Character, a Location) with its
        /// <c>ties</c>, and <see cref="OWStrand"/> reads both; its fixture holds 87 cases where it held 42. Serial 176:
        /// <c>profiles/room.md</c> rules that a mark which is no text makes no <c>letter</c>, as <see cref="OWRoom.TalksOf"/>
        /// already read it, in two more <c>hang_cases</c> (32, read by no reader here); <c>profiles/location-ties.md</c> says to
        /// a writer that a second house is a <c>Holding</c>. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>176 -> 177 (2026-12-28)</b>: canonical unchanged, no schema file moved. <c>profiles/reveal.md</c> says how a book
        /// tells that two Characters are one person (a Relation with supertype <c>Same person</c>), with 15 cases more in its
        /// fixture, and <c>profiles/identity.md</c> names it as the one exception to its third rule. No reader here reads the
        /// reveal page. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>177 -> 178 (2026-12-29)</b>: canonical unchanged, no schema file moved. <c>profiles/reveal.md</c> says how a book
        /// gives an element a later name (a Narrative with supertype <c>Named</c>), with 16 cases more in its fixture. No reader
        /// here reads the reveal page. The generated models changed in their serial stamp only.
        /// </para>
        /// <para>
        /// <b>178 -> 183 (2027-01-02)</b>: canonical <c>00.34.02</c>, a PATCH step: seventeen field descriptions say what their
        /// field is for (serial 179), on ability, character, collective, construct, creature, event, location, marker, relation,
        /// species and zone; no type, field or key moved, and the generated models changed in those summaries. Serial 180:
        /// <c>profiles/message.md</c> shows a sender that is not proved as "from Mara (not confirmed)" and names the hand that
        /// wrote the message, 28 cases more in its fixture. Serial 181, folder format 0.3.35: the README's "Handing a world on"
        /// says what a world file made for somebody else carries, in 40 cases (<c>fixtures/folder-writer/share-carries.cases.json</c>),
        /// and the conformance set's share is built again by it, with one case more; the lens page says which lenses an AI
        /// seat starts with, and no case of its fixture moved. Serial 182: <c>came_in</c> joins <c>server_fields.json</c>, by
        /// which way an element came in, so <see cref="OWElementTypes.ServerFields"/> holds ten. Serial 183:
        /// <c>profiles/grew-from.md</c>, new and optional, which no reader here reads.
        /// </para>
        /// </remarks>
        public const string ManifestSha256 =
            "2b73ce5b31790632969de00a3978e1c2c5da466aa416223c3b5edec64b145729";

        /// <summary>
        /// sha256 of <c>presentation.json</c> as the pinned MANIFEST lists it.
        /// </summary>
        /// <remarks>
        /// The vendored copy at <c>Runtime/Resources/ow-presentation.json</c> must hash to exactly
        /// this. Verified by <c>OWSchemaPinTests</c> on every run, so the sidecar cannot rot
        /// silently the way an unguarded vendored copy always eventually does.
        /// </remarks>
        public const string PresentationSha256 =
            "b06e54317a91beefe30407678a87469cbd0fae7969a10432f010eb8054fd29e7";

        /// <summary>When these constants were last verified against the published dist.</summary>
        public const string PinnedOn = "2027-01-02";

        /// <summary>
        /// ⚑ Rulings that bind THIS SDK and any emitter generating into it. Read the row, not the key.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>Bounds: the <c>maximum: 0</c> trap is GONE from the standard as of canonical
        /// <c>00.30.01</c> / dist.11</b> -- the 26 sentinel fields no longer carry the key at all,
        /// and absence means unbounded, which is what it always meant. (It briefly existed as a
        /// live hazard: an emitter honoring the key naively would have written
        /// <c>[Range(0, 0)]</c> onto every date, weight, height, count and duration in the
        /// standard. Ruled advisory in dist.8, removed at source in dist.11.)
        /// </para>
        /// <para>
        /// <b>What replaces it, and it is subtler.</b> When bounds do surface, the same six names
        /// appear on two types as <i>different quantities</i>: <c>character.charisma</c> is an
        /// unsigned SCORE (0-100), <c>trait.charisma</c> is a signed MODIFIER (-100 to 100),
        /// because a trait is a modifier with an <c>anti_trait</c> sibling and negative is the
        /// point. <b>Never share validation between them.</b>
        /// </para>
        /// <para>
        /// <b>The walk surfaces no bounds, and as of dist.15 that is PERMANENT, not pending.</b>
        /// An earlier draft of the ruling row left the door open ("only then may the walk carry
        /// it"); serial 15 closes it on the argument that reversed an accepted proposal.
        /// The wire does not enforce -- a charisma of 9999 stores against a maximum of 100 -- so a
        /// walk carrying <c>maximum</c> would ship a constraint the platform does not keep, and
        /// any consumer reading a bound is tempted to enforce it. If a docs consumer ever needs
        /// the numbers they belong in the presentation tier as a display hint, never in the
        /// decoder. <c>schema_walk.py</c>'s silence here is <b>load-bearing, not a gap</b>, and
        /// this SDK must never read <c>minimum:</c>/<c>maximum:</c> out of the YAML to fill it.
        /// </para>
        /// <para>
        /// <b><c>change_seq</c> is not unique</b> -- a bulk import stamps every element it creates
        /// with one seq. Never diff, dedupe or key on it. (<see cref="OWSync"/> uses it only as a
        /// watermark maximum, which is safe.)
        /// </para>
        /// <para>
        /// <b><c>""</c> IS the wire's unset for strings</b> -- the server stores them <c>blank=True</c>,
        /// never nullable, so there is no third state. Never round-trip a distinction the wire
        /// cannot carry.
        /// </para>
        /// <para>
        /// <b><c>world</c> is rejected in POST/PATCH bodies</b> -- the API key header determines the
        /// world. Already handled: it is one of the six stripped fields.
        /// </para>
        /// </remarks>
        public const string RulingsPath = "walk/rulings.yaml";
    }
}
