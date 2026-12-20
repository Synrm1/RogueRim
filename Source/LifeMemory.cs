using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    // Only character data belongs here. A Thing, faction, map or relationship
    // from the previous game would carry references to a discarded world.
    public sealed class LifeMemory : IExposable
    {
        public Name name;
        private Gender gender;
        private long age, chronologicalAge;
        private DevelopmentalStage stage;
        private BackstoryDef childhood, adulthood;
        private BodyTypeDef body;
        private HeadTypeDef head;
        private HairDef hair;
        private BeardDef beard;
        private Color hairColor, skinColor;
        private List<RememberedFacePart> faceParts;
        private XenotypeDef xenotype;
        private string xenotypeName;
        private List<GeneDef> endogenes;
        private List<RememberedSkill> skills;
        private List<RememberedTrait> traits;

        private List<AbilityDef> powers;
        internal bool touched;
        public LifeMemory() { }

        public LifeMemory(Pawn p)
        {
            powers = p.abilities?.abilities.Where(a => RogueRun.Anomaly(a.def)).Select(a => a.def).ToList();
            touched = p.health.hediffSet.hediffs.Any(h=>h.def.defName == "VoidTouched");
            name = p.Name;
            gender = p.gender;
            age = p.ageTracker.AgeBiologicalTicks;
            chronologicalAge = p.ageTracker.AgeChronologicalTicks;
            stage = p.DevelopmentalStage;
            childhood = p.story.Childhood;
            adulthood = p.story.Adulthood;
            head = p.story.headType;
            body = p.story.bodyType;
            hair = p.story.hairDef;
            beard = p.style?.beardDef;
            hairColor = p.story.HairColor;
            skinColor = p.story.SkinColorBase;
            faceParts = RememberedFacePart.Capture(p);
            if (p.genes != null)
            {
                xenotype = p.genes.Xenotype;
                xenotypeName = p.genes.xenotypeName;
                endogenes = p.genes.Endogenes.Select(g => g.def).ToList();
            }
            skills = p.skills.skills.Select(s => new RememberedSkill(s)).ToList();
            if (p.genes != null)
                foreach (var gene in p.genes.Xenogenes.Where(g => g.Active && g.def.passionMod != null))
                {
                    var record = skills.FirstOrDefault(s => s.Def == gene.def.passionMod.skill);
                    if (record != null) record.Passion = gene.NewPassionForOnRemoval(p.skills.GetSkill(record.Def));
                }
            traits = p.story.traits.allTraits.Where(t => t.sourceGene == null || p.genes.Endogenes.Contains(t.sourceGene)).Select(t => new RememberedTrait(t)).ToList();
        }

        // A checkpoint can outlive the pawn reference if the body was destroyed.
        internal string DescribeTrait(string description)
        {
            string With(string key, string value) => description
                .Replace("[PAWN_" + key + "]", value).Replace("{PAWN_" + key + "}", value);
            string who = name?.ToStringShort ?? "Protagonist";
            description = With("nameDef", who);
            description = With("nameIndef", who);
            description = With("pronoun", gender.GetPronoun());
            description = With("objective", gender.GetObjective());
            return With("possessive", gender.GetPossessive());
        }

        internal IEnumerable<SkillDef> Skills => skills.Select(s => s.Def).Where(d => d != null);
        internal int SkillLevel(SkillDef def) => skills.First(s => s.Def == def).Level;
        internal void RestorePeakLevels(Wallet w)
        {
            foreach(var skill in skills) skill.RestorePeak(w);
        }
        internal Passion BasePassion(SkillDef def) => skills.First(s => s.Def == def).Passion;
        internal void RemoveImprint(SkillDef skill, Passion prior, Passion applied)
        {
            var record = skills.FirstOrDefault(s => s.Def == skill);
            if (record != null && record.Passion == applied) record.Passion = prior;
        }

        internal IEnumerable<GeneDef> Genes => endogenes ?? Enumerable.Empty<GeneDef>();
        internal bool HasPower(AbilityDef d) => powers?.Contains(d) == true;
        internal void RestoreInnateTraits(Wallet w)
        {
            // Events can give vanilla traits and the shop can sell modded traits.
            // Only the original and growth traits belong here. ApplyUpgrades
            // restores the selected MP and Shard traits independently.
            traits.RemoveAll(t=>!t.FromGene);
            traits.AddRange(w.innateTraits);
        }
        internal void Prepare(Wallet w)
        {
            age = w.firstAge;
            chronologicalAge = w.firstChrono;
            stage = w.firstStage;
            var paid = new HashSet<string>(w.UpgradeKeys);
            endogenes?.RemoveAll(g=>g != null && paid.Contains("g/"+g.defName));
            RestoreInnateTraits(w);
            traits.RemoveAll(t=>t.Purchased(paid));
            powers?.RemoveAll(a=>paid.Contains("a/"+a.defName) || (a.defName=="VoidTerror" && touched));
            if (paid.Contains("v/VoidTouched")) touched = false;
        }

        [System.ThreadStatic] internal static bool generatingSuccessor;

        // Challenges borrow a life. Preserve the best raw skill progress and any
        // innate powers that were deliberately omitted from the temporary pawn.
        internal void RestoreSuppressed(LifeMemory prior,bool skillsPaused,bool powersPaused)
        {
            if(prior==null)return;
            if(skillsPaused)
                foreach(var previous in prior.skills)
                    skills.FirstOrDefault(s=>s.Def==previous.Def)?.KeepBest(previous);
            if(!powersPaused)return;
            touched|=prior.touched;
            if(prior.powers!=null)
                powers=(powers ?? new List<AbilityDef>()).Concat(prior.powers).Where(d=>d!=null).Distinct().ToList();
        }

        public Pawn CreateSuccessor(bool naked = true, Ideo startingIdeo = null) =>
            CreateSuccessor(naked,startingIdeo,false,false);

        internal Pawn CreateSuccessor(bool naked,Ideo startingIdeo,bool skillsPaused,bool powersPaused)
        {
            var request = StartingPawnUtility.GetGenerationRequest(0);
            if (startingIdeo != null) request.FixedIdeo = startingIdeo;
            request.FixedGender = gender;
            request.ExcludeBiologicalAgeRange = null;
            request.BiologicalAgeRange = null;
            request.FixedBiologicalAge = age / (float)GenDate.TicksPerYear;
            request.FixedChronologicalAge = chronologicalAge / (float)GenDate.TicksPerYear;
            request.AllowedDevelopmentalStages = stage;
            request.ForceGenerateNewPawn = true;
            request.AllowAddictions = false;
            request.ForcedXenotype = xenotype;
            StartingPawnUtility.SetGenerationRequest(0, request);
            Pawn p;
            // Companions were generated by the scenario before this single reroll.
            generatingSuccessor = true;
            try { p = StartingPawnUtility.RandomizeInPlace(Find.GameInitData.startingAndOptionalPawns[0]); }
            finally { generatingSuccessor = false; }
            p.Name = name;
            p.ageTracker.AgeBiologicalTicks = age;
            p.ageTracker.AgeChronologicalTicks = chronologicalAge;
            p.story.Childhood = childhood;
            p.story.Adulthood = adulthood;

            // Removing a gene-granted trait also removes its source gene. Clear
            // the generated pawn's traits before restoring inherited endogenes.
            foreach (var trait in p.story.traits.allTraits.ToList()) p.story.traits.RemoveTrait(trait);
            if (endogenes != null && p.genes != null)
            {
                foreach (var gene in p.genes.GenesListForReading.ToList())
                    p.genes.RemoveGene(gene);
                if (xenotype != null) p.genes.SetXenotypeDirect(xenotype);
                p.genes.xenotypeName = xenotypeName;
                foreach (var gene in endogenes.Where(g => g != null)) p.genes.AddGene(gene, false);
            }
            foreach (var memory in traits) if(!powersPaused || !memory.AnomalyBenefit) memory.Apply(p);
            p.Notify_DisabledWorkTypesChanged();
            foreach (var memory in skills) memory.Apply(p,skillsPaused);

            p.story.bodyType = body;
            p.story.headType = head;
            p.story.hairDef = hair;
            p.story.HairColor = hairColor;
            p.story.SkinColorBase = skinColor;
            if (p.style != null && beard != null) p.style.beardDef = beard;
            if (faceParts != null)
                foreach (var part in faceParts) part?.Apply(p);
            if (!powersPaused && ModsConfig.AnomalyActive)
            {
                if (touched) p.health.AddHediff(DefDatabase<HediffDef>.GetNamed("VoidTouched"));
                if (powers != null) foreach (var d in powers)
                    if (d != null && p.abilities.GetAbility(d) == null) p.abilities.GainAbility(d);
            }
            if (!naked) return p;
            p.apparel.DestroyAll();
            p.equipment.DestroyAllEquipment();
            p.inventory.innerContainer.ClearAndDestroyContents();
            Find.GameInitData.startingPossessions[p] = new List<ThingDefCount>();
            return p;
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref powers,"powers",LookMode.Def);
            Scribe_Values.Look(ref touched,"touched");
            Scribe_Deep.Look(ref name, "name");
            Scribe_Values.Look(ref gender, "gender");
            Scribe_Values.Look(ref age, "age");
            Scribe_Values.Look(ref chronologicalAge, "chronologicalAge");
            Scribe_Values.Look(ref stage, "stage");
            Scribe_Defs.Look(ref childhood, "childhood");
            Scribe_Defs.Look(ref adulthood, "adulthood");
            Scribe_Defs.Look(ref body, "body");
            Scribe_Defs.Look(ref head, "head");
            Scribe_Defs.Look(ref hair, "hair");
            Scribe_Defs.Look(ref beard, "beard");
            Scribe_Values.Look(ref hairColor, "hairColor");
            Scribe_Values.Look(ref skinColor, "skinColor");
            Scribe_Collections.Look(ref faceParts, "facialAnimationParts", LookMode.Deep);
            Scribe_Defs.Look(ref xenotype, "xenotype");
            Scribe_Values.Look(ref xenotypeName, "xenotypeName");
            Scribe_Collections.Look(ref endogenes, "endogenes", LookMode.Def);
            Scribe_Collections.Look(ref skills, "skills", LookMode.Deep);
            Scribe_Collections.Look(ref traits, "traits", LookMode.Deep);
        }
    }

    public sealed class RememberedSkill : IExposable
    {
        private SkillDef def;
        private int level;
        private Passion passion;
        private float xp;
        public SkillDef Def => def;
        internal int Level => level;
        public Passion Passion { get => passion; set => passion = value; }
        public RememberedSkill() { }
        public RememberedSkill(SkillRecord s)
        {
            def = s.def;
            level = s.levelInt; // Raw level excludes gene aptitude and disabled-work masking.
            passion = s.passion;
            xp = s.xpSinceLastLevel;
        }
        internal void KeepBest(RememberedSkill previous)
        {
            if(level>previous.level || (level==previous.level && xp>=previous.xp))return;
            level=previous.level;
            xp=previous.xp;
        }
        internal void RestorePeak(Wallet w)
        {
            int peak=w.RecordPeak(def,level);
            if(peak<=level) return;
            // Partial XP belongs to the lower level. Keep it only if the level stayed the same.
            level=peak;
            xp=0;
        }
        public void Apply(Pawn p,bool reset=false)
        {
            if (def == null) return;
            var s = p.skills.GetSkill(def);
            s.Level = reset ? 0 : level;
            s.passion = passion;
            s.xpSinceLastLevel = reset ? 0 : xp;
            s.xpSinceMidnight = 0;
        }
        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref level, "level");
            Scribe_Values.Look(ref passion, "passion");
            Scribe_Values.Look(ref xp, "xp");
        }
    }

    public sealed class RememberedTrait : IExposable
    {
        private TraitDef def;
        private int degree;
        private bool forced;
        private GeneDef gene;
        internal TraitDef Def => def;
        internal bool FromGene => gene != null;
        internal bool AnomalyBenefit => !FromGene && RogueRun.Anomaly(def) &&
            def.degreeDatas.Any(d=>d.degree==degree && RogueRun.TraitPrice(def,d)>0);
        internal bool Purchased(HashSet<string> paid) => gene != null ? paid.Contains("g/"+gene.defName) :
            def != null && paid.Contains("t/"+def.defName+"/"+degree);
        public RememberedTrait() { }
        public RememberedTrait(Trait t)
        {
            def = t.def;
            degree = t.Degree;
            forced = t.ScenForced;
            gene = t.sourceGene?.def;
        }
        public void Apply(Pawn p)
        {
            if (def == null || (gene != null && p.genes?.GetGene(gene) == null)) return;
            if (gene != null && p.story.traits.allTraits.Any(t=>t.def==def && t.sourceGene?.def==gene)) return;
            var trait = new Trait(def, degree, forced);
            if (gene != null) trait.sourceGene = p.genes?.GetGene(gene);
            p.story.traits.GainTrait(trait, true);
        }
        public void ExposeData()
        {
            Scribe_Defs.Look(ref def, "def");
            Scribe_Values.Look(ref degree, "degree");
            Scribe_Values.Look(ref forced, "forced");
            Scribe_Defs.Look(ref gene, "gene");
        }
    }
}
