using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private const int LegacyPassionCost = 25;
        private Dictionary<SkillDef, Passion> priorPassions = new Dictionary<SkillDef, Passion>();
        private static int PassionPrice(Passion tier) => tier == Passion.Major ? 500 : tier == Passion.Minor ? 100 : 0;

        private int Reserved(SkillDef def) => wallet.passions.Contains(def) ? LegacyPassionCost :
            wallet.purchased.TryGetValue(def, out var tier) ? PassionPrice(tier) : 0;

        private Passion Natural(SkillDef skill) => memory != null ? memory.BasePassion(skill) :
            priorPassions.TryGetValue(skill, out var prior) ? prior : hero.skills.GetSkill(skill).passion;

        private Passion AppliedPassion(SkillDef skill, Passion natural)
        {
            if (wallet.passions.Contains(skill)) return natural == Passion.None ? Passion.Minor : Passion.Major;
            return wallet.purchased.TryGetValue(skill, out var tier) && tier > natural ? tier : natural;
        }

        private void ApplyImprints(Pawn pawn)
        {
            foreach (var skill in pawn.skills.skills)
            {
                var tier = AppliedPassion(skill.def, skill.passion);
                if (tier == skill.passion) continue;
                priorPassions[skill.def] = skill.passion;
                skill.passion = tier;
            }
        }

        private void SetPassion(SkillDef def, Passion tier)
        {
            if (changingWorld || (!openingPending && memory == null)) return;
            var natural = Natural(def);
            int reserved = Reserved(def);
            if (tier == Passion.None && reserved == 0) return;
            if (tier != Passion.None && (tier <= AppliedPassion(def, natural) || PassionPrice(tier) - reserved > MP)) return;
            wallet.passions.Remove(def);
            if (tier == Passion.None) wallet.purchased.Remove(def);
            else wallet.purchased[def] = tier;
            wallet.rp = Math.Min(wallet.rp, MP);
            if (memory != null) return;
            if (tier == Passion.None) priorPassions.Remove(def);
            else priorPassions[def] = natural;
            hero.skills.GetSkill(def).passion = AppliedPassion(def, natural);
        }
    }
}
