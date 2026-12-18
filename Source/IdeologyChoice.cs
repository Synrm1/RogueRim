using System;
using System.IO;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        // This reference stays in the departing world, even if the protagonist's body is gone.
        private Ideo departingIdeo;
        private Ideo CurrentIdeology => departingIdeo ?? hero?.Ideo;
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
            picker.layer=WindowLayer.Dialog;
            picker.forcePause=true;
            Find.WindowStack.Add(picker);
        }

        private bool IdeologyFileReady()
        {
            if(!ModsConfig.IdeologyActive || nextIdeoFile.NullOrEmpty()) return true;
            if(Path.GetFileName(nextIdeoFile)==nextIdeoFile && File.Exists(GenFilePaths.AbsPathForIdeo(nextIdeoFile))) return true;
            Messages.Message("The selected ideology file is missing. Load another ideology or reset the selection.",MessageTypeDefOf.RejectInput,false);
            return false;
        }

        private bool PrepareIdeology(out IdeologyTransfer transfer)
        {
            transfer=null;
            if(!ModsConfig.IdeologyActive) return true;
            if(!nextIdeoFile.NullOrEmpty())
            {
                transfer=new IdeologyTransfer { path=GenFilePaths.AbsPathForIdeo(nextIdeoFile) };
                return true;
            }
            var source=CurrentIdeology;
            if(source==null) return true;

            // Use RimWorld's portable format to exclude pawns, relics and other old-world
            // references. Do not overwrite an ideology the player saved or add to their list.
            transfer=new IdeologyTransfer {
                temporary=true, originalName=source.fileName,
                points=source.development?.points??0, reforms=source.development?.reformCount??0
            };
            try
            {
                transfer.path=Path.Combine(Path.GetTempPath(),"RimRogue-"+Guid.NewGuid().ToString("N")+".rid");
                GameDataSaveLoader.SaveIdeo(source,transfer.path);
                if(File.Exists(transfer.path) && new FileInfo(transfer.path).Length>0) return true;
            }
            catch(Exception ex) { Log.Warning("[Rim Rogue] Could not preserve ideology. "+ex.Message); }
            finally { source.fileName=transfer.originalName; }
            transfer.Cleanup();
            Messages.Message("Could not save your current ideology. Try again or load a different ideology.",MessageTypeDefOf.RejectInput,false);
            return false;
        }

        private sealed class IdeologyTransfer
        {
            internal string path, originalName;
            internal bool temporary;
            internal int points, reforms;

            internal void Cleanup()
            {
                if(!temporary || path==null) return;
                try { File.Delete(path); path=null; }
                catch(Exception ex) { Log.Warning("[Rim Rogue] Could not remove temporary ideology. "+ex.Message); }
            }

            internal Ideo Load()
            {
                // Reload after world generation so the ideology and precepts have fresh IDs.
                Ideo saved;
                try
                {
                    if(!GameDataSaveLoader.TryLoadIdeo(path,out saved) || saved==null) return null;
                }
                finally { Cleanup(); }
                var chosen=IdeoGenerator.InitLoadedIdeo(saved);
                var manager=Find.IdeoManager;
                if(temporary)
                {
                    chosen.fileName=originalName;
                    // RimWorld's external format omits development progress.
                    if(chosen.development!=null)
                    {
                        chosen.development.points=points;
                        chosen.development.reformCount=reforms;
                    }
                }
                else manager.classicMode=false;
                Faction.OfPlayer.ideos.SetPrimary(chosen);
                foreach(var other in manager.IdeosListForReading) other.initialPlayerIdeo=false;
                chosen.initialPlayerIdeo=true;
                manager.Add(chosen);
                manager.RemoveUnusedStartingIdeos();
                return chosen;
            }
        }

        private sealed partial class BoundaryWindow
        {
            private void IdeologyChoice(Rect row)
            {
                bool chosen=!run.nextIdeoFile.NullOrEmpty();
                float width=Mathf.Min(158,row.width-(chosen ? 82 : 0));
                if(RogueUI.Button(new Rect(row.x,row.y,width,row.height),chosen ? "Change ideology" : "Load ideology",
                    hint:"Choose a saved ideology instead of keeping your current one.")) run.PickIdeology();
                float space=row.width-width-16-(chosen ? 82 : 0);
                if(space>50)
                {
                    var label=new Rect(row.x+width+10,row.y,space,row.height);
                    string name=chosen ? run.nextIdeoName??run.nextIdeoFile :
                        run.CurrentIdeology==null ? "Scenario default" : "Keep "+run.CurrentIdeology.name;
                    RogueUI.Label(label,name.Truncate(space),chosen ? RogueUI.Cyan : RogueUI.Muted);
                    TooltipHandler.TipRegion(label,chosen ? name+"\n"+run.nextIdeoFile+".rid" : name);
                }
                if(chosen && RogueUI.Button(new Rect(row.xMax-76,row.y,76,row.height),"Reset"))
                    run.nextIdeoFile=run.nextIdeoName=null;
            }
        }
    }
}
