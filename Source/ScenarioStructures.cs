using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        // Reincarnation skips the new-game pages. Supply just their layout choices
        // and leave map generation, resources and pawn placement to the scenario.
        private static void PrepareStartingStructures(Scenario scenario)
        {
            bool prepared=false;
            foreach(var part in scenario.AllParts)
            {
                var type=part.GetType();
                try
                {
                    if(!prepared && type.FullName=="KCSG.ScenPart_AddStartingStructure")
                    {
                        // KCSG checks its starting-pawn page cache even without Prepare Carefully.
                        // Let its own callback clear the last selection and pick from chooseFrom.
                        prepared=true;
                        var setup=type.Assembly.GetType("KCSG.Postfix_Page_ConfigureStartingPawns_PreOpen",true);
                        var callback=AccessTools.Method(setup,"Postfix",Type.EmptyTypes);
                        if(callback==null || !callback.IsStatic) throw new MissingMethodException(setup.FullName,"Postfix");
                        callback.Invoke(null,null);
                    }
                    else if(type.FullName=="VanillaGravshipExpanded.ScenPart_ChooseStartingGravship")
                    {
                        // Match Page_ChooseStartingGravship's default, including modded layouts.
                        var choice=AccessTools.Field(type,"chosenDef");
                        if(choice.GetValue(part)!=null) continue;
                        var tag=(string)AccessTools.Field(type,"tag").GetValue(part);
                        var tags=AccessTools.Field(choice.FieldType,"gravshipTags");
                        var layout=GenDefDatabase.GetAllDefsInDatabaseForDef(choice.FieldType)
                            .FirstOrDefault(d=>(tags.GetValue(d) as IEnumerable<string>)?.Contains(tag)==true);
                        if(layout==null) throw new InvalidOperationException("No starting gravship with tag "+tag);
                        choice.SetValue(part,layout);
                    }
                }
                catch(Exception ex)
                {
                    Log.Warning("[Rim Rogue] Could not prepare "+type.FullName+" for reincarnation. "+ex.GetBaseException().Message);
                }
            }
        }
    }
}
