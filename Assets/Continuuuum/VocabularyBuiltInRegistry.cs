using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// All English (default) built-in vocabulary entries for local Continuuuum-aligned tooling.
/// </summary>
public static class VocabularyBuiltInRegistry
{
    private static readonly VocabularyBuiltInDescriptor[] AllDescriptors = BuildAll();

    public static IReadOnlyList<VocabularyBuiltInDescriptor> All => AllDescriptors;

    public static int Count => AllDescriptors.Length;

    public static VocabularyBuiltInDescriptor? TryGetById(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;
        for (int i = 0; i < AllDescriptors.Length; i++)
        {
            if (AllDescriptors[i].Id == id)
                return AllDescriptors[i];
        }
        return null;
    }

    private static VocabularyBuiltInDescriptor[] BuildAll()
    {
        var list = new List<VocabularyBuiltInDescriptor>(400);
        const string en = "en";
        string[] nsmPrimeTags = { "nsm", "prime" };

        void Add(
            string segment,
            string term,
            string posTag,
            VocabularyBuiltInCategory category,
            string[] tags = null)
        {
            string id = VocabularyLanguageEncoding.FormatBuiltInUrn(en, segment, term);
            list.Add(new VocabularyBuiltInDescriptor(id, en, term, posTag, category, tags));
        }

        void TagOrAddPrime(string segment, string term, string posTag)
        {
            string id = VocabularyLanguageEncoding.FormatBuiltInUrn(en, segment, term);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id != id)
                    continue;
                var old = list[i];
                var merged = new List<string>(old.Tags ?? Array.Empty<string>());
                foreach (var t in nsmPrimeTags)
                {
                    if (!merged.Exists(x => string.Equals(x, t, StringComparison.OrdinalIgnoreCase)))
                        merged.Add(t);
                }
                list[i] = new VocabularyBuiltInDescriptor(
                    old.Id, old.LanguageCode, old.Term, old.PosTag, old.Category, merged);
                return;
            }
            Add(segment, term, posTag, VocabularyBuiltInCategory.SemanticPrime, nsmPrimeTags);
        }

        // Articles / determiners
        string[] detNone = null;
        Add("det", "the", "determiner", VocabularyBuiltInCategory.Article, detNone);
        Add("det", "a", "determiner", VocabularyBuiltInCategory.Article, detNone);
        Add("det", "an", "determiner", VocabularyBuiltInCategory.Article, detNone);
        Add("det", "this", "determiner", VocabularyBuiltInCategory.Determiner, detNone);
        Add("det", "that", "determiner", VocabularyBuiltInCategory.Determiner, detNone);
        Add("det", "these", "determiner", VocabularyBuiltInCategory.Determiner, detNone);
        Add("det", "those", "determiner", VocabularyBuiltInCategory.Determiner, detNone);

        // Prepositions
        string[] prepSpatial = { "spatial" };
        foreach (var w in new[]
                 {
                     "in", "on", "at", "to", "from", "with", "by", "near", "between", "through",
                     "across", "around", "inside", "outside", "along"
                 })
            Add("prep", w, "preposition", VocabularyBuiltInCategory.Preposition, prepSpatial);

        // Discourse / causality
        foreach (var w in new[]
                 {
                     "if", "then", "else", "but", "because", "when", "while", "although", "therefore", "unless",
                     "and", "or", "nor", "yet", "so"
                 })
            Add("conj", w, "conjunction", VocabularyBuiltInCategory.DiscourseCausality, new[] { "causality" });
        Add("adv", "not", "adverb", VocabularyBuiltInCategory.DiscourseCausality, new[] { "causality" });

        // Spatial / gateway vocabulary
        foreach (var w in new[] { "back", "forward", "pause", "center" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.SpatialGateway, new[] { "gateway", "spatial" });
        foreach (var w in new[] { "north", "south", "east", "west" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.SpatialGateway, new[] { "spatial", "cardinal" });
        foreach (var w in new[] { "volume", "region", "path", "boundary", "time", "slice" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.SpatialGateway, new[] { "spatial" });

        foreach (var w in new[] { "roads", "road", "buildings", "building", "town-hall", "highway", "street" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, new[] { "world", "spatial" });
        foreach (var w in new[] { "to-the-left-of", "to-the-right-of", "in-front-of", "through-there", "over-here", "along-the-road", "left-of", "right-of" })
            Add("prep", w, "preposition", VocabularyBuiltInCategory.Preposition, prepSpatial);
        foreach (var w in new[] { "there", "here", "here-here", "there-there" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.SpatialGateway, new[] { "spatial", "deictic" });

        // Actions
        foreach (var w in new[] { "go", "move", "open", "close", "take", "use", "place", "connect", "set", "run", "drink" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, null);

        // Kiss / romance lemmas ({P:kiss|kiss-animation=...})
        string[] kissTags = { "romance", "kiss", "lovemaking" };
        foreach (var w in new[] { "kiss", "peck", "smooch", "smooching", "making-out", "make-out" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, kissTags);

        // Action keymap / button-map lemmas ({P:action|id=jump|maps-to=x})
        string[] inputTags = { "input", "controller", "keymap" };
        foreach (var w in new[] { "action", "keymap", "maps" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, inputTags);

        // Stuntman / Safety Warden / parkour lemmas
        string[] stuntTags = { "stunt", "parkour", "travel" };
        string[] safetyTags = { "safety", "travel", "warden" };
        foreach (var w in new[] { "stunt", "parkour", "mantle", "scale", "vault", "crash-through" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, stuntTags);
        foreach (var w in new[] { "wall-run", "fall-roll", "spring-landing" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, stuntTags);
        Add("adv", "safely", "adverb", VocabularyBuiltInCategory.DiscourseCausality, safetyTags);
        Add("adj", "safe", "adjective", VocabularyBuiltInCategory.DiscourseCausality, safetyTags);
        Add("noun", "runway", "noun", VocabularyBuiltInCategory.SpatialGateway, new[] { "stunt", "spatial", "travel" });
        Add("noun", "terminus", "noun", VocabularyBuiltInCategory.SpatialGateway, new[] { "stunt", "spatial", "travel" });
        Add("noun", "parkour-fall", "noun", VocabularyBuiltInCategory.Subject, stuntTags);

        foreach (var w in new[] { "unlock", "latch", "drawer", "lid", "hinge", "guard" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, new[] { "open-close" });

        // Structural multiplayer chat (open/close the SG2D chat ragdoll; not Continuuuum editor/web chat)
        string[] chatTags = { "structural-chat", "open-close" };
        foreach (var w in new[] { "chat", "chat-session", "word-bank", "compose-box", "chat-history" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, chatTags);
        foreach (var w in new[] { "open-chat", "close-chat", "dismiss" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, chatTags);
        Add("verb", "send", "verb", VocabularyBuiltInCategory.Action, new[] { "structural-chat" });

        // Civil venues / transit / sanitation / fuel (shipped runtimes)
        string[] civilTags = { "civil", "world" };
        string[] transitTags = { "civil", "transit", "travel" };
        string[] sanitationTags = { "civil", "sanitation" };
        string[] fuelTags = { "civil", "fuel" };
        foreach (var w in new[]
                 {
                     "factory", "park", "airport", "hotel", "kitchen", "school", "church", "library",
                     "mall", "gym", "spa", "bar", "nightclub", "police", "fire-station",
                     "elevator", "airplane", "helicopter"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, civilTags);
        foreach (var w in new[]
                 {
                     "transit", "transit-hub", "bus", "bus-depot", "bus-station", "train", "train-station",
                     "rail"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, transitTags);
        foreach (var w in new[]
                 {
                     "sanitation", "sewer", "sewage", "garbage", "garbage-truck", "recycling",
                     "street-blocks", "drain"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, sanitationTags);
        foreach (var w in new[] { "gas", "gas-station", "fuel", "pump" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, fuelTags);
        foreach (var w in new[] { "refuel", "recycle", "commute" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, civilTags);
        string[] voteQueueTags = { "civil", "vote", "queue" };
        foreach (var w in new[] { "vote", "ballot", "recount", "tally", "queue", "address", "home-address", "property" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, voteQueueTags);
        string[] utilityTags = { "civil", "utility" };
        foreach (var w in new[]
                 {
                     "furnace", "water-heater", "water-main", "shutoff", "water-filter", "hvac", "utility",
                     "circuit-breaker", "wall-plug", "jacobs-ladder", "recoup", "imitirrrr", "flood", "gunk",
                     "sump-pump"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, utilityTags);
        foreach (var w in new[] { "vote", "queue", "queued", "tally", "recount" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, voteQueueTags);
        foreach (var w in new[] { "randomly", "happily", "if-so" })
            Add("adv", w, "adverb", VocabularyBuiltInCategory.DiscourseCausality, voteQueueTags);
        string[] legalTags = { "civil", "legal" };
        foreach (var w in new[]
                 {
                     "court", "constitution", "scripture", "chamber", "rights", "law", "junta",
                     "geneva-conventions", "torture", "respects-geneva-conventions", "rights-returned"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, legalTags);
        string[] sessionTags = { "civil", "session", "save" };
        foreach (var w in new[] { "game-session", "local-save", "save-server-to-local", "local-server" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, sessionTags);
        foreach (var w in new[] { "saving", "loading", "save", "load" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, sessionTags);
        string[] scheduleTags = { "civil", "schedule" };
        foreach (var w in new[] { "schedule", "shift", "time-off", "round-robin", "staff" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, scheduleTags);
        Add("verb", "schedule", "verb", VocabularyBuiltInCategory.Action, scheduleTags);
        string[] paperTags = { "civil", "paper", "form" };
        foreach (var w in new[] { "paper", "paper-sheet", "form", "form-document" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, paperTags);
        foreach (var w in new[] { "tear", "burn", "unburn" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, paperTags);
        string[] payrollTags = { "civil", "payroll" };
        foreach (var w in new[] { "payroll", "paycheck", "timesheet" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, payrollTags);
        string[] fireTags = { "civil", "fire" };
        foreach (var w in new[] { "fireman", "fire-marshall", "fire-truck", "ladder" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, fireTags);
        string[] persistTags = { "civil", "persist" };
        foreach (var w in new[] { "checkpoint", "rollback", "instance-save", "subsave", "full-save", "persistence-review" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, persistTags);
        foreach (var w in new[] { "checkpoint", "rollback" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, persistTags);
        string[] audioRenderTags = { "audio", "render" };
        foreach (var w in new[] { "audio-muffler", "semi-gloss" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, audioRenderTags);
        string[] policeTags = { "civil", "police" };
        foreach (var w in new[] { "cop", "investigate", "case", "chalk" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, policeTags);
        foreach (var w in new[] { "investigate" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, policeTags);
        string[] lawyerOfficeTags = { "civil", "legal", "office" };
        foreach (var w in new[] { "law-office", "lawyer", "paralegal", "cafe", "coworking", "bailiff", "judge", "stenographer" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, lawyerOfficeTags);
        string[] charityHrTags = { "civil", "charity", "hr", "service" };
        foreach (var w in new[] { "democratized", "service", "charity", "donation", "nonprofit", "cohort", "hr", "employee", "ceo", "coo", "cto" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, charityHrTags);
        foreach (var w in new[] { "hiring" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, charityHrTags);
        foreach (var w in new[] { "subdue", "stop-fire", "yell", "requisition", "confiscate", "convince" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, fireTags);
        foreach (var w in new[] { "announce", "returned", "announce-rights-returned" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, legalTags);
        string[] carpentryTags = { "civil", "carpentry", "door" };
        foreach (var w in new[]
                 {
                     "top-rail", "bottom-rail", "lock-stile", "lock-rail", "middle-rail",
                     "frieze-rail", "mullion", "moulding", "garage-door", "stile"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, carpentryTags);
        foreach (var w in new[] { "place-stile", "place-rail", "pack-panels", "wrap-moulding" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, carpentryTags);

        string[] inclusionTags = { "civil", "sdf", "inclusion" };
        foreach (var w in new[]
                 {
                     "frame", "shell", "inclusion", "frame-inclusion", "shell-inclusion",
                     "hollow", "hollow-subtract", "frame-id", "door-id", "hinge-label",
                     "slot-kind", "z-index", "hollow-radius"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, inclusionTags);

        string[] sewingTags = { "civil", "clothing", "sewing" };
        foreach (var w in new[]
                 {
                     "sewing-machine", "serger", "stitch", "stitch-program", "lockstitch", "overlock",
                     "hem", "seam", "needle", "bobbin", "looper", "presser", "hook",
                     "needle-throat", "bobbin-race", "thread-path", "looper-race",
                     "door-bobbin", "door-bed", "door-looper",
                     "sewing-shell", "sewing-frame", "serger-shell",
                     "looper-upper", "looper-lower", "differential"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, sewingTags);
        foreach (var w in new[] { "sew", "serge" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, sewingTags);

        string[] latheTags = { "civil", "mill", "lathe" };
        foreach (var w in new[]
                 {
                     "lathe", "headstock", "tailstock",
                     "spindle-bore", "tailstock-quill", "chip-chute",
                     "door-headstock", "door-gearbox", "door-chip-pan",
                     "lathe-frame-bed", "lathe-shell-cover"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, latheTags);

        string[] roadTags = { "civil", "road" };
        foreach (var w in new[]
                 {
                     "road-lane", "sidewalk", "crosswalk", "curb", "grass-strip",
                     "phone-pole", "street-wire", "wire-end", "hanging-shoes", "walk-button",
                     "intersection", "road-sign", "jersey-barrier", "guard-rail",
                     "emergency-bar", "street-luminaire", "street-light", "traffic-signal",
                     "speed-bump", "speed-zone", "speed-limit", "stop-sign", "stop-light",
                     "speed-trap", "road-exit"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, roadTags);

        string[] inkTags = { "paint", "ink" };
        foreach (var w in new[] { "pen", "quill", "nib", "ink", "cap", "paint", "towel", "whiteboard" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, inkTags);
        foreach (var w in new[] { "write", "dip" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, inkTags);
        foreach (var w in new[] { "wet", "dry", "paintlike" })
            Add("adj", w, "adjective", VocabularyBuiltInCategory.DiscourseCausality, inkTags);

        string[] uniTags = { "civil", "education" };
        foreach (var w in new[] { "campus", "curriculum", "headmaster", "dean", "dorm", "course-load", "age-bracket", "teacher", "assistant" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, uniTags);
        Add("verb", "enroll", "verb", VocabularyBuiltInCategory.Action, uniTags);

        string[] scribeTags = { "civil", "scribe" };
        foreach (var w in new[] { "scribe-set", "page", "anchor", "format", "pecking-order", "scribe" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, scribeTags);
        foreach (var w in new[] { "copy", "illuminate", "bind", "deliver" })
            Add("verb", w, "verb", VocabularyBuiltInCategory.Action, scribeTags);

        string[] relTags = { "civil", "romance", "relationship" };
        foreach (var w in new[] { "stage", "consent", "doctrine", "subjects", "affection", "romance" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, relTags);

        // Life systems channels / organs (lemma property ops)
        string[] lifeTags = { "life", "body" };
        foreach (var w in new[]
                 {
                     "heart", "mood", "organ", "fatigue", "adrenaline", "depression", "immune",
                     "homeostasis", "life-force", "bio-rhythm"
                 })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, lifeTags);

        // Drink / comedy liquid lemmas
        foreach (var w in new[] { "almost" })
            Add("adv", w, "adverb", VocabularyBuiltInCategory.DiscourseCausality, new[] { "liquid", "comedy" });
        foreach (var w in new[] { "lips", "mouth", "coffee", "turbulence", "tray" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, new[] { "liquid", "comedy" });
        foreach (var w in new[] { "stalled", "spilled", "empty-handed", "endless" })
            Add("adj", w, "adjective", VocabularyBuiltInCategory.DiscourseCausality, new[] { "liquid", "comedy" });

        // Subjects / world
        foreach (var w in new[] { "object", "scene", "world", "door", "target", "source", "effect" })
            Add("noun", w, "noun", VocabularyBuiltInCategory.Subject, new[] { "world" });
        string[] playerControllerTags = { "controller", "spatial", "player" };
        Add("noun", "player", "noun", VocabularyBuiltInCategory.Subject, new[] { "controller", "spatial", "player", "world" });
        Add("noun", "first-person", "noun", VocabularyBuiltInCategory.Subject, playerControllerTags);
        Add("noun", "third-person", "noun", VocabularyBuiltInCategory.Subject, playerControllerTags);

        // Literal types — pos_tag type_name avoids collision with natural-language homonyms (e.g. time).
        void Lit(string term, string tag)
        {
            Add("literal", term, "type_name", VocabularyBuiltInCategory.LiteralType, new[] { "literal", tag });
        }

        Lit("string", "primitive");
        Lit("integer", "primitive");
        Lit("number", "primitive");
        Lit("float", "primitive");
        Lit("boolean", "primitive");
        Lit("null", "primitive");
        Lit("vector2", "unity");
        Lit("vector3", "unity");
        Lit("vector4", "unity");
        Lit("quaternion", "unity");
        Lit("color", "unity");
        Lit("rect", "unity");
        Lit("bounds", "unity");
        Lit("time", "time");
        Lit("guid", "identity");
        Lit("uuid", "identity");
        Lit("uri", "identity");

        // NSM semantic primes (65). Overlaps tag existing URNs; new terms use SemanticPrime.
        // Substantives
        TagOrAddPrime("pron", "I", "pronoun");
        TagOrAddPrime("pron", "you", "pronoun");
        TagOrAddPrime("noun", "someone", "noun");
        TagOrAddPrime("noun", "something", "noun");
        TagOrAddPrime("noun", "people", "noun");
        TagOrAddPrime("noun", "body", "noun");
        // Relational substantives
        TagOrAddPrime("noun", "kind", "noun");
        TagOrAddPrime("noun", "part", "noun");
        // Determiners
        TagOrAddPrime("det", "this", "determiner");
        TagOrAddPrime("det", "the-same", "determiner");
        TagOrAddPrime("det", "other", "determiner");
        // Quantifiers
        TagOrAddPrime("num", "one", "numeral");
        TagOrAddPrime("num", "two", "numeral");
        TagOrAddPrime("det", "some", "determiner");
        TagOrAddPrime("det", "all", "determiner");
        TagOrAddPrime("det", "much", "determiner");
        TagOrAddPrime("det", "little", "determiner");
        // Evaluators / descriptors
        TagOrAddPrime("adj", "good", "adjective");
        TagOrAddPrime("adj", "bad", "adjective");
        TagOrAddPrime("adj", "big", "adjective");
        TagOrAddPrime("adj", "small", "adjective");
        // Mental predicates
        TagOrAddPrime("verb", "know", "verb");
        TagOrAddPrime("verb", "think", "verb");
        TagOrAddPrime("verb", "want", "verb");
        TagOrAddPrime("verb", "dont-want", "verb");
        TagOrAddPrime("verb", "feel", "verb");
        TagOrAddPrime("verb", "see", "verb");
        TagOrAddPrime("verb", "hear", "verb");
        // Speech
        TagOrAddPrime("verb", "say", "verb");
        TagOrAddPrime("noun", "words", "noun");
        TagOrAddPrime("adj", "true", "adjective");
        // Actions / events / movement / contact
        TagOrAddPrime("verb", "do", "verb");
        TagOrAddPrime("verb", "happen", "verb");
        TagOrAddPrime("verb", "move", "verb");
        TagOrAddPrime("verb", "touch", "verb");
        // Existence / possession
        TagOrAddPrime("verb", "be-somewhere", "verb");
        TagOrAddPrime("verb", "there-is", "verb");
        TagOrAddPrime("verb", "be-someone", "verb");
        TagOrAddPrime("verb", "have", "verb");
        TagOrAddPrime("verb", "give", "verb");
        TagOrAddPrime("verb", "take", "verb");
        TagOrAddPrime("verb", "transfer", "verb");
        TagOrAddPrime("noun", "waypoint", "noun");
        TagOrAddPrime("noun", "formation", "noun");
        TagOrAddPrime("noun", "triangle", "noun");
        TagOrAddPrime("noun", "pineapple", "noun");
        // Life and death
        TagOrAddPrime("verb", "live", "verb");
        TagOrAddPrime("verb", "die", "verb");
        // Time
        TagOrAddPrime("conj", "when", "conjunction");
        TagOrAddPrime("adv", "now", "adverb");
        TagOrAddPrime("adv", "before", "adverb");
        TagOrAddPrime("adv", "after", "adverb");
        TagOrAddPrime("noun", "a-long-time", "noun");
        TagOrAddPrime("noun", "a-short-time", "noun");
        TagOrAddPrime("noun", "for-some-time", "noun");
        TagOrAddPrime("noun", "moment", "noun");
        // Space
        TagOrAddPrime("noun", "where", "noun");
        TagOrAddPrime("noun", "here", "noun");
        TagOrAddPrime("prep", "above", "preposition");
        TagOrAddPrime("prep", "below", "preposition");
        TagOrAddPrime("adj", "far", "adjective");
        TagOrAddPrime("prep", "near", "preposition");
        TagOrAddPrime("noun", "side", "noun");
        TagOrAddPrime("prep", "inside", "preposition");
        // Logical
        TagOrAddPrime("adv", "not", "adverb");
        TagOrAddPrime("adv", "maybe", "adverb");
        TagOrAddPrime("verb", "can", "verb");
        TagOrAddPrime("conj", "because", "conjunction");
        TagOrAddPrime("conj", "if", "conjunction");
        // Intensifier / augmentor / similarity
        TagOrAddPrime("adv", "very", "adverb");
        TagOrAddPrime("adv", "more", "adverb");
        TagOrAddPrime("prep", "like", "preposition");
        // WHEN~TIME overlap: tag existing spatial "time" noun without a second prime row
        TagOrAddPrime("noun", "time", "noun");

        var arr = list.ToArray();
        var dup = arr.GroupBy(x => x.Id).FirstOrDefault(g => g.Count() > 1);
        if (dup != null)
            throw new InvalidOperationException("Duplicate built-in URN: " + dup.Key);

        return arr;
    }
}
