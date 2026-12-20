using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace RimRogue
{
    internal sealed partial class EventOffer
    {
        internal string Family
        {
            get
            {
                switch(Key)
                {
                    case "caravan": return "Trading caravan";
                    case "orbital": return "Orbital trader";
                    case "target": return "Targeted Provocation";
                    case "weather": return "Change weather";
                    case "PsychicSoothe": return "Psychic soothe";
                    case "PsychicDrone": return "Psychic drone";
                    default: return null;
                }
            }
        }

        internal string VariantName => Trader != null ? Trader.LabelCap.ToString() :
            SourceFaction?.Name ?? PulseTarget?.CapitalizeFirst() ?? Name;
    }

    // The row is presentation only. Every action still uses a concrete EventOffer,
    // including its original price, eligibility check, favorite ID and cooldown.
    internal sealed class EventRowGroup
    {
        internal readonly List<EventOffer> Choices;
        internal readonly EventOffer Selected;
        internal EventRowGroup(List<EventOffer> choices, EventOffer selected)
        {
            Choices=choices;
            Selected=selected;
        }
    }

    public sealed partial class RogueTab
    {
        // Remember IDs rather than offers, since the catalog gets rebuilt as the map changes.
        private readonly Dictionary<string,string> eventSelections = new Dictionary<string,string>();
        private void SelectVariant(EventOffer offer)
        {
            eventSelections[offer.Key]=offer.Favorite;
            feedback="";
            eventRows=null;
        }

        private EventOffer DefaultChoice(List<EventOffer> choices)
        {
            if(choices.Count==1)return choices[0];
            return choices.FirstOrDefault(o=>owner.FavoriteEvents.Contains(o.Favorite))
                ?? choices.FirstOrDefault(o=>Unavailable(o)==null) ?? choices[0];
        }

        private EventRowGroup GroupEvents(IGrouping<string,EventOffer> group)
        {
            var choices=group.ToList();
            EventOffer selected=null;
            if(eventSelections.TryGetValue(group.Key,out var chosen))
                selected=choices.FirstOrDefault(o=>o.Favorite==chosen);
            return new EventRowGroup(choices,selected ?? DefaultChoice(choices));
        }

        private void ShowFactions(EventRowGroup row)
        {
            var current=row.Selected;
            var options=new List<FloatMenuOption>();
            foreach(var group in row.Choices.GroupBy(o=>o.SourceFaction).OrderBy(g=>g.Key.Name))
            {
                var trades=group.ToList();
                // Keep the same kind when possible. Factions can have distinct
                // TraderKindDefs with the same label but different inventories.
                var pick=trades.FirstOrDefault(t=>t.Trader==current.Trader)
                    ?? trades.FirstOrDefault(t=>t.Trader.label==current.Trader.label)
                    ?? DefaultChoice(trades);
                string label=group.Key.Name+(group.Key==current.SourceFaction?"  ·  Selected":"");
                string hint=group.Key.Name+"\n"+string.Join("\n",trades.Select(t=>t.VariantName));
                options.Add(RogueUI.EventOption(label,pick.Icon,hint,()=>SelectVariant(pick)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ShowVariants(EventRowGroup row)
        {
            var current=row.Selected;
            var choices=row.Choices.Where(o=>current.Key!="caravan" || o.SourceFaction==current.SourceFaction)
                .OrderBy(o=>o.VariantName).ToList();
            var duplicates=new HashSet<string>(choices.GroupBy(o=>o.VariantName).Where(g=>g.Count()>1).Select(g=>g.Key));
            var options=new List<FloatMenuOption>();
            foreach(var entry in choices)
            {
                string title=entry.VariantName;
                if(duplicates.Contains(title))title+="  ·  "+(entry.Trader?.defName ?? entry.Favorite);
                string reason=Unavailable(entry);
                if(entry==current)title+="  ·  Selected";
                if(owner.FavoriteEvents.Contains(entry.Favorite))title+="  ·  Favorite";
                if(reason!=null)title+="  ·  "+reason;
                options.Add(RogueUI.EventOption(title,entry.VariantIcon,entry.Name+"\n"+entry.Description,()=>SelectVariant(entry)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void VariantButton(Rect r, string name, string hint, bool multiple, Action open)
        {
            if(multiple)
            {
                if(RogueUI.Button(r,name.Truncate(r.width-32)+"  ▾",hint:hint))open();
            }
            else
            {
                RogueUI.Label(r,name.Truncate(r.width-8),RogueUI.Muted,GameFont.Small,TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(r,hint);
            }
        }

        private void DrawVariants(EventRowGroup row,Rect r)
        {
            var selected=row.Selected;
            bool multiple=row.Choices.Count>1;
            string hint=selected.Name+"\nChoose a variation. RP is spent only when the event starts.";
            if(selected.Key=="caravan")
            {
                bool factions=row.Choices.Any(o=>o.SourceFaction!=selected.SourceFaction);
                VariantButton(new Rect(r.x,r.y+5,r.width,31),selected.SourceFaction.Name,
                    selected.SourceFaction.Name+"\nChoose a faction to see its traders.",factions,()=>ShowFactions(row));
                multiple=row.Choices.Any(o=>o.SourceFaction==selected.SourceFaction && o!=selected);
                r.y+=40;
            }
            else r.y+=21;
            r.height=31;
            VariantButton(r,selected.VariantName,hint,multiple,()=>ShowVariants(row));
        }
    }
}
