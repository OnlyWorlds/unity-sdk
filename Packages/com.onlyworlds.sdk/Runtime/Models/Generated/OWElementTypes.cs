// GENERATED from the OnlyWorlds schema distribution -- DO NOT EDIT.
// Regenerate: python codegen/generate_models.py   (drift guard: codegen/check_drift.py)
//
// canonical: 00.34.02
// serial: 183
// published: 2027-01-02

using System;
using System.Collections.Generic;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// Every element type in the standard, and the C# class that models it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// GENERATED, so the membership list cannot drift from the models beside it. This is the
    /// resolver <see cref="OWPin"/>'s generic link needs: the wire hands over an
    /// <c>element_type</c> slug and an <c>element_id</c>, and the slug has to become a type
    /// before anything can be deserialized into it.
    /// </para>
    /// <para>
    /// Both directions are exposed because both are needed and neither is derivable from the
    /// other at a glance: <see cref="TypeFor"/> for reading the wire,
    /// <see cref="SlugFor"/> for writing to it.
    /// </para>
    /// </remarks>
    public static class OWElementTypes
    {
        /// <summary>Every element type slug, in the standard's own order.</summary>
        public static readonly string[] Slugs =
        {
            "ability", "collective", "character", "construct", "creature", "event", "family",
            "institution", "language", "law", "location", "map", "marker", "narrative", "object",
            "phenomenon", "pin", "relation", "species", "title", "trait", "zone",
        };

        private static readonly Dictionary<string, Type> _bySlug =
            new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
        {
            { "ability", typeof(OWAbility) },
            { "collective", typeof(OWCollective) },
            { "character", typeof(OWCharacter) },
            { "construct", typeof(OWConstruct) },
            { "creature", typeof(OWCreature) },
            { "event", typeof(OWEvent) },
            { "family", typeof(OWFamily) },
            { "institution", typeof(OWInstitution) },
            { "language", typeof(OWLanguage) },
            { "law", typeof(OWLaw) },
            { "location", typeof(OWLocation) },
            { "map", typeof(OWMap) },
            { "marker", typeof(OWMarker) },
            { "narrative", typeof(OWNarrative) },
            { "object", typeof(OWObject) },
            { "phenomenon", typeof(OWPhenomenon) },
            { "pin", typeof(OWPin) },
            { "relation", typeof(OWRelation) },
            { "species", typeof(OWSpecies) },
            { "title", typeof(OWTitle) },
            { "trait", typeof(OWTrait) },
            { "zone", typeof(OWZone) },
        };

        private static readonly Dictionary<Type, string> _bySlugReverse = BuildReverse();

        private static Dictionary<Type, string> BuildReverse()
        {
            var map = new Dictionary<Type, string>();
            foreach (var pair in _bySlug) map[pair.Value] = pair.Key;
            return map;
        }

        /// <summary>
        /// The model type for a slug, or <c>null</c> when the slug is not in the standard.
        /// </summary>
        /// <remarks>
        /// Returns null rather than throwing: an unknown slug means a world written by a
        /// NEWER standard than this package was generated against, which a reader should
        /// report and skip, not crash on. Matching is case-insensitive because the wire's
        /// casing is not something a caller should have to know.
        /// </remarks>
        public static Type TypeFor(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return null;
            return _bySlug.TryGetValue(slug, out var type) ? type : null;
        }

        /// <summary>The slug for a model type, or <c>null</c> if it is not a generated model.</summary>
        public static string SlugFor(Type type)
        {
            if (type == null) return null;
            return _bySlugReverse.TryGetValue(type, out var slug) ? slug : null;
        }

        /// <summary>The slug for a model type.</summary>
        public static string SlugFor<T>() where T : OWElement => SlugFor(typeof(T));

        /// <summary>True when the slug names a type in the standard.</summary>
        public static bool IsKnown(string slug) => TypeFor(slug) != null;

        /// <summary>
        /// The JSON field names each generated model carries, per slug -- NOT including the
        /// shared base fields.
        /// </summary>
        /// <remarks>
        /// Generated alongside the models so a test can ask what a model knows without
        /// reflecting over private fields, and so a folder reader can report an unknown key
        /// rather than swallowing it. <c>pin</c> carries <c>element_type</c> and
        /// <c>element_id</c> here, which is what the wire carries -- there is no field named
        /// <c>element</c>.
        /// </remarks>
        public static readonly IReadOnlyDictionary<string, string[]> FieldNames =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "ability", new[] { "activation", "duration", "potency", "range", "effects", "challenges", "talents", "requisites", "prevalence", "tradition", "source", "locus", "instruments", "systems" } },
            { "collective", new[] { "composition", "count", "formation_date", "operator", "equipment", "activity", "disposition", "state", "abilities", "symbolism", "species", "characters", "creatures", "phenomena" } },
            { "character", new[] { "physicality", "mentality", "height", "weight", "species", "traits", "abilities", "background", "motivations", "birth_date", "birthplace", "languages", "reputation", "location", "objects", "institutions", "charisma", "coercion", "competence", "compassion", "creativity", "courage", "family", "friends", "rivals", "level", "hit_points", "STR", "DEX", "CON", "INT", "WIS", "CHA" } },
            { "construct", new[] { "rationale", "history", "status", "reach", "start_date", "end_date", "founder", "custodian", "characters", "objects", "locations", "species", "creatures", "institutions", "traits", "collectives", "zones", "abilities", "phenomena", "languages", "families", "relations", "titles", "constructs", "events", "narratives" } },
            { "creature", new[] { "appearance", "weight", "height", "species", "habits", "demeanor", "traits", "abilities", "languages", "status", "birth_date", "location", "zone", "challenge_rating", "hit_points", "armor_class", "speed", "actions" } },
            { "event", new[] { "history", "challenges", "consequences", "start_date", "end_date", "triggers", "characters", "objects", "locations", "species", "creatures", "institutions", "traits", "collectives", "zones", "abilities", "phenomena", "languages", "families", "relations", "titles", "constructs" } },
            { "family", new[] { "spirit", "history", "traditions", "traits", "abilities", "languages", "ancestors", "reputation", "estates", "governs", "heirlooms", "creatures" } },
            { "institution", new[] { "doctrine", "founding_date", "parent_institution", "zones", "objects", "creatures", "status", "allies", "adversaries", "constructs" } },
            { "language", new[] { "phonology", "grammar", "lexicon", "writing", "classification", "status", "spread", "dialects" } },
            { "law", new[] { "declaration", "purpose", "date", "parent_law", "penalties", "author", "locations", "zones", "prohibitions", "adjudicators", "enforcers" } },
            { "location", new[] { "form", "function", "founding_date", "parent_location", "vehicle", "populations", "political_climate", "primary_power", "governing_title", "secondary_powers", "zone", "rival", "partner", "customs", "founders", "cults", "delicacies", "extraction_methods", "extraction_goods", "industry_methods", "industry_goods", "infrastructure", "extraction_markets", "industry_markets", "currencies", "architecture", "buildings", "building_methods", "defensibility", "elevation", "fighters", "defensive_objects" } },
            { "map", new[] { "background_color", "hierarchy", "width", "height", "depth", "parent_map", "location" } },
            { "marker", new[] { "map", "zone", "x", "y", "z", "order" } },
            { "narrative", new[] { "story", "consequences", "start_date", "end_date", "order", "parent_narrative", "protagonist", "antagonist", "narrator", "conservator", "events", "characters", "objects", "locations", "species", "creatures", "institutions", "traits", "collectives", "zones", "abilities", "phenomena", "languages", "families", "relations", "titles", "constructs", "laws" } },
            { "object", new[] { "aesthetics", "weight", "amount", "parent_object", "materials", "technology", "utility", "effects", "abilities", "consumes", "origins", "location", "language", "affinities" } },
            { "phenomenon", new[] { "expression", "effects", "duration", "catalysts", "empowerments", "mythology", "system", "triggers", "wielders", "environments" } },
            { "pin", new[] { "map", "element_type", "element_id", "x", "y", "z" } },
            { "relation", new[] { "background", "start_date", "end_date", "intensity", "actor", "events", "characters", "objects", "locations", "species", "creatures", "institutions", "traits", "collectives", "zones", "abilities", "phenomena", "languages", "families", "titles", "constructs", "narratives" } },
            { "species", new[] { "appearance", "life_span", "weight", "nourishment", "reproduction", "adaptations", "instincts", "sociality", "temperament", "communication", "aggression", "traits", "role", "parent_species", "locations", "zones", "affinities" } },
            { "title", new[] { "authority", "eligibility", "grant_date", "revoke_date", "issuer", "body", "superior_title", "holders", "symbols", "status", "history", "characters", "institutions", "families", "zones", "locations", "objects", "constructs", "laws", "collectives", "creatures", "phenomena", "species", "languages" } },
            { "trait", new[] { "social_effects", "physical_effects", "functional_effects", "personality_effects", "behaviour_effects", "charisma", "coercion", "competence", "compassion", "creativity", "courage", "significance", "anti_trait", "empowered_abilities" } },
            { "zone", new[] { "role", "shape", "start_date", "end_date", "phenomena", "linked_zones", "context", "populations", "titles", "principles" } },
        };

        /// <summary>Field names on <see cref="OWElement"/>, shared by every type.</summary>
        /// <remarks>
        /// A CONSTANT in the emitter rather than a walk result: these are
        /// <c>base_properties.yaml</c>'s fields (lowercased to their wire spelling) plus the
        /// server-managed fields that live in no element YAML at all. Change it in
        /// <c>codegen/generate_models.py</c> beside <see cref="OWElement"/>, never here.
        /// It sits next to the generated per-type lists so a caller can ask "does this
        /// model know this key?" in one place.
        /// It mixes two lists: the base fields (<c>world</c> among them) and eight of the ten
        /// <see cref="ServerFields"/> (not <c>doors</c> or <c>came_in</c>). To ask whether a key is one of an element's own
        /// fields, use <see cref="IsOwnField"/>.
        /// </remarks>
        public static readonly string[] BaseFieldNames =
        {
            "id", "name", "description", "supertype", "subtype", "image_url",
            "world", "type", "created_at", "updated_at", "change_seq", "created_by",
            "changed_by", "changed_via", "changed_client",
        };

        /// <summary>
        /// The base fields every element has, as <c>schema.json</c>'s <c>base</c> lists them, and nothing else:
        /// <see cref="BaseFieldNames"/> without the server's keys. <c>world</c> is among them; it names the
        /// element's world, a served body does not carry it, and it is not one of the element's own fields.
        /// Internal: <see cref="IsOwnField"/> and the tests read it.
        /// </summary>
        internal static readonly string[] SchemaBaseFieldNames =
        {
            "id", "name", "description", "supertype", "subtype", "image_url",
            "world",
        };

        /// <summary>
        /// The keys the server adds to an element body it serves (<c>server_fields.json</c>'s <c>server_fields</c>,
        /// in its order): the type, the times and <c>change_seq</c>, and who made the element and its last write,
        /// through which door, and by which way the element came in. None of them is a field of the world.
        /// </summary>
        public static readonly string[] ServerFields =
        {
            "type", "created_at", "updated_at", "change_seq", "created_by", "changed_by",
            "changed_via", "changed_client", "doors", "came_in",
        };

        /// <summary>
        /// Those of <see cref="ServerFields"/> that say which member and which tool wrote an element, and by which way
        /// it came in (<c>server_fields.json</c>'s kind <c>author</c>): what a world file handed on leaves out. Internal:
        /// <see cref="OWWorldArchive"/> and the tests read it.
        /// </summary>
        internal static readonly string[] AuthorFields =
        {
            "created_by", "changed_by", "changed_via", "changed_client", "doors", "came_in",
        };

        /// <summary>
        /// The marks the server sets on an element it serves (<c>server_fields.json</c>'s <c>marks</c>): a hidden
        /// element, a stub the reader knows of, the names served with ids left out. A reader shows them as marks;
        /// none is a field of the world, whatever its prefix (<c>x_served_trimmed</c>). Internal, as the
        /// TypeScript SDK keeps it: <see cref="IsOwnField"/> and the tests read it.
        /// </summary>
        internal static readonly string[] Marks =
        {
            "hidden", "known_of", "x_served_trimmed",
        };

        /// <summary>
        /// The prefixes that make a key an extension field of the world (<c>server_fields.json</c>'s
        /// <c>extension_prefixes</c>), matched as written: <c>X_mood</c> and <c>xenon</c> are not extensions.
        /// </summary>
        public static readonly string[] ExtensionPrefixes =
        {
            "x_", "atlas_", "shadow_",
        };

        /// <summary>
        /// True when <paramref name="key"/> in an element body of type <paramref name="slug"/> is one of the
        /// element's own fields, the rule under the schema distribution README's "Reading schema.json".
        /// </summary>
        /// <remarks>
        /// Own fields are the base fields and the type's fields, each under the key it has in a body (a Pin's
        /// generic link is <c>element_type</c> and <c>element_id</c>, never <c>element</c>), and any key that
        /// starts with one of <see cref="ExtensionPrefixes"/>. Not fields: <c>world</c> (a field of no
        /// element), every key in <see cref="ServerFields"/> or among the marks (<c>hidden</c>,
        /// <c>known_of</c>, <c>x_served_trimmed</c>) whatever its prefix, and any other key, whether a list
        /// names it or not (another type's field, a tool's folder key). The key and the slug are matched as
        /// written, case included (<c>STR</c> on a Character, never <c>str</c>), as the TypeScript SDK matches
        /// them: <c>"Character"</c> is not a slug here, where <see cref="FieldNames"/> and the other
        /// per-type lists read a slug without case. A slug that is not one of
        /// <see cref="Slugs"/> has only its prefixed keys. The rule is about keys: a field with an unset
        /// value is still a field. The TypeScript SDK's <c>isOwnField</c>.
        /// </remarks>
        public static bool IsOwnField(string slug, string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            if (Array.IndexOf(ServerFields, key) >= 0 || Array.IndexOf(Marks, key) >= 0) return false;
            foreach (var prefix in ExtensionPrefixes)
                if (key.StartsWith(prefix, StringComparison.Ordinal)) return true;
            if (string.IsNullOrEmpty(slug) || Array.IndexOf(Slugs, slug) < 0) return false;
            if (key == "world") return false;
            return Array.IndexOf(SchemaBaseFieldNames, key) >= 0 || Array.IndexOf(FieldNames[slug], key) >= 0;
        }

        /// <summary>
        /// The SCALAR string fields each generated model carries, per slug -- NOT including the
        /// shared base ones (<see cref="BaseStringFieldNames"/>).
        /// </summary>
        /// <remarks>
        /// rulings.yaml <c>string-empty-is-unset</c>: for these, <c>""</c> IS the wire's unset and
        /// there is no third state, so the write path sends <c>""</c> where a caller left
        /// <c>null</c>. Single links are strings too and are deliberately absent: <c>null</c> is a
        /// link's unset. A type with no scalar string of its own maps to an empty array.
        /// </remarks>
        public static readonly IReadOnlyDictionary<string, string[]> StringFieldNames =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "ability", new string[] { "activation", "challenges", "prevalence" } },
            { "collective", new string[] { "composition", "activity", "disposition", "state" } },
            { "character", new string[] { "physicality", "mentality", "background", "motivations", "reputation" } },
            { "construct", new string[] { "rationale", "history", "status", "reach" } },
            { "creature", new string[] { "appearance", "habits", "demeanor", "status" } },
            { "event", new string[] { "history", "challenges", "consequences" } },
            { "family", new string[] { "spirit", "history", "reputation" } },
            { "institution", new string[] { "doctrine", "status" } },
            { "language", new string[] { "phonology", "grammar", "lexicon", "writing", "status" } },
            { "law", new string[] { "declaration", "purpose" } },
            { "location", new string[] { "form", "function", "political_climate", "customs", "infrastructure", "architecture", "defensibility" } },
            { "map", new string[] { "background_color" } },
            { "marker", new string[0] },
            { "narrative", new string[] { "story", "consequences" } },
            { "object", new string[] { "aesthetics", "utility", "origins" } },
            { "phenomenon", new string[] { "expression", "effects", "mythology" } },
            { "pin", new string[0] },
            { "relation", new string[] { "background" } },
            { "species", new string[] { "appearance", "instincts", "sociality", "temperament", "communication", "role" } },
            { "title", new string[] { "authority", "eligibility", "status", "history" } },
            { "trait", new string[] { "social_effects", "physical_effects", "functional_effects", "personality_effects", "behaviour_effects", "significance" } },
            { "zone", new string[] { "role", "shape", "context" } },
        };

        /// <summary>Scalar string fields on <see cref="OWElement"/>, shared by every type.</summary>
        /// <remarks>
        /// Derived from <c>base_properties.yaml</c>'s string fields minus <c>id</c> (identity: null
        /// means mint one) and <c>world</c> (a link, and never sent).
        /// </remarks>
        public static readonly string[] BaseStringFieldNames =
        {
            "name", "description", "supertype", "subtype", "image_url",
        };

        /// <summary>
        /// True when <paramref name="field"/> is a scalar string on this type, base fields included.
        /// </summary>
        /// <remarks>
        /// An unknown slug answers for the base fields only: a type from a newer standard still
        /// has a name and a description, and nothing else about it can be assumed.
        /// </remarks>
        public static bool IsStringField(string slug, string field)
        {
            if (string.IsNullOrEmpty(field)) return false;
            if (Array.IndexOf(BaseStringFieldNames, field) >= 0) return true;
            return !string.IsNullOrEmpty(slug)
                && StringFieldNames.TryGetValue(slug, out var names)
                && Array.IndexOf(names, field) >= 0;
        }

        /// <summary>
        /// The integer fields each generated model carries, per slug (the schema's <c>scalar_int</c>; the
        /// shared base fields hold none). A type with no integer field maps to an empty array.
        /// </summary>
        /// <remarks>
        /// The kinds a write is checked against before sending (<see cref="IsIntegerField"/>,
        /// <see cref="IsTextField"/>): the server stores a value of another kind as something else.
        /// </remarks>
        public static readonly IReadOnlyDictionary<string, string[]> IntegerFieldNames =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "ability", new string[] { "duration", "potency", "range" } },
            { "collective", new string[] { "count", "formation_date" } },
            { "character", new string[] { "height", "weight", "birth_date", "charisma", "coercion", "competence", "compassion", "creativity", "courage", "level", "hit_points", "STR", "DEX", "CON", "INT", "WIS", "CHA" } },
            { "construct", new string[] { "start_date", "end_date" } },
            { "creature", new string[] { "weight", "height", "birth_date", "challenge_rating", "hit_points", "armor_class", "speed" } },
            { "event", new string[] { "start_date", "end_date" } },
            { "family", new string[0] },
            { "institution", new string[] { "founding_date" } },
            { "language", new string[0] },
            { "law", new string[] { "date" } },
            { "location", new string[] { "founding_date", "elevation" } },
            { "map", new string[] { "hierarchy", "width", "height", "depth" } },
            { "marker", new string[] { "x", "y", "z", "order" } },
            { "narrative", new string[] { "start_date", "end_date", "order" } },
            { "object", new string[] { "weight", "amount" } },
            { "phenomenon", new string[] { "duration" } },
            { "pin", new string[] { "x", "y", "z" } },
            { "relation", new string[] { "start_date", "end_date", "intensity" } },
            { "species", new string[] { "life_span", "weight", "aggression" } },
            { "title", new string[] { "grant_date", "revoke_date" } },
            { "trait", new string[] { "charisma", "coercion", "competence", "compassion", "creativity", "courage" } },
            { "zone", new string[] { "start_date", "end_date" } },
        };

        /// <summary>
        /// True when <paramref name="field"/> is an integer field of this type in the standard; false for a
        /// slug outside the standard.
        /// </summary>
        public static bool IsIntegerField(string slug, string field)
        {
            return !string.IsNullOrEmpty(slug) && !string.IsNullOrEmpty(field)
                && IntegerFieldNames.TryGetValue(slug, out var names)
                && Array.IndexOf(names, field) >= 0;
        }

        /// <summary>
        /// True when <paramref name="field"/> is a text field of this type in the standard: a scalar string,
        /// base fields included, or a generic link's type key (<c>pin.element_type</c>), which the wire carries as text. False for a
        /// slug outside the standard, unlike <see cref="IsStringField"/>.
        /// </summary>
        public static bool IsTextField(string slug, string field)
        {
            if (string.IsNullOrEmpty(field) || !StringFieldNames.ContainsKey(slug ?? "")) return false;
            if (string.Equals(slug, "pin", StringComparison.OrdinalIgnoreCase) && field == "element_type") return true;
            return IsStringField(slug, field);
        }

        /// <summary>
        /// The type each link field points at, per slug: the field's wire name to the target's slug,
        /// in the schema's field order -- NOT including the shared base fields.
        /// </summary>
        /// <remarks>
        /// The walk's <c>target</c> for every <c>single-link</c> and <c>multi-link</c>, the same word
        /// each model's link field names in its doc comment. <c>pin</c>'s generic pair is absent:
        /// its <c>element_type</c> names its target. A type with no link of its own maps to an
        /// empty table.
        /// </remarks>
        public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LinkTargets =
            new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            { "ability", new Dictionary<string, string> { { "effects", "phenomenon" }, { "talents", "trait" }, { "requisites", "construct" }, { "tradition", "construct" }, { "source", "phenomenon" }, { "locus", "location" }, { "instruments", "object" }, { "systems", "construct" } } },
            { "collective", new Dictionary<string, string> { { "operator", "institution" }, { "equipment", "object" }, { "abilities", "ability" }, { "symbolism", "construct" }, { "species", "species" }, { "characters", "character" }, { "creatures", "creature" }, { "phenomena", "phenomenon" } } },
            { "character", new Dictionary<string, string> { { "species", "species" }, { "traits", "trait" }, { "abilities", "ability" }, { "birthplace", "location" }, { "languages", "language" }, { "location", "location" }, { "objects", "object" }, { "institutions", "institution" }, { "family", "family" }, { "friends", "character" }, { "rivals", "character" } } },
            { "construct", new Dictionary<string, string> { { "founder", "character" }, { "custodian", "institution" }, { "characters", "character" }, { "objects", "object" }, { "locations", "location" }, { "species", "species" }, { "creatures", "creature" }, { "institutions", "institution" }, { "traits", "trait" }, { "collectives", "collective" }, { "zones", "zone" }, { "abilities", "ability" }, { "phenomena", "phenomenon" }, { "languages", "language" }, { "families", "family" }, { "relations", "relation" }, { "titles", "title" }, { "constructs", "construct" }, { "events", "event" }, { "narratives", "narrative" } } },
            { "creature", new Dictionary<string, string> { { "species", "species" }, { "traits", "trait" }, { "abilities", "ability" }, { "languages", "language" }, { "location", "location" }, { "zone", "zone" }, { "actions", "ability" } } },
            { "event", new Dictionary<string, string> { { "triggers", "event" }, { "characters", "character" }, { "objects", "object" }, { "locations", "location" }, { "species", "species" }, { "creatures", "creature" }, { "institutions", "institution" }, { "traits", "trait" }, { "collectives", "collective" }, { "zones", "zone" }, { "abilities", "ability" }, { "phenomena", "phenomenon" }, { "languages", "language" }, { "families", "family" }, { "relations", "relation" }, { "titles", "title" }, { "constructs", "construct" } } },
            { "family", new Dictionary<string, string> { { "traditions", "construct" }, { "traits", "trait" }, { "abilities", "ability" }, { "languages", "language" }, { "ancestors", "character" }, { "estates", "location" }, { "governs", "institution" }, { "heirlooms", "object" }, { "creatures", "creature" } } },
            { "institution", new Dictionary<string, string> { { "parent_institution", "institution" }, { "zones", "zone" }, { "objects", "object" }, { "creatures", "creature" }, { "allies", "institution" }, { "adversaries", "institution" }, { "constructs", "construct" } } },
            { "language", new Dictionary<string, string> { { "classification", "construct" }, { "spread", "location" }, { "dialects", "language" } } },
            { "law", new Dictionary<string, string> { { "parent_law", "law" }, { "penalties", "construct" }, { "author", "institution" }, { "locations", "location" }, { "zones", "zone" }, { "prohibitions", "construct" }, { "adjudicators", "title" }, { "enforcers", "title" } } },
            { "location", new Dictionary<string, string> { { "parent_location", "location" }, { "vehicle", "object" }, { "populations", "collective" }, { "primary_power", "institution" }, { "governing_title", "title" }, { "secondary_powers", "institution" }, { "zone", "zone" }, { "rival", "location" }, { "partner", "location" }, { "founders", "character" }, { "cults", "construct" }, { "delicacies", "species" }, { "extraction_methods", "construct" }, { "extraction_goods", "construct" }, { "industry_methods", "construct" }, { "industry_goods", "construct" }, { "extraction_markets", "location" }, { "industry_markets", "location" }, { "currencies", "construct" }, { "buildings", "object" }, { "building_methods", "construct" }, { "fighters", "construct" }, { "defensive_objects", "object" } } },
            { "map", new Dictionary<string, string> { { "parent_map", "map" }, { "location", "location" } } },
            { "marker", new Dictionary<string, string> { { "map", "map" }, { "zone", "zone" } } },
            { "narrative", new Dictionary<string, string> { { "parent_narrative", "narrative" }, { "protagonist", "character" }, { "antagonist", "character" }, { "narrator", "character" }, { "conservator", "institution" }, { "events", "event" }, { "characters", "character" }, { "objects", "object" }, { "locations", "location" }, { "species", "species" }, { "creatures", "creature" }, { "institutions", "institution" }, { "traits", "trait" }, { "collectives", "collective" }, { "zones", "zone" }, { "abilities", "ability" }, { "phenomena", "phenomenon" }, { "languages", "language" }, { "families", "family" }, { "relations", "relation" }, { "titles", "title" }, { "constructs", "construct" }, { "laws", "law" } } },
            { "object", new Dictionary<string, string> { { "parent_object", "object" }, { "materials", "construct" }, { "technology", "construct" }, { "effects", "phenomenon" }, { "abilities", "ability" }, { "consumes", "construct" }, { "location", "location" }, { "language", "language" }, { "affinities", "trait" } } },
            { "phenomenon", new Dictionary<string, string> { { "catalysts", "object" }, { "empowerments", "ability" }, { "system", "phenomenon" }, { "triggers", "construct" }, { "wielders", "character" }, { "environments", "location" } } },
            { "pin", new Dictionary<string, string> { { "map", "map" } } },
            { "relation", new Dictionary<string, string> { { "actor", "character" }, { "events", "event" }, { "characters", "character" }, { "objects", "object" }, { "locations", "location" }, { "species", "species" }, { "creatures", "creature" }, { "institutions", "institution" }, { "traits", "trait" }, { "collectives", "collective" }, { "zones", "zone" }, { "abilities", "ability" }, { "phenomena", "phenomenon" }, { "languages", "language" }, { "families", "family" }, { "titles", "title" }, { "constructs", "construct" }, { "narratives", "narrative" } } },
            { "species", new Dictionary<string, string> { { "nourishment", "species" }, { "reproduction", "construct" }, { "adaptations", "ability" }, { "traits", "trait" }, { "parent_species", "species" }, { "locations", "location" }, { "zones", "zone" }, { "affinities", "phenomenon" } } },
            { "title", new Dictionary<string, string> { { "issuer", "institution" }, { "body", "institution" }, { "superior_title", "title" }, { "holders", "character" }, { "symbols", "object" }, { "characters", "character" }, { "institutions", "institution" }, { "families", "family" }, { "zones", "zone" }, { "locations", "location" }, { "objects", "object" }, { "constructs", "construct" }, { "laws", "law" }, { "collectives", "collective" }, { "creatures", "creature" }, { "phenomena", "phenomenon" }, { "species", "species" }, { "languages", "language" } } },
            { "trait", new Dictionary<string, string> { { "anti_trait", "trait" }, { "empowered_abilities", "ability" } } },
            { "zone", new Dictionary<string, string> { { "phenomena", "phenomenon" }, { "linked_zones", "zone" }, { "populations", "collective" }, { "titles", "title" }, { "principles", "construct" } } },
        };

        /// <summary>
        /// The slug <paramref name="field"/> links to on this type (<see cref="LinkTargets"/>); null
        /// when the field is not one of its links or the slug is not in the standard.
        /// </summary>
        public static string LinkTarget(string slug, string field)
        {
            return !string.IsNullOrEmpty(slug) && field != null
                && LinkTargets.TryGetValue(slug, out var targets)
                && targets.TryGetValue(field, out var target)
                ? target
                : null;
        }
    }
}
