#!/usr/bin/env python3
"""OnlyWorlds schema -> C# Unity models (the emitter).

Reads the VENDORED, hash-verified schema distribution under codegen/schema-dist/
and emits one C# file per element type into
Packages/com.onlyworlds.sdk/Runtime/Models/Generated/, plus a slug<->Type
registry that OWPin's generic link needs to resolve a target.

    python codegen/generate_models.py            # emit
    python codegen/generate_models.py --check    # exit 1 if the tree would change

THE WALK IS IMPORTED, NEVER RE-IMPLEMENTED. schema_walk.py is the one decoder of
what the YAMLs mean; the dist's own README says "vendor it or port it, but keep
its semantics", and ten copies of it were deleted on 2026-07-28 for exactly the
reason this file does not make an eleventh. If this emitter needs something the
walk does not return, the fix is upstream in schema-dist, not a local patch.

WHAT THE RULING TABLE BINDS HERE (walk/rulings.yaml, read the row not the key):

  nullable-by-default  -- ONLY `name` is required. Every scalar int is emitted as
      SerializableNullable<int>, never int. No `required:` list is enforced in
      construction; pin/marker's lists are schema intent, not wire enforcement,
      and Titus ruled them dropped from canonical.
  string-empty-is-unset -- strings are plain `string`. "" IS the wire's unset;
      keel stores them blank=True and never nullable, so there is no third state
      and the emitter must not invent one by making strings nullable. Scalar
      strings are therefore INITIALIZED to "" (a fresh model says what the wire
      says, and what Unity's serializer turns null into after a reload anyway),
      and the registry lists them per type (StringFieldNames) so the write path
      can map a null that still reaches it back to "". Single links are strings
      too but NOT scalar strings: null is a link's unset, and "" is not an id.
  maximum-is-advisory-and-zero-means-unbounded -- NO range validation is emitted.
      The walk does not surface bounds at all, and that silence is load-bearing.
      Reading `minimum:`/`maximum:` directly out of the YAML here would be
      re-deriving schema semantics OUTSIDE the one decoder, which the row
      forbids in as many words.
  extension-passthrough -- handled by OWElement's [JsonExtensionData] bag, which
      every generated class inherits. Nothing to emit per type.
  unknown-field-types-must-be-surfaced -- a real note sink is passed on every
      walk call and every note is printed AND written into the generated header.
      The walk's default sink is a no-op, so a pinned older walk meeting a newer
      schema drops fields in silence; --check treats an unexpected note as a
      hard failure.
  required-world-wire-caveat -- `world` is on OWElement as a read-only property.
      Not emitted per type.

CONVENTIONS REPRODUCED FROM THE THREE HAND-WRITTEN PROVING MODELS
(Runtime/Models/OWCharacter.cs, OWPin.cs, OWMarker.cs -- they are the contract):

  * [Serializable] + [JsonObject(MemberSerialization.OptIn)] on EVERY class.
    OptIn is load-bearing, not tidiness: Newtonsoft's default is OptOut, which
    serializes public properties beside the attributed fields, sending every
    field to the wire twice ("name" AND "Name"). The server ignores the
    PascalCase copies, so it survived a day of green tests and a real
    1,087-element world. Newtonsoft does NOT inherit [JsonObject], so the line
    must be repeated on every subclass, and a member reaches the wire only if it
    carries [JsonProperty].
  * [SerializeField] private backing field, camelCase with a leading underscore.
  * Public property, PascalCase. Scalars and single-links get get/set; LISTS ARE
    GET-ONLY and initialized inline, matching OWCharacter -- reassigning a list
    Unity is serializing is how you lose a reference silently.
  * Field ORDER is the schema's document order, which IS display order.
  * Links are bare UUIDs (v2 wire truth): single-link -> string,
    multi-link -> List<string>, no _ids suffix (dead v1 dialect), no link stubs.
  * generic-link (pin.element only) -> the element_type/element_id STRING PAIR,
    not one field named `element`. The walk's own note says so.
"""

from __future__ import annotations

import argparse
import difflib
import sys
from pathlib import Path

CODEGEN = Path(__file__).resolve().parent
REPO = CODEGEN.parent
DIST_DIR = CODEGEN / "schema-dist"
SCHEMA_DIR = DIST_DIR / "schema"
OUT_DIR = REPO / "Packages" / "com.onlyworlds.sdk" / "Runtime" / "Models" / "Generated"

# Bytecode writing OFF before the import. Importing from the vendored tree makes
# CPython drop walk/__pycache__/*.pyc INSIDE a hash-verified directory, and a
# verifier that refuses untracked files there goes red for a file the import
# itself created. (Kael hit exactly this on the npm side, 2026-07-29.)
sys.dont_write_bytecode = True
sys.path.insert(0, str(DIST_DIR / "walk"))
import schema_walk as walk  # noqa: E402  (path must be set first)

ELEMENT_TYPES = walk.ELEMENT_TYPES

# ---------------------------------------------------------------------------
# Notes from the walk. Two are EXPECTED at the pinned dist; anything else is a
# schema the emitter cannot fully read, and emitting a partial type from a
# schema you cannot fully read is the failure the ruling row exists to prevent.
# ---------------------------------------------------------------------------
EXPECTED_NOTE_PREFIXES = (
    "pin.element: `generic-link`",
    "relation.events: field declared more than once",
)

notes: list[str] = []


def note(msg: str) -> None:
    notes.append(msg)


