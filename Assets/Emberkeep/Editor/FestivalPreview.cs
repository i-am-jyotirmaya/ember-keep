using UnityEditor;
using UnityEngine;

namespace Emberkeep.Editor
{
    public static class FestivalPreview
    {
        const string Menu="Emberkeep/Seasons/";

        [MenuItem(Menu+"Edit calendar",false,1)]
        static void Calendar() => Selection.activeObject=Resources.Load<FestivalCalendar>("Emberkeep/FestivalCalendar");

        [MenuItem(Menu+"Follow calendar",false,20)]
        static void Follow() => Preview(Occasion.Automatic);
        [MenuItem(Menu+"No event",false,21)]
        static void Clear() => Preview(Occasion.Off);
        [MenuItem(Menu+"Christmas",false,22)]
        static void Snow() => Preview(Occasion.Christmas);
        [MenuItem(Menu+"Spring",false,23)]
        static void Bloom() => Preview(Occasion.Spring);

        [MenuItem(Menu+"Halloween",false,24)]
        static void Halloween() => Preview(Occasion.Halloween);

        [MenuItem(Menu+"Follow calendar",true)]
        [MenuItem(Menu+"No event",true)]
        [MenuItem(Menu+"Christmas",true)]
        [MenuItem(Menu+"Spring",true)]
        [MenuItem(Menu+"Halloween",true)]
        static bool CanPreview() => EditorApplication.isPlaying && Object.FindAnyObjectByType<Lookout>();

        static void Preview(Occasion theme)
        {
            var scene=Object.FindAnyObjectByType<Lookout>();
            if(scene) scene.PreviewFestival(theme);
        }
    }
}
