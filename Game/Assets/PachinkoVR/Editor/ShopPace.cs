#if UNITY_EDITOR
using System;
using System.Linq;
using PachinkoVR.Core;
using UnityEngine;

namespace PachinkoVR.EditorTools {
// Estimate active play, never a timer or a requirement for purchasing.
public static class ShopPace {
    const int Trials=501;
    public static void Run(){
        var goods=PachinkoSession.Shelves.SelectMany(s=>s).OrderBy(PachinkoSession.Cost).ToArray();
        var table=new Table();
        double flight=0;
        int landed=0;
        // Sample normal pulls at 60-100%. Failed pulls incur return and re-aim time.
        for(int i=0;i<=400;i++){
            table.Shoot(.6f+i*.001f);
            int slot;
            do slot=table.Step();while(slot==-1);
            flight+=table.age+.94+1.6;
            if(slot>=0)landed++;
        }
        flight/=landed;
        Debug.Log($"PIG pace {goods.Length} goods cost={goods.Sum(PachinkoSession.Cost)} tickets, pull/flight/return={flight:F2}s");
        int[] bets={5,10,15,15,20,25};
        foreach(int fixedBet in new[]{0,10,15}){
            double[] hours=new double[Trials],rounds=new double[Trials];
            long spent=0,earned=0;
            for(int sample=0;sample<Trials;sample++){
                var rng=new System.Random(104729+sample);
                var game=new PachinkoSession();
                double time=0;
                int next=0;
                while(next<goods.Length && time<3600*200){
                    if(game.CanRefill){game.Refill();time+=3;}
                    else if(game.Phase==RoundPhase.GameOver){
                        if(!game.RedeemOne())throw new Exception("No way to continue");
                        spent++;time+=2.5;
                    }
                    int stake=Math.Min(game.Chips,fixedBet==0?bets[rng.Next(bets.Length)]:fixedBet);
                    for(int i=0;i<stake;i++)game.FeedChip();
                    game.StartRound(rng);
                    game.Launch();
                    // Every landed slot has equal probability of being lit by the random draw.
                    bool win=game.ResolveChannel(rng.Next(PachinkoSession.ChannelCount));
                    earned+=game.PendingTickets;
                    game.Returned();
                    game.Collect();game.CollectTickets();
                    // Last chip rolls in, draw completes, next round is prepared. Include re-grips and claims.
                    time+=stake*.17+1.85+.35+flight+1.35+(win?2.2:0);
                    rounds[sample]++;
                    while(next<goods.Length&&game.Unlock(goods[next])){next++;time+=12;}
                }
                hours[sample]=time/3600;
            }
            Array.Sort(hours);Array.Sort(rounds);
            Debug.Log($"PIG pace bet={fixedBet} n={Trials} hours P10={hours[50]:F1} median={hours[250]:F1} P90={hours[450]:F1} median rounds={rounds[250]} mean tickets earned={earned/Trials} converted={spent/Trials}");
        }
    }
}
}
#endif
