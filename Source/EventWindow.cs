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
        private const string AllEvents="All events";
        private string eventGroup=AllEvents,eventSearch="";
        private bool eventStars,eventBudget,eventReady;
        private Vector2 offerScroll;
        private int eventCheck=-1, eventBalance;
        private List<EventRowGroup> eventRows;
        private readonly Dictionary<EventOffer,string> reasons=new Dictionary<EventOffer,string>();
        private static readonly Color EventDanger=new Color32(247,161,119,255);

        private void ResetEventView()
        {
            eventRows=null;
            offerScroll=Vector2.zero;
            feedback="";
        }

        private string Unavailable(EventOffer offer)
        {
            if(!reasons.TryGetValue(offer,out var reason))
                reasons[offer]=reason=owner.EventBlock(offer);
            return reason;
        }

        private List<EventRowGroup> FilterEvents()
        {
            string query=eventSearch.Trim();
            bool Matches(string text)=>text!=null && text.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0;
            return offers.Where(o=>(query.Length>0 ? Matches(o.Name) || Matches(o.Family) || Matches(o.Group) || Matches(o.Description) :
                    eventGroup==AllEvents || o.Group==eventGroup) &&
                (!eventStars || owner.FavoriteEvents.Contains(o.Favorite)) &&
                (!eventBudget || o.Price<=owner.RP) && (!eventReady || Unavailable(o)==null))
                .GroupBy(o=>o.Key)
                .Select(GroupEvents)
                .OrderByDescending(row=>row.Choices.Any(o=>owner.FavoriteEvents.Contains(o.Favorite))).ToList();
        }

        private void DrawEvents(Rect rect)
        {
            if(!owner.Here){RogueUI.Label(rect,"Open the protagonist’s map to request an event.",RogueUI.Muted);return;}
            int check=Find.TickManager.TicksGame/250;
            if(offers==null || offerMap!=owner.Hero.Map || eventCheck!=check)
            {
                offerMap=owner.Hero.Map;
                offers=EventOffer.For(offerMap).ToList();
                if(!offers.Any(o=>o.Group==eventGroup))eventGroup=AllEvents;
                reasons.Clear();
                eventRows=null;
                eventCheck=check;
            }
            float w=rect.width;
            var input=new Rect(0,0,w-70,31);
            string value=Widgets.TextField(input,eventSearch);
            if(value!=eventSearch){eventSearch=value;ResetEventView();}
            if(value.Length==0)RogueUI.Label(input.ContractedBy(5),"Search all events, factions and effects…",RogueUI.Muted);
            if(RogueUI.Button(new Rect(w-66,0,66,31),"Clear",value.Length>0 || eventStars || eventBudget || eventReady || eventGroup!=AllEvents))
            {
                eventSearch="";eventStars=eventBudget=eventReady=false;
                eventGroup=AllEvents;ResetEventView();
            }
            float type=Math.Min(w*.34f,234f);
            if(RogueUI.Button(new Rect(0,36,type,32),(string.IsNullOrWhiteSpace(eventSearch)?eventGroup:AllEvents)+"  ▾"))
            {
                var names=new[]{AllEvents}.Concat(offers.Select(o=>o.Group).Distinct().OrderBy(s=>s));
                Find.WindowStack.Add(new FloatMenu(names.Select(name=>new FloatMenuOption(name,()=>{
                    eventGroup=name;eventSearch="";ResetEventView();
                })).ToList()));
            }
            float span=(w-type)/3;
            bool Toggle(int index,string label,bool state,string tip)
            {
                if(!RogueUI.Button(new Rect(type+span*index+4,36,span-4,32),label,selected:state,hint:tip))return state;
                ResetEventView();
                return !state;
            }
            eventStars=Toggle(0,"Favorites",eventStars,"Show starred events. Favorites stay pinned across lives.");
            eventBudget=Toggle(1,"Affordable",eventBudget,"Show events within your current RP balance.");
            eventReady=Toggle(2,"Available",eventReady,"Hide events on cooldown or blocked by the map, factions or trials.");

            if(eventRows==null || (eventBudget && eventBalance!=owner.RP))
            {
                eventBalance=owner.RP;
                eventRows=FilterEvents();
            }
            var rows=eventRows;
            var view=new Rect(0,75,w,rect.height-110);
            const float h=80;
            var inside=new Rect(0,0,w-18,Math.Max(view.height,rows.Count*h));
            offerScroll.y=Mathf.Clamp(offerScroll.y,0,inside.height-view.height);
            Widgets.BeginScrollView(view,ref offerScroll,inside);
            if(rows.Count==0)RogueUI.Label(new Rect(10,4,inside.width-20,48),
                eventStars && owner.FavoriteEvents.Count==0?"Star an event to pin it here.":"No matching events. Clear the filters to see more.",RogueUI.Muted);
            int first=Math.Max(0,(int)(offerScroll.y/h));
            for(int i=first;i<rows.Count && i*h<offerScroll.y+view.height+h;i++)
                EventRow(rows[i],new Rect(0,i*h,inside.width,h-4),i);
            Widgets.EndScrollView();
            string status=feedback!="" ? feedback : owner.BoxPending ? "Pandora’s Box has pending events. They will retry automatically." :
                rows.Count+(rows.Count==1?" event":" events")+"   ·   Star a choice to pin it   ·   Orange events ask for confirmation";
            RogueUI.Label(new Rect(4,rect.yMax-32,w-8,30),status.Truncate(w-10),feedback==""?RogueUI.Muted:RogueUI.Gold);
        }

        private void EventRow(EventRowGroup group,Rect row,int index)
        {
            var o=group.Selected;
            var accent=o.Confirm?EventDanger:RogueUI.Cyan;
            Widgets.DrawBoxSolid(row,index%2==0?RogueUI.Panel:RogueUI.Surface);
            Widgets.DrawBoxSolid(new Rect(0,row.y,3,row.height),accent);
            if(StarButton(new Rect(5,row.y+20,27,36),owner.FavoriteEvents,o.Favorite))eventRows=null;
            var icon=new Rect(31,row.y+15,46,46);
            RogueUI.EventIcon(icon,o.Icon);
            var info=new Rect(82,row.y,row.width-243,row.height);
            if(o.Family!=null)
            {
                float width=Math.Min(250,info.width*.49f);
                DrawVariants(group,new Rect(info.xMax-width,row.y,width,row.height));
                info.width-=width+10;
            }
            string category=o.Group.ToUpperInvariant()+(o.Days>0?"   ·   "+o.Days+"d cooldown":"");
            RogueUI.Label(new Rect(info.x,row.y+1,info.width,20),category.Truncate(info.width),accent,GameFont.Tiny);
            RogueUI.Label(new Rect(info.x,row.y+21,info.width,24),(o.Family??o.Name).Truncate(info.width),Color.white);
            RogueUI.Label(new Rect(info.x,row.y+46,info.width,25),o.Description.Truncate(info.width),RogueUI.Muted);
            string reason=Unavailable(o);
            if(reason==null && owner.RP<o.Price)reason="Short "+(o.Price-owner.RP)+" RP";
            string tip=o.Name+"   ·   "+o.Price+" RP\n"+o.Description+
                (o.Days>0?"\nCooldown after purchase   "+o.Days+" days":"")+(reason!=null?"\n\n"+reason:"");
            TooltipHandler.TipRegion(info,tip);
            TooltipHandler.TipRegion(icon,tip);
            string label=reason??(o.Confirm?"Review risk":"Ready");
            RogueUI.Label(new Rect(row.xMax-154,row.y+5,148,24),label.Truncate(146),reason==null?accent:RogueUI.Gold,GameFont.Small,TextAnchor.MiddleCenter);
            if(RogueUI.Button(new Rect(row.xMax-149,row.y+32,139,35),(o.Confirm?"Review":"Call")+" · "+o.Price+" RP",reason==null,hint:tip))
                RequestEvent(o);
        }

        private void RequestEvent(EventOffer o)
        {
            var run=owner;
            var map=offerMap;
            void Purchase()
            {
                if(owner!=run || run!=RogueRun.Live || !run.Here || run.Hero.Map!=map)return;
                feedback=run.BuyEvent(o)?o.Name+" started.  −"+o.Price+" RP":"Conditions changed. No RP spent.";
                offers=null;
            }
            if(!o.Confirm){Purchase();return;}
            string prompt=o.Description+"\n\nSpend "+o.Price+" RP on "+map.Parent.LabelCap+"?"+
                (o.Days>0?"\nCooldown   "+o.Days+" days":"");
            var confirm=Dialog_MessageBox.CreateConfirmation(prompt,Purchase,true,o.Name);
            confirm.forcePause=true;
            Find.WindowStack.Add(confirm);
        }
    }
}
