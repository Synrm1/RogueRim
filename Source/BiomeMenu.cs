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
        // One-time RP prices, charged only once a matching starting site is found.
        private static readonly Dictionary<string,int> BiomePrices=new Dictionary<string,int>
        {
            {"TemperateForest",40}, {"Grasslands",30}, {"AridShrubland",20},
            {"BorealForest",15}, {"TropicalRainforest",10},
            {"TemperateSwamp",0}, {"Desert",0}, {"TropicalSwamp",0},
            {"ColdBog",0}, {"Tundra",0}, {"Glowforest",0}, {"Scarlands",0},
            {"GlacialPlain",0}, {"ExtremeDesert",0}, {"LavaField",0},
            {"IceSheet",0}, {"SeaIce",0}
        };

        private static bool Selectable(BiomeDef biome) => biome!=null && biome.implemented &&
            biome.canBuildBase && !biome.impassable && BiomePrices.ContainsKey(biome.defName);
        private static string BiomePrice(int price) => price>0 ? price+" RP" : "Free";
        private bool CanAffordBiome => !BiomesUnlocked || wallet.biome==null ||
            !BiomePrices.TryGetValue(wallet.biome,out int cost) || cost<=RP;
        private string LandingSummary
        {
            get
            {
                var b=DefDatabase<BiomeDef>.GetNamedSilentFail(wallet.biome??"");
                if(!Selectable(b)) return "Random location";
                return b.LabelCap+"  ·  "+BiomePrice(BiomePrices[b.defName]);
            }
        }

        private void ChooseBiome(BiomeDef biome)
        {
            if(!Between || !BiomesUnlocked || (biome!=null && !Selectable(biome)))return;
            if(biome!=null && BiomePrices[biome.defName]>RP)return;
            wallet.biome=biome?.defName;
        }

        private static string ChooseLanding(GameInitData data,Wallet w)
        {
            if(w.shipLaunches>0 && w.biome!=null)
            {
                var biome=DefDatabase<BiomeDef>.GetNamedSilentFail(w.biome);
                if(Selectable(biome) && BiomePrices[w.biome]<=w.rp)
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
                        int price=BiomePrices[w.biome];
                        if(price>0)w.rp-=price;
                        w.biome=null;
                        return biome.LabelCap+"  ·  "+(price>0 ? price+" RP spent." : "Free landing.");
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
                        .OrderByDescending(b=>BiomePrices[b.defName]).ThenBy(b=>b.label).ToList();
                var random=new Rect(area.x,area.y,214,42);
                if(RogueUI.Button(random,"Random location  ·  Free",true,run.wallet.biome==null))
                    run.ChooseBiome(null);
                RogueUI.Label(new Rect(random.xMax+14,area.y,area.width-random.width-14,44),
                    "You pay RP once when you land. If the chosen biome has no valid site, you land at a random location for free.",RogueUI.Muted);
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
                    int price=BiomePrices[b.defName];
                    bool selected=run.wallet.biome==b.defName;
                    int need=price-run.RP;
                    var row=new Rect((i%cols)*(width+gap),(i/cols)*step,width,step-5);
                    Widgets.DrawBoxSolid(row,selected ? new Color32(45,83,83,255) : RogueUI.Panel);
                    if(selected) Widgets.DrawBoxSolid(new Rect(row.x,row.y,4,row.height),RogueUI.Cyan);
                    else if(need<=0) Widgets.DrawHighlightIfMouseover(row);
                    RogueUI.Label(new Rect(row.x+12,row.y,width-173,row.height),b.LabelCap.ToString().Truncate(width-173),
                        selected ? RogueUI.Cyan : need>0 ? RogueUI.Muted : Color.white);
                    RogueUI.Label(new Rect(row.xMax-158,row.y,148,row.height),need>0 ? "Need "+need+" more RP" : BiomePrice(price),
                        price==0 ? RogueUI.Cyan : RogueUI.Gold,GameFont.Small,TextAnchor.MiddleRight);
                    TooltipHandler.TipRegion(row,b.LabelCap+"  ·  "+BiomePrice(price)+"\n\n"+b.description);
                    if(!selected && need<=0 && Widgets.ButtonInvisible(row)) run.ChooseBiome(b);
                }
                Widgets.EndScrollView();
            }
        }
    }
}
