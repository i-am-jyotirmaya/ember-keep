using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Emberkeep.GildedPanel;
using static Emberkeep.Inlay;

namespace Emberkeep
{
    internal sealed class SettingsPanel
    {
        readonly GildedPanel ui;
        readonly DisplayOptions display;
        readonly Action close;
        readonly Button[] options=new Button[4];
        readonly Button haptics;
        readonly TMP_Text detail,warning;
        Detail selection;
        bool vibrate;

        internal SettingsPanel(Hud hud,DisplayOptions display,Action close)
        {
            this.display=display;
            this.close=close;
            ui=new GildedPanel(hud,"Settings");
            TMP_Text Line(string label,int y,int px,int color,bool bold=false)
            {
                var t=ui.Text(label,color,bold);
                t.text=label;
                Type(t,0,y,930,px+23,px);
                return t;
            }
            Line("SETTINGS",309,55,Gold,true);
            Line("GRAPHICS QUALITY",222,32,Aqua,true);
            for(int i=0;i<options.Length;i++)
            {
                var value=(Detail)i;
                options[i]=ui.Link(value.ToString().ToUpperInvariant(),()=>Select(value));
                Fit(options[i],(i-1.5f)*230,140,219,91,31);
            }
            detail=Line("Quality description",50,28,White);
            warning=Line("Power warning",-26,27,0xffc78b);
            Type(warning,0,-28,907,92,28,true);
            warning.text="Higher quality may slow your device, drain the battery faster and cause it to heat up.";
            Box(ui.Art("Divider",null,0x475981),0,-102,884,2);
            var damage=Line("DAMAGE HAPTICS",-174,31,White,true);
            Type(damage,-201,-174,460,60,31);
            haptics=ui.Link("Haptics",Toggle);
            Fit(haptics,258,-174,330,83,30);
            Fit(ui.Link("BACK",close),-218,-297,408,90,34);
            Fit(ui.Link("APPLY",Save,true),218,-297,408,90,34);
        }

        internal void Open()
        {
            vibrate=display.Haptics;
            Select(display.Selected);
            ui.root.SetActive(true);
            ui.root.transform.SetAsLastSibling();
        }

        void Select(Detail value)
        {
            selection=value;
            for(int i=0;i<options.Length;i++)
            {
                bool on=i==(int)value;
                options[i].targetGraphic.color=C(on?0x75ffff:White);
                options[i].GetComponentInChildren<TMP_Text>(true).color=C(on?Gold:White);
            }
            var active=value==Detail.Auto?display.Recommended:value;
            string summary=active switch {
                Detail.Low=>"Reduced resolution and effects for longer play",
                Detail.Balanced=>"Soft lighting and smoother edges at reduced resolution",
                _=>"Full resolution, detailed surfaces and reflections"
            };
            detail.text=(value==Detail.Auto?$"Auto chose {active}   •   ":$"{active}   •   ")+summary;
            warning.color=C(active==Detail.High?0xffaa82:0xffd096);
            Caption(haptics,vibrate?"ON":"OFF");
        }

        void Toggle() { vibrate=!vibrate; Select(selection); }
        void Save() { display.Apply(selection,vibrate); close(); }
        internal void Layout(float width) => ui.Resize(width);
        internal void Close() => ui.root.SetActive(false);

        internal void Navigate(Keyboard keys,Gamepad pad,bool back)
        {
            if(back) { close(); return; }
            if(keys?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true)
                Select((Detail)(((int)selection+3)%4));
            if(keys?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true)
                Select((Detail)(((int)selection+1)%4));
            if(keys?.hKey.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true) Toggle();
            if(keys?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true) Save();
        }
    }
}
