using NOAH90.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace NOAH90.Game
{
    // E4 (Seb, 2026-12-07, 0.12.0): the AH-90's icon in the hangar's aircraft
    // list and on the map (both UnitDefinition.mapIcon) is the UH-90's with
    // two stubs for the fuselage pylons (IconStubs). The UH-90's texture is not
    // readable, so it is copied through the GPU and painted on each machine;
    // the mod ships no game art. A dedicated server has no graphics and keeps
    // the UH-90's icon.
    internal static class IconPainter
    {
        internal static void Paint(AircraftDefinition def)
        {
            Sprite source = def.mapIcon;
            if (source == null || source.texture == null)
            {
                Plugin.Log.LogWarning("AH-90 icon: the UH-90 has no map icon, unchanged");
                return;
            }
            if (Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Plugin.Log.LogInfo("AH-90 icon: no graphics (server), the UH-90's icon stays");
                return;
            }
            Rect area = source.textureRect;
            int width = (int)area.width, height = (int)area.height;
            if (width != IconStubs.IconSize || height != IconStubs.IconSize)
            {
                Plugin.Log.LogWarning($"AH-90 icon: the UH-90's icon is {width} x {height}, 0.34.6 had {IconStubs.IconSize} (game update?), unchanged");
                return;
            }

            Texture2D copy = Copy(source.texture, area);
            Color body = copy.GetPixel(IconStubs.SampleX, IconStubs.TextureRow(IconStubs.SampleY, height));
            body.a = 1f;
            for (int y = IconStubs.Y0; y < IconStubs.Y1; y++)
            {
                for (int x = IconStubs.X0; x < IconStubs.X1; x++)
                {
                    float cover = IconStubs.Coverage(x, y);
                    if (cover <= 0f) continue;
                    int row = IconStubs.TextureRow(y, height);
                    Color was = copy.GetPixel(x, row);
                    copy.SetPixel(x, row, new Color(IconStubs.Blend(was.r, body.r, cover), IconStubs.Blend(was.g, body.g, cover),
                        IconStubs.Blend(was.b, body.b, cover), Mathf.Max(was.a, cover)));
                }
            }
            copy.Apply(false, false);
            // With DebugDump on, the painted icon goes next to the log to be looked at.
            if (Plugin.DebugDump.Value)
            {
                string file = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "NO-AH90-icon.png");
                System.IO.File.WriteAllBytes(file, copy.EncodeToPNG());
                Plugin.Log.LogInfo("AH-90 icon: written to " + file);
            }
            copy.Apply(false, true);

            Vector2 pivot = new Vector2(source.pivot.x / source.rect.width, source.pivot.y / source.rect.height);
            Sprite painted = Sprite.Create(copy, new Rect(0, 0, width, height), pivot, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            painted.name = "mapIcon_" + Ah90Spec.JsonKey;
            // Made at runtime and referenced only through the definition:
            // keep them through Resources.UnloadUnusedAssets.
            painted.hideFlags = HideFlags.DontUnloadUnusedAsset;
            def.mapIcon = painted;
            Plugin.Log.LogInfo($"AH-90 icon: {source.name} with two pylon stubs (shape C1v4) in {body} -> {painted.name}");
        }

        // A readable copy of part of a texture: drawn into a temporary render
        // target and read back. The render target follows the project's colour
        // space and the copy is sRGB like the source, so the colours stay.
        private static Texture2D Copy(Texture2D texture, Rect area)
        {
            RenderTexture target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                var copy = new Texture2D((int)area.width, (int)area.height, TextureFormat.RGBA32, false, false)
                {
                    name = "mapIcon_" + Ah90Spec.JsonKey,
                    filterMode = texture.filterMode,
                    wrapMode = TextureWrapMode.Clamp,
                };
                copy.ReadPixels(area, 0, 0, false);
                copy.Apply(false, false);
                copy.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return copy;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
