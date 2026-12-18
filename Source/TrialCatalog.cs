using System;
using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimRogue
{
    internal enum TrialGroup { Combat, Production, Colony, Restriction, Calamity, Mythical, Community }
    internal enum TrialTier { Common, Uncommon, Rare, Legendary, Mythical }
    internal enum TrialRule { Raid, Quantity, Hold, Survive, Deadline }

    // Use the wealth portion of the storyteller calculation for stable offers.
    // Difficulty, adaptation and the incident roll belong to raids only.
    internal static class TrialWealth
    {
        internal const double MaxPoints=4200;
        private static readonly SimpleCurve PointsPerWealth =
            HarmonyLib.AccessTools.Field(typeof(StorytellerUtility),"PointsPerWealthCurve")?.GetValue(null) as SimpleCurve
            // RimWorld 1.7 fallback if the private field changes.
            ?? new SimpleCurve { new CurvePoint(0,0), new CurvePoint(14000,0), new CurvePoint(400000,2400),
                new CurvePoint(700000,3600), new CurvePoint(1000000,4200) };

        // A scale of 0 is the starting workload. At 1 the old maximums apply.
        internal static double Scale(float wealth) =>
            Math.Sqrt(Math.Max(0,Math.Min(1,PointsPerWealth.Evaluate(wealth)/MaxPoints)));
        internal static double Percent(double scale) => 100+150*scale;
        internal static string Bonus(double scale) => (150*scale).ToString("0.#");
        internal static int Round(double value) => (int)Math.Round(value,MidpointRounding.AwayFromZero);
    }

    internal sealed class Trial
    {
        internal readonly string id, title, objective;
        internal readonly TrialGroup group;
        internal readonly TrialTier tier;
        internal readonly TrialRule rule;
        internal readonly int mpTenths, days, target;
        internal readonly bool survival;
        private readonly int maximum;
        internal bool Raid => rule==TrialRule.Raid;
        internal int WaveDays => id=="last" ? 10 : id=="horde" ? 0 : 5;
        internal int FirstRaidPoints(float threat,double scale)
        {
            // Multi-wave trials already use the full storyteller budget. Single raids
            // blend its growth with the stable wealth points of all player homes.
            if(target>1) return TrialWealth.Round(Math.Max(100,threat)*(1+.3*scale));
            int baseline=id=="blood" ? 150 : id=="untouched" ? 200 : id=="scrap" ? 350 : 600;
            double growth=(scale*scale+Math.Max(0,threat-100)/TrialWealth.MaxPoints)/2;
            return TrialWealth.Round(Math.Min(StorytellerUtility.GlobalPointsMax,baseline*(1+12*growth)));
        }
        private int Workload(int start,double scale)
        {
            // Large orders grow a little more slowly in a new colony.
            double fraction=rule==TrialRule.Quantity && maximum>=50 ? Math.Pow(scale,2.5) : scale*scale;
            return TrialWealth.Round(start+(maximum-start)*fraction);
        }
        internal int Target(double scale)
        {
            if(maximum>0 && rule!=TrialRule.Survive) return Workload(target,scale);
            if(rule==TrialRule.Quantity) return Reward(target,TrialWealth.Percent(scale));
            return target;
        }
        internal int Days(double scale)
        {
            // Keep the same recovery window if a consecutive-day objective resets.
            if(rule==TrialRule.Hold) return days+Target(scale)-target;
            if(rule==TrialRule.Survive) return maximum>0 ? Workload(days,scale) : Reward(days,100+60*scale);
            if(rule==TrialRule.Deadline) return Math.Max(1,Reward(days,100-30*scale));
            return days;
        }
        internal int Earnings(double scale) => Reward(mpTenths,TrialWealth.Percent(scale));
        internal static QualityCategory WeaponQuality(double scale) =>
            (QualityCategory)TrialWealth.Round((int)QualityCategory.Excellent*scale);
        internal string Objective(int goal,int duration,QualityCategory weaponQuality)
        {
            string quality=weaponQuality==QualityCategory.Awful ? "any quality" :
                weaponQuality.ToString().ToLowerInvariant()+" quality or better";
            return string.Format(objective,goal,duration,quality,goal==1?"":"s",goal==1?"child":"children");
        }
        internal static readonly int[] Weights={40,30,20,8,2};
        private static readonly int[] Terms={10,15,20,30,60};

        private Trial(TrialGroup group,TrialRule rule,string id,string title,string objective,int mpTenths,int target=0,int days=0,int maximum=0)
        {
            this.group=group; this.rule=rule; this.id=id; this.title=title; this.objective=objective;
            this.mpTenths=mpTenths; this.target=target; this.maximum=maximum;
            tier=group==TrialGroup.Mythical ? TrialTier.Mythical : mpTenths<=50 ? TrialTier.Common :
                mpTenths<=100 ? TrialTier.Uncommon : mpTenths<=150 ? TrialTier.Rare : TrialTier.Legendary;
            this.days=days==0 ? Terms[(int)tier] : days;
            survival=target==0 || id=="last" || id=="wrath";
        }
        internal static readonly Trial[] All={
            new Trial(TrialGroup.Community,TrialRule.Survive,"shepherd","The Shepherd","Keep at least 5 of your current colonists for {1} days without any colonist deaths.",200,0,60),
            new Trial(TrialGroup.Community,TrialRule.Survive,"delegate","The Delegator","Leave all work assignments to companions for {1} days. Stay in a group.",150,0,30),
            new Trial(TrialGroup.Community,TrialRule.Raid,"defense","Strength in Numbers","Defeat 3 raids, 5 days apart. Keep the protagonist out of combat.",250,3,60),
            new Trial(TrialGroup.Community,TrialRule.Quantity,"school","School of Excellence","Have {0} colonists newly reach level 20, each in a different skill.",300,2,120,5),
            new Trial(TrialGroup.Community,TrialRule.Hold,"home","A Place Called Home","Keep at least 10 colonists above 80% mood for {0} consecutive days.",250,5,35,30),
            new Trial(TrialGroup.Community,TrialRule.Quantity,"refuge","No One Left Behind","Rescue and recruit {0} downed outsider{3} unrelated to the colony.",200,1,120,5),
            new Trial(TrialGroup.Community,TrialRule.Quantity,"generation","The Next Generation","Raise {0} {4} to adulthood in the colony.",500,1,300,3),
            new Trial(TrialGroup.Community,TrialRule.Hold,"civilization","Civilization","Keep at least 30 colonists for {0} consecutive days.",500,15,45,60),

            new Trial(TrialGroup.Combat,TrialRule.Raid,"blood","Blood Tribute","Defeat the raiders sent to your home.",40,1),
            new Trial(TrialGroup.Combat,TrialRule.Raid,"scrap","Scrapyard","Defeat a mechanoid raid at home.",75,1),
            new Trial(TrialGroup.Combat,TrialRule.Raid,"untouched","Untouchable","Defeat the raid without the protagonist taking damage.",100,1),
            new Trial(TrialGroup.Combat,TrialRule.Deadline,"base","Extermination","Defeat a hostile settlement.",125,1),
            new Trial(TrialGroup.Combat,TrialRule.Raid,"army","One Man Army","Defeat a large raid at home.",150,1),
            new Trial(TrialGroup.Combat,TrialRule.Raid,"horde","Endless Horde","Defeat 3 raids. Each victory immediately triggers the next wave.",250,3),

            new Trial(TrialGroup.Production,TrialRule.Quantity,"harvest","Stockpiler","Harvest {0:N0} units of edible crops.",30,100,15,5000),
            new Trial(TrialGroup.Production,TrialRule.Quantity,"components","Industrialist","Manufacture {0:N0} components.",50,3,15,75),
            new Trial(TrialGroup.Production,TrialRule.Quantity,"arms","Arms Dealer","Craft {0} weapons of {2}.",75,2,15,10),
            new Trial(TrialGroup.Production,TrialRule.Quantity,"medicine","Pharmaceutical Empire","Produce {0:N0} units of medicine.",100,5,20,200),
            new Trial(TrialGroup.Production,TrialRule.Quantity,"master","Master Craftsman","Craft {0} masterwork or better item{3}.",125,1,30,5),
            new Trial(TrialGroup.Production,TrialRule.Deadline,"legend","Divine Inspiration","Craft a legendary item.",200,1,45),

            new Trial(TrialGroup.Colony,TrialRule.Quantity,"wealth","Prosperity","Increase home colony wealth by {0:N0} silver.",40,1000,15,60000),
            new Trial(TrialGroup.Colony,TrialRule.Hold,"mood","Paradise","Keep average colonist mood above 80% for {0} consecutive days.",75,2,15,12),
            new Trial(TrialGroup.Colony,TrialRule.Quantity,"recruits","Sanctuary","Recruit {0} new colonist{3}.",75,1,30,5),
            new Trial(TrialGroup.Colony,TrialRule.Quantity,"science","Scholarly Pursuits","Generate {0:N0} research points.",100,250,15,10000),
            new Trial(TrialGroup.Colony,TrialRule.Survive,"breaks","Utopia","Avoid all colonist mental breaks for {1} days.",125,0,10,40),
            new Trial(TrialGroup.Colony,TrialRule.Hold,"society","Perfect Society","Keep at least 15 colonists and average mood above 75% for {0} days.",200,5,20,30),

            new Trial(TrialGroup.Restriction,TrialRule.Survive,"drugs","Abstinence","No colonist may consume recreational drugs.",50,0,15),
            new Trial(TrialGroup.Restriction,TrialRule.Survive,"shop","Self-Reliance","All Rogue purchases are disabled.",75,0,15),
            new Trial(TrialGroup.Restriction,TrialRule.Survive,"power","Primitive","Use no powered devices. Switch them off before accepting.",100,0,15),
            new Trial(TrialGroup.Restriction,TrialRule.Survive,"solo","Isolation","Remain the only colonist.",125,0,30),
            new Trial(TrialGroup.Restriction,TrialRule.Survive,"psy","Severed Connection","The protagonist cannot cast psycasts.",150,0,30),
            new Trial(TrialGroup.Restriction,TrialRule.Survive,"flesh","Mortal Flesh","Suspend all purchased Anomaly powers and beneficial traits.",150,0,30),
            new Trial(TrialGroup.Restriction,TrialRule.Survive,"reject","Rejection of the System","Keep all Rogue purchases disabled for {1} days.",250,0,30),

            new Trial(TrialGroup.Calamity,TrialRule.Survive,"night","Eternal Night","Survive an immediate eclipse.",75,0,10),
            new Trial(TrialGroup.Calamity,TrialRule.Survive,"winter","Nuclear Winter","Survive an immediate volcanic winter.",125,0,30),
            new Trial(TrialGroup.Calamity,TrialRule.Survive,"toxic","Contamination","Survive immediate toxic fallout.",150,0,15),
            new Trial(TrialGroup.Calamity,TrialRule.Survive,"drone","Psychic Torment","Survive a severe psychic drone targeting the protagonist’s gender.",150,0,10),
            new Trial(TrialGroup.Calamity,TrialRule.Survive,"flare","Technological Collapse","Survive an immediate solar flare.",175,0,15),
            new Trial(TrialGroup.Calamity,TrialRule.Survive,"apocalypse","Apocalypse","Survive an eclipse, toxic fallout and a solar flare at once.",300,0,15),

            new Trial(TrialGroup.Mythical,TrialRule.Raid,"last","The Last Man Standing","Remain solo for 60 days and defeat 5 raids, 10 days apart.",400,5),
            new Trial(TrialGroup.Mythical,TrialRule.Raid,"wrath","Wrath of the System","Defeat 6 increasingly strong raids, 5 days apart.",500,6,30),
            new Trial(TrialGroup.Mythical,TrialRule.Quantity,"migration","The Great Migration","Abandon this settlement. Found a new one at least 100 tiles away and reach {0:N0} wealth there.",400,100000),
            new Trial(TrialGroup.Mythical,TrialRule.Survive,"mortal","True Mortal","Disable Rogue purchases, psycasts and purchased Anomaly powers for {1} days.",500)
        };
        internal static Trial Get(string id) => id==null ? null : All.FirstOrDefault(t=>t.id==id);
        internal static int Reward(int amount,double percent) => (int)Math.Round(amount*percent/100d,MidpointRounding.AwayFromZero);
    }

    // Stored in this world's game component, never copied into the next life's wallet.
    internal sealed class TrialBoard : IExposable
    {
        internal int next;
        internal List<string> offers=new List<string>();
        internal Dictionary<string,int> cooldowns=new Dictionary<string,int>();
        internal List<TrialState> active=new List<TrialState>();
        public TrialBoard() {}
        public void ExposeData()
        {
            Scribe_Values.Look(ref next,"nextOffer");
            Scribe_Collections.Look(ref offers,"offers",LookMode.Value);
            Scribe_Collections.Look(ref cooldowns,"cooldowns",LookMode.Value,LookMode.Value);
            Scribe_Collections.Look(ref active,"acceptedTrials",LookMode.Deep);
            if(Scribe.mode!=LoadSaveMode.PostLoadInit) return;
            active??=new List<TrialState>();
            active.RemoveAll(a=>a==null || Trial.Get(a.id)==null);
            offers??=new List<string>();
            offers.RemoveAll(id=>Trial.Get(id)==null || active.Any(a=>a.id==id));
            cooldowns??=new Dictionary<string,int>();
        }
    }

    internal sealed class TrialState : IExposable
    {
        internal int start, mapId, origin, wave, nextWave, holdSince=-1, goal=-1, duration;
        internal double scale;
        internal string id;
        internal float progress, wealth, threat, raidPoints;
        internal bool hurt;
        internal QualityCategory weaponQuality=QualityCategory.Excellent;
        internal List<string> priorMastery=new List<string>();
        internal List<string> newMastery=new List<string>();
        internal List<int> rescued=new List<int>();
        internal List<int> conditions=new List<int>(), recruits=new List<int>(), oldHomes=new List<int>();
        internal List<Pawn> raiders=new List<Pawn>();
        public TrialState(){}
        public void ExposeData()
        {
            Scribe_Values.Look(ref id,"active");
            Scribe_Values.Look(ref start,"accepted");
            Scribe_Values.Look(ref mapId,"map");
            Scribe_Values.Look(ref origin,"origin");
            Scribe_Values.Look(ref scale,"wealthScale",-1d);
            if(Scribe.mode==LoadSaveMode.LoadingVars && scale<0)
            {
                // Keep already accepted offers at their original reward multiplier.
                int prior=0;
                Scribe_Values.Look(ref prior,"wealthStep");
                scale=prior/6d;
            }
            Scribe_Values.Look(ref goal,"lockedGoal",-1);
            Scribe_Values.Look(ref duration,"lockedDays");
            if(id=="arms") Scribe_Values.Look(ref weaponQuality,"weaponQuality",QualityCategory.Excellent);
            if(Scribe.mode==LoadSaveMode.LoadingVars && goal<0 && Trial.Get(id) is Trial old)
            {
                // Previously accepted offers only scaled six quantity targets.
                int percent=100;
                Scribe_Values.Look(ref percent,"targetPercent",100);
                goal=old.rule==TrialRule.Quantity && id!="migration" ? Trial.Reward(old.target,percent) : old.target;
                duration=old.days;
            }
            Scribe_Values.Look(ref wave,"wave");
            Scribe_Values.Look(ref nextWave,"nextRaid");
            Scribe_Values.Look(ref holdSince,"holdSince",-1);
            Scribe_Values.Look(ref progress,"progress");
            Scribe_Values.Look(ref wealth,"baseline");
            Scribe_Values.Look(ref threat,"threatScale");
            Scribe_Values.Look(ref raidPoints,"raidPoints");
            Scribe_Values.Look(ref hurt,"hurt");
            Scribe_Collections.Look(ref priorMastery,"priorMastery",LookMode.Value);
            Scribe_Collections.Look(ref newMastery,"newMastery",LookMode.Value);
            Scribe_Collections.Look(ref rescued,"rescued",LookMode.Value);
            Scribe_Collections.Look(ref conditions,"conditions",LookMode.Value);
            Scribe_Collections.Look(ref recruits,"recruits",LookMode.Value);
            Scribe_Collections.Look(ref oldHomes,"previousSites",LookMode.Value);
            Scribe_Collections.Look(ref raiders,"raiders",LookMode.Reference);
            if(Scribe.mode==LoadSaveMode.PostLoadInit)
            {
                priorMastery=priorMastery??new List<string>();
                newMastery=newMastery??new List<string>();
                rescued=rescued??new List<int>();
                conditions=conditions??new List<int>(); recruits=recruits??new List<int>();
                oldHomes=oldHomes??new List<int>(); raiders=raiders??new List<Pawn>();
            }
        }
    }
}