def unexpected_notes() -> list[str]:
    return [n for n in notes if not n.startswith(EXPECTED_NOTE_PREFIXES)]


# ---------------------------------------------------------------------------
# Naming
# ---------------------------------------------------------------------------
def class_name(slug: str) -> str:
    """`character` -> `OWCharacter`. Matches the three hand-written models."""
    return "OW" + slug.capitalize()


def pascal(field: str) -> str:
    """`hit_points` -> `HitPoints`; `STR` -> `Str`.

    The all-caps case is the schema's six TTRPG stats, and the hand-written
    OWCharacter names them Str/Dex/Con/Int/Wis/Cha -- so the JSON key stays
    `STR` while the C# property reads as a name rather than a shout. `Int` is
    legal as a property name (only lowercase `int` is the keyword).
    """
    if field.isupper():
        return field[0] + field[1:].lower()
    return "".join(part.capitalize() for part in field.split("_"))


def camel(field: str) -> str:
    """Backing-field name, without the leading underscore. `STR` -> `str`."""
    p = pascal(field)
    return p[0].lower() + p[1:]


def escape_xml(text: str) -> str:
    return text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


# ---------------------------------------------------------------------------
# Field emission
# ---------------------------------------------------------------------------
def cs_type(kind: str) -> str:
    return {
        "scalar_str": "string",
        "scalar_int": "SerializableNullable<int>",
        "single": "string",
        "multi": "List<string>",
    }[kind]


def emit_field(spec: dict, lines: list[str]) -> None:
    """One backing field, with its doc comment, in the hand-written style."""
    kind = spec["kind"]

    if kind == "generic":
        # pin.element. The generic link is a (type, id) PAIR on the wire, so it
        # is two fields with two JSON names -- never one field called `element`.
        desc = spec.get("desc", "")
        lines.append("        /// <summary>")
        lines.append(f"        /// Element type slug the link points at, e.g. <c>character</c>.")
        lines.append("        /// </summary>")
        lines.append("        /// <remarks>")
        lines.append("        /// The schema's ONLY <c>generic-link</c>: it points at any element type, carried on")
        lines.append("        /// the wire as an (<c>element_type</c>, <c>element_id</c>) pair rather than a bare")
        lines.append("        /// UUID. Resolve the slug through <see cref=\"OWElementTypes\"/>.")
        if desc:
            lines.append(f"        /// <para>Schema: {escape_xml(desc)}</para>")
        lines.append("        /// </remarks>")
        lines.append('        [JsonProperty("element_type")]')
        lines.append("        [SerializeField] private string _elementType;")
        lines.append("")
        lines.append("        /// <summary>UUID of the element the link points at.</summary>")
        lines.append('        [JsonProperty("element_id")]')
        lines.append("        [SerializeField] private string _elementId;")
        lines.append("")
        return

    name = spec["name"]
    desc = spec.get("desc", "")
    if desc:
        lines.append(f"        /// <summary>{escape_xml(desc)}</summary>")
    if kind in ("single", "multi"):
        target = spec.get("target")
        arity = "UUID" if kind == "single" else "UUIDs"
        if target:
            lines.append(
                f"        /// <remarks>Link: {arity} of {target}. Bare id{'s' if kind == 'multi' else ''}"
                " -- resolve through the cache.</remarks>"
            )
        else:
            # A link the walk could not resolve. Say so in the generated file
            # rather than emitting a confident-looking untargeted link.
            lines.append(
                f"        /// <remarks>Link: {arity} with NO resolved category in the schema.</remarks>"
            )

    lines.append(f'        [JsonProperty("{name}")]')
    decl = f"        [SerializeField] private {cs_type(kind)} _{camel(name)}"
    if kind == "multi":
        decl += " = new List<string>()"
    elif kind == "scalar_str":
        # rulings.yaml string-empty-is-unset: "" is the wire's only unset string.
        decl += ' = ""'
    lines.append(decl + ";")
    lines.append("")


def emit_property(spec: dict, lines: list[str]) -> None:
    kind = spec["kind"]

    if kind == "generic":
        lines.append("        public string ElementType { get => _elementType; set => _elementType = value; }")
        lines.append("        public string ElementId { get => _elementId; set => _elementId = value; }")
        lines.append("")
        lines.append("        /// <summary>True when the generic link points somewhere resolvable.</summary>")
        lines.append(
            "        public bool HasTarget => "
            "!string.IsNullOrEmpty(_elementType) && !string.IsNullOrEmpty(_elementId);"
        )
        lines.append("")
        return

    name = spec["name"]
    prop = pascal(name)
    backing = f"_{camel(name)}"

    if kind == "multi":
        # Get-only, exactly as the hand-written models do it. A settable list
        # property lets a caller swap out the instance Unity is serializing.
        lines.append(f"        public List<string> {prop} => {backing};")
    else:
        lines.append(
            f"        public {cs_type(kind)} {prop} "
            f"{{ get => {backing}; set => {backing} = value; }}"
        )


# ---------------------------------------------------------------------------
# File emission
# ---------------------------------------------------------------------------
def provenance() -> list[str]:
    version = (DIST_DIR / "VERSION").read_text(encoding="utf-8").strip().splitlines()
    return [f"// {line.strip()}" for line in version]


