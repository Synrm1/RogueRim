using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace RimRogue
{
    public sealed partial class RogueRun
    {
        private Dictionary<string,int> eventTimers=new Dictionary<string,int>();
        private int pendingGood,pendingBad,boxRetry;
        internal bool BoxPending => pendingGood+pendingBad>0;
        internal HashSet<string> FavoriteEvents => wallet.eventFavorites;
        private void SaveEvents()
        {
            Scribe_Collections.Look(ref eventTimers,"eventCooldowns",LookMode.Value,LookMode.Value);
            Scribe_Values.Look(ref pendingGood,"boxPositive");
            Scribe_Values.Look(ref pendingBad,"boxNegative");
            Scribe_Values.Look(ref boxRetry,"boxRetry");
            if(Scribe.mode==LoadSaveMode.PostLoadInit)eventTimers??=new Dictionary<string,int>();
        }

        internal int EventWait(EventOffer offer) => eventTimers.TryGetValue(offer.Key,out int until) ? Math.Max(0,until-Now) : 0;

        internal string EventBlock(EventOffer offer)
        {
            if(!Here || openingPending || changingWorld || offer==null)return "Return to the protagonist";
            if(TrialShopLocked)return "Locked by "+ShopRestriction.title;
            int wait=EventWait(offer);
            if(wait>0)return "Ready in "+TrialClock(wait);
            // Browsing the shop should not advance the simulation's random sequence.
            Rand.PushState();
            try{return offer.Block(hero.Map);}
            catch(Exception e){EventOffer.Report(offer.Key,e);return "Event unavailable";}
            finally{Rand.PopState();}
        }

        internal bool BuyEvent(EventOffer offer)
        {
            if(offer==null || RP<offer.Price || EventBlock(offer)!=null)return false;
            try
            {
                if(!offer.Execute(hero.Map))return false;
            }
            catch(Exception e){EventOffer.Report(offer.Key,e);return false;}
            wallet.rp-=offer.Price;
            if(offer.Days>0)eventTimers[offer.Key]=Now+offer.Days*Day;
            return true;
        }

        internal bool OpenPandora(Map map)
        {
            if(BoxPending || !EventOffer.DrawIncident(map,EventOffer.Pool.Negative,true))return false;
            pendingGood=2;
            pendingBad=1;
            ResolveBox(map);
            return true;
        }

        // An earlier draw can make a later incident impossible. Keep only unspent
        // draws, scoped to this life, without ever charging a second time.
        private void ResolveBox(Map map)
        {
            while(pendingGood>0 && EventOffer.DrawIncident(map,EventOffer.Pool.Positive,true))pendingGood--;
            if(pendingBad>0 && EventOffer.DrawIncident(map,EventOffer.Pool.Negative,true))pendingBad--;
            if(BoxPending)boxRetry=Now+GenDate.TicksPerHour;
        }
        private void TickPandora()
        {
            if(BoxPending && Now>=boxRetry && hero.Spawned && hero.Map.IsPlayerHome)
                ResolveBox(hero.Map);
        }
    }
}
