using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using RimWorld;
using RimWorld.QuestGen;
using Verse;

namespace RimRogue
{
    internal static class ModEndings
    {
        internal const string Empire="VFEE_Parade", Deserters="VFED_DeserterEndgame";
        internal const int ContinuingReward=500, Reward=1000, DeserterReward=3000;
        internal static bool HasEmpire => ModsConfig.RoyaltyActive && DefDatabase<QuestScriptDef>.GetNamedSilentFail(Empire)!=null;
        internal static bool HasDeserters => ModsConfig.RoyaltyActive && DefDatabase<QuestScriptDef>.GetNamedSilentFail(Deserters)!=null;
        internal static bool Branch(string id) => id==Empire || id==Deserters;
        private static readonly Dictionary<string,string> known=new Dictionary<string,string>();
        private static bool scanned;

        // XML quests may nest an EndGame node inside sequences, choices or signals.
        // A normal QuestNode_End only closes a quest and is never a victory marker.
        private static bool HasFinale(QuestNode node,HashSet<QuestNode> seen)
        {
            if(node==null || !seen.Add(node)) return false;
            if(node is QuestNode_EndGame) return true;
            foreach(var f in node.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
            {
                if(typeof(QuestNode).IsAssignableFrom(f.FieldType) && HasFinale(f.GetValue(node) as QuestNode,seen)) return true;
                if(typeof(IEnumerable<QuestNode>).IsAssignableFrom(f.FieldType) && f.GetValue(node) is IEnumerable<QuestNode> nodes &&
                    nodes.Any(n=>HasFinale(n,seen))) return true;
            }
            return false;
        }
        private static bool Optional(QuestScriptDef d) => d?.modContentPack?.IsOfficialMod==false && !Branch(d.defName);
        private static string Remember(QuestScriptDef d)
        {
            if(!known.ContainsKey(d.defName))
                known[d.defName]=string.IsNullOrEmpty(d.label) ? d.defName.Replace("_"," ") : d.LabelCap.ToString();
            return d.defName;
        }
        internal static bool IsFinale(Quest q) => Branch(q.root?.defName) ||
            (Optional(q.root) && (known.ContainsKey(q.root.defName) || q.PartsListForReading.Any(p=>p is QuestPart_EndGame)));

        internal static IEnumerable<KeyValuePair<string,string>> Discover(Wallet wallet)
        {
            if(!scanned)
            {
                foreach(var d in DefDatabase<QuestScriptDef>.AllDefs.Where(Optional))
                    if(HasFinale(d.root,new HashSet<QuestNode>())) Remember(d);
                scanned=true;
            }
            foreach(var q in Find.QuestManager.ActiveQuestsListForReading)
                if(Optional(q.root) && IsFinale(q)) Remember(q.root);
            return known.Concat(wallet.modVictories.Where(x=>!known.ContainsKey(x.Key))).OrderBy(x=>x.Value);
        }

        internal static void Signal(RogueRun run,Quest quest)
        {
            var d=quest?.root;
            if(run==null || d==null) return;
            if(d.defName=="EndGame_RoyalAscent") run.Story("Royal ascent");
            else if(Branch(d.defName)) run.Story(d.defName);
            else if(Optional(d)) run.TrackModCountdown(Remember(d),known[d.defName],quest.id);
        }

        // Some code-only victories have neither a quest nor an EndGame node.
        // Only attribute a direct call from a loaded mod. Stop at a vanilla
        // countdown or quest part, even if a mod initiated the surrounding tick.
        internal static void DirectVictory(Screen_Credits credits)
        {
            var run=RogueRun.Live;
            if(run==null) return;
            foreach(var frame in new StackTrace(false).GetFrames())
            {
                // Harmony wrappers can otherwise hide the vanilla victory handler and
                // make a mod calling it look like an additional, unrelated ending.
                var method=HarmonyLib.Harmony.GetOriginalMethodFromStackframe(frame) ?? frame.GetMethod();
                var type=method?.DeclaringType;
                if(type==typeof(ShipCountdown))
                {
                    if(method.Name=="InitiateCountdown") continue;
                    if(method.Name=="CountdownEnded" && credits!=null) run.FinishModCountdown(credits);
                    return;
                }
                if(type==null || type.Assembly==typeof(ModEndings).Assembly || type==typeof(Screen_Credits) ||
                    type==typeof(WindowStack) || type==typeof(Window) || type==typeof(GameVictoryUtility)) continue;
                if(type.Assembly==typeof(Quest).Assembly) return;
                var mod=LoadedModManager.RunningModsListForReading.FirstOrDefault(m=>!m.IsOfficialMod && m.assemblies?.loadedAssemblies?.Contains(type.Assembly)==true);
                if(mod==null) return;
                if(type.FullName=="VFED.MapComponent_FlagshipFight" && method.Name=="DamageFlagship")
                    run.Story(Deserters);
                else
                {
                    string id=mod.PackageId+"/"+type.FullName+"/"+method.Name;
                    if(credits==null) run.TrackModCountdown(id,mod.Name);
                    else run.ModVictory(id,mod.Name,credits.exitToMainMenu);
                }
                return;
            }
        }
    }

    public sealed partial class Wallet
    {
        internal Dictionary<string,string> modVictories=new Dictionary<string,string>();
        internal int bonusPsylinkLevels;
        internal int ImperialLevels => royalAscents+bonusPsylinkLevels;
        private void SaveEndings()
        {
            Scribe_Values.Look(ref bonusPsylinkLevels,"bonusPsylinkLevels");
            Scribe_Collections.Look(ref modVictories,"modVictories",LookMode.Value,LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit) modVictories??=new Dictionary<string,string>();
        }
    }

    public sealed partial class RogueRun
    {
        internal IEnumerable<KeyValuePair<string,string>> OptionalEndings => ModEndings.Discover(wallet);
        internal bool WonOptional(string id) => wallet.modVictories.ContainsKey(id);

        // A custom ship countdown is transient, just like ShipCountdown itself.
        // Wait for winning credits so a cancelled countdown pays nothing.
        private string pendingModId, pendingModName;
        private int pendingModQuest=-1;

        internal void TrackModCountdown(string id,string name,int questId=-1)
        {
            // QuestPart_EndGame increments this same counter for departing passengers.
            launchesSeen=Find.StoryWatcher.statsRecord.colonistsLaunched;
            pendingModId=id;
            pendingModName=name;
            pendingModQuest=questId;
        }

        internal void ClearModCountdown()
        {
            pendingModName=pendingModId=null;
            pendingModQuest=-1;
        }

        internal void FinishModCountdown(Screen_Credits credits)
        {
            string id=pendingModId, name=pendingModName;
            int questId=pendingModQuest;
            ClearModCountdown();
            if(id==null || (questId>=0 && !settled.Add(questId))) return;
            ModVictory(id,name,credits.exitToMainMenu);
        }

        internal void ModVictory(string id,string name,bool exitToMenu)
        {
            if(Live!=this) return;
            bool endsLife=exitToMenu || hero.Dead || hero.Destroyed;
            wallet.modVictories[id]=name;
            wallet.cycle.Ending(name);
            int amount=EarnMP(endsLife ? ModEndings.Reward : ModEndings.ContinuingReward);
            Messages.Message(name+"  ·  +"+amount+" permanent MP.",MessageTypeDefOf.PositiveEvent,false);
            if(endsLife) EndStoryLife(name);
        }

        private void EndStoryLife(string name)
        {
            outcome=name;
            shipEnding=true;
            RecordDeath(hero);
        }
    }
}