def emit_type(slug: str, fields: list[dict], doc_desc: str | None) -> str:
    cls = class_name(slug)
    lines: list[str] = []

    lines.append("// GENERATED from the OnlyWorlds schema distribution -- DO NOT EDIT.")
    lines.append("// Regenerate: python codegen/generate_models.py   (drift guard: codegen/check_drift.py)")
    lines.append("//")
    lines += provenance()
    lines.append("")
    lines.append("using System;")
    lines.append("using System.Collections.Generic;")
    lines.append("using Newtonsoft.Json;")
    lines.append("using UnityEngine;")
    lines.append("")
    lines.append("namespace OnlyWorlds.Sdk")
    lines.append("{")

    lines.append("    /// <summary>")
    if doc_desc:
        lines.append(f"    /// {escape_xml(doc_desc)}")
    else:
        lines.append(f"    /// The <c>{slug}</c> element type.")
    lines.append("    /// </summary>")
    lines.append("    /// <remarks>")
    lines.append("    /// <para>")
    lines.append("    /// Only <c>name</c> is required (rulings.yaml: <c>nullable-by-default</c>). Every scalar")
    lines.append("    /// integer is a <see cref=\"SerializableNullable{T}\"/> because unset and 0 are different")
    lines.append("    /// claims, and no range validation is generated -- <c>maximum:</c> is advisory and the")
    lines.append("    /// walk does not surface bounds at all.")
    lines.append("    /// </para>")
    lines.append("    /// <para>")
    lines.append("    /// Field order is the schema's document order, which is also display order.")
    lines.append("    /// </para>")
    lines.append("    /// </remarks>")

    # OptIn must be repeated on every subclass -- Newtonsoft does not inherit
    # [JsonObject]. The hand-written models carry this comment; so does every
    # generated one, because the emitter is where the rule now lives.
    lines.append("    // OptIn must be repeated on every subclass -- Newtonsoft does not inherit [JsonObject],")
    lines.append("    // so a model without it silently serializes every public property alongside the")
    lines.append("    // attributed fields, duplicating each one on the wire.")
    lines.append("    [Serializable]")
    lines.append("    [JsonObject(MemberSerialization.OptIn)]")
    lines.append(f"    public class {cls} : OWElement")
    lines.append("    {")

    current_section = None
    for spec in fields:
        section = spec.get("section")
        if section != current_section:
            current_section = section
            if section:
                dashes = "-" * max(4, 60 - len(section))
                lines.append(f"        // -- {section} {dashes}")
                lines.append("")
        emit_field(spec, lines)

    lines.append("        // -- Accessors --------------------------------------------------------")
    lines.append("")
    current_section = None
    for spec in fields:
        section = spec.get("section")
        if section != current_section and current_section is not None:
            lines.append("")
        current_section = section
        emit_property(spec, lines)

    lines.append("    }")
    lines.append("}")
    return "\n".join(lines) + "\n"


def _chunk(items: list[str], size: int):
    for i in range(0, len(items), size):
        yield items[i:i + size]


# The fields that exist on every wire body and in no element YAML. They are
# server-managed and read-only on OWElement; the schema has no place to declare
# them, so they are the emitter's one legitimate literal. `created_by` joined on
# 2026-09-29: keel put it on every v2 body (the membership that created the
# element, or null), folder spec section 5 calls it server-managed and not part
# of the standard, and the live world has carried it since b9e68b080.
# `changed_by` and `changed_via` joined on 2026-10-16: keel stamps
# the membership and the door of every write, and schema-dist serial 24 names
# both as server-set body keys. `changed_client` joined on 2026-10-22: keel
# stamps the name a client gave in X-OW-Client, and schema-dist serial 46 names
# it beside the other two.
SERVER_MANAGED_FIELDS = [
    "type", "created_at", "updated_at", "change_seq", "created_by", "changed_by", "changed_via",
    "changed_client",
]


def base_field_names() -> list[str]:
    """The base wire fields, DERIVED from base_properties.yaml rather than retyped.

    Two transformations the schema does not carry, both deliberate:

      * Schema keys are TitleCase (`Id`, `Name`, `Image_URL`); the wire is
        snake_case. Lowercasing is the whole mapping -- `Image_URL` -> `image_url`.
      * `world` is KEPT here even though the v2 API rejects it in a request body
        (rulings.yaml: required-world-wire-caveat). This list answers "does a model
        know this key when READING", and world is present on every body the server
        returns. Stripping it on write is OWPayload's job, not this list's.

    Reading the YAML rather than restating it means a base_properties change
    reaches this list on the next regeneration instead of never.
    """
    return schema_base_field_names() + SERVER_MANAGED_FIELDS


def schema_base_field_names() -> list[str]:
    """base_properties.yaml's fields alone, lowercased to their wire spelling: schema.json's `base`, `world`
    included (it names the element's world and is not a field of it, so IsOwnField leaves it out)."""
    doc = walk.load_yaml(SCHEMA_DIR, "base_properties")
    return [key.lower() for key in (doc.get("properties") or {})]


SERVER_FIELDS_FILE = DIST_DIR / "server_fields.json"

# The base field that names the element's world and is not a field of it (rulings.yaml
# required-world-wire-caveat; the dist README's "Reading schema.json", serial 153).
WORLD_KEY = "world"


