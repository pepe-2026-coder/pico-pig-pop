using System;

namespace PachinkoVR.Core {
    // Values are stored in pig.portal.intro. Versions through 0.9.1 stored 1 on entry.
    public enum DoorGuide { Fresh=0, Completed=1, AwaitingHit=2 }

    public sealed class StarRun {
        public static double DoorChance(int stake){
            if(stake<50)return 0;
            if(stake>=1000)return .80;
            return (950+7*(stake-50))/9500.0;
        }
        public static int RollDoor(double chance,double tier,DoorGuide guide,int stake){
            if(guide==DoorGuide.Fresh)return 0;
            if(guide==DoorGuide.AwaitingHit)return 30;
            if(chance>=DoorChance(stake))return 0;
            return tier<.2?10:tier<.5?20:30;
        }
        public readonly int Duration,Multiplier,Stake;
        readonly int[] power;
        readonly int startSlot;
        public float Elapsed{get;private set;}
        public float Remaining=>Math.Max(0,Duration-Elapsed);
        public int Phase=>Elapsed<10?0:Elapsed<20?1:2;
        public int Shots{get;private set;}
        public int Hits{get;private set;}
        public int WinValue=>(int)Math.Min(int.MaxValue,(long)Stake*Multiplier);
        public int Reward=>(int)Math.Min(int.MaxValue,(long)WinValue*Hits);
        public int Center=>power[Target];
        public int Width=>Phase==0?5:Phase==1?4:3;
        public bool Flying{get;private set;}
        public bool Paid{get;private set;}
        public bool Done=>Remaining<=0&&!Flying;
        public bool Ready=>Remaining>0&&!Flying;
        public int Target{get;private set;}
        public float Position{get;private set;}
        public StarRun(int duration,int multiplier,int stake,int[] calibration){
            if(stake<PachinkoSession.MinBet||(duration!=10&&duration!=20&&duration!=30)||multiplier<2||multiplier>10||
               calibration==null||calibration.Length!=12)throw new ArgumentException("Invalid portal");
            Duration=duration;Multiplier=multiplier;Stake=stake;power=calibration;
            Target=Closest(5);
            if(Target<0)throw new ArgumentException("No calibrated pockets");
            Position=startSlot=Target;
        }
        int Closest(float position){
            int best=-1;
            for(int i=0;i<12;i++)if(power[i]!=0&&(best<0||Math.Abs(i-position)<Math.Abs(best-position)))best=i;
            return best;
        }
        public void Tick(float dt,bool releasing=false){
            if(Paid||dt<=0)return;
            Elapsed=Math.Min(Duration,Elapsed+dt);
            if(Flying||releasing||Done)return;
            // The catcher sweeps continuously. Release locks the location until the ball lands.
            double cycle=Elapsed<10?0:Elapsed<20?(Elapsed-10)/6.0:10/6.0+(Elapsed-20)/3.0;
            Position=startSlot+(float)Math.Sin(cycle*2*Math.PI)*Math.Min(4,Math.Min(startSlot,11-startSlot));
            Target=Closest(Position);
        }
        public bool InBand(float pull)=>Math.Abs(pull*100-Center)<=Width+.001f;
        public float Launch(float pull){
            if(!Ready||pull<.04f||pull>1)return 0;
            Flying=true;Shots++;
            return InBand(pull)?Center*.01f:pull;
        }
        public bool Land(int slot){
            if(!Flying)return false;
            Flying=false;
            bool hit=slot>=0&&slot<12&&(slot==Target||Math.Abs(slot-Position)<=.95f);
            if(hit)Hits++;
            return hit;
        }
        public bool Settle(PachinkoSession wallet){
            if(!Done||Paid)return false;
            Paid=true;
            wallet.PortalPrize(Reward);
            return true;
        }
    }

    public sealed partial class PachinkoSession {
         internal void PortalPrize(int reward){
            PrintCount=0;
            if(reward<=0)return;
            int amount=Math.Min(reward,int.MaxValue-TotalBalls);
            PayoutTray+=amount;
            PrintReward(amount);
            if(Phase==RoundPhase.GameOver&&TotalBalls>=MinBet)Phase=RoundPhase.Idle;
            Changed?.Invoke();
        }
        public bool SnowTicket(){
            if(TotalTickets>=int.MaxValue)return false;
            PendingTickets++;
            Changed?.Invoke();
            return true;
        }
        public bool PocketGift(){
            if(TotalTickets>=int.MaxValue)return false;
            Tickets++;
            Changed?.Invoke();
            return true;
        }
    }
}
