using System;
using System.Collections.Generic;

namespace Locomotion.Narrative
{
    /// <summary>Compound spatial lemmas and relation token normalization for layout parsing.</summary>
    public static class WithLemmaRegistry
    {
        static readonly Dictionary<string, LayoutSpatialRelation> RelationByLemma =
            new Dictionary<string, LayoutSpatialRelation>(StringComparer.OrdinalIgnoreCase)
            {
                { "with", LayoutSpatialRelation.With },
                { "left-of", LayoutSpatialRelation.LeftOf },
                { "to-the-left-of", LayoutSpatialRelation.LeftOf },
                { "to the left of", LayoutSpatialRelation.LeftOf },
                { "right-of", LayoutSpatialRelation.RightOf },
                { "to-the-right-of", LayoutSpatialRelation.RightOf },
                { "to the right of", LayoutSpatialRelation.RightOf },
                { "in-front-of", LayoutSpatialRelation.ForwardOf },
                { "in front of", LayoutSpatialRelation.ForwardOf },
                { "forward-of", LayoutSpatialRelation.ForwardOf },
                { "behind", LayoutSpatialRelation.Behind },
                { "through", LayoutSpatialRelation.Through },
                { "through-there", LayoutSpatialRelation.Through },
                { "through there", LayoutSpatialRelation.Through },
                { "near", LayoutSpatialRelation.Near },
                { "along", LayoutSpatialRelation.Along },
                { "along-the-road", LayoutSpatialRelation.Along },
                { "along the road", LayoutSpatialRelation.Along },
                { "inside", LayoutSpatialRelation.Inside },
                { "outside", LayoutSpatialRelation.Outside },
                { "there", LayoutSpatialRelation.Through },
                { "here", LayoutSpatialRelation.Near },
                { "over-here", LayoutSpatialRelation.Near },
                { "over here", LayoutSpatialRelation.Near },
                { "where", LayoutSpatialRelation.Near },
                { "above", LayoutSpatialRelation.Above },
                { "below", LayoutSpatialRelation.Below },
                { "far", LayoutSpatialRelation.Far },
                { "side", LayoutSpatialRelation.Side },
                { "crash-through", LayoutSpatialRelation.Through },
                { "crash through", LayoutSpatialRelation.Through },
                { "wall-run", LayoutSpatialRelation.Along },
                { "scale", LayoutSpatialRelation.Along }
            };

