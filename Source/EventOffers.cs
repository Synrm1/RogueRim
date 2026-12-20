using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal sealed partial class EventOffer
    {
        internal readonly string Key,Group,Name,Description,Favorite;
        internal readonly EventGlyph Icon;
        internal readonly int Price,Days;
        internal readonly bool Confirm;
        internal readonly Func<Map,string> Block;
        internal readonly Func<Map,bool> Execute;
        internal readonly Faction SourceFaction;
        internal readonly TraderKindDef Trader;
        internal readonly string PulseTarget;

        private EventOffer(string key,string group,string name,int price,int days,EventGlyph icon,string description,
            Func<Map,string> block,Func<Map,bool> execute,bool confirm=false,string variant=null,Faction faction=null,
            TraderKindDef trader=null,string pulseTarget=null)
        {
            Key=key; Group=group; Name=name; Price=price; Days=days; Description=description; Icon=icon;
            Block=block; Execute=execute; Confirm=confirm; SourceFaction=faction;
            Trader=trader; PulseTarget=pulseTarget;
            Favorite=variant==null ? key : key+"/"+variant;
        }

        internal static IEnumerable<EventOffer> For(Map map)
        {
            yield return Native("distress","People","Distress Signal",100,5,EventGlyph.Distress,
                "A wounded stranger crashes nearby in a transport pod. Rescue them before they die.","RefugeePodCrash");
            yield return Native("wanderer","People","Wanderer",300,10,EventGlyph.Wanderer,
                "A wanderer asks to join your colony. You decide whether to accept.","WandererJoin");
            yield return new EventOffer("specialist","People","Wandering Specialist",500,15,EventGlyph.Specialist,
                "An adult with at least one usable skill at level 13 or higher asks to join.",
                m=>JoinBlock(m,false),m=>RequestJoiner(m,false));
            yield return new EventOffer("family","People","Family Reunion",300,10,EventGlyph.Family,
                "An available living relative of a colonist asks to join. Leaders, hostile and occupied pawns stay away.",
                m=>JoinBlock(m,true),m=>RequestJoiner(m,true));
            yield return new EventOffer("mercs","People","Mercenary Company",300,10,EventGlyph.Mercenaries,
                "Hire a friendly fighting group to defend this map for three days. Survivors then leave.",
                MercenaryBlock,HireMercenaries);

            yield return Native("migration","Wildlife","Animal Migration",75,5,EventGlyph.Migration,
                "A herd passes through a suitable biome. You can hunt or tame animals as they pass.","HerdMigration");
            yield return Native("farm","Wildlife","Farm Animals",150,5,EventGlyph.Livestock,
                "A group of domesticated animals joins. Make sure you have enough food and pen space.","FarmAnimalsWanderIn");
            yield return Native("meteor","Resources","Meteorite",150,5,EventGlyph.Meteorite,
                "A random mineral deposit falls from the sky. The impact can destroy buildings or injure pawns.","MeteoriteImpact",true);
            yield return new EventOffer("precious","Resources","Precious Meteorite",400,15,EventGlyph.Precious,
                "A meteorite of gold, jade, silver, uranium or plasteel strikes a random location. The impact can cause damage.",
                m=>OrePool().Any()?IncidentBlock(FindDef("MeteoriteImpact"),m,false):"No suitable ore",
                m=>new PreciousImpact{def=FindDef("MeteoriteImpact")}.TryExecute(Parameters(FindDef("MeteoriteImpact"),m)),true);
            yield return Native("ambrosia","Resources","Ambrosia Bloom",100,5,EventGlyph.Ambrosia,
                "Sprout a patch of ambrosia on suitable ground. Harvest it once it matures.","AmbrosiaSprout");
            yield return Native("pods","Resources","Resource Pod Crash",150,5,EventGlyph.Pods,
                "Supply pods scatter random items nearby.","ResourcePodCrash");

            yield return Native("raid","Combat","Provocation",50,5,EventGlyph.Raid,
                "Trigger an enemy raid at your storyteller’s current strength. It cannot replace a trial wave.","RaidEnemy",true);
            foreach(var f in Find.FactionManager.AllFactions.Where(f=>!f.IsPlayer && !f.defeated && !f.temporary &&
                !f.def.raidsForbidden && (!f.Hidden || f==Faction.OfMechanoids || f==Faction.OfInsects) && f.HostileTo(Faction.OfPlayer)).OrderBy(f=>f.Name))
                yield return Native("target","Combat","Targeted Provocation · "+f.Name,150,5,EventGlyph.Target,
                    "Provoke a raid from "+f.Name+". All targeted factions share this cooldown.","RaidEnemy",true,f);
            yield return Native("pack","Combat","Manhunter Pack",75,5,EventGlyph.Pack,
                "A pack of maddened animals arrives to hunt people on this map.","ManhunterPack",true);
            yield return Native("bugs","Combat","Infestation",100,5,EventGlyph.Infestation,
                "Start an infestation in suitable terrain. Insects can emerge inside your base.","Infestation",true);
            if(ModsConfig.RoyaltyActive)
                yield return Native("cluster","Combat","Mechanoid Cluster",150,5,EventGlyph.Cluster,
                    "An armed mechanoid cluster lands nearby. It may activate immediately or later.","MechCluster",true);
            yield return Native("allies","Combat","Allied Reinforcements",350,10,EventGlyph.Allies,
                "Call an eligible allied faction for immediate military aid during an attack.","RaidFriendly");
            if(ModsConfig.AnomalyActive)
            {
                yield return Native("stranger","Anomaly","Stranger in the Night",400,15,EventGlyph.Stranger,
                    "A creepjoiner arrives with their usual hidden risks. You decide whether to accept.","CreepJoinerJoin",true);
                yield return Random("void","Void Provocation",100,5,Pool.Void,EventGlyph.Void,
                    "Invite a random major Anomaly threat available at your current level.");
            }
            yield return new EventOffer("pandora","Random events","Pandora’s Box",100,15,EventGlyph.Pandora,
                "Release two positive and two negative events. Major threats are possible. Blocked draws retry when eligible.",
                m=>RogueRun.Live?.BoxPending==true ? "Previous box pending" : PoolBlock(m,Pool.Negative) ?? PoolBlock(m,Pool.Positive),
                m=>RogueRun.Live?.OpenPandora(m)==true,true);

            foreach(var weather in map.Biome.baseWeatherCommonalities.Where(w=>w.commonality>0 && w.weather!=null).Select(w=>w.weather).Distinct().OrderBy(w=>w.label))
                yield return new EventOffer("weather","Weather",weather.LabelCap,50,0,WeatherIcon(weather),
                    "Start a local weather transition. Active forced weather takes priority.",
                    m=>m.weatherDecider.ForcedWeather!=null ? "Weather is forced" : m.weatherManager.curWeather==weather ?
                    "Already active" : weather.temperatureRange.Includes(m.mapTemperature.OutdoorTemp) ? null : "Outside temperature range",
                    m=>{m.weatherManager.TransitionTo(weather);return true;},variant:weather.defName);

            foreach(var f in Find.FactionManager.AllFactionsVisible.Where(f=>!f.IsPlayer && !f.defeated && !f.temporary && !f.HostileTo(Faction.OfPlayer)))
                foreach(var kind in (f.def.caravanTraderKinds??new List<TraderKindDef>()).Where(k=>k!=null).Distinct().OrderBy(k=>k.label))
                    yield return Native("caravan","Caravans",kind.LabelCap+" · "+f.Name,100,0,EventGlyph.Caravan,
                        "Call this trading caravan to the map edge.","TraderCaravanArrival",false,f,kind);
            foreach(var kind in DefDatabase<TraderKindDef>.AllDefs.Where(k=>k.orbital && k.CalculatedCommonality>0).OrderBy(k=>k.label))
                yield return Native("orbital","Orbital traders",kind.LabelCap,200,0,EventGlyph.Orbital,
                    "Call an orbital trader. Use a comms console to trade.","OrbitalTraderArrival",false,null,kind);
            foreach(var gender in new[]{Gender.Female,Gender.Male})
                foreach(bool positive in new[]{true,false})
                {
                    var key=positive?"PsychicSoothe":"PsychicDrone";
                    yield return new EventOffer(key,"Psychic pulses",(positive?"Psychic soothe · ":"Psychic drone · ")+gender.GetLabel(),
                        250,0,positive?EventGlyph.Soothe:EventGlyph.Drone,
                        (positive?"Raise":"Reduce")+" mood for psychically sensitive "+gender.GetLabel()+" pawns on this map.",
                        m=>m.gameConditionManager.ConditionIsActive(GameConditionDefOf.PsychicDrone) ||
                           m.gameConditionManager.ConditionIsActive(GameConditionDefOf.PsychicSoothe) ? "Psychic pulse active" :
                           IncidentBlock(FindDef(key),m,true),m=>Pulse(m,gender,positive),!positive,gender.ToString(),pulseTarget:gender.GetLabel());
                }
            yield return Native("quest","Quests","Random quest offer",50,0,EventGlyph.Quest,
                "Request a new quest using the active storyteller and loaded quest definitions.","GiveQuest_Random");
            foreach(var offer in ExpansionOffers(map))yield return offer;
            yield return Random("positive","Random Positive Event",200,0,Pool.Positive,EventGlyph.Positive,"Trigger one eligible beneficial event.");
            yield return Random("negative","Random Negative Event",100,0,Pool.Negative,EventGlyph.Negative,"Trigger one eligible harmful event, possibly a major threat.");
        }
    }
}
