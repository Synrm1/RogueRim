using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace RimRogue
{
    // Store only the appearance that [NL] Facial Animation itself saves. Never carry
    // a controller, its old pawn, or transient expressions into the new world.
    internal sealed class RememberedFacePart : IExposable
    {
        private string controller, defName;
        private Color color, secondColor;

        public RememberedFacePart() { }

        internal static List<RememberedFacePart> Capture(Pawn pawn)
        {
            List<RememberedFacePart> parts=null;
            foreach(var comp in pawn.AllComps)
            {
                var type=comp.GetType();
                // Emotion and lid overlays use ControllerBaseCompNoSave instead.
                if(type.Namespace!="FacialAnimation" || type.BaseType?.Name!="ControllerBaseComp`2") continue;
                try
                {
                    var name=type.GetProperty("FaceTypeDefName")?.GetValue(comp) as string;
                    if(string.IsNullOrEmpty(name)) continue;
                    var part=new RememberedFacePart { controller=type.FullName, defName=name };
                    if(type.GetProperty("FaceColor")?.GetValue(comp) is Color primary) part.color=primary;
                    if(type.GetProperty("FaceSecondColor")?.GetValue(comp) is Color secondary) part.secondColor=secondary;
                    (parts??=new List<RememberedFacePart>()).Add(part);
                }
                catch(Exception ex) { Warn(type.Name,ex); }
            }
            return parts;
        }

        internal void Apply(Pawn pawn)
        {
            var comp=pawn.AllComps.Find(c=>c.GetType().FullName==controller);
            if(comp==null) return;
            var type=comp.GetType();
            try
            {
                // The controller resolves the name using its own DefDatabase. If a
                // face pack was removed, leave the successor's fallback colors alone.
                var face=type.GetProperty("FaceTypeDefName");
                if(face?.CanWrite!=true || string.IsNullOrEmpty(defName)) return;
                face.SetValue(comp,defName);
                if((string)face.GetValue(comp)!=defName) return;
                type.GetProperty("FaceColor")?.SetValue(comp,color);
                type.GetProperty("FaceSecondColor")?.SetValue(comp,secondColor);
                type.GetMethod("SetDirty",Type.EmptyTypes)?.Invoke(comp,null);
            }
            catch(Exception ex) { Warn(type.Name,ex); }
        }

        private static void Warn(string part,Exception ex) =>
            Log.Warning("[Rim Rogue] Could not transfer Facial Animation part "+part+". "+ex.GetBaseException().Message);

        public void ExposeData()
        {
            Scribe_Values.Look(ref controller,"controller");
            Scribe_Values.Look(ref defName,"faceType");
            Scribe_Values.Look(ref color,"color");
            Scribe_Values.Look(ref secondColor,"secondColor");
        }
    }
}
