using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Object;

namespace Emberkeep
{
    // Each device keeps its own layout. Plugging in a controller never
    // disables the mouse, keyboard or touch buttons.
    internal sealed class ControlMenu
    {
        const string Preference="emberkeep.controls";
        const int KeyboardRow=0, TouchRow=1, StickRow=2;
        static readonly Choice[,] Layouts={
            {Choice.KeysAD,Choice.KeysJL},
            {Choice.PadsLeft,Choice.PadsRight},
            {Choice.StandardSticks,Choice.SwapSticks}
        };
        readonly GameObject panel;
        readonly RectTransform dialog, frame;
        readonly List<(RectTransform mark,float y)> trim=new();
        readonly Button done, defaults;
        readonly TMP_Text[] titles=new TMP_Text[3], hints=new TMP_Text[3];
        readonly Button[,] options=new Button[3,2];
        readonly TMP_Text keyboardHint, moveHint, henHint, guardHint, note, titleLink, pauseLink;
        readonly Texture selected, idle;
        int settings, row;
        bool gamepad, touch, padConnected;
        bool? portrait;

        bool Alternate(int index) => (settings & (1<<index))!=0;
        internal bool KeysJL => Alternate(KeyboardRow);
        internal bool PadsRight => Alternate(TouchRow);
        internal bool SwapSticks => Alternate(StickRow);
        string Pickup => KeysJL?"K":"F";
        internal string PickupKey => gamepad?"Y":Pickup;
        internal string GuardKey => gamepad?"LB":"SHIFT";
        internal string ReviveKey => gamepad?"Y":"R";

        internal ControlMenu(Hud hud,Action<Choice> act)
        {
#if !EMBERKEEP_CHECK
            settings=PlayerPrefs.GetInt(Preference);
#endif
            var guide=hud.panels[(int)ScreenPanel.Guide];
            var pause=hud.panels[(int)ScreenPanel.Pause];
            var navy=pause.transform.Find("Dialog/HOW TO PLAY Button").GetComponent<Button>();
            keyboardHint=hud.keyboardHint.GetComponent<TMP_Text>();
            hud.touchHint.GetComponent<TMP_Text>().text="STOP TO FIRE"+Inlay.Divider+"NET TO PICK UP";
            moveHint=hud.mouseTips.transform.Find("MOVE & FIRE Hint").GetComponent<TMP_Text>();
            guardHint=hud.mouseTips.transform.Find("REFLECT OR DODGE Hint").GetComponent<TMP_Text>();
            henHint=guide.transform.Find("Dialog/3 EGGS PER HEN Hint").GetComponent<TMP_Text>();

            // Reuse the authored guide frame, type and ornaments before
            // Hud.Bind installs the original button callbacks.
            panel=Instantiate(guide,guide.transform.parent,false);
            panel.name="Controls";
            panel.SetActive(false);
            dialog=(RectTransform)panel.transform.Find("Dialog");
            frame=(RectTransform)dialog.Find("Frame");
            foreach(RectTransform child in dialog)
            {
                bool top=child.name is "Star Left" or "Star Right" or "Gold" or "Setting" or "Turquoise" or "Heading";
                if(top) trim.Add((child,child.anchoredPosition.y));
                child.gameObject.SetActive(top || child==frame || child.name is "Diamond rule" or "GOT IT Button");
            }
            var title=dialog.Find("Heading").GetComponent<TMP_Text>();
            title.text="CONTROLS";
            note=dialog.Find("Diamond rule").GetComponent<TMP_Text>();
            note.fontSize=22;
            done=dialog.Find("GOT IT Button").GetComponent<Button>();
            idle=((RawImage)navy.targetGraphic).texture;
            selected=((RawImage)done.targetGraphic).texture;

            Button Bind(Button button,string text,Choice choice)
            {
                button.GetComponentInChildren<TMP_Text>(true).text=text;
                button.name=text.Replace(" / "," ")+" Button";
                button.onClick=new Button.ButtonClickedEvent();
                button.onClick.AddListener(()=>act(choice));
                return button;
            }

            void AddRow(int i,string device,string left,string right)
            {
                var caption=titles[i]=Instantiate(title,dialog,false);
                caption.name=caption.text=device;
                options[i,0]=Bind(Instantiate(navy,dialog,false),left,Layouts[i,0]);
                options[i,1]=Bind(Instantiate(navy,dialog,false),right,Layouts[i,1]);
                var hint=hints[i]=Instantiate(note,dialog,false);
                hint.name=device+" Hint";
                hint.fontSize=24;
                hint.color=Inlay.C(0xc6e4ff);
                hint.rectTransform.sizeDelta=new Vector2(624,42);
            }
            AddRow(KeyboardRow,"KEYBOARD","A / D","J / L");
            AddRow(TouchRow,"TOUCH","PADS LEFT","PADS RIGHT");
            AddRow(StickRow,"GAMEPAD","STANDARD","SWAPPED");
            Bind(done,"DONE",Choice.Close);
            defaults=Bind(Instantiate(navy,dialog,false),"DEFAULTS",Choice.ResetControls);

            TMP_Text SplitRow(Button help,float w,float font)
            {
                var rect=(RectTransform)help.transform;
                float x=w/2+8, y=rect.anchoredPosition.y, h=rect.sizeDelta.y;
                var link=Bind(Instantiate(navy,help.transform.parent,false),"CONTROLS",Choice.Controls);
                Place(link,x,y,w,h,font);
                Place(help,-x,y,w,h,font);
                return link.GetComponentInChildren<TMP_Text>(true);
            }
            var startHelp=hud.startGroup.Find("HOW TO PLAY Button").GetComponent<Button>();
            titleLink=SplitRow(startHelp,250,27);
            ((RectTransform)startHelp.transform.Find("Icon")).anchoredPosition=new Vector2(-92,2);
            pauseLink=SplitRow(navy,288,31);
            Refresh();
        }