def server_fields() -> dict[str, list[str]]:
    """server_fields.json (serial 153 on), read as data: the names of its three lists, in the file's order, and of the
    first list the ones of kind `author`.

    Refuses a version other than 1, a list that is empty or holds an entry with no name, a key named twice, and a
    prefix that is not lower case ending in `_`, so a file this emitter cannot read never becomes a partial list.
    """
    import json

    doc = json.loads(SERVER_FIELDS_FILE.read_text(encoding="utf-8"))
    if doc.get("version") != 1:
        raise SystemExit(f"server_fields.json: version {doc.get('version')!r}, this emitter reads 1")

    def names(key: str) -> list[str]:
        rows = doc.get(key)
        if not isinstance(rows, list) or not rows:
            raise SystemExit(f"server_fields.json: {key} is not a list")
        out = []
        for row in rows:
            name = row.get("name") if isinstance(row, dict) else None
            if not isinstance(name, str) or not name:
                raise SystemExit(f"server_fields.json: {key} holds an entry with no name")
            out.append(name)
        return out

    server, marks = names("server_fields"), names("marks")
    prefixes = doc.get("extension_prefixes")
    if (not isinstance(prefixes, list) or not prefixes
            or not all(isinstance(p, str) and p.endswith("_") and p[:-1].isalpha() and p == p.lower() for p in prefixes)):
        raise SystemExit("server_fields.json: extension_prefixes is not a list of lower-case prefixes ending in _")
    listed = server + marks
    if len(set(listed)) != len(listed):
        raise SystemExit("server_fields.json names one key twice")
    authors = [row["name"] for row in doc["server_fields"] if row.get("kind") == "author"]
    if not authors:
        raise SystemExit("server_fields.json gives no key the kind author")
    return {"server_fields": server, "author_fields": authors, "marks": marks, "extension_prefixes": list(prefixes)}


# Base keys that are strings in base_properties.yaml but are NOT scalar text:
# `id` is identity (null means "mint one"), `world` is a link the wire never takes.
NOT_SCALAR_STRINGS = {"id", "world"}


def base_string_field_names() -> list[str]:
    """The base SCALAR string fields, derived from base_properties.yaml.

    rulings.yaml string-empty-is-unset binds "all scalar string fields", and the
    base ones (name, description, supertype, subtype, image_url) are the fields
    every element has. Derived rather than retyped, like base_field_names().
    """
    doc = walk.load_yaml(SCHEMA_DIR, "base_properties")
    return [
        key.lower() for key, spec in (doc.get("properties") or {}).items()
        if (spec or {}).get("type") == "string" and key.lower() not in NOT_SCALAR_STRINGS
    ]


