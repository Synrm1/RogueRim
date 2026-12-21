using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class Filters : ModSettings
    {
        internal bool overwriteReincarnationSave;
        internal HashSet<string> hidden = new HashSet<string>();
        private HashSet<string> enabledDefaults = new HashSet<string>();
        private Dictionary<string,int> shardPrices = new Dictionary<string,int>();
        internal static string Key(Def d) => (d is ThingDef ? "item" : d is TraitDef ? "trait" : d is ScenarioDef ? "scenario" :
            d is AbilityDef ? "ability" : d is HediffDef ? "condition" : "gene")+"/"+d.defName;
        internal int Price(Option o) => shardPrices.TryGetValue(o.key,out int n) && n>0 ? n : o.defaultCost;
        internal void SetPrice(Option o,int n)
        {
            if (n<=0 || n==o.defaultCost) shardPrices.Remove(o.key);
            else shardPrices[o.key]=n;
        }
        internal bool HasCustomPrices => shardPrices.Count!=0;
        internal void ResetPrices() => shardPrices.Clear();
        private static bool DefaultExcluded(Def d)
        {
            if (!(d is ThingDef item)) return false;
            if (item.defName=="GeneBank" || item.defName=="Xenogerm" || item.defName=="PsychicAmplifier") return true;
            if (item.GetCompProperties<CompProperties_UniqueWeapon>()!=null || item.HasComp<CompUniqueWeapon>()) return true;
            return item.thingCategories?.Any(c=>c?.defName=="NeurotrainersSkill" || c?.defName=="NeurotrainersPsycast")==true ||
                item.GetCompProperties<CompProperties_UseEffect_LearnSkill>()!=null ||
                item.GetCompProperties<CompProperties_UseEffect_GainAbility>()?.ability?.IsPsycast==true;
        }
        // Starjack generates these from other mods' genes and keeps the original package ID.
        internal static bool Astrogene(GeneDef gene) =>
            gene.defName.EndsWith("_Astrogene",StringComparison.OrdinalIgnoreCase) ||
            gene.geneClass?.Name=="Gene_Astrogene" || gene.defName=="VREStarjack_Gene_Randomizer";
        internal static bool Blocked(Def d)
        {
            if(d is GeneDef gene && Astrogene(gene)) return true;
            var settings=RogueMod.Settings;
            string key=Key(d);
            return settings?.hidden.Contains(key)==true ||
                (DefaultExcluded(d) && settings?.enabledDefaults.Contains(key)!=true);
        }
        internal void SetExcluded(Def d, bool excluded)
        {
            string key=Key(d);
            if(excluded) { hidden.Add(key); enabledDefaults.Remove(key); }
            else
            {
                hidden.Remove(key);
                if(DefaultExcluded(d)) enabledDefaults.Add(key);
            }
        }
        public override void ExposeData()
        {
            Scribe_Values.Look(ref overwriteReincarnationSave,"overwriteReincarnationSave",false);
            SaveMechCosts();
            Scribe_Collections.Look(ref hidden,"excluded",LookMode.Value);
            Scribe_Collections.Look(ref enabledDefaults,"enabledDefaultItems",LookMode.Value);
            Scribe_Collections.Look(ref shardPrices,"anomalyShardPrices",LookMode.Value,LookMode.Value);
            if (Scribe.mode==LoadSaveMode.PostLoadInit)
            {
                if (hidden==null) hidden=new HashSet<string>();
                if (enabledDefaults==null) enabledDefaults=new HashSet<string>();
                if (shardPrices==null) shardPrices=new Dictionary<string,int>();
            }
        }
    }

    public sealed partial class RogueMod : Mod
    {
        internal static Filters Settings;
        private readonly Dictionary<int,(string query,Vector2 scroll)> settingsViews = new();
        private string query="";
        private int page;
        private Vector2 scroll;
        private List<Def> entries;
        private List<Option> anomalyEntries;
        public RogueMod(ModContentPack content) : base(content)
        {
            Settings=GetSettings<Filters>();
            Hooks.Install();
        }
        public override string SettingsCategory() => "Rim Rogue";
        private void SelectSettingsPage(int next)
        {
            if(page==next) return;
            UI.UnfocusCurrentTextField();
            settingsViews[page]=(query,scroll);
            page=next;
            settingsViews.TryGetValue(page,out var view);
            query=view.query ?? "";
            scroll=view.scroll;
            entries=null;
            anomalyEntries=null;
            filteredMechs=null;
        }

        private bool SearchChanged(string next)
        {
            if(query==next) return false;
            query=next;
            scroll=Vector2.zero;
            return true;
        }

        private void BeginSettingsList(Rect view,Rect content)
        {
            scroll.y=Mathf.Clamp(scroll.y,0,content.height-view.height);
            Widgets.BeginScrollView(view,ref scroll,content);
        }

        public override void DoSettingsWindowContents(Rect r)
        {
            var saves=new Rect(r.x,r.y,r.width,30);
            Widgets.CheckboxLabeled(saves,"Overwrite reincarnation saves (one checkpoint per playthrough)",ref Settings.overwriteReincarnationSave);
            TooltipHandler.TipRegion(saves,"Each new life replaces this playthrough’s previous rolling checkpoint. Existing numbered checkpoints, manual saves and autosaves are kept. Turn this off to keep a separate checkpoint for each life.");
            r.yMin+=40;
            var names=new List<string>{"Items","Traits","Scenarios"};
            if(ModsConfig.BiotechActive) names.Add("Genes");
            if(ModsConfig.AnomalyActive) names.Add("Anomaly");
            if(ModsConfig.BiotechActive) names.Add("Mechanoids");
            int count=names.Count;
            for(int i=0;i<count;i++)
                if(RogueUI.Button(new Rect(r.x+i*r.width/count,r.y,r.width/count-3,32),names[i],true,page==i))
                    SelectSettingsPage(i);
            if(names[page]=="Anomaly") { DrawAnomalySettings(r); return; }
            if(names[page]=="Mechanoids") { DrawMechSettings(r); return; }
            string next=Widgets.TextField(new Rect(r.x,r.y+42,r.width*.5f,30),query);
            RogueUI.Label(new Rect(r.center.x+10,r.y+42,r.width*.5f-10,30),"Checked entries are excluded from the shop.",RogueUI.Muted);
            if(SearchChanged(next) || entries==null)
            {
                IEnumerable<Def> source;
                if(page==0) source=DefDatabase<ThingDef>.AllDefs.Where(ShopCart.Eligible);
                else if(page==1) source=DefDatabase<TraitDef>.AllDefs;
                else if(page==2) source=DefDatabase<ScenarioDef>.AllDefs.Where(Start.Selectable);
                else source=DefDatabase<GeneDef>.AllDefs.Where(g=>!Filters.Astrogene(g));
                entries=source.Where(d=>Name(d).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).OrderBy(Name).ToList();
            }
            Rect view=new Rect(r.x,r.y+82,r.width,r.height-82);
            Rect area=new Rect(0,0,r.width-18,Math.Max(view.height,entries.Count*32));
            BeginSettingsList(view,area);
            int start=Math.Max(0,(int)(scroll.y/32));
            for(int i=start;i<Math.Min(entries.Count,start+view.height/32+2);i++)
            {
                var d=entries[i];
                bool previous=Filters.Blocked(d), excluded=previous;
                var row=new Rect(0,i*32,area.width,30);
                Widgets.CheckboxLabeled(row,Name(d).Truncate(row.width-32),ref excluded);
                if(excluded!=previous) Settings.SetExcluded(d,excluded);
            }
            Widgets.EndScrollView();
        }
        private void DrawAnomalySettings(Rect r)
        {
            var search=new Rect(r.x,r.y+42,r.width-200,30);
            string next=Widgets.TextField(search,query);
            if(next=="") RogueUI.Label(search.ContractedBy(6,0),"Search by name or mod…",RogueUI.Muted);
            if(RogueUI.Button(new Rect(r.xMax-190,search.y,190,30),"Reset default prices",Settings.HasCustomPrices,
                hint:"Restore all default Anomaly prices, including filtered entries. Exclusions stay unchanged."))
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "Restore all default Anomaly prices? This keeps exclusions and existing purchases.",Settings.ResetPrices));
            if(SearchChanged(next) || anomalyEntries==null)
            {
                anomalyEntries=RogueRun.AnomalyOptions()
                    .Where(o=>(o.name+" "+o.def.defName+" "+o.def.modContentPack?.Name)
                        .IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0)
                    .OrderBy(o=>o.name).ToList();
            }
            RogueUI.Label(new Rect(r.x,r.y+76,r.width,28),
                "Changes apply to future purchases. Refunds return the original amount.",RogueUI.Muted);
            var view=new Rect(r.x,r.y+136,r.width,r.height-136);
            const float height=54;
            var area=new Rect(0,0,view.width-18,Math.Max(view.height,anomalyEntries.Count*height));
            float controls=area.width-318;
            RogueUI.Label(new Rect(r.x+10,r.y+104,controls-12,30),"Upgrade  ·  "+anomalyEntries.Count,RogueUI.Cyan);
            RogueUI.Label(new Rect(r.x+controls,r.y+104,162,30),"Shard price",RogueUI.Cyan,GameFont.Small,TextAnchor.MiddleCenter);
            RogueUI.Label(new Rect(r.x+area.width-68,r.y+104,68,30),"Exclude",RogueUI.Cyan,GameFont.Small,TextAnchor.MiddleCenter);
            BeginSettingsList(view,area);
            int start=Math.Max(0,(int)(scroll.y/height));
            for(int i=start;i<Math.Min(anomalyEntries.Count,start+view.height/height+2);i++)
            {
                var o=anomalyEntries[i];
                var row=new Rect(0,i*height,area.width,height-3);
                Widgets.DrawBoxSolid(row,i%2==0 ? RogueUI.Panel : RogueUI.Surface);
                bool before=Filters.Blocked(o.def), excluded=before;
                float width=controls-18;
                string kind=o.def is TraitDef ? "Trait" : o.def is HediffDef ? "Condition" : "Ability";
                string detail=kind+"  ·  "+o.def.modContentPack?.Name;
                RogueUI.Label(new Rect(10,row.y+2,width,24),o.name.Truncate(width),before ? RogueUI.Muted : Color.white);
                RogueUI.Label(new Rect(10,row.y+25,width,22),detail.Truncate(width),RogueUI.Muted,GameFont.Tiny);
                TooltipHandler.TipRegion(new Rect(0,row.y,controls,row.height),o.name+"  ·  "+o.def.defName+"\n"+detail);
                float y=row.y+9;
                int price=o.cost;
                bool drawback=o.defaultCost<0;
                string Format(int n)=>n<0 ? "+"+(-n)+" MP" : n+(n==1 ? " Shard" : " Shards");
                if(RogueUI.Button(new Rect(controls,y,32,32),"−",price>1 || (price==1 && drawback),
                    hint:price==1 && drawback ? "Restore the MP bonus." : "Lower the price by 1 Shard."))
                    Settings.SetPrice(o,price-1);
                RogueUI.Label(new Rect(controls+32,y,98,32),Format(price),RogueUI.Gold,GameFont.Small,TextAnchor.MiddleCenter);
                if(RogueUI.Button(new Rect(controls+130,y,32,32),"+",price<int.MaxValue,
                    hint:price<0 ? "Replace the MP bonus with a cost of 1 Shard." : "Raise the price by 1 Shard."))
                    Settings.SetPrice(o,price<0 ? 1 : price+1);
                if(RogueUI.Button(new Rect(controls+171,y,77,32),"Default",price!=o.defaultCost,
                    hint:"Restore "+Format(o.defaultCost)+".")) Settings.SetPrice(o,o.defaultCost);
                Widgets.Checkbox(row.xMax-46,y+4,ref excluded);
                if(before!=excluded) Settings.SetExcluded(o.def,excluded);
                TooltipHandler.TipRegion(new Rect(row.xMax-68,row.y,68,row.height),"Hide this upgrade from the shop. Existing purchases can still be refunded.");
            }
            if(anomalyEntries.Count==0) RogueUI.Label(new Rect(8,0,area.width-16,40),"No matching Anomaly upgrades.",RogueUI.Muted);
            Widgets.EndScrollView();
        }
        static string Name(Def d) => (d is TraitDef t ? string.Join(", ",t.degreeDatas.Select(a=>a.label)) : d.label)+"  ·  "+d.defName+"  ·  "+d.modContentPack?.Name;
    }
}
