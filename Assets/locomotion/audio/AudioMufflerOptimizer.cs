using System.Collections.Generic;
using UnityEngine;

namespace Locomotion.Audio
{
    public static class AudioMufflerOptimizer
    {
        public static void Optimize(
            Bounds bounds,
            List<Transform> wantToHear,
            List<Transform> wantToMuffle,
            List<GameObject> absorbers,
            List<GameObject> bouncers,
            int placementBudget)
        {
            if (absorbers == null || bouncers == null)
                return;
            absorbers.Clear();
            bouncers.Clear();
            var solver = AudioPathingSolver.Instance ?? Object.FindFirstObjectByType<AudioPathingSolver>();
            int budget = Mathf.Max(1, placementBudget);
            if (wantToMuffle != null)
            {
                for (int i = 0; i < wantToMuffle.Count && absorbers.Count < budget; i++)
                {
                    Transform target = wantToMuffle[i];
                    if (target == null)
                        continue;
                    if (solver != null && wantToHear != null)
                    {
                        for (int h = 0; h < wantToHear.Count; h++)
                        {
                            if (wantToHear[h] != null)
                                solver.ComputeTransmission(wantToHear[h].position, target.position);
                        }
                    }
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "AudioAbsorber_" + target.name;
                    go.transform.position = Vector3.Lerp(bounds.center, target.position, 0.5f);
                    var mat = go.AddComponent<AcousticMaterial>();
                    mat.transmission = 0.12f;
                    mat.echoContribution = 0.02f;
                    absorbers.Add(go);
                }
            }
            if (wantToHear == null)
                return;
            for (int i = 0; i < wantToHear.Count && bouncers.Count + absorbers.Count < budget * 2; i++)
            {
                Transform target = wantToHear[i];
                if (target == null)
                    continue;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "AudioBouncer_" + target.name;
                go.transform.position = Vector3.Lerp(bounds.center, target.position, 0.35f);
                var mat = go.AddComponent<AcousticMaterial>();
                mat.transmission = 0.7f;
                mat.echoContribution = 0.65f;
                bouncers.Add(go);
            }
        }
    }
}
