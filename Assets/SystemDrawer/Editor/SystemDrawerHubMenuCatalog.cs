using System;
using System.Collections.Generic;

/// <summary>
/// Menu paths for Facilitator Hub buttons (<see cref="UnityEditor.EditorApplication.ExecuteMenuItem"/>).
/// Includes Window/System Drawer/ and Locomotion/ designer windows.
/// </summary>
internal static class SystemDrawerHubMenuCatalog
{
    internal readonly struct Entry
    {
        public readonly string Category;
        public readonly string Label;
        public readonly string MenuPath;

        public Entry(string category, string label, string menuPath)
        {
            Category = category;
            Label = label;
            MenuPath = menuPath;
        }

        internal bool Matches(string filter)
        {
            if (string.IsNullOrWhiteSpace(filter))
                return true;
            string q = filter.Trim();
            return Contains(Category, q) || Contains(Label, q) || Contains(MenuPath, q);
        }

        static bool Contains(string hay, string needle) =>
            !string.IsNullOrEmpty(hay) &&
            hay.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    internal static IEnumerable<Entry> Filter(string filter, bool distinctMenuPath = false)
    {
        var seen = distinctMenuPath
            ? new HashSet<string>(StringComparer.Ordinal)
            : null;
        for (int i = 0; i < All.Length; i++)
        {
            var e = All[i];
            if (!e.Matches(filter))
                continue;
            if (seen != null && !seen.Add(e.MenuPath))
                continue;
            yield return e;
        }
    }

    internal static readonly Entry[] All =
    {
        new Entry("Create", "Create Object Search", "Window/System Drawer/Create Object Search"),
        new Entry("Narrative", "Quest Map", "Window/System Drawer/Quest Map"),
        new Entry("Narrative", "Dream Cycle", "Window/System Drawer/Dream Cycle"),
        new Entry("Narrative", "Tree Editor", "Window/System Drawer/Narrative/Tree Editor"),
        new Entry("Narrative", "Calendar Wizard", "Window/System Drawer/Narrative/Calendar Wizard"),
        new Entry("Narrative", "Calendar Timeline", "Window/System Drawer/Narrative/Calendar Timeline"),
        new Entry("Narrative", "Prompt Editor", "Window/System Drawer/Narrative/Prompt Editor"),
        new Entry("Narrative", "Prompt Tree Inspector", "Window/System Drawer/Narrative/Prompt Tree Inspector"),
        new Entry("Narrative", "Interpretation Examiner", "Window/System Drawer/Narrative/Interpretation Examiner"),
        new Entry("Narrative", "Prompt Interpreter Diff", "Window/System Drawer/Narrative/Prompt Interpreter Diff"),
        new Entry("Narrative", "Weather Event Wizard", "Window/System Drawer/Narrative/Weather Event Wizard"),
        new Entry("Narrative", "Import Dialogue Set From Text", "Window/Locomotion/Narrative/Import Dialogue Set From Text"),
        new Entry("Animation", "Animation Hierarchy", "Window/System Drawer/Animation/Animation Hierarchy"),
        new Entry("Animation", "Behavior Tree Timeline", "Window/System Drawer/Animation/Behavior Tree Timeline"),
        new Entry("Animation", "IK Animation Training", "Window/System Drawer/Animation/IK Animation Training"),
        new Entry("Animation", "IK Webcam Video Interpretation", "Window/System Drawer/Animation/IK Webcam Video Interpretation"),
        new Entry("Animation", "Vehicle Video Steering", "Window/System Drawer/Animation/Vehicle Video Steering"),
        new Entry("Animation", "Dance Animation Editor", "Window/System Drawer/Animation/Dance Animation Editor"),
        new Entry("Animation", "Animal Animation Fitting Wizard", "Window/System Drawer/Animation/Animal Animation Fitting Wizard"),
        new Entry("Animation", "Mesh animation bone assignment", "Window/System Drawer/Animation/Mesh animation bone assignment"),
        new Entry("Travel", "Pathing Editor", "Window/System Drawer/Travel/Pathing Editor"),
        new Entry("Travel", "Airplane Designer", "Locomotion/Airplane Designer"),
        new Entry("Travel", "Magneto / Helicopter Designer", "Locomotion/Magneto / Helicopter Designer"),
        new Entry("City Planning", "Vehicle Video Steering", "Locomotion/Vehicle Video Steering"),
        new Entry("City Planning", "City Pixel Grid Designer", "Locomotion/City Pixel Grid Designer"),
        new Entry("City Planning", "Road Lanes Designer", "Locomotion/Road Lanes Designer"),
        new Entry("City Planning", "Street Blocks Designer", "Locomotion/Street Blocks Designer"),
        new Entry("City Planning", "Building Requirements", "Window/System Drawer/Civil/Building Requirements"),
        new Entry("City Planning", "House Foundation Layers", "Locomotion/House Foundation Layers"),
        new Entry("City Planning", "Wall Brush Designer", "Locomotion/Wall Brush Designer"),
        new Entry("City Planning", "House Envelope Designer", "Locomotion/House Envelope Designer"),
        new Entry("City Planning", "Window PixelLight Grid Designer", "Locomotion/Window PixelLight Grid Designer"),
        new Entry("City Planning", "House Construction Travel Agent", "Locomotion/House Construction Travel Agent"),
        new Entry("City Planning", "Park Plant Planner", "Locomotion/Park Plant Planner"),
        new Entry("Plants", "Park Plant Planner", "Locomotion/Park Plant Planner"),
        new Entry("Plants", "Flower Travel Agent", "Locomotion/Flower Travel Agent"),
        new Entry("Plants", "Tailored Flower Designer", "Locomotion/Tailored Flower Designer"),
        new Entry("Plants", "Tree Growth Travel Agent", "Locomotion/Tree Growth Travel Agent"),
        new Entry("Plants", "Chainsaw Designer", "Locomotion/Chainsaw Designer"),
        new Entry("Plants", "Plant Root System", "Locomotion/Plant Root System"),
        new Entry("Plants", "Grass Designer", "Window/System Drawer/Grass Designer"),
        new Entry("Plants", "Leaf Designer", "Window/System Drawer/Leaf Designer"),
        new Entry("Plants", "Grass Travel Agent", "Locomotion/Grass Travel Agent"),
        new Entry("Plants", "Snow Wizard", "Window/System Drawer/Snow Wizard"),
        new Entry("Plants", "Branch Configuration", "Locomotion/Branch Configuration"),
        new Entry("City Planning", "Ladder Logic Designer", "Locomotion/Ladder Logic Designer"),
        new Entry("City Planning", "Pixel Light Timed Designer", "Locomotion/Pixel Light Timed Designer"),
        new Entry("City Planning", "Airport Pixel Light Designer", "Locomotion/Airport Pixel Light Designer"),
        new Entry("City Planning", "Prison Warden Power Diamond", "Locomotion/Prison Warden Power Diamond"),
        new Entry("City Planning", "Campus Pixel Grid Designer", "Locomotion/Campus Pixel Grid Designer"),
        new Entry("City Planning", "Courtroom PixelLight Designer", "Locomotion/Courtroom PixelLight Designer"),
        new Entry("City Planning", "Civilian Paper Doll", "Locomotion/Civilian Paper Doll"),
        new Entry("City Planning", "Educational Travel Agent", "Locomotion/Educational Travel Agent"),
        new Entry("Narrative", "Relationship Travel Agent", "Locomotion/Relationship Travel Agent"),
        new Entry("Narrative", "Conversation Bus", "Locomotion/Conversation Bus"),
        new Entry("Narrative", "Law Travel Agent", "Locomotion/Law Travel Agent"),
        new Entry("Narrative", "Vote Runs", "Locomotion/Vote Runs"),
        new Entry("City Planning", "SDF Max Composition Editor", "Window/System Drawer/SDF Max Composition Editor"),
        new Entry("Civil", "Campus Pixel Grid Designer", "Locomotion/Campus Pixel Grid Designer"),
        new Entry("Civil", "Educational Travel Agent", "Locomotion/Educational Travel Agent"),
        new Entry("Civil", "Relationship Travel Agent", "Locomotion/Relationship Travel Agent"),
        new Entry("Civil", "Courtroom PixelLight Designer", "Locomotion/Courtroom PixelLight Designer"),
        new Entry("Civil", "Conversation Bus", "Locomotion/Conversation Bus"),
        new Entry("Civil", "Law Travel Agent", "Locomotion/Law Travel Agent"),
        new Entry("Civil", "Retinue Cohort Selector", "Locomotion/Retinue Cohort Selector"),
        new Entry("Civil", "Charity", "Locomotion/Charity"),
        new Entry("Civil", "Human Resources Office", "Locomotion/Human Resources Office"),
        new Entry("Civil", "Democratized Service", "Locomotion/Democratized Service"),
        new Entry("Civil", "Employee Wizard", "Locomotion/Employee Wizard"),
        new Entry("Civil", "Voting Place", "Locomotion/Voting Place"),
        new Entry("Civil", "Ballot UI", "Locomotion/Ballot UI"),
        new Entry("Civil", "Vote Runs", "Locomotion/Vote Runs"),
        new Entry("Civil", "Civilian Paper Doll", "Locomotion/Civilian Paper Doll"),
        new Entry("Civil", "Payroll", "Window/System Drawer/Payroll"),
        new Entry("Civil", "Tax Remuneration", "Window/System Drawer/Tax Remuneration"),
        new Entry("Civil", "Rules Engine", "Window/System Drawer/Rules Engine"),
        new Entry("Civil", "Civic Rules Editor Wizard", "Window/System Drawer/Civic Rules Editor Wizard"),
        new Entry("Civil", "Speed Bump Editor", "Window/System Drawer/Speed Bump Editor"),
        new Entry("Civil", "Form Editor", "Window/System Drawer/Form Editor"),
        new Entry("Civil", "Paper Sheet Prebake", "Window/System Drawer/Civil/Paper Sheet Prebake"),
        new Entry("Civil", "Schedule", "Window/System Drawer/Schedule"),
        new Entry("Civil", "Persistence Review Wizard", "Window/System Drawer/Persistence Review Wizard"),
        new Entry("Civil", "Audio Muffler Designer", "Window/System Drawer/Audio Muffler Designer"),
        new Entry("Ragdoll", "Fitting Wizard", "Window/System Drawer/Ragdoll/Fitting Wizard"),
        new Entry("Ragdoll", "From-Scratch Replicator", "Window/System Drawer/Ragdoll/From-Scratch Replicator"),
        new Entry("Ragdoll", "Systems Matrix", "Window/System Drawer/Ragdoll/Systems Matrix"),
        new Entry("Hair", "Hairdo Designer", "Window/System Drawer/Hairdo Designer"),
        new Entry("Hair", "Hair Lattice Bake", "Window/System Drawer/Hair Lattice Bake"),
        new Entry("Mesh", "Skinned Loop Section", "Window/System Drawer/Mesh/Skinned Loop Section"),
        new Entry("Mesh", "Image to Model", "Window/System Drawer/Mesh/Image to Model"),
        new Entry("Physics", "Nervous System Impulse Viewer", "Window/System Drawer/Physics/Nervous System Impulse Viewer"),
        new Entry("Physics", "Card Game Visualizer", "Window/System Drawer/Physics/Card Game Visualizer"),
        new Entry("Physics", "Card Planning Editor", "Window/System Drawer/Physics/Card Planning Editor"),
        new Entry("Physics", "Physics Bridge Editor", "Window/System Drawer/Physics/Physics Bridge Editor"),
        new Entry("Physics", "Aquaplane Demo Setup", "Window/System Drawer/Physics/Aquaplane Demo Setup"),
        new Entry("Cards", "Active Cards", "Window/System Drawer/Active Cards"),
        new Entry("Cards", "Recipes", "Window/System Drawer/Recipes"),
        new Entry("Cards", "Combat", "Window/System Drawer/Cards/Combat"),
        new Entry("Cards", "Love", "Window/System Drawer/Cards/Love"),
        new Entry("Cards", "Wrestling", "Window/System Drawer/Cards/Wrestling"),
        new Entry("Cards", "Chef", "Window/System Drawer/Cards/Chef"),
        new Entry("Cards", "Scribe", "Window/System Drawer/Cards/Scribe"),
        new Entry("Cards", "Damage Types", "Window/System Drawer/Combat/Damage Types"),
        new Entry("Audio", "Sound Cache Generator", "Window/System Drawer/Audio/Sound Cache Generator"),
        new Entry("Music", "Composition Summary", "Window/System Drawer/Music/Composition Summary"),
        new Entry("Music", "Timeline Overlays", "Window/System Drawer/Music/Timeline Overlays"),
        new Entry("Music", "Audio Equipment Timeline", "Window/System Drawer/Music/Audio Equipment Timeline"),
        new Entry("Weather", "Weather Service Wizard", "Window/System Drawer/Weather/Service Wizard"),
        new Entry("Weather", "Cloud Perspective Bake", "Window/Weather/Cloud Perspective Bake"),
        new Entry("Hygiene", "Hygiene Editor", "Window/System Drawer/Hygiene/Hygiene Editor"),
        new Entry("Look", "Paint Studio Bake", "Window/System Drawer/Paint Studio Bake"),
        new Entry("Look", "Pen and Ink Studio", "Window/System Drawer/Pen and Ink Studio"),
        new Entry("Look", "Open-Close Topology Preview", "Window/Locomotion/Open-Close Topology Preview"),
        new Entry("Look", "Object Open-Close Topology", "Window/Locomotion/Object Open-Close Topology"),
        new Entry("System Tests", "Audio", "Window/System Drawer/System Tests/Audio"),
        new Entry("System Tests", "Smell", "Window/System Drawer/System Tests/Smell"),
        new Entry("System Tests", "Ragdoll Cohesion", "Window/System Drawer/System Tests/Ragdoll Cohesion"),
        new Entry("Continuuuum", "Continuuuum Library", "Window/Continuuuum/Continuuuum Library"),
        new Entry("Continuuuum", "Continuuuum Explorer", "Window/Continuuuum/Continuuuum Explorer"),
        new Entry("Continuuuum", "Continuuuum Episodes", "Window/Continuuuum/Continuuuum Episodes"),
        new Entry("Continuuuum", "Continuuuum Work Orders", "Window/Continuuuum/Continuuuum Work Orders"),
        new Entry("Continuuuum", "Build Manager", "Window/Continuuuum/Build Manager"),
        new Entry("Continuuuum", "Lemma Properties", "Window/Continuuuum/Lemma Properties"),
        new Entry("Continuuuum", "Lemma Build", "Window/System Drawer/Lemmas/Lemma Build"),
        new Entry("Continuuuum", "Script Editor", "Window/Continuuuum/Script Editor"),
        new Entry("Continuuuum", "Script Editor + Lemma Properties", "Window/Continuuuum/Script Editor + Lemma Properties"),
        new Entry("Continuuuum", "Change Lists", "Window/Continuuuum/Change Lists"),
        new Entry("Continuuuum", "Script Karaoke", "Window/Continuuuum/Script Karaoke"),
        new Entry("Continuuuum", "Drink Flow Bake", "Window/Continuuuum/Drink Flow Bake"),
        new Entry("Continuuuum", "Drink Jaw Tilt Audit", "Window/Continuuuum/Drink Jaw Tilt Audit"),
        new Entry("Continuuuum", "Telecom Webtop Dev", "Window/Continuuuum/Telecom Webtop Dev"),
        new Entry("Continuuuum", "Notifications", "Window/Continuuuum/Notifications"),
        new Entry("Continuuuum", "Stations", "Window/System Drawer/Stations"),
        new Entry("Diagnostics", "Memory Swizzle View", "Window/System Drawer/Diagnostics/Memory Swizzle View"),
        new Entry("Diagnostics", "Perf Trace View", "Window/System Drawer/Diagnostics/Perf Trace View"),
        new Entry("Diagnostics", "Feature Budget", "Window/System Drawer/Diagnostics/Feature Budget"),
        new Entry("Diagnostics", "Perform GC Pass", "Window/System Drawer/Diagnostics/Perform GC Pass"),
        new Entry("Diagnostics", "Skinned Loop Section", "Window/System Drawer/Mesh/Skinned Loop Section"),
        new Entry("Planet", "Import Planar Scan", "Window/System Drawer/Planet/Import Planar Scan"),
        new Entry("Planet", "Bake Composition", "Window/System Drawer/Planet/Bake Composition"),
        new Entry("Planet", "Composition UI", "Window/System Drawer/Planet/Composition UI"),
        new Entry("Planet", "Asteroid Belt", "Window/System Drawer/Planet/Asteroid Belt"),
        new Entry("Planet", "Galactic Night Sky Bake", "Window/System Drawer/Planet/Galactic Night Sky Bake"),
        new Entry("Networking", "Game Sessions", "Window/System Drawer/Networking/Game Sessions"),
        new Entry("Networking", "Game Lobbies", "Window/System Drawer/Networking/Game Lobbies"),
        new Entry("Networking", "Lobby Prefab Sync", "Window/System Drawer/Networking/Lobby Prefab Sync"),
        new Entry("Networking", "Dedicated Server Window", "Window/System Drawer/Networking/Dedicated Server Window"),
        new Entry("Networking", "Create Main Menu Ragdoll", "Window/System Drawer/Networking/Create Main Menu Ragdoll"),
        new Entry("Networking", "Update Main Menu Network Requirements", "Window/System Drawer/Networking/Update Main Menu for Network Requirements"),
        new Entry("Networking", "Create Structured Chat Ragdoll", "Window/System Drawer/Networking/Create Structured Chat Ragdoll"),
        new Entry("Networking", "Update Structured Chat for Lexicon", "Window/System Drawer/Networking/Update Structured Chat for Lexicon"),
        new Entry("Networking", "Structured Chat Lexicon", "Window/System Drawer/Networking/Structured Chat Lexicon"),
        new Entry("Networking", "Copy Dedicated Server Launch Args", "Window/System Drawer/Networking/Copy Dedicated Server Launch Args"),
        new Entry("Networking", "Apply Launch Args To Scene Server", "Window/System Drawer/Networking/Apply Launch Args To Scene Server"),
    };
}
