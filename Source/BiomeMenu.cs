using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private string biomeNotice;
        private bool BiomesUnlocked => wallet!=null && wallet.shipLaunches>0;
        private static readonly HashSet<string> LandingBiomes=new HashSet<string>
        {
            "TemperateForest", "Grasslands", "AridShrubland", "BorealForest", "TropicalRainforest",
            "TemperateSwamp", "Desert", "TropicalSwamp", "ColdBog", "Tundra", "Glowforest",
            "Scarlands", "GlacialPlain", "ExtremeDesert", "LavaField", "IceSheet", "SeaIce"
        };

        private static bool Selectable(BiomeDef biome) => biome!=null && biome.implemented &&
            biome.canBuildBase && !biome.impassable && LandingBiomes.Contains(biome.defName);
        private string LandingSummary
        {
            get
            {
                var b=DefDatabase<BiomeDef>.GetNamedSilentFail(wallet.biome??"");
                if(!Selectable(b)) return "Random location";
                return b.LabelCap.ToString();
            }
        }

        private void ChooseBiome(BiomeDef biome)
        {
            if(!Between || !BiomesUnlocked || (biome!=null && !Selectable(biome)))return;
            wallet.biome=biome?.defName;
        }

        private static string ChooseLanding(GameInitData data,Wallet w)
        {
            // PostWorldGenerate may already have paired a tile with a scenario map
            // generator. Replacing it with a surface tile breaks orbital starts.
            if(data.startingTile.Valid && (data.mapGeneratorDef!=null || Find.Scenario.AllParts.Any(p=>p is ScenPart_ForcedMap)))
            {
                bool hadChoice=w.biome!=null;
                w.biome=null;
                return hadChoice ? "This scenario determines the landing site. Biome selection skipped." : null;
            }
            if(w.shipLaunches>0 && w.biome!=null)
            {
                var biome=DefDatabase<BiomeDef>.GetNamedSilentFail(w.biome);
                if(Selectable(biome))
                {
                    // A random sample of the whole planet can miss rare biomes. Draw from
                    // matching surface tiles without replacement, then check settlement rules.
                    var surface=Find.WorldGrid.Surface;
                    var candidates=new List<int>();
                    for(int i=0;i<surface.TilesCount;i++)
                        if(surface[i].PrimaryBiome==biome)candidates.Add(i);
                    while(candidates.Count>0)
                    {
                        int index=Rand.Range(0,candidates.Count);
                        var tile=surface[candidates[index]].tile;
                        candidates[index]=candidates[candidates.Count-1];
                        candidates.RemoveAt(candidates.Count-1);
                        if(!TileFinder.IsValidTileForNewSettlement(tile,null,false))continue;
                        data.startingTile=tile;
                        w.biome=null;
                        return "Landing biome  ·  "+biome.LabelCap;
                    }
                }
            }
            bool missed=w.biome!=null;
            w.biome=null;
            data.ChooseRandomStartingTile();
            return missed ? "Chosen biome unavailable. Random landing selected for free." : null;
        }

        private sealed partial class BoundaryWindow
        {
            private List<BiomeDef> landings;
            private void Biomes(Rect area)
            {
                if(landings==null)
                    landings=DefDatabase<BiomeDef>.AllDefs.Where(Selectable)
                        .OrderBy(b=>b.label).ToList();
                var random=new Rect(area.x,area.y,214,42);
                if(RogueUI.Button(random,"Random location",true,run.wallet.biome==null))
                    run.ChooseBiome(null);
                RogueUI.Label(new Rect(random.xMax+14,area.y,area.width-random.width-14,44),
                    "All biomes are free. If your chosen biome has no valid site, you’ll land at a random location.",RogueUI.Muted);
                var list=new Rect(area.x,area.y+56,area.width,area.height-56);
                int cols=list.width>=700 ? 2 : 1;
                int rows=(landings.Count+cols-1)/cols;
                float gap=8, step=Mathf.Clamp(Mathf.Floor(list.height/Math.Max(1,rows)),39,50);
                var view=new Rect(0,0,list.width-(rows*step>list.height?18:0),Math.Max(list.height,step*rows));
                float width=(view.width-(cols-1)*gap)/cols;
                Widgets.BeginScrollView(list,ref scroll,view);
                for(int i=0;i<landings.Count;i++)
                {
                    var b=landings[i];
                    bool selected=run.wallet.biome==b.defName;
                    var row=new Rect((i%cols)*(width+gap),(i/cols)*step,width,step-5);
                    Widgets.DrawBoxSolid(row,selected ? new Color32(45,83,83,255) : RogueUI.Panel);
                    if(selected) Widgets.DrawBoxSolid(new Rect(row.x,row.y,4,row.height),RogueUI.Cyan);
                    else Widgets.DrawHighlightIfMouseover(row);
                    float labelWidth=width-(selected ? 108 : 24);
                    RogueUI.Label(new Rect(row.x+12,row.y,labelWidth,row.height),b.LabelCap.ToString().Truncate(labelWidth),
                        selected ? RogueUI.Cyan : Color.white);
                    if(selected) RogueUI.Label(new Rect(row.xMax-92,row.y,80,row.height),"Selected",RogueUI.Cyan,GameFont.Small,TextAnchor.MiddleRight);
                    TooltipHandler.TipRegion(row,b.LabelCap+"\n\n"+b.description);
                    if(!selected && Widgets.ButtonInvisible(row)) run.ChooseBiome(b);
                }
                Widgets.EndScrollView();
            }
        }
    }
}
