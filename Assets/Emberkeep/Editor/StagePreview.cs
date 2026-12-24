using UnityEditor;
using UnityEngine;

namespace Emberkeep.Editor
{
    // Preview changes are ordinary active-state overrides. They support Undo
    // and never recreate a prefab or rewrite its artwork or RectTransforms.
    public static class StagePreview
    {
        const string Menu = "Emberkeep/Preview/";
        static EmberGame Current()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return null;
            var camera = Camera.main;
            if (camera && camera.TryGetComponent<EmberGame>(out var game)) return game;
            Debug.LogWarning("Open the Emberkeep scene to preview its artwork.");
            return null;
        }

        [MenuItem("Emberkeep/Frame Scene", false, 1)]
        public static void Frame()
        {
            var game = Current();
            if (!game) return;
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            var lens = game.scene.lens;
            view.Focus();
            view.in2DMode = false;
            view.showGrid = false;
            var settings = view.cameraSettings;
            float fit = Mathf.Max(1, lens.aspect / Mathf.Max(.1f, view.camera.aspect));
            float halfAngle = Mathf.Atan(Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * .5f) * fit);
            settings.fieldOfView = halfAngle * Mathf.Rad2Deg * 2;
            view.cameraSettings = settings;
            const float distance = 10;
            view.LookAt(lens.transform.position + lens.transform.forward * distance,
                        lens.transform.rotation, distance * Mathf.Sin(halfAngle), false, true);
            view.Repaint();
        }

        static void Set(GameObject item, bool visible)
        {
            if (item.activeSelf == visible) return;
            Undo.RecordObject(item, "Switch Emberkeep preview");
            item.SetActive(visible);
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }

        static void Show(ScreenPanel? panel, int stage = -1)
        {
            var game = Current();
            if (!game) return;
            var pages = game.hud.panels;
            for (int i=0; i<pages.Length; i++)
                Set(pages[i], panel == (ScreenPanel)i);
            if (stage >= 0)
            {
                for (int i=0; i<game.scene.drakes.Length; i++)
                {
                    Set(game.scene.drakes[i].gameObject, i == stage);
                    Set(game.scene.skies[i], i == stage);
                }
            }
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
        }

        [MenuItem(Menu+"Title", false, 1)] public static void Title() => Show(ScreenPanel.Title, 0);
        [MenuItem(Menu+"How to Play", false, 2)] public static void Guide() => Show(ScreenPanel.Guide);
        [MenuItem(Menu+"Battle HUD", false, 3)] public static void Battle() => Show(ScreenPanel.Battle);
        [MenuItem(Menu+"Pause", false, 4)] public static void Pause() => Show(ScreenPanel.Pause);
        [MenuItem(Menu+"First Upgrade", false, 5)] public static void Forge() => Show(ScreenPanel.Forge);
        [MenuItem(Menu+"Second Upgrade", false, 6)] public static void Arsenal() => Show(ScreenPanel.Arsenal);
        [MenuItem(Menu+"Victory", false, 7)] public static void Victory() => Show(ScreenPanel.Victory);
        [MenuItem(Menu+"Defeat", false, 8)] public static void Defeat() => Show(ScreenPanel.Defeat);
        [MenuItem(Menu+"Cinder and Valley", false, 20)] public static void Valley() => Show(null, 0);
        [MenuItem(Menu+"Glacia and Frost", false, 21)] public static void Frost() => Show(null, 1);
        [MenuItem(Menu+"Vesper and Dusk", false, 22)] public static void Dusk() => Show(null, 2);
    }
}
