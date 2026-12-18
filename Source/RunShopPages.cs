using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueTab
    {
        private List<EventOffer> offers;
        private Map offerMap;
        private List<GeneDef> geneCatalog, foundGenes;
        private string eventGroup = "Weather", geneQuery = "";
        private Vector2 offerScroll, geneScroll;

        private void DrawEvents(Rect rect)
        {
            if (!owner.Here) { RogueUI.Label(rect, "Open the protagonist’s map to request an event.", RogueUI.Muted); return; }
            if (offers == null || offerMap != owner.Hero.Map)
            {
                offerMap = owner.Hero.Map;
                offers = EventOffer.For(offerMap).ToList();
            }
            string[] groups = {"Weather", "Caravans", "Orbital traders", "Psychic pulses", "Quests", "Random events"};
            if (RogueUI.Button(new Rect(0, 0, Math.Min(220, rect.width), 32), eventGroup + "  ▾"))
                Find.WindowStack.Add(new FloatMenu(groups.Select(g => new FloatMenuOption(g, () =>
                { eventGroup = g; offerScroll = Vector2.zero; feedback = ""; })).ToList()));
            var choices = offers.Where(o => o.Group == eventGroup).ToList();
            var view = new Rect(0, 42, rect.width, rect.height - 83);
            var inside = new Rect(0, 0, view.width - 18, Math.Max(view.height, choices.Count * 46));
            Widgets.BeginScrollView(view, ref offerScroll, inside);
            if (choices.Count == 0) RogueUI.Label(new Rect(8, 0, inside.width - 16, 46), "No available " + eventGroup.ToLower() + " for this map.", RogueUI.Muted);
            for (int i = 0; i < choices.Count; i++)
            {
                var offer = choices[i];
                var row = new Rect(0, i * 46, inside.width, 42);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? RogueUI.Panel : RogueUI.Surface);
                RogueUI.Label(new Rect(12, row.y, row.width - 152, 42), offer.Name.Truncate(row.width - 152), Color.white);
                TooltipHandler.TipRegion(row.LeftPart(.6f), offer.Name);
                if (RogueUI.Button(new Rect(row.xMax - 132, row.y + 4, 126, 34), "Call · " + offer.Price + " RP", owner.RP >= offer.Price,
                        hint: "Costs " + offer.Price + " RP when the event starts."))
                    feedback = owner.BuyEvent(offer) ? offer.Name + " started." : "Unavailable under current map conditions. No RP spent.";
            }
            Widgets.EndScrollView();
            RogueUI.Label(new Rect(0, rect.yMax - 36, rect.width, 34), feedback == "" ? "Choose an event type and variant. Each purchase takes effect immediately." : feedback, RogueUI.Muted);
        }

        private void DrawGenes(Rect rect)
        {
            if(owner.ChallengeActive("genes"))
            {
                RogueUI.Label(rect,"Genetic Purity  ·  Purchased genes are disabled for this life.",RogueUI.Gold);
                return;
            }
            float searchWidth = rect.width - RogueUI.ArchogeneWidth - 12;
            RogueUI.ArchogeneHint(rect.xMax, 0, owner);
            string query = Widgets.TextField(new Rect(0, 0, searchWidth, 30), geneQuery);
            if (query == "") RogueUI.Label(new Rect(7, 0, searchWidth - 14, 30), "Search xenogenes", RogueUI.Muted);
            if (geneCatalog == null)
            {
                geneCatalog = DefDatabase<GeneDef>.AllDefs.Where(owner.AllowedGene).OrderBy(ShopFilters.GeneName).ToList();
                geneFilters = new ShopFilters(geneCatalog, true);
            }
            bool changed = geneFilters.Draw(new Rect(0,36,rect.width,30),owner.RP);
            if (changed || foundGenes == null || geneQuery != query)
            {
                geneQuery = query;
                string term = query.Trim();
                foundGenes = geneCatalog.Where(g => geneFilters.Matches(g,owner.GenePrice(g)) &&
                    (ShopFilters.GeneName(g).IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0 ||
                     g.defName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
                geneScroll = Vector2.zero;
            }
            RogueUI.Label(new Rect(0, 68, rect.width, 28), "200 RP per complexity (min 100)  ·  +20% each purchase  ·  +250 RP per archite", RogueUI.Muted);
            RogueUI.EfficiencyBar(new Rect(0,96,rect.width,28),owner,owner.CurrentEfficiency);
            var view = new Rect(0, 130, rect.width, rect.height - 172);
            var inside = new Rect(0, 0, view.width - 18, Math.Max(view.height, foundGenes.Count * 46));
            Widgets.BeginScrollView(view, ref geneScroll, inside);
            int first = Math.Max(0, (int)(geneScroll.y / 46));
            for (int i = first; i < Math.Min(foundGenes.Count, first + (int)(view.height / 46) + 2); i++)
            {
                GeneDef gene = foundGenes[i];
                var row = new Rect(0, i * 46, inside.width, 42);
                Widgets.DrawBoxSolid(row, i % 2 == 0 ? RogueUI.Panel : RogueUI.Surface);
                ShopFilters.GeneIcon(new Rect(5, row.y + 3, 36, 36), gene);
                RogueUI.Label(new Rect(48, row.y, row.width - 302, 42), ShopFilters.GeneName(gene).Truncate(row.width - 302), Color.white);
                RogueUI.Label(new Rect(row.xMax - 245, row.y, 102, 42), gene.biostatCpx + " complexity", RogueUI.Muted);
                TooltipHandler.TipRegion(row.LeftPart(.63f), () => gene.DescriptionFull, gene.shortHash);
                long price = owner.GenePrice(gene);
                var genes = owner.Hero?.genes;
                bool owned = genes?.HasGene(gene) == true;
                bool missing = gene.prerequisite != null && genes?.HasActiveGene(gene.prerequisite) != true;
                string limit = owned || missing ? null : owner.XenogeneLimit(gene);
                string label = owned ? "Already present" : missing ? "Prerequisite" : limit ?? price + " RP";
                if (RogueUI.Button(new Rect(row.xMax - 139, row.y + 4, 133, 34), label, owner.Here && genes != null && !owned && !missing && limit==null && owner.RP >= price,
                    hint: limit!=null ? RogueUI.EfficiencyRule : missing ? "Requires " + gene.prerequisite.label : "Apply this xenogene for the current life."))
                {
                    feedback = owner.BuyGene(gene) ? ShopFilters.GeneName(gene) + " applied." : "Purchase unavailable.";
                }
            }
            if (foundGenes.Count == 0) RogueUI.Label(new Rect(8, 0, inside.width - 16, 40), "No matching xenogenes.", RogueUI.Muted);
            Widgets.EndScrollView();
            RogueUI.Label(new Rect(0, rect.yMax - 36, rect.width, 34), feedback == "" ? "Reincarnation clears xenogenes and resets their prices." : feedback, RogueUI.Muted);
        }
    }
}
