using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimRogue
{
    // Build each selector from the actual catalog so excluded definitions, absent DLC
    // and third-party categories do not require special cases.
    internal sealed class ShopFilters
    {
        private readonly Dictionary<Def,string[]> groups = new Dictionary<Def,string[]>();
        private readonly List<string> categories, sources, complexities;
        private string category, source, complexity;
        private bool affordable, dirty;
        private decimal? lastBudget;

        // A saved view needs only the choices, not another copy of the entire mod catalog.
        internal struct Selection
        {
            internal string category, source, complexity;
            internal bool affordable;
        }

        internal Selection Capture() => new Selection {
            category=category, source=source, complexity=complexity, affordable=affordable
        };

        internal void Restore(Selection saved,decimal budget)
        {
            category=categories.Contains(saved.category) ? saved.category : null;
            source=sources.Contains(saved.source) ? saved.source : null;
            complexity=complexities?.Contains(saved.complexity)==true ? saved.complexity : null;
            affordable=saved.affordable;
            lastBudget=budget;
            dirty=false;
        }

        internal ShopFilters(IEnumerable<Def> catalog, bool genes)
        {
            foreach (var d in catalog) groups[d] = Groups(d).Distinct().ToArray();
            categories = groups.Values.SelectMany(names => names).Distinct().OrderBy(n => n).ToList();
            sources = groups.Keys.Select(Source).Distinct().OrderBy(n => n).ToList();
            if (genes) complexities = groups.Keys.OfType<GeneDef>().Select(g => g.biostatCpx)
                .Distinct().OrderBy(c => c).Select(c => c + " complexity").ToList();
        }

        private static string Source(Def d) => d.modContentPack?.Name ?? "Other";
        private static IEnumerable<string> Groups(Def d)
        {
            if (d is GeneDef gene && gene.displayCategory != null)
            {
                yield return gene.displayCategory.LabelCap.ToString();
                yield break;
            }
            if (d is ThingDef item && !item.thingCategories.NullOrEmpty())
            {
                foreach (var cat in item.thingCategories)
                {
                    if (cat == null) continue;
                    var main = cat;
                    while (main.parent?.parent != null) main = main.parent;
                    yield return main.LabelCap.ToString();
                    if (cat != main) yield return main.LabelCap + " / " + cat.LabelCap;
                }
                yield break;
            }
            yield return "Other";
        }

        internal bool Matches(Def d, decimal price)
        {
            return (!affordable || price <= lastBudget)
                && (source == null || Source(d) == source)
                && (category == null || groups[d].Contains(category))
                && (complexity == null || (d is GeneDef gene && complexity == gene.biostatCpx + " complexity"));
        }

        private void Picker(Rect r, string all, string value, List<string> choices, Action<string> set)
        {
            string label = value ?? all;
            if (!RogueUI.Button(r, label.Truncate(r.width - 25) + "  ▾", true, value != null, label)) return;
            var menu = new List<FloatMenuOption> { new FloatMenuOption(all, () => { set(null); dirty = true; }) };
            foreach (string choice in choices)
                menu.Add(new FloatMenuOption(choice, () => { set(choice); dirty = true; }));
            Find.WindowStack.Add(new FloatMenu(menu) { layer = WindowLayer.Super });
        }

        internal bool Draw(Rect r, decimal budget) => Draw(r,budget,out _);

        internal bool Draw(Rect r, decimal budget,out bool edited)
        {
            float toggle = Math.Min(110, r.width * .30f);
            float cell = (r.width - toggle) / (complexities == null ? 2 : 3);
            Picker(new Rect(r.x,r.y,cell-4,r.height), "All groups", category, categories, v => category = v);
            Picker(new Rect(r.x+cell,r.y,cell-4,r.height), "All sources", source, sources, v => source = v);
            if (complexities != null)
                Picker(new Rect(r.x+cell*2,r.y,cell-4,r.height), "All complexities", complexity, complexities, v => complexity = v);
            if (RogueUI.Button(new Rect(r.xMax-toggle,r.y,toggle,r.height), "Affordable", true, affordable,
                complexities == null ? "Compare base prices with RP remaining after your cart." : "Show genes within your current balance."))
            {
                affordable = !affordable;
                dirty = true;
            }
            // A new budget can change results without the player editing any filters.
            edited = dirty;
            bool changed = dirty || lastBudget==null || (affordable && budget != lastBudget);
            dirty = false;
            lastBudget = budget;
            return changed;
        }

        internal static string GeneName(GeneDef def)
        {
            string name = def.LabelCap.ToString();
            if (!def.skinColorBase.HasValue) return name;
            int index = PawnSkinColors.SkinColorGenesInOrder.IndexOf(def);
            return name + " · " + (index >= 0 ? "Tone " + (index + 1) : def.defName);
        }

        internal static void GeneIcon(Rect r, GeneDef def)
        {
            RogueUI.Icon(r.ExpandedBy(2),RogueUI.Glyph.Hex,RogueUI.Cyan);
            var original = GUI.color;
            try
            {
                GUI.color = def.IconColor;
                Widgets.DrawTextureFitted(r.ContractedBy(5),def.Icon,1f);
            }
            finally { GUI.color = original; }
            var color = def.skinColorOverride ?? def.skinColorBase ?? def.hairColorOverride;
            if (!color.HasValue) return;
            var swatch = new Rect(r.xMax-14,r.yMax-14,15,15);
            Widgets.DrawBoxSolid(swatch,Color.black);
            Widgets.DrawBoxSolid(swatch.ContractedBy(1),color.Value);
        }
    }
}
