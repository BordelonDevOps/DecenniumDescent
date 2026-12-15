#if UNITY_EDITOR && DECENNIUM_TEST_ONLY
// For a transient, styled UIDocument in Unity 6000.3.28f1 batch tests.
// Mirrors the private UI Toolkit preview pass in ShaderGraph PreviewManager.RenderPreview.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

public static class CampfireOffscreen
{
    static MethodInfo Find(object target, string name, params Type[] args)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                                   BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (var t = target.GetType(); t != null; t = t.BaseType)
        {
            var m = t.GetMethod(name, flags, null, args, null);
            if (m != null) return m;
        }
        throw new MissingMethodException(target.GetType().FullName, name);
    }

    public static void Capture(UIDocument doc, string path, int width, int height, RenderTexture scene=null)
    {
        if ((Application.isPlaying && (!Application.isBatchMode || !scene)) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            throw new InvalidOperationException("Use an isolated Editor with a graphics device. Omit -nographics.");
        if (width <= 0 || height <= 0 || width > SystemInfo.maxTextureSize || height > SystemInfo.maxTextureSize)
            throw new ArgumentOutOfRangeException(nameof(width), "Expected renderable pixel dimensions.");
        if (!doc || !doc.panelSettings || doc.rootVisualElement?.panel == null ||
            EditorUtility.IsPersistent(doc.panelSettings))
            throw new InvalidOperationException("Expected an initialized transient UIDocument with cloned runtime panel settings.");

        var settings = doc.panelSettings;
        var root = doc.rootVisualElement;
        var panel = root.panel;
        var apply = Find(settings, "ApplyPanelSettings");
        var update = Find(panel, "Update");
        var repaint = Find(panel, "Repaint", typeof(Event));
        var render = Find(panel, "Render");

        var oldTexture = settings.targetTexture;
        var oldScale = settings.scale;
        var oldMode = settings.scaleMode;
        var oldActive = RenderTexture.active;
        bool oldAsync = ShaderUtil.allowAsyncCompilation;
        Texture2D readback = null;
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32,
                                                RenderTextureReadWrite.sRGB);
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            settings.targetTexture = target;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = Mathf.Max(1f, height / 900f);
            apply.Invoke(settings, null);
            var paintArgs = new object[] { new Event { type = EventType.Repaint } };
            // Settle responsive class switches, font metrics, scheduled popovers and geometry.
            // Only this document's UI Toolkit panel runs, never gameplay Update or input.
            for (int pass = 0; pass < 4; ++pass)
            {
                RenderTexture.active = target;
                GL.Clear(true, true, new Color(0.006f, 0.010f, 0.013f, 1f));
                if(scene){ Graphics.CopyTexture(scene,0,0,target,0,0); RenderTexture.active = target; }
                root.MarkDirtyRepaint();
                update.Invoke(panel, null);
                repaint.Invoke(panel, paintArgs);
                render.Invoke(panel, null);
            }

            RenderTexture.active = target;
            readback = new Texture2D(width, height, TextureFormat.RGB24, false);
            readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            readback.Apply(false, false);
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, readback.EncodeToPNG());
            Debug.Log($"Campfire offscreen HUD {width}x{height} at {settings.scale:F3}x, layout {root.worldBound}, {path}");
        }
        finally
        {
            RenderTexture.active = oldActive;
            ShaderUtil.allowAsyncCompilation = oldAsync;
            try
            {
                settings.targetTexture = oldTexture;
                settings.scaleMode = oldMode;
                settings.scale = oldScale;
                apply.Invoke(settings, null);
            }
            finally
            {
                if (readback) UnityEngine.Object.DestroyImmediate(readback);
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
#endif
