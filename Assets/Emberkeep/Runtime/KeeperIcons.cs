using UnityEngine;
using UnityEngine.UI;

namespace Emberkeep
{
    // Artwork is ordered left to right, starting at the top of the sheet.
    internal enum KeeperIcon
    {
        Gold, Ore, Token, Diamond, Mortar, Shield, Basket, Carriage,
        Hen, Armor, Chest, Pass, Star, Lock, Bundle, Book,
        Trophy, Target, Heart, Info
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal static partial class KeeperIcons
    {
        static Texture sheet,symbols;

        internal static void Set(RawImage image,KeeperIcon icon)
        {
            if(icon>=KeeperIcon.Trophy)
            {
                if(!symbols) symbols=Resources.Load<Texture>("Emberkeep/AtlasSymbols");
                image.texture=symbols;
            }
            else
            {
                if(!sheet) sheet=Resources.Load<Texture>("Emberkeep/KeeperIcons");
                image.texture=sheet;
            }
            // Center each hand-painted silhouette, with a little space for mip filtering.
            var (x,y,size)=icon switch
            {
                KeeperIcon.Gold=>(160,177,270), KeeperIcon.Ore=>(466,173,286),
                KeeperIcon.Token=>(785,173,310), KeeperIcon.Diamond=>(1095,176,268),
                KeeperIcon.Mortar=>(158,470,284), KeeperIcon.Shield=>(472,470,288),
                KeeperIcon.Basket=>(782,470,292), KeeperIcon.Carriage=>(1094,486,304),
                KeeperIcon.Hen=>(160,774,298), KeeperIcon.Armor=>(469,776,304),
                KeeperIcon.Chest=>(781,774,290), KeeperIcon.Pass=>(1094,770,302),
                KeeperIcon.Star=>(158,1088,276), KeeperIcon.Lock=>(468,1084,278),
                KeeperIcon.Bundle=>(772,1080,300), KeeperIcon.Book=>(1089,1082,314),
                KeeperIcon.Trophy=>(318,341,600), KeeperIcon.Target=>(935,330,596),
                KeeperIcon.Heart=>(315,953,596), KeeperIcon.Info=>(925,945,582),
                _=>throw new System.ArgumentOutOfRangeException(nameof(icon))
            };
            const float side=1254;
            image.uvRect=new Rect((x-size*.5f)/side,1-(y+size*.5f)/side,size/side,size/side);
        }
    }
}