        internal static void Place(Button button,float x,float y,float w,float h,float size)
        {
            var rect=(RectTransform)button.transform;
            rect.anchoredPosition=new Vector2(x,y);
            rect.sizeDelta=new Vector2(w,h);
            var label=button.GetComponentInChildren<TMP_Text>(true);
            label.fontSize=size;
            label.rectTransform.sizeDelta=new Vector2(w,h*.8f);
        }

        internal void Resize(float width,float height)
        {
            // Use spare height on phones for wider, thumb-sized buttons.
            bool tall=height>1.25f*width;
            dialog.localScale=Vector3.one*Mathf.Min(1,Mathf.Min(width/830,height/(tall?1160:790)));
            if(portrait==tall) return;
            portrait=tall;
            dialog.sizeDelta=frame.sizeDelta=new Vector2(769,tall?1088:718);
            foreach(var (mark,y) in trim)
                mark.anchoredPosition=new Vector2(mark.anchoredPosition.x,y+(tall?185:0));
            for(int i=0;i<titles.Length;i++)
            {
                float y=tall?262-230*i:182-139*i;
                var caption=titles[i];
                caption.fontSize=tall?36:32;
                caption.alignment=hints[i].alignment=tall?TextAlignmentOptions.Center:TextAlignmentOptions.Left;
                caption.rectTransform.anchoredPosition=tall?new Vector2(0,y+91):new Vector2(-207,y);
                caption.rectTransform.sizeDelta=new Vector2(tall?624:210,56);
                hints[i].rectTransform.anchoredPosition=new Vector2(0,y-(tall?81:57));
                for(int side=0;side<2;side++)
                    if(tall) Place(options[i,side],side==0?-161:161,y,294,100,33);
                    else Place(options[i,side],8+211*side,y,198,70,27);
            }
            note.rectTransform.anchoredPosition=new Vector2(0,tall?-355:-211);
            Place(done,153,tall?-445:-281,282,tall?100:84,37);
            Place(defaults,-153,tall?-445:-281,282,tall?100:84,31);
        }

        internal void Show(bool open)
        {
            panel.SetActive(open);
            if(open) Focus(touch?TouchRow:gamepad?StickRow:KeyboardRow);
        }

        internal void UseDevice(bool usingTouch,bool usingGamepad)
        {
            bool connected=Gamepad.current!=null;
            if(touch==usingTouch && gamepad==usingGamepad && padConnected==connected) return;
            touch=usingTouch;
            gamepad=usingGamepad;
            padConnected=connected;
            Refresh();
        }

