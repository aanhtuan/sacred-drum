using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SacredDrum.EditorTools
{
    [InitializeOnLoad]
    internal static class AnMocSceneView
    {
        private const string Village = "Assets/_SacredDrum/03_Levels/Level03_DinhLang/Scenes/Level3_DinhLang.unity";
        private const string Menu = "Tools/Sacred Drum/Frame Level 3";
        private const string Framed = "SacredDrum.AnMocSceneView.Framed";

        static AnMocSceneView()
        {
            if (Application.isBatchMode) return;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            if (!SessionState.GetBool(Framed, false))
                EditorApplication.delayCall += FrameVillage;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && !SessionState.GetBool(Framed, false))
                EditorApplication.delayCall += FrameVillage;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == Village && mode == OpenSceneMode.Single)
                EditorApplication.delayCall += FrameVillage;
        }

        [MenuItem(Menu, true)]
        private static bool CanFrame() =>
            !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetActiveScene().path == Village &&
            PrefabStageUtility.GetCurrentPrefabStage() == null;

        [MenuItem(Menu)]
        private static void FrameVillage()
        {
            if (!CanFrame()) return;
            var view = SceneView.lastActiveSceneView;
            var art = GameObject.Find("/Level3_DinhLang/Courtyard artwork");
            if (!view || !art || !art.TryGetComponent<SpriteRenderer>(out var sprite) || !sprite.sprite) return;

            var visibility = SceneVisibilityManager.instance;
            if (visibility.IsHidden(art)) visibility.Show(art, false);
            view.in2DMode = true;
            view.Frame(sprite.bounds, true);
            view.Repaint();
            SessionState.SetBool(Framed, true);
        }
    }
}
