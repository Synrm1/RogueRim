using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal static string TrialClock(int ticks)
        {
            if(ticks<=0)return "now";
            if(ticks<Day)return Math.Max(1,(int)Math.Ceiling(ticks/(double)GenDate.TicksPerHour))+"h";
            return (Math.Ceiling(10d*ticks/Day)/10).ToString("0.#")+"d";
        }

        internal static string WavePlan(Trial t,float first)
        {
            if(t.id=="breach")return "All mobile hostile captives escape immediately.";
            if(t.id=="horsemen")return "Outbreak now    ·    Day 3 toxic fallout    ·    Day 6 psychic drone\nDay 9 elite raid    "+first.ToString("N0")+" points";
            if(t.target==1 && t.SpecialistRaid && t.id!="hunt")
                return "Immediate raid    "+SpecialistCount(t,first)+" attackers    "+first.ToString("N0")+" points";
            string WaveLabel(int i) => t.id switch {
                "siegebattery"=>"Siege camp "+(i+1),
                "gauntlet"=>new[]{"Snipers","Shield wall","Demolitions","Psycasters","Super soldiers"}[i],
                "ragnarok"=>new[]{"Mechanoids","Industrial soldiers","Gene soldiers"}[i],
                _=>"Wave "+(i+1)
            };
            return string.Join("\n",Enumerable.Range(0,t.target).Select(i=>
                WaveLabel(i)+"    "+WavePoints(first,i).ToString("N0")+" points    "+
                (i==0 || t.Simultaneous ? "Immediate" : t.WaveDays==0 ? "After the preceding wave" : "Day "+(i*t.WaveDays))));
        }

        internal static float WavePoints(float first,int index) => first*(1f+.2f*index);
        internal string TrialProgress(TrialState state)
        {
            var t=Trial.Get(state.id);
            if(t.id=="pandora")return "Events  "+state.progress+" / 5   ·   "+
                (state.progress<5 ? "Next in "+TrialClock(state.nextWave-Now) : "Survive to the end");
            if(t.id=="breach")return "Containment breach   ·   "+state.raiders.Count(p=>p?.Spawned==true && !p.DeadOrDowned)+" at large";
            if(t.Raid)
            {
                string current="Waves cleared  "+(int)state.progress+" / "+state.goal;
                if(state.wave<state.goal)
                {
                    string when=t.WaveDays==0 && !t.Simultaneous && state.raiders.Count>0 ? "after victory" :
                        state.nextWave<=Now ? "due now" : "in "+TrialClock(state.nextWave-Now);
                    return current+"  ·  Next "+when+"  ·  "+WavePoints(state.raidPoints,state.wave).ToString("N0")+" points";
                }
                return current+(state.raiders.Count>0 ? "  ·  Final wave active" :
                    t.survival ? "  ·  Survive to the end" : "");
            }
            if(state.goal==0)
                return Math.Floor(100d*(1-TrialTime(state)/(double)(state.duration*Day)))+"% survived";
            return state.progress.ToString("#,0.#")+" / "+state.goal.ToString("N0")+(t.rule==TrialRule.Hold ? " consecutive days" : "");
        }

        internal string RemainingObjectives(TrialState s)
        {
            switch(s.id)
            {
                case "promised":
                    var stats=PromisedStats();
                    return stats.count+" colonists  ·  "+stats.rooms+" housed  ·  "+stats.mood.ToString("P0")+" mood  ·  "+stats.days.ToString("0.#")+" days of food";
                case "designer":return s.recruits.Count==0 ? "Assemble a qualifying xenogerm" : "Implant a qualifying xenogerm you assembled during this trial";
                case "horsemen":return "Outbreak now   ·   Day 3 fallout   ·   Day 6 drone   ·   Day 9 raid";
                case "machinesonly":return s.fought ? "Keep all other defenders out of combat" : "At least one controlled mech must fight";
                case "darkscience":return "Completed   ·   "+string.Join(", ",s.milestones.Select(k=>DefDatabase<PsychicRitualDef>.GetNamedSilentFail(k)?.label ?? k));
                case "jack":
                    return "Still needed  ·  "+string.Join(", ",new[]{"weapon","apparel","meal","furniture","art"}.Except(s.milestones));
                case "migration":
                    if(TrialMap(s)!=null || Find.WorldObjects.Settlements.Any(x=>x.Faction==Faction.OfPlayer && x.Tile.Layer==Find.WorldGrid.Surface && x.Tile.tileId==s.origin))
                        return "First abandon the original settlement";
                    var newHomes=Find.Maps.Where(m=>m.IsPlayerHome && m.Tile.Layer==Find.WorldGrid.Surface && !s.oldHomes.Contains(m.Tile.tileId)).ToList();
                    if(newHomes.Count==0)return "Found a new settlement at least 100 tiles away";
                    var distance=newHomes.Max(m=>m.Tile.Layer.ApproxDistanceInTiles(s.origin,m.Tile.tileId));
                    return distance<100 ? "Farthest new settlement  ·  "+distance.ToString("0.#")+" / 100 tiles" :
                        "Distance met  ·  "+Math.Ceiling(Math.Max(0,s.goal-s.progress)).ToString("N0")+" more wealth needed";
                case "shepherd": return s.recruits.Count+" original colonists remain  ·  Keep at least 5 alive";
                case "refuge": return s.rescued.Count+" rescued outsiders awaiting recruitment";
                case "society": case "mood":
                    var moods=People.Where(p=>p.needs?.mood!=null).Select(p=>p.needs.mood.CurLevel);
                    return "Average mood "+moods.DefaultIfEmpty().Average().ToString(s.id=="mood" ? "P1" : "P0")+
                        (s.id=="society" ? " / above 75%  ·  "+People.Count+" colonists, need 15" : " / above "+s.moodPercent+"%");
                case "home":return Colonists().Count(p=>p.needs?.mood?.CurLevel>.8f)+" / 10 colonists above 80% mood";
                case "civilization":return Colonists().Count+" / 30 colonists";
                case "deathless":return Colonists().Count+" colonists  ·  Keep at least 10 alive";
                case "gladiator":return s.fought ? "Protagonist has fought  ·  Keep other defenders out" : "The protagonist still needs to fight";
                case "school":return Math.Max(0,s.goal-(int)s.progress)+" more distinct colonists and skills needed";
                case "contain": case "nomad":
                    string recorded=string.Join(", ",s.milestones.Select(key=>s.id=="contain" ?
                        DefDatabase<PawnKindDef>.GetNamedSilentFail(key)?.label ?? key :
                        DefDatabase<BiomeDef>.GetNamedSilentFail(key)?.label ?? key));
                    return (s.goal-s.milestones.Count)+" more distinct "+(s.id=="contain" ? "entity types" : "biomes")+" needed"+
                        (recorded.Length>0 ? "  ·  Recorded  "+recorded : "");
                default:return WorkshopRemaining(s);
            }
        }

        // Read-only map overlay. It never intercepts map clicks or opens a new window.
        internal void DrawPinnedTrials()
        {
            if(Live!=this || openingPending || Find.CurrentMap==null || Find.ScreenshotModeHandler.Active || WorldRendererUtility.WorldRendered ||
                Find.WindowStack.NonImmediateDialogWindowOpen || Find.MainTabsRoot.OpenTab!=null ||
                !board.active.Any(s=>s.pinned))return;
            const float w=300;
            float y=100;
            foreach(var state in board.active)
            {
                if(!state.pinned)continue;
                var t=Trial.Get(state.id);
                var row=new Rect(UI.screenWidth-w-64,y,w,46);
                Widgets.DrawBoxSolid(row,new Color(.08f,.12f,.14f,.9f));
                RogueUI.Label(new Rect(row.x+6,y,w-74,23),t.title.Truncate(w-76),RogueUI.Cyan);
                int remaining=TrialTime(state);
                RogueUI.Label(new Rect(row.xMax-68,y,62,23),TrialClock(remaining),remaining<=Day ? RogueUI.Gold : Color.white,GameFont.Small,TextAnchor.MiddleRight);
                string status=TrialProgress(state);
                RogueUI.Label(new Rect(row.x+6,y+22,w-12,22),status.Truncate(w-12),Color.white);
                TooltipHandler.TipRegion(row,t.Objective(state.goal,state.duration,state.minQuality,state.moodPercent)+"\n"+status+"\n"+RemainingObjectives(state));
                y+=48;
            }
        }
    }
}
