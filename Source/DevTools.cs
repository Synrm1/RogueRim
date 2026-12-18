using System;
using System.Globalization;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        internal bool CanDebug => Prefs.DevMode && CanForceReincarnate;

        internal bool CanGrantMP(string text,out int amount)
        {
            if(!int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out amount) || amount<=0 || !CanDebug)
                return false;
            // Leave room for active drawback credits, even after all reservations are refunded.
            long credits=wallet.upgrades.Values.Where(price=>price<0).Sum(price=>-(long)price);
            return (long)wallet.mp+credits+amount<int.MaxValue;
        }

        internal void DebugGrantMP(string text)
        {
            if(!CanGrantMP(text,out int amount)) return;
            wallet.mp+=amount;
            Messages.Message("Added "+amount.ToString("N0")+" permanent MP.",MessageTypeDefOf.PositiveEvent,false);
        }

        private void UnlockEverything()
        {
            foreach(var goal in StoryGoal.All.Where(g=>g.Enabled && !HasEnding(g)))
            {
                bool empire=goal.name=="Royal ascent" && ModEndings.HasEmpire;
                GrantMilestone(goal.name,empire,false);
                wallet.cycle.Ending(empire ? "Empire" : goal.name);
            }
            if(wallet.maximumMiraclePoints==0)
                wallet.miraclePoints=wallet.maximumMiraclePoints=1;
            Messages.Message("Rim Rogue features unlocked for this save.",MessageTypeDefOf.PositiveEvent,false);
        }

        internal void DebugAction(string name)
        {
            if(!CanDebug) return;
            switch(name)
            {
                case "Fill RP": wallet.rp=MP; break;
                case "Unlock everything": UnlockEverything(); break;
                case "Prestige":
                    Find.MainTabsRoot.EscapeCurrentTab(false);
                    outcome="Dev prestige";
                    RecordDeath(hero);
                    if(Between) ApplyPrestige();
                    break;
                case "End life": outcome="Dev mode"; RecordDeath(hero); break;
                case "Empire": Story(ModEndings.Empire); break;
                case "Deserters": Story(ModEndings.Deserters); break;
                default: Story(name); break;
            }
        }
    }

    public sealed partial class RogueTab
    {
        private string devMP="1000";

        private void Dev(Rect r)
        {
            if(!Prefs.DevMode) return;
            var run=owner;
            bool active=run.CanDebug;
            float half=(r.width-8)/2;
            RogueUI.Label(new Rect(0,0,r.width,28),"Developer tools change this save.",RogueUI.Gold);
            devMP=Widgets.TextField(new Rect(0,34,half-124,32),devMP,10);
            bool valid=run.CanGrantMP(devMP,out _);
            if(RogueUI.Button(new Rect(half-118,32,118,36),"Add MP",valid,
                hint:valid ? "Add this exact amount of permanent MP." : "Enter a positive whole number that fits the balance."))
                run.DebugGrantMP(devMP);
            if(RogueUI.Button(new Rect(half+8,32,half,36),"Fill RP",active)) run.DebugAction("Fill RP");
            if(RogueUI.Button(new Rect(0,76,half,36),"Prestige",active))
                ConfirmDev(run,"Prestige","End this life and prestige without meeting the usual requirements?\n\n"+
                    "This clears MP upgrades, sets permanent MP to 500 and opens the between-lives menu. "+
                    "The usual sacrifice bonus and Miracle Points apply. Story milestones stay unlocked."+run.PendingChallengeWarning);
            if(RogueUI.Button(new Rect(half+8,76,half,36),"Unlock everything",active))
                ConfirmDev(run,"Unlock everything","Grant all missing first wins for enabled story endings, including their slots and milestones?\n\n"+
                    "This opens Miracles and Challenges and grants one Miracle Point if you have no capacity. "+
                    "It keeps this life running without awarding story MP, buying upgrades or counting a prestige.");

            RogueUI.Label(new Rect(0,120,r.width,34),"Simulated endings award permanent MP and may end this life.",RogueUI.Cyan);
            var actions=StoryGoal.All.Where(s=>s.Enabled).Select(s=>s.name=="Royal ascent" && ModEndings.HasEmpire ? "Empire" : s.name);
            if(ModEndings.HasDeserters) actions=actions.Append("Deserters");
            int i=0;
            foreach(var name in actions.Append("End life"))
            {
                var rect=new Rect(i%2*(half+8),158+(i/2)*44,half,36);
                i++;
                if(RogueUI.Button(rect,name,active))
                    ConfirmDev(run,name,"Simulate "+name+" in this save?");
            }
        }

        private static void ConfirmDev(RogueRun run,string action,string prompt)
        {
            var dialog=Dialog_MessageBox.CreateConfirmation(prompt,()=>run.DebugAction(action),true,action);
            dialog.forcePause=true;
            Find.WindowStack.Add(dialog);
        }
    }
}