def emit_registry(per_type: dict[str, list[dict]]) -> str:
    lines: list[str] = []
    lines.append("// GENERATED from the OnlyWorlds schema distribution -- DO NOT EDIT.")
    lines.append("// Regenerate: python codegen/generate_models.py   (drift guard: codegen/check_drift.py)")
    lines.append("//")
    lines += provenance()
    lines.append("")
    lines.append("using System;")
    lines.append("using System.Collections.Generic;")
    lines.append("")
    lines.append("namespace OnlyWorlds.Sdk")
    lines.append("{")
    lines.append("    /// <summary>")
    lines.append("    /// Every element type in the standard, and the C# class that models it.")
    lines.append("    /// </summary>")
    lines.append("    /// <remarks>")
    lines.append("    /// <para>")
    lines.append("    /// GENERATED, so the membership list cannot drift from the models beside it. This is the")
    lines.append("    /// resolver <see cref=\"OWPin\"/>'s generic link needs: the wire hands over an")
    lines.append("    /// <c>element_type</c> slug and an <c>element_id</c>, and the slug has to become a type")
    lines.append("    /// before anything can be deserialized into it.")
    lines.append("    /// </para>")
    lines.append("    /// <para>")
    lines.append("    /// Both directions are exposed because both are needed and neither is derivable from the")
    lines.append("    /// other at a glance: <see cref=\"TypeFor\"/> for reading the wire,")
    lines.append("    /// <see cref=\"SlugFor\"/> for writing to it.")
    lines.append("    /// </para>")
    lines.append("    /// </remarks>")
    lines.append("    public static class OWElementTypes")
    lines.append("    {")
    lines.append("        /// <summary>Every element type slug, in the standard's own order.</summary>")
    lines.append("        public static readonly string[] Slugs =")
    lines.append("        {")
    # Wrap the slug list at a readable width.
    row: list[str] = []
    width = 0
    for slug in ELEMENT_TYPES:
        token = f'"{slug}",'
        if width + len(token) + 1 > 88:
            lines.append("            " + " ".join(row))
            row, width = [], 0
        row.append(token)
        width += len(token) + 1
    if row:
        lines.append("            " + " ".join(row))
    lines.append("        };")
    lines.append("")
    lines.append("        private static readonly Dictionary<string, Type> _bySlug =")
    lines.append("            new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)")
    lines.append("        {")
    for slug in ELEMENT_TYPES:
        lines.append(f'            {{ "{slug}", typeof({class_name(slug)}) }},')
    lines.append("        };")
    lines.append("")
    lines.append("        private static readonly Dictionary<Type, string> _bySlugReverse = BuildReverse();")
    lines.append("")
    lines.append("        private static Dictionary<Type, string> BuildReverse()")
    lines.append("        {")
    lines.append("            var map = new Dictionary<Type, string>();")
    lines.append("            foreach (var pair in _bySlug) map[pair.Value] = pair.Key;")
    lines.append("            return map;")
    lines.append("        }")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append("        /// The model type for a slug, or <c>null</c> when the slug is not in the standard.")
    lines.append("        /// </summary>")
    lines.append("        /// <remarks>")
    lines.append("        /// Returns null rather than throwing: an unknown slug means a world written by a")
    lines.append("        /// NEWER standard than this package was generated against, which a reader should")
    lines.append("        /// report and skip, not crash on. Matching is case-insensitive because the wire's")
    lines.append("        /// casing is not something a caller should have to know.")
    lines.append("        /// </remarks>")
    lines.append("        public static Type TypeFor(string slug)")
    lines.append("        {")
    lines.append("            if (string.IsNullOrEmpty(slug)) return null;")
    lines.append("            return _bySlug.TryGetValue(slug, out var type) ? type : null;")
    lines.append("        }")
    lines.append("")
    lines.append("        /// <summary>The slug for a model type, or <c>null</c> if it is not a generated model.</summary>")
    lines.append("        public static string SlugFor(Type type)")
    lines.append("        {")
    lines.append("            if (type == null) return null;")
    lines.append("            return _bySlugReverse.TryGetValue(type, out var slug) ? slug : null;")
    lines.append("        }")
    lines.append("")
    lines.append("        /// <summary>The slug for a model type.</summary>")
    lines.append("        public static string SlugFor<T>() where T : OWElement => SlugFor(typeof(T));")
    lines.append("")
    lines.append("        /// <summary>True when the slug names a type in the standard.</summary>")
    lines.append("        public static bool IsKnown(string slug) => TypeFor(slug) != null;")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append("        /// The JSON field names each generated model carries, per slug -- NOT including the")
    lines.append("        /// shared base fields.")
    lines.append("        /// </summary>")
    lines.append("        /// <remarks>")
    lines.append("        /// Generated alongside the models so a test can ask what a model knows without")
    lines.append("        /// reflecting over private fields, and so a folder reader can report an unknown key")
    lines.append("        /// rather than swallowing it. <c>pin</c> carries <c>element_type</c> and")
    lines.append("        /// <c>element_id</c> here, which is what the wire carries -- there is no field named")
    lines.append("        /// <c>element</c>.")
    lines.append("        /// </remarks>")
    lines.append("        public static readonly IReadOnlyDictionary<string, string[]> FieldNames =")
    lines.append("            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)")
    lines.append("        {")
    for slug in ELEMENT_TYPES:
        names: list[str] = []
        for spec in per_type[slug]:
            if spec["kind"] == "generic":
                names += ["element_type", "element_id"]
            else:
                names.append(spec["name"])
        joined = ", ".join(f'"{n}"' for n in names)
        lines.append(f'            {{ "{slug}", new[] {{ {joined} }} }},')
    lines.append("        };")
    lines.append("")
    lines.append("        /// <summary>Field names on <see cref=\"OWElement\"/>, shared by every type.</summary>")
    lines.append("        /// <remarks>")
    lines.append("        /// A CONSTANT in the emitter rather than a walk result: these are")
    lines.append("        /// <c>base_properties.yaml</c>'s fields (lowercased to their wire spelling) plus the")
    lines.append("        /// server-managed fields that live in no element YAML at all. Change it in")
    lines.append("        /// <c>codegen/generate_models.py</c> beside <see cref=\"OWElement\"/>, never here.")
    lines.append("        /// It sits next to the generated per-type lists so a caller can ask \"does this")
    lines.append("        /// model know this key?\" in one place.")
    lines.append("        /// It mixes two lists: the base fields (<c>world</c> among them) and eight of the ten")
    lines.append("        /// <see cref=\"ServerFields\"/> (not <c>doors</c> or <c>came_in</c>). To ask whether a key is one of an element's own")
    lines.append("        /// fields, use <see cref=\"IsOwnField\"/>.")
    lines.append("        /// </remarks>")
    lines.append("        public static readonly string[] BaseFieldNames =")
    lines.append("        {")
    for chunk in _chunk(base_field_names(), 6):
        lines.append("            " + " ".join(f'"{n}",' for n in chunk))
    lines.append("        };")
    lines.append("")
    sf = server_fields()

    def literal_lines(names: list[str]) -> None:
        lines.append("        {")
        for chunk in _chunk(names, 6):
            lines.append("            " + " ".join(f'"{n}",' for n in chunk))
        lines.append("        };")
        lines.append("")

    lines.append("        /// <summary>")
    lines.append("        /// The base fields every element has, as <c>schema.json</c>'s <c>base</c> lists them, and nothing else:")
    lines.append("        /// <see cref=\"BaseFieldNames\"/> without the server's keys. <c>world</c> is among them; it names the")
    lines.append("        /// element's world, a served body does not carry it, and it is not one of the element's own fields.")
    lines.append("        /// Internal: <see cref=\"IsOwnField\"/> and the tests read it.")
    lines.append("        /// </summary>")
    lines.append("        internal static readonly string[] SchemaBaseFieldNames =")
    literal_lines(schema_base_field_names())
    lines.append("        /// <summary>")
    lines.append("        /// The keys the server adds to an element body it serves (<c>server_fields.json</c>'s <c>server_fields</c>,")
    lines.append("        /// in its order): the type, the times and <c>change_seq</c>, and who made the element and its last write,")
    lines.append("        /// through which door, and by which way the element came in. None of them is a field of the world.")
    lines.append("        /// </summary>")
    lines.append("        public static readonly string[] ServerFields =")
    literal_lines(sf["server_fields"])
    lines.append("        /// <summary>")
    lines.append("        /// Those of <see cref=\"ServerFields\"/> that say which member and which tool wrote an element, and by which way")
    lines.append("        /// it came in (<c>server_fields.json</c>'s kind <c>author</c>): what a world file handed on leaves out. Internal:")
    lines.append("        /// <see cref=\"OWWorldArchive\"/> and the tests read it.")
    lines.append("        /// </summary>")
    lines.append("        internal static readonly string[] AuthorFields =")
    literal_lines(sf["author_fields"])
    lines.append("        /// <summary>")
    lines.append("        /// The marks the server sets on an element it serves (<c>server_fields.json</c>'s <c>marks</c>): a hidden")
    lines.append("        /// element, a stub the reader knows of, the names served with ids left out. A reader shows them as marks;")
    lines.append("        /// none is a field of the world, whatever its prefix (<c>x_served_trimmed</c>). Internal, as the")
    lines.append("        /// TypeScript SDK keeps it: <see cref=\"IsOwnField\"/> and the tests read it.")
    lines.append("        /// </summary>")
    lines.append("        internal static readonly string[] Marks =")
    literal_lines(sf["marks"])
    lines.append("        /// <summary>")
    lines.append("        /// The prefixes that make a key an extension field of the world (<c>server_fields.json</c>'s")
    lines.append("        /// <c>extension_prefixes</c>), matched as written: <c>X_mood</c> and <c>xenon</c> are not extensions.")
    lines.append("        /// </summary>")
    lines.append("        public static readonly string[] ExtensionPrefixes =")
    literal_lines(sf["extension_prefixes"])
    lines.append("        /// <summary>")
    lines.append("        /// True when <paramref name=\"key\"/> in an element body of type <paramref name=\"slug\"/> is one of the")
    lines.append("        /// element's own fields, the rule under the schema distribution README's \"Reading schema.json\".")
    lines.append("        /// </summary>")
    lines.append("        /// <remarks>")
    lines.append("        /// Own fields are the base fields and the type's fields, each under the key it has in a body (a Pin's")
    lines.append("        /// generic link is <c>element_type</c> and <c>element_id</c>, never <c>element</c>), and any key that")
    lines.append("        /// starts with one of <see cref=\"ExtensionPrefixes\"/>. Not fields: <c>world</c> (a field of no")
    lines.append("        /// element), every key in <see cref=\"ServerFields\"/> or among the marks (<c>hidden</c>,")
    lines.append("        /// <c>known_of</c>, <c>x_served_trimmed</c>) whatever its prefix, and any other key, whether a list")
    lines.append("        /// names it or not (another type's field, a tool's folder key). The key and the slug are matched as")
    lines.append("        /// written, case included (<c>STR</c> on a Character, never <c>str</c>), as the TypeScript SDK matches")
    lines.append("        /// them: <c>\"Character\"</c> is not a slug here, where <see cref=\"FieldNames\"/> and the other")
    lines.append("        /// per-type lists read a slug without case. A slug that is not one of")
    lines.append("        /// <see cref=\"Slugs\"/> has only its prefixed keys. The rule is about keys: a field with an unset")
    lines.append("        /// value is still a field. The TypeScript SDK's <c>isOwnField</c>.")
    lines.append("        /// </remarks>")
    lines.append("        public static bool IsOwnField(string slug, string key)")
    lines.append("        {")
    lines.append("            if (string.IsNullOrEmpty(key)) return false;")
    lines.append("            if (Array.IndexOf(ServerFields, key) >= 0 || Array.IndexOf(Marks, key) >= 0) return false;")
    lines.append("            foreach (var prefix in ExtensionPrefixes)")
    lines.append("                if (key.StartsWith(prefix, StringComparison.Ordinal)) return true;")
    lines.append("            if (string.IsNullOrEmpty(slug) || Array.IndexOf(Slugs, slug) < 0) return false;")
    lines.append(f"            if (key == \"{WORLD_KEY}\") return false;")
    lines.append("            return Array.IndexOf(SchemaBaseFieldNames, key) >= 0 || Array.IndexOf(FieldNames[slug], key) >= 0;")
    lines.append("        }")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append("        /// The SCALAR string fields each generated model carries, per slug -- NOT including the")
    lines.append('        /// shared base ones (<see cref="BaseStringFieldNames"/>).')
    lines.append("        /// </summary>")
    lines.append("        /// <remarks>")
    lines.append('        /// rulings.yaml <c>string-empty-is-unset</c>: for these, <c>""</c> IS the wire\'s unset and')
    lines.append('        /// there is no third state, so the write path sends <c>""</c> where a caller left')
    lines.append("        /// <c>null</c>. Single links are strings too and are deliberately absent: <c>null</c> is a")
    lines.append("        /// link's unset. A type with no scalar string of its own maps to an empty array.")
    lines.append("        /// </remarks>")
    lines.append("        public static readonly IReadOnlyDictionary<string, string[]> StringFieldNames =")
    lines.append("            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)")
    lines.append("        {")
    for slug in ELEMENT_TYPES:
        names = [spec["name"] for spec in per_type[slug] if spec["kind"] == "scalar_str"]
        joined = ", ".join(f'"{n}"' for n in names)
        lines.append(f'            {{ "{slug}", new string[] {{ {joined} }} }},' if names
                     else f'            {{ "{slug}", new string[0] }},')
    lines.append("        };")
    lines.append("")
    lines.append('        /// <summary>Scalar string fields on <see cref="OWElement"/>, shared by every type.</summary>')
    lines.append("        /// <remarks>")
    lines.append("        /// Derived from <c>base_properties.yaml</c>'s string fields minus <c>id</c> (identity: null")
    lines.append("        /// means mint one) and <c>world</c> (a link, and never sent).")
    lines.append("        /// </remarks>")
    lines.append("        public static readonly string[] BaseStringFieldNames =")
    lines.append("        {")
    for chunk in _chunk(base_string_field_names(), 6):
        lines.append("            " + " ".join(f'"{n}",' for n in chunk))
    lines.append("        };")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append('        /// True when <paramref name="field"/> is a scalar string on this type, base fields included.')
    lines.append("        /// </summary>")
    lines.append("        /// <remarks>")
    lines.append("        /// An unknown slug answers for the base fields only: a type from a newer standard still")
    lines.append("        /// has a name and a description, and nothing else about it can be assumed.")
    lines.append("        /// </remarks>")
    lines.append("        public static bool IsStringField(string slug, string field)")
    lines.append("        {")
    lines.append("            if (string.IsNullOrEmpty(field)) return false;")
    lines.append("            if (Array.IndexOf(BaseStringFieldNames, field) >= 0) return true;")
    lines.append("            return !string.IsNullOrEmpty(slug)")
    lines.append("                && StringFieldNames.TryGetValue(slug, out var names)")
    lines.append("                && Array.IndexOf(names, field) >= 0;")
    lines.append("        }")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append("        /// The integer fields each generated model carries, per slug (the schema's <c>scalar_int</c>; the")
    lines.append("        /// shared base fields hold none). A type with no integer field maps to an empty array.")
    lines.append("        /// </summary>")
    lines.append("        /// <remarks>")
    lines.append("        /// The kinds a write is checked against before sending (<see cref=\"IsIntegerField\"/>,")
    lines.append("        /// <see cref=\"IsTextField\"/>): the server stores a value of another kind as something else.")
    lines.append("        /// </remarks>")
    lines.append("        public static readonly IReadOnlyDictionary<string, string[]> IntegerFieldNames =")
    lines.append("            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)")
    lines.append("        {")
    for slug in ELEMENT_TYPES:
        names = [spec["name"] for spec in per_type[slug] if spec["kind"] == "scalar_int"]
        joined = ", ".join(f'"{n}"' for n in names)
        lines.append(f'            {{ "{slug}", new string[] {{ {joined} }} }},' if names
                     else f'            {{ "{slug}", new string[0] }},')
    lines.append("        };")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append('        /// True when <paramref name="field"/> is an integer field of this type in the standard; false for a')
    lines.append("        /// slug outside the standard.")
    lines.append("        /// </summary>")
    lines.append("        public static bool IsIntegerField(string slug, string field)")
    lines.append("        {")
    lines.append("            return !string.IsNullOrEmpty(slug) && !string.IsNullOrEmpty(field)")
    lines.append("                && IntegerFieldNames.TryGetValue(slug, out var names)")
    lines.append("                && Array.IndexOf(names, field) >= 0;")
    lines.append("        }")
    lines.append("")
    generic_type_keys = [(slug, spec.get("type_key", "element_type")) for slug in ELEMENT_TYPES
                         for spec in per_type[slug] if spec["kind"] == "generic"]
    lines.append("        /// <summary>")
    lines.append('        /// True when <paramref name="field"/> is a text field of this type in the standard: a scalar string,')
    lines.append("        /// base fields included, or a generic link's type key (" + ", ".join(
        f"<c>{s}.{k}</c>" for s, k in generic_type_keys) + "), which the wire carries as text. False for a")
    lines.append('        /// slug outside the standard, unlike <see cref="IsStringField"/>.')
    lines.append("        /// </summary>")
    lines.append("        public static bool IsTextField(string slug, string field)")
    lines.append("        {")
    lines.append("            if (string.IsNullOrEmpty(field) || !StringFieldNames.ContainsKey(slug ?? \"\")) return false;")
    for s, k in generic_type_keys:
        lines.append(f'            if (string.Equals(slug, "{s}", StringComparison.OrdinalIgnoreCase) && field == "{k}") return true;')
    lines.append("            return IsStringField(slug, field);")
    lines.append("        }")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append("        /// The type each link field points at, per slug: the field's wire name to the target's slug,")
    lines.append("        /// in the schema's field order -- NOT including the shared base fields.")
    lines.append("        /// </summary>")
    lines.append("        /// <remarks>")
    lines.append("        /// The walk's <c>target</c> for every <c>single-link</c> and <c>multi-link</c>, the same word")
    lines.append("        /// each model's link field names in its doc comment. <c>pin</c>'s generic pair is absent:")
    lines.append("        /// its <c>element_type</c> names its target. A type with no link of its own maps to an")
    lines.append("        /// empty table.")
    lines.append("        /// </remarks>")
    lines.append("        public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LinkTargets =")
    lines.append("            new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)")
    lines.append("        {")
    for slug in ELEMENT_TYPES:
        pairs = [(spec["name"], spec["target"]) for spec in per_type[slug]
                 if spec["kind"] in ("single", "multi") and spec.get("target")]
        joined = ", ".join(f'{{ "{n}", "{t}" }}' for n, t in pairs)
        lines.append(f'            {{ "{slug}", new Dictionary<string, string> {{ {joined} }} }},' if pairs
                     else f'            {{ "{slug}", new Dictionary<string, string>() }},')
    lines.append("        };")
    lines.append("")
    lines.append("        /// <summary>")
    lines.append('        /// The slug <paramref name="field"/> links to on this type (<see cref="LinkTargets"/>); null')
    lines.append("        /// when the field is not one of its links or the slug is not in the standard.")
    lines.append("        /// </summary>")
    lines.append("        public static string LinkTarget(string slug, string field)")
    lines.append("        {")
    lines.append("            return !string.IsNullOrEmpty(slug) && field != null")
    lines.append("                && LinkTargets.TryGetValue(slug, out var targets)")
    lines.append("                && targets.TryGetValue(field, out var target)")
    lines.append("                ? target")
    lines.append("                : null;")
    lines.append("        }")
    lines.append("    }")
    lines.append("}")
    return "\n".join(lines) + "\n"


