#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using PachinkoVR.Core;
using UnityEngine;

namespace PachinkoVR.EditorTools {
// Shopping habits, aim and time between shots are assumptions, not measured retention.
public static class ShopPace {
    const int Trials=301;
    public static void Run(){
        var goods=PachinkoSession.Shelves.SelectMany(s=>s).OrderBy(PachinkoSession.Cost).ToArray();
        var table=new Table();
        var doors=new List<Vector2>();
        for(int power=52;power<=94;power++){
            table.Shoot(power*.01f);
            Vector2 crossing=Vector2.zero;int result;
            do{
                result=table.Step();
                if(crossing==Vector2.zero&&Mathf.Abs(table.p.x)<.212f&&table.p.y>-.16f&&table.p.y<-.12f&&table.v.y>0)
                    crossing=table.p;
            }while(result==-1&&table.age<6);
            if(result>=0&&crossing!=Vector2.zero)doors.Add(crossing);
        }
        double flight=0;
        int landed=0,passes=0,snow=0;
        // Sample all door sites and a grid of possible walker locations on the actual paths.
        var grid=new List<Vector2>();
        for(int side=-1;side<=1;side+=2)for(int x=0;x<6;x++)for(int y=0;y<6;y++)
            grid.Add(new Vector2(side*(.045f+.152f*(x+.5f)/6),-.063f+.19f*(y+.5f)/6));
        for(int i=0;i<=400;i++){
            table.Shoot(.6f+i*.001f);
            bool[] pass=new bool[doors.Count],hit=new bool[grid.Count];
            int slot,k=0;
            do{
                slot=table.Step();
                if(++k%3!=0)continue;
                if(table.p.y<-.09f&&table.p.y>-.19f)for(int d=0;d<doors.Count;d++)
                    if(!pass[d]&&(table.p-doors[d]).sqrMagnitude<=.030f*.030f){passes++;pass[d]=true;}
                if(table.p.y>-.093f&&table.p.y<.16f)for(int n=0;n<grid.Count;n++)
                    if(!hit[n]&&(table.p-grid[n]).sqrMagnitude<=PachinkoPrototype.SnowContact*PachinkoPrototype.SnowContact){snow++;hit[n]=true;}
            }while(slot==-1);
            flight+=table.age+.94+1.6;
            if(slot>=0)landed++;
        }
        flight/=landed;
        double doorHit=(double)passes/(landed*doors.Count),snowHit=(double)snow/(landed*grid.Count);
        Debug.Log($"PIG pace goods={goods.Length} cost={goods.Sum(PachinkoSession.Cost)} 7={goods.Take(7).Sum(PachinkoSession.Cost)} 8={goods.Take(8).Sum(PachinkoSession.Cost)} flight={flight:F2} door={doorHit:F3} snow={snowHit:F3}");
        int[] routes=Enumerable.Repeat(75,12).ToArray();
        int[] bets={5,10,15,15,20,25};
        foreach(int fixedBet in new[]{0,10,15,-1}){
            int[] items=new int[Trials],budget=new int[Trials],first=new int[Trials];
            for(int sample=0;sample<Trials;sample++){
                var rng=new System.Random(104729+sample);
                var game=new PachinkoSession();
                game.EnablePrints(new System.Random(19013+sample));
                double time=0;
                int next=0,round=0;
                bool initial=true;
                while(time<24*3600){
                    if(game.CanRefill){game.Refill();time+=3;}
                    else if(game.Phase==RoundPhase.GameOver){
                        if(!game.RedeemOne())throw new Exception("No way to continue");
                        time+=2.5;
                    }
                    int stake=Math.Min(game.Chips,fixedBet<=0?bets[rng.Next(bets.Length)]:fixedBet);
                    for(int i=0;i<stake;i++)game.FeedChip();
                    game.StartRound(rng);game.Launch();
                    var guide=round==0?DoorGuide.Fresh:round==1?DoorGuide.AwaitingHit:DoorGuide.Completed;
                    int duration=StarRun.RollDoor(rng.NextDouble(),rng.NextDouble(),guide,stake);
                    int multiplier=game.Multiplier;
                    bool win=game.ResolveChannel(rng.Next(PachinkoSession.ChannelCount));
                    if(win&&(multiplier>=6||initial)){game.PocketGift();initial=false;}
                    // Half of eligible rounds on the Christmas cabinet, or none in the control.
                    bool festive=fixedBet!=-1&&game.Owned(Good.Noel)&&rng.NextDouble()<.5;
                    if(festive)for(int n=0;n<2;n++)if(rng.NextDouble()<snowHit)game.SnowTicket();
                    if(duration>0&&(round==1||rng.NextDouble()<doorHit)){
                        int hits=0;
                        for(int second=0;second<duration;second+=3){
                            if(rng.NextDouble()<(second<10?.74:second<20?.56:.41))hits++;
                            if(festive&&rng.NextDouble()<snowHit)game.SnowTicket();
                        }
                        var run=new StarRun(duration,multiplier,stake,routes);
                        for(int h=0;h<hits;h++){run.Launch(run.Center*.01f);run.Land(run.Target);}
                        run.Tick(duration);run.Settle(game);
                        time+=duration+5;
                    }
                    game.Returned();game.Collect();game.CollectTickets();round++;
                    time+=stake*.17+1.85+.35+flight+1.35+(win?2.2:0);
                    while(next<goods.Length&&game.Unlock(goods[next])){
                        if(next==0)first[sample]=(int)(time/60);
                        next++;time+=12;
                    }
                }
                items[sample]=next;budget[sample]=game.TotalTickets+goods.Take(next).Sum(PachinkoSession.Cost);
            }
            Array.Sort(items);Array.Sort(budget);Array.Sort(first);
            Debug.Log($"PIG pace bet={fixedBet} n={Trials} 24h items P10={items[30]} median={items[150]} P90={items[270]} first={first[150]}min net={budget[150]}");
        }
    }
}
}
#endif
