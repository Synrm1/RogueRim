using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class Wallet
    {
        private bool hasPawnSettings, selfTend, manualPriorities;
        private HostilityResponseMode hostility;
        private Dictionary<string,int> workPriorities;

        private void SavePawnSettings()
        {
            Scribe_Values.Look(ref hasPawnSettings,"hasPawnSettings");
            Scribe_Values.Look(ref selfTend,"selfTend");
            Scribe_Values.Look(ref hostility,"hostilityResponse");
            Scribe_Values.Look(ref manualPriorities,"manualPriorities");
            Scribe_Collections.Look(ref workPriorities,"workPriorities",LookMode.Value,LookMode.Value);
        }

        internal void RememberPawnSettings(Pawn pawn)
        {
            if(pawn.playerSettings!=null)
            {
                hasPawnSettings=true;
                selfTend=pawn.playerSettings.selfTend;
                hostility=pawn.playerSettings.hostilityResponse;
            }
            var work=pawn.workSettings;
            if(work?.Initialized!=true) return;
            manualPriorities=Find.PlaySettings.useWorkPriorities;
            // In checkbox mode GetPriority reports 3 for every enabled work type.
            // Keep the underlying ranks for players who turn manual priorities back on.
            var ranks=manualPriorities ? null :
                AccessTools.Field(typeof(Pawn_WorkSettings),"priorities")?.GetValue(work) as DefMap<WorkTypeDef,int>;
            workPriorities??=new Dictionary<string,int>();
            foreach(var type in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                if(!pawn.WorkTypeIsDisabled(type))
                    workPriorities[type.defName]=ranks?[type] ?? work.GetPriority(type);
        }

        internal void RestoreWorkMode()
        {
            // The checkbox is colony-wide. Set it before starting pawns take jobs.
            if(workPriorities!=null) Find.PlaySettings.useWorkPriorities=manualPriorities;
        }

        internal void RestorePawnSettings(Pawn pawn)
        {
            if(hasPawnSettings && pawn.playerSettings!=null)
            {
                pawn.playerSettings.selfTend=selfTend && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Doctor);
                if(hostility!=HostilityResponseMode.Attack || !pawn.WorkTagIsDisabled(WorkTags.Violent))
                    pawn.playerSettings.hostilityResponse=hostility;
            }
            if(workPriorities==null || pawn.workSettings==null) return;
            pawn.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
            foreach(var type in DefDatabase<WorkTypeDef>.AllDefsListForReading)
                if(workPriorities.TryGetValue(type.defName,out int rank) && !pawn.WorkTypeIsDisabled(type))
                    pawn.workSettings.SetPriority(type,rank);
        }
    }
}
