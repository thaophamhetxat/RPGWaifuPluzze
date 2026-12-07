using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Resolves a hero's portrait sprite from CostumeConfig.portrait or, when absent,
    /// captures a 1-frame offscreen 3D bust snapshot of the hero's existing 3D model
    /// via HeroFactory.Create so no new portrait PNGs need to be invented.
    /// </summary>
    public static class HeroPortraitSnapshotUtility
    {
        private const int SnapshotSize = 256;
        private static readonly Color SnapshotBgColor = new Color32(34, 29, 51, 255);

        public static Sprite ResolvePortrait(
            HeroPresentationEntry entry,
            int costumeIndex,
            List<Texture2D> runtimeTextures,
            List<Sprite> runtimeSprites)
        {
            if (entry == null) return null;

            if (entry.costumes != null && costumeIndex >= 0 && costumeIndex < entry.costumes.Length)
            {
                CostumeConfig costume = entry.costumes[costumeIndex];
                if (costume != null && costume.portrait != null)
                {
                    return costume.portrait;
                }
            }

            Sprite snapshot = TryCaptureBustSnapshot(entry, costumeIndex, runtimeTextures, runtimeSprites);
            return snapshot != null ? snapshot : entry.fallbackPortrait;
        }

        private static Sprite TryCaptureBustSnapshot(
            HeroPresentationEntry entry,
            int costumeIndex,
            List<Texture2D> runtimeTextures,
            List<Sprite> runtimeSprites)
        {
            if (!Application.isPlaying || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return null;
            }

            if (entry.heroConfig == null || entry.costumes == null || entry.costumes.Length == 0)
            {
                return null;
            }

            if (GameRoot.Instance == null || GameRoot.Instance.HeroFactory == null)
            {
                return null;
            }

            GameObject tempRoot = null;
            GameObject tempCamGo = null;
            GameObject tempLightGo = null;
            RenderTexture rt = null;
            RenderTexture prevActive = RenderTexture.active;

            try
            {
                tempRoot = new GameObject("TempPortraitStageRoot");
                tempRoot.transform.position = new Vector3(120f, 0f, 0f);
                tempRoot.transform.rotation = Quaternion.identity;

                GameObject model = GameRoot.Instance.HeroFactory.Create(
                    entry.heroConfig.heroId,
                    Mathf.Clamp(costumeIndex, 0, entry.costumes.Length - 1),
                    tempRoot.transform,
                    null,
                    entry.animatorController,
                    entry.facialPrefab,
                    entry.costumes);

                if (model == null)
                {
                    return null;
                }

                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(false);
                if (renderers.Length == 0)
                {
                    return null;
                }

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    if (renderers[i].enabled)
                    {
                        bounds.Encapsulate(renderers[i].bounds);
                    }
                }

                if (bounds.size.sqrMagnitude <= 0.0001f)
                {
                    return null;
                }

                Vector3 lookTarget = new Vector3(
                    bounds.center.x,
                    bounds.min.y + bounds.size.y * 0.72f,
                    bounds.center.z);
                float distance = Mathf.Max(0.85f, bounds.size.y * 0.62f);

                tempCamGo = new GameObject("TempPortraitCam");
                tempCamGo.transform.position = lookTarget + new Vector3(0f, bounds.size.y * 0.06f, distance);
                tempCamGo.transform.LookAt(lookTarget);

                Camera cam = tempCamGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = SnapshotBgColor;
                cam.fieldOfView = 32f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 20f;
                cam.enabled = false;

                tempLightGo = new GameObject("TempPortraitLight");
                tempLightGo.transform.rotation = Quaternion.Euler(22f, 165f, 0f);
                Light light = tempLightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.color = Color.white;

                rt = new RenderTexture(SnapshotSize, SnapshotSize, 24, RenderTextureFormat.ARGB32);
                rt.Create();
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(SnapshotSize, SnapshotSize, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.DontSave;
                tex.ReadPixels(new Rect(0f, 0f, SnapshotSize, SnapshotSize), 0, 0);
                tex.Apply(false, false);

                Sprite sprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, SnapshotSize, SnapshotSize),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sprite.hideFlags = HideFlags.DontSave;

                runtimeTextures?.Add(tex);
                runtimeSprites?.Add(sprite);
                return sprite;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[HeroPortraitSnapshotUtility] Could not capture portrait for '{entry.heroConfig?.heroId}': {ex.Message}");
                return null;
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (rt != null)
                {
                    rt.Release();
                    Object.DestroyImmediate(rt);
                }
                if (tempCamGo != null) Object.DestroyImmediate(tempCamGo);
                if (tempLightGo != null) Object.DestroyImmediate(tempLightGo);
                if (tempRoot != null) Object.DestroyImmediate(tempRoot);
            }
        }
    }
}
