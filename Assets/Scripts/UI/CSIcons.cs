using System.Collections.Generic;
using UnityEngine;

namespace AgriSkyline3D.UI
{
    /// <summary>
    /// Loads 256x256 PNG bytes directly into uncompressed RGBA32 textures with mipChain = false,
    /// completely bypassing Unity's default MipMap & DXT compression blur!
    /// </summary>
    public static class CSIcons
    {
        private static readonly Dictionary<string, Texture2D> _cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => _cache.Clear();

        public static Texture2D Get(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName)) return null;
            if (_cache.TryGetValue(resourceName, out var tex) && tex != null) return tex;

            // Load uncompressed raw PNG bytes with trilinear mipmaps + negative mip bias -> crisp & anti-aliased at any icon size!
            TextAsset raw = Resources.Load<TextAsset>("Icons/" + resourceName);
            if (raw != null && raw.bytes != null && raw.bytes.Length > 0)
            {
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true);
                ImageConversion.LoadImage(tex, raw.bytes, markNonReadable: false);
                tex.filterMode = FilterMode.Trilinear;
                tex.anisoLevel = 4;
                tex.mipMapBias = -0.35f;
                tex.wrapMode = TextureWrapMode.Clamp;
                _cache[resourceName] = tex;
                return tex;
            }

            tex = Resources.Load<Texture2D>("Icons/" + resourceName);
            if (tex != null) _cache[resourceName] = tex;
            return tex;
        }
    }
}
