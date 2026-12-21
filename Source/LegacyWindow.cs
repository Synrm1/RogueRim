using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private sealed partial class BoundaryWindow
        {
            private string legacyPage;
            private Vector2 legacyScroll;
            private readonly Dictionary<string,Vector2> legacyPositions = new();

            private void SelectLegacyPage(string next)
            {
                if (legacyPage==next) return;
                if (legacyPage!=null)
                {
                    UI.UnfocusCurrentTextField();
                    legacyPositions[legacyPage]=legacyScroll;
                }
                legacyPage=next;
                if (next==null || !legacyPositions.TryGetValue(next,out legacyScroll)) legacyScroll=Vector2.zero;
            }

            private List<string> LegacyTabs()
            {
                var tabs=new List<string>();
                if(run.VaultOpen) tabs.Add("Vault");
                if(run.RoyalShop && ModsConfig.RoyaltyActive) tabs.Add("Imperial");
                if(run.VoidShop && ModsConfig.AnomalyActive) tabs.Add("Contracts");
                if(run.MechanitorUnlocked) tabs.Add("Mechanitor");
                if(run.PrestigeVisible) tabs.Add("Prestige");
                if(run.PrestigeFeaturesUnlocked) tabs.Add("Challenges");
                if(!tabs.Contains(legacyPage)) SelectLegacyPage(tabs.FirstOrDefault());
                return tabs;
            }

            private void Legacy(Rect area, List<string> tabs)
            {
                // A click can select Legacy after this frame's header was drawn.
                tabs ??= LegacyTabs();
                if(tabs.Count==0) return;
                float cell=Math.Min(190,area.width/tabs.Count);
                for(int i=0;i<tabs.Count;i++)
                    if(RogueUI.Tab(new Rect(area.x+i*cell,area.y,cell-3,32),tabs[i],selected:legacyPage==tabs[i]))
                        SelectLegacyPage(tabs[i]);
                var body=new Rect(area.x,area.y+40,area.width,area.height-40);
                string title,quote;
                switch (legacyPage)
                {
                    case "Vault": title="Interstellar Inheritance"; quote="You escaped a world. Now carry a piece of it with you."; break;
                    case "Imperial": title="Imperial Legacy"; quote="Even across lifetimes, the Empire remembers your service."; break;
                    case "Mechanitor": title="Machine Sovereignty"; quote="The hive remembers your signal."; break;
                    case "Challenges": title="Prestige Challenges"; quote="Choose the burdens you will carry into the next life."; break;
                    case "Prestige": title="Apotheosis"; quote="What will you give up to carry more into every life?"; break;
                    default: title="Beyond Humanity"; quote="Something followed you through the darkness. It recognizes you now."; break;
                }
                RogueUI.Label(new Rect(body.x,body.y,body.width,24),title+"    /    "+quote,
                    legacyPage=="Contracts" ? RogueUI.Crimson :
                    legacyPage=="Prestige" || legacyPage=="Challenges" ? RogueUI.Amber : RogueUI.Cyan);
                var content=new Rect(body.x,body.y+30,body.width,body.height-30);
                switch (legacyPage)
                {
                    case "Vault": VaultLegacy(content); break;
                    case "Imperial": Imperial(content); break;
                    case "Contracts": Contracts(content); break;
                    case "Mechanitor": Mechanitor(content); break;
                    case "Challenges": ChallengePanel(content); break;
                    case "Prestige": PrestigePanel(content); break;
                }
            }

            private void Rows(Rect area,int count,float height,Action<int,Rect> draw)
            {
                var full=new Rect(0,0,area.width-18,Math.Max(area.height,count*height));
                legacyScroll.y=Mathf.Clamp(legacyScroll.y,0,full.height-area.height);
                Widgets.BeginScrollView(area,ref legacyScroll,full);
                int first=Math.Max(0,(int)(legacyScroll.y/height));
                for(int i=first;i<Math.Min(count,first+area.height/height+2);i++)
                {
                    var row=new Rect(0,i*height,full.width,height-4);
                    Widgets.DrawBoxSolid(row,i%2==0?RogueUI.Panel:RogueUI.Surface);
                    draw(i,row);
                }
                Widgets.EndScrollView();
            }
            private static Rect Below(Rect a,float y) => new Rect(a.x,a.y+y,a.width,a.height-y);
            private void VaultLegacy(Rect r)
            {
                RogueUI.Label(new Rect(0,r.y,r.width-220,36),"Sub Space Vault    "+run.Stored.Count+" / "+run.VaultSlots+" slots",Color.white);
                RogueUI.Label(new Rect(r.width-210,r.y,210,36),"+1 slot per Ship Launch",RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
                RogueUI.Label(new Rect(0,r.y+42,r.width,40),"Store, repair or withdraw items while alive in Rim Rogue → Vault. Only the stacks below travel with you.",RogueUI.Muted);
                if(run.Stored.Count==0) RogueUI.Label(Below(r,88),"The vault is empty.",RogueUI.Muted,GameFont.Small,TextAnchor.UpperLeft);
                Rows(Below(r,88),run.Stored.Count,46,(i,row)=>{
                    Widgets.ThingIcon(new Rect(6,row.y+4,34,34),run.Stored[i]);
                    RogueUI.Label(new Rect(48,row.y,row.width-58,row.height),run.Stored[i].LabelCap,Color.white);
                });
            }

            private void Imperial(Rect r)
            {
                int level=run.LinkLevel;
                string title=!Expanded && level>=run.LevelLimit ? "Permanent psylink  ·  Level "+level+" (max)" :
                    "Permanent psylink  ·  Level "+level;
                RogueUI.Label(new Rect(0,r.y,r.width,36),title,RogueUI.Gold);
                string info=ModEndings.HasEmpire ?
                    "Empire grants 3 levels and Deserters grants 1."+(Expanded ? " VPE awards levels only." : " Each level above 6 becomes a permanent psycast.") :
                    Expanded ? "Manage powers in Vanilla Psycasts Expanded." :
                    run.AllCastsEarned ? "All permanent psycasts earned. Royal Ascent still awards permanent MP." :
                    "Each Royal Ascent grants a random permanent psycast at the new level. After level 6, it draws from all levels without repeats.";
                RogueUI.Label(new Rect(0,r.y+39,r.width,36),info,RogueUI.Muted);
                if(Expanded) return;
                var earned=run.wallet.permanentCasts;
                Rows(Below(r,80),earned.Count,45,(i,row)=>{
                    var a=earned[i];
                    RogueUI.Label(new Rect(10,row.y,row.width-155,row.height),"Level "+a.level+"  ·  "+a.LabelCap,Color.white);
                    RogueUI.Label(new Rect(row.xMax-137,row.y,125,row.height),"Permanent",RogueUI.Cyan,GameFont.Small,TextAnchor.MiddleRight);
                    if(!string.IsNullOrEmpty(a.description)) TooltipHandler.TipRegion(row,a.description);
                });
            }

            private void Contracts(Rect r)
            {
                RogueUI.Label(new Rect(0,r.y,r.width,50),"Every colonist shares the penalty. Survive 60 days in one life to lift it and earn permanent MP once per contract. Early death restarts the timer.",RogueUI.Crimson);
                Rows(Below(r,56),Contract.All.Length,78,(i,row)=>{
                    var c=Contract.All[i];
                    bool signed=run.Signed(c);
                    RogueUI.Label(new Rect(12,row.y+3,row.width-220,24),c.name+"  ·  "+Contract.Days+" days  ·  +"+run.NextContractReward(c.reward)+" permanent MP",RogueUI.Crimson);
                    RogueUI.Label(new Rect(12,row.y+25,row.width-220,22),c.effect,Color.white);
                    RogueUI.Label(new Rect(12,row.y+47,row.width-220,22),signed?"Signed  ·  Starts next life":"Available  ·  Repeatable between lives",RogueUI.Muted);
                    TooltipHandler.TipRegion(row.LeftPart(.65f),c.Def.description);
                    if(RogueUI.Button(new Rect(row.xMax-195,row.y+17,188,38),signed?"Cancel contract":"Sign contract",true,signed,accent:RogueUI.Crimson))
                        run.ToggleContract(c);
                });
            }
        }
    }
}
