using System.IO;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        // This is a one-life choice on the departing run, never a permanent wallet upgrade.
        private string nextIdeoFile, nextIdeoName;

        private void PickIdeology()
        {
            if(!Between || !ModsConfig.IdeologyActive) return;
            var picker=new Dialog_IdeoList_Load(ideo=>
            {
                if(!Between || ideo==null || ideo.fileName.NullOrEmpty()) return;
                nextIdeoFile=ideo.fileName;
                nextIdeoName=ideo.name;
            });
            picker.layer=WindowLayer.Super;
            picker.forcePause=true;
            Find.WindowStack.Add(picker);
        }

        private bool IdeologyFileReady()
        {
            if(!ModsConfig.IdeologyActive || nextIdeoFile.NullOrEmpty()) return true;
            if(Path.GetFileName(nextIdeoFile)==nextIdeoFile && File.Exists(GenFilePaths.AbsPathForIdeo(nextIdeoFile))) return true;
            Messages.Message("The selected ideology file is missing. Load another ideology or clear the selection.",MessageTypeDefOf.RejectInput,false);
            return false;
        }

        private static Ideo LoadStartingIdeology(string file)
        {
            if(file.NullOrEmpty()) return null;
            // Reload in the new world so the ideology and its precepts receive fresh IDs.
            if(!GameDataSaveLoader.TryLoadIdeo(GenFilePaths.AbsPathForIdeo(file),out var saved) || saved==null) return null;
            var chosen=IdeoGenerator.InitLoadedIdeo(saved);
            var manager=Find.IdeoManager;
            manager.classicMode=false;
            Faction.OfPlayer.ideos.SetPrimary(chosen);
            foreach(var other in manager.IdeosListForReading) other.initialPlayerIdeo=false;
            chosen.initialPlayerIdeo=true;
            manager.Add(chosen);
            manager.RemoveUnusedStartingIdeos();
            return chosen;
        }

        private sealed partial class BoundaryWindow
        {
            private void IdeologyChoice(Rect row)
            {
                bool chosen=!run.nextIdeoFile.NullOrEmpty();
                float width=Mathf.Min(158,row.width-(chosen ? 82 : 0));
                if(RogueUI.Button(new Rect(row.x,row.y,width,row.height),chosen ? "Change ideology" : "Load ideology",
                    hint:"Use a saved RimWorld ideology for your next life only.")) run.PickIdeology();
                float space=row.width-width-16-(chosen ? 82 : 0);
                if(space>50)
                {
                    var label=new Rect(row.x+width+10,row.y,space,row.height);
                    string name=chosen ? run.nextIdeoName??run.nextIdeoFile : "Scenario default";
                    RogueUI.Label(label,name.Truncate(space),chosen ? RogueUI.Cyan : RogueUI.Muted);
                    TooltipHandler.TipRegion(label,chosen ? name+"\n"+run.nextIdeoFile+".rid" : "Use the usual starting ideology.");
                }
                if(chosen && RogueUI.Button(new Rect(row.xMax-76,row.y,76,row.height),"Clear"))
                    run.nextIdeoFile=run.nextIdeoName=null;
            }
        }
    }
}