        void Focus(int index)
        {
            row=(index+titles.Length)%titles.Length;
            for(int i=0;i<titles.Length;i++)
                titles[i].color=Inlay.C(i==row?Inlay.Aqua:Inlay.White);
        }

        internal Choice Navigate(Keyboard keys,Gamepad pad)
        {
            if(keys?.escapeKey.wasPressedThisFrame==true || keys?.enterKey.wasPressedThisFrame==true ||
                keys?.cKey.wasPressedThisFrame==true || pad?.selectButton.wasPressedThisFrame==true ||
                keys?.spaceKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true ||
                pad?.buttonSouth.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true)
                return Choice.Close;
            if(keys?.backspaceKey.wasPressedThisFrame==true || pad?.rightShoulder.wasPressedThisFrame==true)
                return Choice.ResetControls;
            if(keys?.upArrowKey.wasPressedThisFrame==true || pad?.dpad.up.wasPressedThisFrame==true) Focus(row-1);
            if(keys?.downArrowKey.wasPressedThisFrame==true || pad?.dpad.down.wasPressedThisFrame==true) Focus(row+1);
            if(keys?.leftArrowKey.wasPressedThisFrame==true || pad?.dpad.left.wasPressedThisFrame==true)
                return Layouts[row,0];
            if(keys?.rightArrowKey.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true)
                return Layouts[row,1];
            return Choice.None;
        }

        internal void Apply(Choice choice)
        {
            if(choice==Choice.ResetControls) settings=0;
            else for(int i=0;i<titles.Length;i++)
            {
                if(choice!=Layouts[i,0] && choice!=Layouts[i,1]) continue;
                Focus(i);
                if(choice==Layouts[i,1]) settings|=1<<i;
                else settings&=~(1<<i);
                break;
            }
#if !EMBERKEEP_CHECK
            PlayerPrefs.SetInt(Preference,settings);
            PlayerPrefs.Save();
#endif
            Refresh();
        }

        void Refresh()
        {
            for(int i=0;i<titles.Length;i++)
            for(int side=0;side<2;side++)
            {
                var button=options[i,side];
                bool active=Alternate(i)==(side==1);
                ((RawImage)button.targetGraphic).texture=active?selected:idle;
                var label=button.GetComponentInChildren<TMP_Text>(true);
                label.color=Inlay.C(active?Inlay.Ink:Inlay.White);
                if(label.TryGetComponent<Shadow>(out var shadow)) shadow.enabled=!active;
            }
            string move=KeysJL?"J/L":"A/D";
            string stick=SwapSticks?"R":"L";
            keyboardHint.text=$"{(gamepad?stick+" STICK":move)}  MOVE    STOP TO FIRE    {PickupKey}  PICK UP";
            moveHint.text=gamepad?$"Move with {stick} stick. Stop, aim and fire with RT."
                :$"Move with {move}. Stop, aim and click to fire.";
            guardHint.text=$"Press {(gamepad?"LB":"Shift")} before impact. Recharge takes {Siege.ReflectSeconds}s.";
            henHint.text=(touch?"Tap the net":$"Press {PickupKey}")+" to collect. Special hens lay elemental eggs.";
            titleLink.text=pauseLink.text=padConnected && !touch?
                "CONTROLS   <size=65%><color=#55F8FF>SELECT</color></size>":"CONTROLS";
            hints[KeyboardRow].text=$"{move} move    {Pickup} pick up    {(KeysJL?"U":"E")} or Shift reflect    Click to fire";
            hints[TouchRow].text=PadsRight?"Move on the right. Net and shield on the left. Tap to fire."
                :"Move on the left. Net and shield on the right. Tap to fire.";
            hints[StickRow].text=(SwapSticks?"R stick move   L stick aim":"L stick move   R stick aim")+"   RT fire   Y pick up   LB reflect";
            note.text=touch?"Tap a layout to use it. Changes save automatically."
                :gamepad?$"D-pad to choose{Inlay.Divider}RB for defaults{Inlay.Divider}A to finish"
                :$"Arrows to choose{Inlay.Divider}Backspace resets{Inlay.Divider}Enter to finish";
        }
    }
}
