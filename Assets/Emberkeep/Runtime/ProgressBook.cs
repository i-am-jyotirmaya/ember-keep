using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Emberkeep
{
    // All progress belongs to the local player. Never use a run's score or
    // wallet balance to infer past unlocks because both can go down.
    // Immutable catalog data has no state to clear when entering Play mode.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class ProgressBook
    {
        const string Key="emberkeep.collection.v1";
        internal bool Persistent { get; }
        [Serializable]
        sealed class Record
        {
            public int clears,earned,skin,hits,pickups,returns,kills,purchased;
        }
        readonly Record saved;
        readonly Queue<int> pending=new();
        Siege run;
        int lastPickups,lastReturns,lastKills;

        // Entry number is the saved award bit. Append new entries at the end.
        internal static readonly (string name,string task,int goal,int gems)[] Awards={
            ("On target","Land an egg",1,1),
            ("Backfire","Reflect 3 attacks",3,1),
            ("Hen keeper","Collect 5 hens",5,1),
            ("Icebreaker","Clear level 2",2,1),
            ("Storm chaser","Clear level 5",5,1),
            ("Double trouble","Clear level 6",6,2),
            ("Keep saved","Clear level 8",8,3),
            ("Dragon slayer","Defeat 20 dragons",20,2)
        };

        // The first set is always free. Each other set shares its award index.
        internal static readonly (string name,int fur,int scarf,int barrel,int trim)[] Skins={
            ("Emberkeep",0xf76c20,0x04dfdc,0x24537a,0xfed371),
            ("Night watch",0x6858b4,0xfcee95,0x272860,0xabacff),
            ("Briar",0xb8d14f,0xff6e66,0x236451,0xffcf68),
            ("Frostfall",0xd8efff,0x2dbffa,0x3479c8,0xafeeff),
            ("Thunderbolt",0xffd24b,0x803cc3,0x53227f,0xffe866),
            ("Wildfire",0xee3b46,0x68fada,0xab2149,0xff9a44),
            ("Starlight",0x7bf6ed,0xff7eb9,0x362974,0xe4b9ff),
            ("Sovereign",0xffc273,0xb82f67,0x73398e,0xffce39)
        };

        internal ProgressBook(bool persistent=true)
        {
#if EMBERKEEP_CHECK
            Persistent=false;
#else
            Persistent=persistent;
#endif
            if(Persistent && PlayerPrefs.HasKey(Key))
            {
                try { saved=JsonUtility.FromJson<Record>(PlayerPrefs.GetString(Key)); }
                catch(ArgumentException) { } // A truncated local save must not block startup.
            }
            saved??=new Record();
            saved.clears=Clamp(saved.clears,0,Siege.Names.Length);
            if(!HasSkin(saved.skin)) saved.skin=0;
        }

        internal int Cleared => saved.clears;
        internal int HighestLevel => Min(Cleared,Siege.Names.Length-1);
        internal int Skin => saved.skin;
        internal bool HasAward(int id) => id>=0 && id<Awards.Length && (saved.earned & (1<<id))!=0;
        // Purchases grant only the outfit. Keep the achievement and its
        // diamond reward available until the player completes the objective.
        internal static int Price(int id) => id switch {
            1 or 2=>6, 3 or 4=>9, 5=>12, 6=>15, 7=>18, _=>0
        };
        internal bool HasSkin(int id) => id==0 || (id>0 && id<Skins.Length &&
            (HasAward(id) || (saved.purchased & (1<<id))!=0));
        internal bool Buy(int id,Diamonds purse)
        {
            int price=Price(id);
            if(price<=0 || HasSkin(id) || purse.Local<price) return false;
            saved.purchased|=1<<id;
            saved.skin=id;
            // Stage both keys before the wallet flushes them to disk.
            if(Persistent) PlayerPrefs.SetString(Key,JsonUtility.ToJson(saved));
            return purse.Spend(price);
        }
        internal bool Bought(int id) => id>0 && id<Skins.Length && (saved.purchased & (1<<id))!=0;
        internal int NextAward()=>pending.Count==0?-1:pending.Dequeue();
        internal int Progress(int id) => Min(Awards[id].goal,id switch {
            0=>saved.hits,1=>saved.returns,2=>saved.pickups,7=>saved.kills,_=>Cleared
        });

        void Save()
        {
            if(!Persistent) return;
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(saved));
            PlayerPrefs.Save();
        }

        internal bool Equip(int id)
        {
            if(!HasSkin(id)) return false;
            if(id!=Skin) { saved.skin=id; Save(); }
            return true;
        }

        // The resumed run's cumulative stats were already credited on the
        // device. Only count changes that happen after this checkpoint.
        internal void Anchor(Siege game)
        {
            run=game;
            lastPickups=game.Pickups;
            lastReturns=game.Returns;
            lastKills=game.Kills;
        }

        internal void Observe(Siege game)
        {
            if(game==null) return;
            if(run!=game)
            {
                run=game;
                lastPickups=lastReturns=lastKills=0;
            }
            // Count each run's deltas exactly once across pause, upgrade and
            // revive. Stop tracking a stat once its final target is reached.
            int hits=Max(saved.hits,Min(game.ShotsHit,1));
            int pickups=Min(5,saved.pickups+Max(0,game.Pickups-lastPickups));
            int returns=Min(3,saved.returns+Max(0,game.Returns-lastReturns));
            int kills=Min(20,saved.kills+Max(0,game.Kills-lastKills));
            Anchor(game);
            int cleared=game.Phase is Phase.Falling or Phase.Forge or Phase.Victory
                ? Max(Cleared,game.Round+1) : Cleared;
            if(hits==saved.hits && pickups==saved.pickups && returns==saved.returns &&
                kills==saved.kills && cleared==Cleared) return;
            saved.hits=hits;
            saved.pickups=pickups;
            saved.returns=returns;
            saved.kills=kills;
            saved.clears=cleared;
            int gems=0;
            for(int i=0;i<Awards.Length;i++)
            {
                if(HasAward(i) || Progress(i)<Awards[i].goal) continue;
                saved.earned|=1<<i;
                gems+=Awards[i].gems;
                pending.Enqueue(i);
            }
            Save();
            for(int i=0;i<gems;i++) game.Wallet.Earn();
        }
    }
}
