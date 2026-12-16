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
        internal const int Reward=1000, DeserterReward=3000;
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

        internal static void Signal(RogueRun run,QuestScriptDef d)
        {
            if(run==null || d==null) return;
            if(d.defName=="EndGame_RoyalAscent") run.Story("Royal ascent");
            else if(Branch(d.defName)) run.Story(d.defName);
            else if(Optional(d)) run.ModVictory(Remember(d),known[d.defName]);
        }

        // Some code-only victories have neither a quest nor an EndGame node.
        // Only attribute a direct call from a loaded mod. Stop at a vanilla
        // countdown or quest part, even if a mod initiated the surrounding tick.
        internal static void DirectVictory()
        {
            var run=RogueRun.Live;
            if(run==null) return;
            foreach(var frame in new StackTrace(false).GetFrames())
            {
                var method=frame.GetMethod();
                var type=method?.DeclaringType;
                if(type==typeof(ShipCountdown) && method.Name=="InitiateCountdown") continue;
                if(type==null || type.Assembly==typeof(ModEndings).Assembly || type==typeof(Screen_Credits) ||
                    type==typeof(WindowStack) || type==typeof(Window) || type==typeof(GameVictoryUtility)) continue;
                if(type.Assembly==typeof(Quest).Assembly) return;
                var mod=LoadedModManager.RunningModsListForReading.FirstOrDefault(m=>!m.IsOfficialMod && m.assemblies?.loadedAssemblies?.Contains(type.Assembly)==true);
                if(mod==null) return;
                if(type.FullName=="VFED.MapComponent_FlagshipFight" && method.Name=="DamageFlagship")
                    run.Story(Deserters);
                else run.ModVictory(mod.PackageId+"/"+type.FullName+"/"+method.Name,mod.Name);
                return;
            }
        }
    }

    public sealed partial class Wallet
    {
        internal Dictionary<string,string> modVictories=new Dictionary<string,string>();
        internal int deserterWins;
        internal int ImperialLevels => royalAscents-deserterWins;
        private void SaveEndings()
        {
            Scribe_Values.Look(ref deserterWins,"deserterWins");
            Scribe_Collections.Look(ref expandedCasts,"expandedPsycasts",LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit) expandedCasts??=new List<string>();
            Scribe_Collections.Look(ref modVictories,"modVictories",LookMode.Value,LookMode.Value);
            if(Scribe.mode==LoadSaveMode.PostLoadInit) modVictories??=new Dictionary<string,string>();
        }
    }

    public sealed partial class RogueRun
    {
        internal IEnumerable<KeyValuePair<string,string>> OptionalEndings => ModEndings.Discover(wallet);
        internal bool WonOptional(string id) => wallet.modVictories.ContainsKey(id);

        internal void ModVictory(string id,string name)
        {
            if(Live!=this) return;
            wallet.modVictories[id]=name;
            int amount=EarnMP(ModEndings.Reward);
            Messages.Message(name+"  ·  +"+amount+" permanent MP.",MessageTypeDefOf.PositiveEvent,false);
            EndStoryLife(name);
        }

        private void EndStoryLife(string name)
        {
            outcome=name;
            shipEnding=true;
            RecordDeath(hero);
        }
    }
}
