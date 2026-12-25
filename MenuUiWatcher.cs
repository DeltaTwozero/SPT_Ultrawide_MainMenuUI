using System;
using System.IO;
using System.Text;
using BepInEx;
using Comfort.Common;
using EFT.UI;
using UnityEngine;

namespace UltrawideMainMenuUI
{
    /// <summary>
    /// Persistent component that waits for the main menu UI and (for now) dumps its hierarchy.
    /// IL2CPP: custom MonoBehaviours must be registered via ClassInjector and need the IntPtr constructor.
    /// </summary>
    public class MenuUiWatcher : MonoBehaviour
    {
        // Preloader UI (canvas) > BottomPanel > Content > UpperPart > TaskBar > Tabs
        // "Content" is centered and 1920 wide; the version label, TaskBar and notifier all sit under it
        // and follow its width through layout groups, so widening Content moves everything to the edges.
        private const string ContentPath = "Preloader UI/Preloader UI/BottomPanel/Content";

        private float _nextCheck;
        private float _menuSeenAt = -1f;
        private float _nextFind;
        private RectTransform _content;
        private float _origMinX, _origMaxX, _origSizeX;
        private Canvas _versionCanvas;
        private bool _versionHiddenByUs;

        public MenuUiWatcher(IntPtr ptr) : base(ptr) { }

        private void Update()
        {
            try
            {
                PinBottomBar();
            }
            catch (Exception e)
            {
                Plugin.LogSource.LogError("PinBottomBar failed (disabling): " + e);
                Plugin.Enabled.Value = false;
            }

            try
            {
                ApplyVersionVisibility();
            }
            catch (Exception e)
            {
                Plugin.LogSource.LogError("Version text toggle failed (disabling): " + e);
                Plugin.HideVersionText.Value = false;
            }

            if (Time.unscaledTime < _nextCheck)
            {
                return;
            }
            _nextCheck = Time.unscaledTime + 0.5f;

            var menu = Singleton<MenuUI>.Instantiated ? Singleton<MenuUI>.Instance : null;
            if (menu == null)
            {
                _menuSeenAt = -1f;
                return;
            }

            if (_menuSeenAt < 0f)
            {
                _menuSeenAt = Time.unscaledTime;
            }

            // Give the menu a few seconds to finish building before dumping.
            if (Plugin.DumpHierarchy.Value && Time.unscaledTime - _menuSeenAt > 5f)
            {
                Plugin.DumpHierarchy.Value = false;
                try
                {
                    Dump(menu.gameObject);
                }
                catch (Exception e)
                {
                    Plugin.LogSource.LogError("Dump failed: " + e);
                }
            }
        }

        /// <summary>
        /// The version text is "AlphaLabel" under UpperPart. It is hidden by disabling its Canvas rather than
        /// deactivating the object, so it keeps its slot in the layout group and nothing else shifts.
        /// </summary>
        private void ApplyVersionVisibility()
        {
            if (_content == null)
            {
                return;
            }

            if (_versionCanvas == null)
            {
                var label = _content.Find("UpperPart/AlphaLabel");
                if (label == null)
                {
                    return;
                }
                _versionCanvas = label.GetComponent<Canvas>();
                if (_versionCanvas == null)
                {
                    return;
                }
            }

            if (Plugin.HideVersionText.Value)
            {
                if (_versionCanvas.enabled)
                {
                    _versionCanvas.enabled = false;
                    _versionHiddenByUs = true;
                }
            }
            else if (_versionHiddenByUs)
            {
                _versionCanvas.enabled = true;
                _versionHiddenByUs = false;
            }
        }