        public static void RegisterBuiltInSynonyms()
        {
            BuiltInSynonyms.RegisterAlias("to the left of", "to-the-left-of");
            BuiltInSynonyms.RegisterAlias("to the right of", "to-the-right-of");
            BuiltInSynonyms.RegisterAlias("in front of", "in-front-of");
            BuiltInSynonyms.RegisterAlias("through there", "through-there");
            BuiltInSynonyms.RegisterAlias("over here", "over-here");
            BuiltInSynonyms.RegisterAlias("along the road", "along-the-road");
            BuiltInSynonyms.RegisterAlias("here here", "here-here");
            BuiltInSynonyms.RegisterAlias("there there", "there-there");
            BuiltInSynonyms.RegisterAlias("crash through", "crash-through");
            BuiltInSynonyms.RegisterAlias("wall run", "wall-run");
            BuiltInSynonyms.RegisterAlias("open chat", "open-chat");
            BuiltInSynonyms.RegisterAlias("open the chat", "open-chat");
            BuiltInSynonyms.RegisterAlias("close chat", "close-chat");
            BuiltInSynonyms.RegisterAlias("close the chat", "close-chat");
            BuiltInSynonyms.RegisterAlias("dismiss chat", "close-chat");
            BuiltInSynonyms.RegisterAlias("chat window", "chat");
            BuiltInSynonyms.RegisterAlias("word bank", "word-bank");
            BuiltInSynonyms.RegisterAlias("road lane", "road-lane");
            BuiltInSynonyms.RegisterAlias("phone pole", "phone-pole");
            BuiltInSynonyms.RegisterAlias("street wire", "street-wire");
            BuiltInSynonyms.RegisterAlias("wire end", "wire-end");
            BuiltInSynonyms.RegisterAlias("hanging shoes", "hanging-shoes");
            BuiltInSynonyms.RegisterAlias("walk button", "walk-button");
            BuiltInSynonyms.RegisterAlias("grass strip", "grass-strip");
            BuiltInSynonyms.RegisterAlias("road sign", "road-sign");
            BuiltInSynonyms.RegisterAlias("jersey barrier", "jersey-barrier");
            BuiltInSynonyms.RegisterAlias("guard rail", "guard-rail");
            BuiltInSynonyms.RegisterAlias("emergency bar", "emergency-bar");
            BuiltInSynonyms.RegisterAlias("street luminaire", "street-luminaire");
            BuiltInSynonyms.RegisterAlias("street light", "street-light");
            BuiltInSynonyms.RegisterAlias("traffic signal", "traffic-signal");
            BuiltInSynonyms.RegisterAlias("single layer mix", "single-layer-mix");
            BuiltInSynonyms.RegisterAlias("max bend deg", "max-bend-deg");
            BuiltInSynonyms.RegisterAlias("see through sec", "see-through-sec");
            BuiltInSynonyms.RegisterAlias("cap open", "cap-open");
            BuiltInSynonyms.RegisterAlias("course load", "course-load");
            BuiltInSynonyms.RegisterAlias("age bracket", "age-bracket");
            BuiltInSynonyms.RegisterAlias("head master", "headmaster");
            BuiltInSynonyms.RegisterAlias("scribe set", "scribe-set");
            BuiltInSynonyms.RegisterAlias("pecking order", "pecking-order");
            BuiltInSynonyms.RegisterAlias("paint like", "paintlike");
            BuiltInSynonyms.RegisterAlias("home address", "home-address");
            BuiltInSynonyms.RegisterAlias("geneva conventions", "geneva-conventions");
            BuiltInSynonyms.RegisterAlias("respects geneva conventions", "respects-geneva-conventions");
            BuiltInSynonyms.RegisterAlias("rights returned", "rights-returned");
            BuiltInSynonyms.RegisterAlias("announce rights returned", "announce-rights-returned");
            BuiltInSynonyms.RegisterAlias("constitution rights returned", "announce-rights-returned");
            BuiltInSynonyms.RegisterAlias("water heater", "water-heater");
            BuiltInSynonyms.RegisterAlias("water main", "water-main");
            BuiltInSynonyms.RegisterAlias("water filter", "water-filter");
            BuiltInSynonyms.RegisterAlias("circuit breaker", "circuit-breaker");
            BuiltInSynonyms.RegisterAlias("wall plug", "wall-plug");
            BuiltInSynonyms.RegisterAlias("jacobs ladder", "jacobs-ladder");
            BuiltInSynonyms.RegisterAlias("sump pump", "sump-pump");
            BuiltInSynonyms.RegisterAlias("imitirrrr__", "imitirrrr");
            BuiltInSynonyms.RegisterAlias("recoup wheel", "recoup");
            BuiltInSynonyms.RegisterAlias("frame inclusion", "frame-inclusion");
            BuiltInSynonyms.RegisterAlias("shell inclusion", "shell-inclusion");
            BuiltInSynonyms.RegisterAlias("hollow subtract", "hollow-subtract");
            BuiltInSynonyms.RegisterAlias("frame id", "frame-id");
            BuiltInSynonyms.RegisterAlias("door id", "door-id");
            BuiltInSynonyms.RegisterAlias("hinge label", "hinge-label");
            BuiltInSynonyms.RegisterAlias("slot kind", "slot-kind");
            BuiltInSynonyms.RegisterAlias("z index", "z-index");
            BuiltInSynonyms.RegisterAlias("hollow radius", "hollow-radius");
            BuiltInSynonyms.RegisterAlias("sewing machine", "sewing-machine");
            BuiltInSynonyms.RegisterAlias("stitch program", "stitch-program");
            BuiltInSynonyms.RegisterAlias("needle throat", "needle-throat");
            BuiltInSynonyms.RegisterAlias("bobbin race", "bobbin-race");
            BuiltInSynonyms.RegisterAlias("thread path", "thread-path");
            BuiltInSynonyms.RegisterAlias("looper race", "looper-race");
            BuiltInSynonyms.RegisterAlias("door bobbin", "door-bobbin");
            BuiltInSynonyms.RegisterAlias("door bed", "door-bed");
            BuiltInSynonyms.RegisterAlias("door looper", "door-looper");
            BuiltInSynonyms.RegisterAlias("sewing shell", "sewing-shell");
            BuiltInSynonyms.RegisterAlias("sewing frame", "sewing-frame");
            BuiltInSynonyms.RegisterAlias("serger shell", "serger-shell");
            BuiltInSynonyms.RegisterAlias("looper upper", "looper-upper");
            BuiltInSynonyms.RegisterAlias("looper lower", "looper-lower");
            BuiltInSynonyms.RegisterAlias("spindle bore", "spindle-bore");
            BuiltInSynonyms.RegisterAlias("tailstock quill", "tailstock-quill");
            BuiltInSynonyms.RegisterAlias("chip chute", "chip-chute");
            BuiltInSynonyms.RegisterAlias("door headstock", "door-headstock");
            BuiltInSynonyms.RegisterAlias("door gearbox", "door-gearbox");
            BuiltInSynonyms.RegisterAlias("door chip pan", "door-chip-pan");
            BuiltInSynonyms.RegisterAlias("lathe frame bed", "lathe-frame-bed");
            BuiltInSynonyms.RegisterAlias("lathe shell cover", "lathe-shell-cover");
            BuiltInSynonyms.RegisterAlias("game session", "game-session");
            BuiltInSynonyms.RegisterAlias("local save", "local-save");
            BuiltInSynonyms.RegisterAlias("save server to local", "save-server-to-local");
            BuiltInSynonyms.RegisterAlias("local server", "local-server");
            BuiltInSynonyms.RegisterAlias("time off", "time-off");
            BuiltInSynonyms.RegisterAlias("round robin", "round-robin");
            BuiltInSynonyms.RegisterAlias("paper sheet", "paper-sheet");
            BuiltInSynonyms.RegisterAlias("form document", "form-document");
            BuiltInSynonyms.RegisterAlias("fire marshall", "fire-marshall");
            BuiltInSynonyms.RegisterAlias("fire marshal", "fire-marshall");
            BuiltInSynonyms.RegisterAlias("fire truck", "fire-truck");
            BuiltInSynonyms.RegisterAlias("instance save", "instance-save");
            BuiltInSynonyms.RegisterAlias("full save", "full-save");
            BuiltInSynonyms.RegisterAlias("persistence review", "persistence-review");
            BuiltInSynonyms.RegisterAlias("audio muffler", "audio-muffler");
            BuiltInSynonyms.RegisterAlias("semi gloss", "semi-gloss");
            BuiltInSynonyms.RegisterAlias("law office", "law-office");
            BuiltInSynonyms.RegisterAlias("lawyers office", "law-office");
            BuiltInSynonyms.RegisterAlias("coffee shop", "cafe");
            BuiltInSynonyms.RegisterAlias("coffeehouse", "cafe");
            BuiltInSynonyms.RegisterAlias("co working", "coworking");
            BuiltInSynonyms.RegisterAlias("coworking space", "coworking");
            BuiltInSynonyms.RegisterAlias("non profit", "nonprofit");
            BuiltInSynonyms.RegisterAlias("human resources", "hr");
            BuiltInSynonyms.RegisterAlias("hr office", "hr");
        }

