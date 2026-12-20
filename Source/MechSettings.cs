using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class Filters
    {
        private Dictionary<string,int> mechCosts=new Dictionary<string,int>();

        private void SaveMechCosts()
        {
            Scribe_Collections.Look(ref mechCosts,"nanoMachineCosts",LookMode.Value,LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit)mechCosts??=new Dictionary<string,int>();
        }

        internal bool HasMechCosts => mechCosts.Count>0;
        internal void ResetMechCosts() => mechCosts.Clear();
        // Research can add zero. Multipliers and complete mech prices stay positive.
        internal static int MechMinimum(string key) =>
            key=="bandwidth" || key=="level" || key.StartsWith("mech/",StringComparison.Ordinal) ? 1 : 0;
        internal int MechRate(string key,int fallback) =>
            mechCosts.TryGetValue(key,out int value) && value>=MechMinimum(key) ? value : fallback;

        internal void SetMechRate(string key,int value,int fallback)
        {
            if(value<MechMinimum(key) || value==fallback)mechCosts.Remove(key);
            else mechCosts[key]=value;
        }

        internal static int DefaultLevel(MechTier tier) => tier==MechTier.Custom ? 1 : (int)tier;
        internal int MechLevel(MechTier tier) => MechRate(tier.ToString(),DefaultLevel(tier));
        internal int FormulaPrice(StarterMech mech)
        {
            long cost=(long)mech.bandwidth*MechRate("bandwidth",1)+(long)MechLevel(mech.tier)*MechRate("level",1);
            return (int)Math.Clamp(cost,1L,int.MaxValue);
        }

        internal bool HasOverride(StarterMech mech) => mechCosts.ContainsKey(mech.PriceKey);
        internal int MechPrice(StarterMech mech) => MechRate(mech.PriceKey,FormulaPrice(mech));
    }

    public sealed partial class RogueMod
    {
        private List<StarterMech> mechEntries;
        private List<StarterMech> filteredMechs;
        private void MechRateControl(Rect rect,string key,string title,int standard)
        {
            int value=Settings.MechRate(key,standard);
            var ink=RogueUI.Nano;
            Widgets.DrawBoxSolid(rect,RogueUI.Panel);
            RogueUI.Label(new Rect(rect.x+5,rect.y,rect.width-10,21),title,ink,GameFont.Tiny,TextAnchor.MiddleCenter);
            float width=Math.Min(30,rect.width*.27f);
            float y=rect.y+23;
            if(RogueUI.Button(new Rect(rect.x+3,y,width,25),"−",value>Filters.MechMinimum(key),accent:ink))
                Settings.SetMechRate(key,value-1,standard);
            if(RogueUI.Button(new Rect(rect.xMax-width-3,y,width,25),"+",value<int.MaxValue,accent:ink))
                Settings.SetMechRate(key,value+1,standard);
            RogueUI.Label(new Rect(rect.x+width+3,y,rect.width-width*2-6,25),value.ToString(),Color.white,GameFont.Small,TextAnchor.MiddleCenter);
        }

        private void DrawMechSettings(Rect r)
        {
            var ink=RogueUI.Nano;
            RogueUI.NanoIcon(new Rect(r.x+3,r.y+44,28,28));
            RogueUI.Label(new Rect(r.x+39,r.y+40,r.width-200,36),"NanoMachine Points   ·   Bandwidth × rate + research level × rate",ink);
            if(RogueUI.Button(new Rect(r.xMax-158,r.y+42,158,32),"Reset prices",Settings.HasMechCosts,accent:ink))
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "Reset all mechanoid prices, multipliers and research levels? Your existing squad keeps its original costs.",Settings.ResetMechCosts));
            float cell=r.width/7;
            MechRateControl(new Rect(r.x,r.y+80,cell-3,51),"bandwidth","Bandwidth ×",1);
            MechRateControl(new Rect(r.x+cell,r.y+80,cell-3,51),"level","Level ×",1);
            int index=2;
            foreach(MechTier tier in Enum.GetValues(typeof(MechTier)))
                MechRateControl(new Rect(r.x+cell*index++,r.y+80,cell-3,51),tier.ToString(),tier.ToString(),Filters.DefaultLevel(tier));

            var search=new Rect(r.x,r.y+140,r.width*.5f,30);
            string next=Widgets.TextField(search,query);
            if(next=="")RogueUI.Label(search.ContractedBy(5,0),"Search mechs, tiers or mods…",RogueUI.Muted);
            RogueUI.Label(new Rect(search.xMax+10,search.y,r.width-search.width-10,30),"Prices affect new purchases. Refunds use the price paid.",RogueUI.Muted,GameFont.Tiny);
            mechEntries??=StarterMech.Catalog();
            if(filteredMechs==null || next!=query)
            {
                query=next; scroll=Vector2.zero;
                filteredMechs=mechEntries.Where(m=>m.Matches(next.Trim())).ToList();
            }
            const float step=54;
            var view=new Rect(r.x,r.y+180,r.width,r.height-180);
            var inner=new Rect(0,0,view.width-18,Math.Max(view.height,step*filteredMechs.Count));
            Widgets.BeginScrollView(view,ref scroll,inner);
            int first=Math.Max(0,(int)(scroll.y/step));
            for(int i=first;i<Math.Min(filteredMechs.Count,first+view.height/step+2);i++)
            {
                var model=filteredMechs[i];
                var row=new Rect(0,i*step,inner.width,step-3);
                Widgets.DrawBoxSolid(row,i%2==0 ? RogueUI.Panel : RogueUI.Surface);
                float left=inner.width-287;
                int price=model.Price;
                int standard=Settings.FormulaPrice(model);
                RogueUI.MechLabel(new Rect(0,row.y,left,row.height),model);
                float y=row.y+9;
                if(RogueUI.Button(new Rect(left,y,34,32),"−",price>1,accent:ink))
                    Settings.SetMechRate(model.PriceKey,price-1,standard);
                RogueUI.Label(new Rect(left+34,y,96,32),price==1?"1 pt":price+" pts",Settings.HasOverride(model)?RogueUI.Gold:ink,GameFont.Small,TextAnchor.MiddleCenter);
                if(RogueUI.Button(new Rect(left+130,y,34,32),"+",price<int.MaxValue,accent:ink))
                    Settings.SetMechRate(model.PriceKey,price+1,standard);
                if(RogueUI.Button(new Rect(left+172,y,108,32),"Formula",Settings.HasOverride(model),
                    hint:"Use the calculated price of "+RogueUI.NanoPrice(standard)+" for this mech.",accent:ink))
                    Settings.SetMechRate(model.PriceKey,standard,standard);
            }
            if(filteredMechs.Count==0)RogueUI.Label(new Rect(8,0,inner.width-16,40),"No matching mechanoids.",RogueUI.Muted);
            Widgets.EndScrollView();
        }
    }
}