README_TEXT = """\
GENERATED CODE -- DO NOT EDIT ANY FILE IN THIS DIRECTORY.

Every .cs file here is emitted by codegen/generate_models.py from the vendored,
hash-verified OnlyWorlds schema distribution under codegen/schema-dist/.

Regenerate on a schema-pin bump:

    python codegen/generate_models.py

Check for drift (CI, and before any push that touches the pin):

    python codegen/check_drift.py

An edit made here is lost on the next regeneration, silently and without a
conflict. If a model needs to be different, the emitter changes; if the SCHEMA
needs to be different, that is a Council motion, and if a semantic CONVENTION
needs to change, that is a row in walk/rulings.yaml -- not a hand edit here.

Hand-written code that extends a generated model belongs in a partial class in
Runtime/Models/, outside this folder.
"""


# ---------------------------------------------------------------------------
# Driver
# ---------------------------------------------------------------------------
def build() -> dict[str, str]:
    """Returns {relative filename: content} for the whole generated tree."""
    per_type: dict[str, list[dict]] = {}
    descriptions: dict[str, str | None] = {}

    for slug in ELEMENT_TYPES:
        doc = walk.load_yaml(SCHEMA_DIR, slug)
        descriptions[slug] = doc.get("description")
        per_type[slug] = walk.flatten_fields(
            doc,
            slug,
            note=note,
            include_desc=True,
            include_sections=True,
        )

    out: dict[str, str] = {}
    for slug in ELEMENT_TYPES:
        out[f"{class_name(slug)}.cs"] = emit_type(slug, per_type[slug], descriptions[slug])
    out["OWElementTypes.cs"] = emit_registry(per_type)
    out["README.md"] = README_TEXT
    return out