        public static string CanonicalizeDeictic(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return token;
            return BuiltInSynonyms.CanonicalizeToken(token.Trim());
        }

        public static bool TryMergeDeicticAnchor(string current, string next, out string merged)
        {
            merged = null;
            if (string.IsNullOrEmpty(current) || string.IsNullOrEmpty(next))
                return false;
            string a = CanonicalizeDeictic(current);
            string b = CanonicalizeDeictic(next);
            if (a != b)
                return false;
            merged = a + "-" + b;
            return true;
        }

        public static bool TryParseDeicticPhrase(string[] tokens, int start, out string deictic, out int consumed)
        {
            deictic = null;
            consumed = 0;
            if (tokens == null || start >= tokens.Length)
                return false;

            for (int len = Math.Min(4, tokens.Length - start); len >= 1; len--)
            {
                var slice = new string[len];
                Array.Copy(tokens, start, slice, 0, len);
                string multi = BuiltInSynonyms.TryCanonicalizeMultiWordPhrase(slice);
                if (!string.IsNullOrEmpty(multi) && IsDeictic(multi))
                {
                    deictic = multi;
                    consumed = len;
                    return true;
                }
                if (len == 1 && IsDeictic(slice[0]))
                {
                    deictic = CanonicalizeDeictic(slice[0]);
                    consumed = 1;
                    return true;
                }
            }
            return false;
        }

        public static bool IsPlayerDeictic(string anchor)
        {
            if (string.IsNullOrWhiteSpace(anchor))
                return false;
            string t = CanonicalizeDeictic(anchor);
            return t == "here" || t == "here-here" || t == "over-here";
        }

        public static bool IsCausalityDeictic(string anchor)
        {
            if (string.IsNullOrWhiteSpace(anchor))
                return false;
            string t = CanonicalizeDeictic(anchor);
            return t == "there" || t == "there-there" || t == "through-there";
        }

        public static bool TryParseRelation(string token, out LayoutSpatialRelation relation)
        {
            relation = LayoutSpatialRelation.None;
            if (string.IsNullOrWhiteSpace(token))
                return false;
            string canon = BuiltInSynonyms.CanonicalizeToken(token);
            return RelationByLemma.TryGetValue(canon, out relation);
        }

        public static bool TryParseRelationPhrase(string[] tokens, int start, out LayoutSpatialRelation relation, out int consumed)
        {
            relation = LayoutSpatialRelation.None;
            consumed = 0;
            if (tokens == null || start >= tokens.Length)
                return false;

            for (int len = Math.Min(4, tokens.Length - start); len >= 1; len--)
            {
                var slice = new string[len];
                Array.Copy(tokens, start, slice, 0, len);
                string joined = string.Join(" ", slice);
                string canon = BuiltInSynonyms.TryCanonicalizeMultiWordPhrase(slice) ?? joined;
                if (RelationByLemma.TryGetValue(canon, out relation))
                {
                    consumed = len;
                    return true;
                }
            }
            return false;
        }

        public static bool IsDeictic(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return false;
            string t = CanonicalizeDeictic(token);
            return t == "there" || t == "there-there" || t == "here" || t == "here-here"
                || t == "over-here" || t == "through-there";
        }
    }
}
