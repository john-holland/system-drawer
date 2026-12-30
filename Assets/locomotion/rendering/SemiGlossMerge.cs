using UnityEngine;

/// <summary>CPU stand-in for the semi-gloss depth-trace Gaussian merge, used by tests and prebake.</summary>
public static class SemiGlossMerge
{
    public static float Merge(float depthA, float opacityA, float depthB, float opacityB, float slipLimit, float translucencyLimit)
    {
        float nearer = depthA <= depthB ? opacityA : opacityB;
        float farther = depthA <= depthB ? opacityB : opacityA;
        float delta = Mathf.Abs(depthA - depthB);
        float translucency = Mathf.Abs(opacityA - opacityB);
        if (delta > slipLimit || translucency > translucencyLimit)
            return nearer;
        float w = Gaussian(delta, Mathf.Max(0.0001f, slipLimit * 0.5f));
        return Mathf.Lerp(nearer, (opacityA + opacityB) * 0.5f, w) + farther * (1f - nearer) * 0.15f;
    }

    public static float ScatterRadius(float manifoldDensity, float opacity)
    {
        return Mathf.Max(0.001f, opacity * 0.08f * Mathf.Max(0.1f, manifoldDensity));
    }

    static float Gaussian(float x, float sigma)
    {
        float s = Mathf.Max(0.0001f, sigma);
        return Mathf.Exp(-(x * x) / (2f * s * s));
    }
}

/// <summary>Radial texture cache along estimated camera paths.</summary>
public sealed class SemiGlossRadialCameraCache
{
    readonly int _azimuthBins;
    readonly int _pathBins;
    readonly Color[] _pixels;
    public Texture2D Texture { get; }

    public SemiGlossRadialCameraCache(int azimuthBins = 32, int pathBins = 16)
    {
        _azimuthBins = Mathf.Max(8, azimuthBins);
        _pathBins = Mathf.Max(4, pathBins);
        _pixels = new Color[_azimuthBins * _pathBins];
        Texture = new Texture2D(_azimuthBins, _pathBins, TextureFormat.RGBA32, false, true)
        {
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "SemiGlossRadialCameraCache"
        };
    }

    public void SamplePath(Vector3 cameraPos, Vector3 lookDir, System.Func<Vector3, Color> sample)
    {
        Vector3 dir = lookDir.sqrMagnitude > 1e-6f ? lookDir.normalized : Vector3.forward;
        for (int p = 0; p < _pathBins; p++)
        {
            float t = p / (float)(_pathBins - 1);
            for (int a = 0; a < _azimuthBins; a++)
            {
                float yaw = (a / (float)_azimuthBins) * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * t;
                Color c = sample != null ? sample(cameraPos + dir * t + offset) : Color.black;
                _pixels[p * _azimuthBins + a] = c;
            }
        }
        Texture.SetPixels(_pixels);
        Texture.Apply(false, false);
    }

    public Color Get(int azimuth, int path)
    {
        azimuth = ((azimuth % _azimuthBins) + _azimuthBins) % _azimuthBins;
        path = Mathf.Clamp(path, 0, _pathBins - 1);
        return _pixels[path * _azimuthBins + azimuth];
    }
}

[DisallowMultipleComponent]
[AddComponentMenu("Locomotion/Rendering/Semi Gloss Slip Surface")]
public sealed class SemiGlossSlipSurface : MonoBehaviour
{
    public Renderer target;
    public float slip = 0.01f;
    public float smoothness = 0.82f;
    public float opacity = 0.65f;
    public Texture[] prebakedLayers;
    public SemiGlossRadialCameraCache cache;

    void Awake()
    {
        if (target == null)
            target = GetComponent<Renderer>();
        cache = new SemiGlossRadialCameraCache();
        ApplyPrebake();
    }

    public void ApplyPrebake()
    {
        if (target == null || target.sharedMaterial == null)
            return;
        target.sharedMaterial.SetFloat("_Slip", slip);
        target.sharedMaterial.SetFloat("_Glossiness", smoothness);
        target.sharedMaterial.SetFloat("_Opacity", opacity);
        if (prebakedLayers != null && prebakedLayers.Length > 0 && prebakedLayers[0] != null)
            target.sharedMaterial.SetTexture("_MainTex", prebakedLayers[0]);
        if (prebakedLayers != null && prebakedLayers.Length > 1 && prebakedLayers[1] != null)
            target.sharedMaterial.SetTexture("_LayerB", prebakedLayers[1]);
    }
}
