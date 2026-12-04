using UnityEngine;

namespace Locomotion.Open
{
    public static class CoverageTopologyBt
    {
        public static OpenCloseTopologyAsset FromCards(HealthCareCard health, DentalCareCard dental, float narrativeSeconds)
        {
            var asset = ScriptableObject.CreateInstance<OpenCloseTopologyAsset>();
            asset.linearOnly = true;
            asset.rootId = "coverage";
            OpenCloseTopologyNode root = asset.Root;
            root.nodeId = "coverage";
            root.enabledInGameplay = false;
            if (health != null && health.Covers(narrativeSeconds))
            {
                asset.AddChild(root, Node("health_admit"));
                asset.AddChild(root, Node("health_treat"));
            }
            if (dental != null && dental.Covers(narrativeSeconds))
            {
                asset.AddChild(root, Node("dental_exam"));
                asset.AddChild(root, Node("dental_treat"));
            }
            return asset;
        }

        static OpenCloseTopologyNode Node(string id)
        {
            return new OpenCloseTopologyNode { nodeId = id, enabledInGameplay = true };
        }
    }
}
