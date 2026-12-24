using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Object;

namespace Emberkeep
{
    // Multi-window, foldables and browsers can ignore a requested rotation.
    // Block input and suspend the encounter until a landscape area is available.
    internal sealed class LandscapeGate
    {
        readonly RectTransform cover;
        internal LandscapeGate(Hud hud)
        {
            var curtain=new GameObject("Landscape required",typeof(RectTransform),typeof(RawImage));
            curtain.layer=hud.gameObject.layer;
            cover=(RectTransform)curtain.transform;
            cover.SetParent(hud.panels[0].transform.parent,false);
            cover.anchorMin=Vector2.zero;
            cover.anchorMax=Vector2.one;
            cover.offsetMin=cover.offsetMax=Vector2.zero;
            curtain.GetComponent<RawImage>().color=Inlay.C(Inlay.Ink);
            var guide=hud.panels[(int)ScreenPanel.Guide].transform.Find("Dialog");
            var label=Instantiate(guide.Find("Heading").GetComponent<TMP_Text>(),cover,false);
            label.text="PLAY IN LANDSCAPE";
            label.color=Inlay.C(Inlay.Gold);
            GildedPanel.Type(label,0,28,340,60,34);
            var help=Instantiate(guide.Find("Diamond rule").GetComponent<TMP_Text>(),cover,false);
            help.text=Application.isMobilePlatform?"Turn your device sideways.":"Rotate your device or widen the window.";
            help.color=Inlay.C(Inlay.White);
            GildedPanel.Type(help,0,-33,325,80,23,true);
            curtain.SetActive(false);
        }

        internal bool Blocked(float width)
        {
            bool blocked=width<900;
            if(cover.gameObject.activeSelf!=blocked) cover.gameObject.SetActive(blocked);
            if(blocked) cover.SetAsLastSibling();
            return blocked;
        }
    }
}
