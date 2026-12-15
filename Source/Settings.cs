using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed class Filters : ModSettings
    {
        internal HashSet<string> hidden = new HashSet<string>();
        private HashSet<string> enabledDefaults = new HashSet<string>();
        internal static string Key(Def d) => (d is ThingDef ? "item" : d is TraitDef ? "trait" : d is ScenarioDef ? "scenario" : "gene")+"/"+d.defName;
        private static bool DefaultExcluded(Def d)
        {
            if (!(d is ThingDef item)) return false;
            if (item.defName=="GeneBank" || item.defName=="Xenogerm") return true;
            if (item.thingCategories?.Any(c=>c?.defName=="NeurotrainersSkill")==true) return false;
            return item.thingCategories?.Any(c=>c?.defName=="NeurotrainersPsycast")==true ||
                item.GetCompProperties<CompProperties_UseEffect_GainAbility>()?.ability?.IsPsycast==true;
        }
        internal static bool Blocked(Def d)
        {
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
            Scribe_Collections.Look(ref hidden,"excluded",LookMode.Value);
            Scribe_Collections.Look(ref enabledDefaults,"enabledDefaultItems",LookMode.Value);
            if (Scribe.mode==LoadSaveMode.PostLoadInit)
            {
                if (hidden==null) hidden=new HashSet<string>();
                if (enabledDefaults==null) enabledDefaults=new HashSet<string>();
            }
        }
    }

    public sealed class RogueMod : Mod
    {
        internal static Filters Settings;
        private string query="";
        private int page;
        private Vector2 scroll;
        private List<Def> entries;
        public RogueMod(ModContentPack content) : base(content)
        {
            Settings=GetSettings<Filters>();
            Hooks.Install();
        }
        public override string SettingsCategory() => "Rim Rogue";
        public override void DoSettingsWindowContents(Rect r)
        {
            string[] names={"Items","Traits","Scenarios","Genes"};
            int count=ModsConfig.BiotechActive ? 4 : 3;
            for(int i=0;i<count;i++)
                if(RogueUI.Button(new Rect(r.x+i*r.width/count,r.y,r.width/count-3,32),names[i],true,page==i))
                { page=i; entries=null; query=""; }
            string next=Widgets.TextField(new Rect(r.x,r.y+42,r.width*.5f,30),query);
            RogueUI.Label(new Rect(r.center.x+10,r.y+42,r.width*.5f-10,30),"Checked entries are excluded from the shop.",RogueUI.Muted);
            if(next!=query || entries==null)
            {
                query=next; scroll=Vector2.zero;
                IEnumerable<Def> source;
                if(page==0) source=DefDatabase<ThingDef>.AllDefs.Where(ShopCart.Eligible);
                else if(page==1) source=DefDatabase<TraitDef>.AllDefs;
                else if(page==2) source=DefDatabase<ScenarioDef>.AllDefs.Where(d=>d.defName!="RimRogue");
                else source=DefDatabase<GeneDef>.AllDefs;
                entries=source.Where(d=>Name(d).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0).OrderBy(Name).ToList();
            }
            Rect view=new Rect(r.x,r.y+82,r.width,r.height-82);
            Rect area=new Rect(0,0,r.width-18,Math.Max(view.height,entries.Count*32));
            Widgets.BeginScrollView(view,ref scroll,area);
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
        static string Name(Def d) => (d is TraitDef t ? string.Join(", ",t.degreeDatas.Select(a=>a.label)) : d.label)+"  ·  "+d.defName+"  ·  "+d.modContentPack?.Name;
    }
}