def write(tree: dict[str, str]) -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    for name, content in tree.items():
        # newline="\n" on write with no read: nothing here is a round trip, every
        # file is produced whole, so LF is chosen once and stays chosen. The dist
        # is LF-normalized for the same reason -- bytes that change on checkout
        # break hash verification.
        (OUT_DIR / name).write_text(content, encoding="utf-8", newline="\n")


def check(tree: dict[str, str]) -> int:
    """Diff the tree we WOULD write against what is committed. 0 = clean."""
    problems = 0

    existing = {p.name for p in OUT_DIR.glob("*") if p.is_file() and p.suffix != ".meta"}
    expected = set(tree)

    for name in sorted(expected - existing):
        print(f"MISSING from Generated/: {name}")
        problems += 1
    for name in sorted(existing - expected):
        print(f"UNEXPECTED file in Generated/ (not emitted by this generator): {name}")
        problems += 1

    for name in sorted(expected & existing):
        on_disk = (OUT_DIR / name).read_text(encoding="utf-8", newline="")
        wanted = tree[name]
        if on_disk == wanted:
            continue
        problems += 1
        print(f"DRIFT in {name}:")
        diff = difflib.unified_diff(
            on_disk.splitlines(), wanted.splitlines(),
            fromfile=f"committed/{name}", tofile=f"generated/{name}", lineterm="",
        )
        for line in list(diff)[:40]:
            print("  " + line)

    return problems


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--check", action="store_true",
        help="do not write; exit 1 if the committed tree differs from a fresh generation",
    )
    args = parser.parse_args()

    tree = build()

    # Notes first, always, and before anything is written. The walk's default
    # sink is a no-op; a vendored walk meeting a newer schema drops fields in
    # total silence, so an unexpected note means this emitter cannot fully read
    # the schema it was pointed at and must not pretend otherwise.
    for n in notes:
        print(f"note: {n}")
    bad = unexpected_notes()
    if bad:
        print()
        print("UNKNOWN SCHEMA CONSTRUCT -- refusing to emit a partial model.")
        print("rulings.yaml: unknown-field-types-must-be-surfaced.")
        for n in bad:
            print(f"  {n}")
        return 2

    if args.check:
        problems = check(tree)
        if problems:
            print(f"\n{problems} file(s) differ. Run: python codegen/generate_models.py")
            return 1
        print(f"\nclean: {len(tree)} generated files match a fresh generation.")
        return 0

    write(tree)
    total_fields = sum(
        len(walk.flatten_fields(walk.load_yaml(SCHEMA_DIR, s), s)) for s in ELEMENT_TYPES
    )
    print(f"\nwrote {len(tree)} files to {OUT_DIR}")
    print(f"{len(ELEMENT_TYPES)} element types, {total_fields} schema fields")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