        private void PinBottomBar()
        {
            if (_content == null)
            {
                if (Time.unscaledTime < _nextFind)
                {
                    return;
                }
                _nextFind = Time.unscaledTime + 1f;

                var go = GameObject.Find(ContentPath);
                if (go == null)
                {
                    return;
                }

                _content = go.GetComponent<RectTransform>();
                if (_content == null)
                {
                    return;
                }

                _origMinX = _content.anchorMin.x;
                _origMaxX = _content.anchorMax.x;
                _origSizeX = _content.sizeDelta.x;
                Plugin.LogSource.LogDebug($"Bottom bar found. Original anchors x={_origMinX}..{_origMaxX}, width={_origSizeX}");
            }

            float minX, maxX, sizeX;
            if (Plugin.Enabled.Value)
            {
                // Stretch to full canvas width; negative sizeDelta shrinks it equally on both sides.
                minX = 0f;
                maxX = 1f;
                sizeX = -2f * Plugin.EdgePadding.Value;
            }
            else
            {
                minX = _origMinX;
                maxX = _origMaxX;
                sizeX = _origSizeX;
            }

            var aMin = _content.anchorMin;
            var aMax = _content.anchorMax;
            var size = _content.sizeDelta;
            if (Mathf.Approximately(aMin.x, minX) && Mathf.Approximately(aMax.x, maxX) && Mathf.Approximately(size.x, sizeX))
            {
                return;
            }

            aMin.x = minX;
            aMax.x = maxX;
            size.x = sizeX;
            _content.anchorMin = aMin;
            _content.anchorMax = aMax;
            _content.sizeDelta = size;

            var pos = _content.anchoredPosition;
            pos.x = 0f;
            _content.anchoredPosition = pos;
        }

        private static void Dump(GameObject root)
        {
            // Pass 1: every root object except the (huge, already captured) "Menu UI".
            // The bottom bar and version label are not under "Menu UI".
            var sb = new StringBuilder();
            sb.AppendLine("Screen: " + Screen.width + "x" + Screen.height);

            var all = Resources.FindObjectsOfTypeAll<Transform>();
            sb.AppendLine("== Root objects ==");
            foreach (var t in all)
            {
                if (t == null || t.parent != null) continue;
                sb.AppendLine((t.gameObject.activeInHierarchy ? "[active] " : "[inactive] ") + t.name);
            }

            sb.AppendLine();
            sb.AppendLine("== Hierarchies (depth <= 8, excluding 'Menu UI') ==");
            // Only the roots that can hold the bottom bar / version label, each with its own budget
            // (the first dump ran out of budget on POOLS and Application (Main Client)).
            foreach (var t in all)
            {
                if (t == null || t.parent != null) continue;
                if (t.name != "Canvas" && t.name != "Environment UI" && t.name != "Preloader UI" && t.name != "Common UI") continue;
                if (!t.gameObject.activeInHierarchy) continue;
                int budget = 8000;
                sb.AppendLine("---- ROOT: " + t.name);
                Walk(t, 0, sb, 10, ref budget);
            }

            var path = Path.Combine(BepInEx.Paths.BepInExRootPath, "UltrawideMainMenuUI_dump_roots.txt");
            File.WriteAllText(path, sb.ToString());
            Plugin.LogSource.LogInfo("Root UI hierarchies written to " + path);
        }

        private static void Walk(Transform t, int depth, StringBuilder sb, int maxDepth, ref int budget)
        {
            if (depth > maxDepth || budget-- <= 0)
            {
                return;
            }

            var line = new StringBuilder();
            line.Append(' ', depth * 2);
            line.Append(t.name);
            line.Append(t.gameObject.activeSelf ? "" : " [inactive]");

            var rect = t.TryCast<RectTransform>();
            if (rect != null)
            {
                line.Append("  aMin=").Append(rect.anchorMin);
                line.Append(" aMax=").Append(rect.anchorMax);
                line.Append(" pivot=").Append(rect.pivot);
                line.Append(" pos=").Append(rect.anchoredPosition);
                line.Append(" size=").Append(rect.sizeDelta);
            }

            var comps = t.GetComponents<Component>();
            line.Append("  {");
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) continue;
                var typeName = comps[i].GetIl2CppType().Name;
                if (typeName == "RectTransform" || typeName == "CanvasRenderer") continue;
                line.Append(typeName).Append(i < comps.Length - 1 ? "," : "");
            }
            line.Append('}');

            sb.AppendLine(line.ToString());

            for (int i = 0; i < t.childCount; i++)
            {
                Walk(t.GetChild(i), depth + 1, sb, maxDepth, ref budget);
            }
        }
    }
}
