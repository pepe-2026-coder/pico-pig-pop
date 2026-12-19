using System;

namespace PachinkoVR.Core
{
    public enum RoundPhase
    {
        Idle,
        Betting,
        Ready,
        InPlay,
        Settling,
        Payout,
        GameOver
    }

    /// Pure C# round economy and state machine.
    /// No Unity dependencies; used by the Unity presentation layer and unit tests.
    public sealed partial class PachinkoSession
    {
        public const int ChannelCount = 12;
        public const int MinBet = 5;
        public const int StartingChips = 30;
        public const int TicketSize = 30;
        public const int MaxTicketsPerRound = 5;

        public int Chips { get; private set; } = StartingChips;
        public int Bet { get; private set; }
        public int Multiplier { get; private set; }
        public int PendingTickets { get; private set; }
        public int Tickets { get; private set; }
        public int Potential => (int)Math.Min(int.MaxValue,(long)Bet * Multiplier);
        public static int TicketCount(int amount,int cap=MaxTicketsPerRound) =>
            amount<=0 ? 0 : Math.Min(cap,amount/TicketSize);
        public int EarnedTickets(int amount)=>TicketCount(amount,TicketCap);
        public int LastTickets {get;private set;}

        // One physical print per base ticket. Its value replaces that ticket, never stacks with it.
        // Tests and projections can omit the independent cosmetic/prize RNG.
        public enum Print { Classic, Sailor, Space, Citrus, Gold, Platinum }
        Random ticketRandom;
        readonly Print[] batch=new Print[160];
        public int PrintCount {get;private set;}
        public Print Printed(int index)=>batch[index];
        public void EnablePrints(Random random)=>ticketRandom=random??throw new ArgumentNullException(nameof(random));
        public static Print Design(int roll){
            if(roll<0||roll>=200)throw new ArgumentOutOfRangeException(nameof(roll));
            return roll<188?(Print)(roll/47):roll<198?Print.Gold:Print.Platinum;
        }
        public static int FaceValue(Print design)=>design==Print.Platinum?20:design==Print.Gold?10:1;
        int PrintReward(int amount){
            int room=int.MaxValue-TotalTickets;
            int count=Math.Min(room,EarnedTickets(amount));
            int credit=0;
            for(int i=0;i<count;i++){
                var design=ticketRandom==null?Print.Classic:Design(ticketRandom.Next(200));
                // Reserve room for every remaining base ticket near the wallet limit.
                if(FaceValue(design)>room-credit-(count-i-1))design=Print.Classic;
                batch[i]=design;
                credit+=FaceValue(design);
            }
            PrintCount=count;
            PendingTickets+=credit;
            return credit;
        }
        public const int TopVip=5;
        static readonly int[] caps={5,10,20,40,80,160};
        static readonly int[] exchangeRates={10,15,20,30,40,50};
        static readonly int[] refills={30,50,80,120,200,300};
        static readonly int[] prices={0,30,100,250,600,1200};
        static readonly int[] batches={1,5,10,25};
        public int VipLevel {get;private set;}
        public int FeedSetting {get;private set;}
        public int BatchSize=>batches[FeedSetting];
        public int TicketCap=>caps[VipLevel];
        public int RefillBalance=>refills[VipLevel];
        public static int VipPrice(int tier)=>prices[tier];
        public static int VipCap(int tier)=>caps[tier];
        public static int VipRefill(int tier)=>refills[tier];
        public void RestoreProgress(int level,int speed){
            VipLevel=Math.Max(0,Math.Min(TopVip,level));
            FeedSetting=Math.Max(0,Math.Min(batches.Length-1,speed));
        }
        public void NextSpeed(){
            FeedSetting=(FeedSetting+1)%batches.Length;
            Changed?.Invoke();
        }
        public bool UpgradeVip(int tier){
            if(tier<1||tier>TopVip||tier!=VipLevel+1||TotalTickets<prices[tier])return false;
            if(Tickets<prices[tier]){Tickets+=PendingTickets;PendingTickets=0;}
            Tickets-=prices[tier];
            VipLevel=tier;
            Changed?.Invoke();
            return true;
        }
        public int LastBet, LastReward;
        public int RoundReward { get; private set; }
        public int PayoutTray { get; private set; }
        public RoundPhase Phase { get; private set; } = RoundPhase.Idle;
        public bool BallReady { get; private set; } = true;
        public bool[] LitChannels { get; } = new bool[ChannelCount];

        public event Action Changed;

        public int TotalBalls => Chips + PayoutTray;
        public int TotalTickets => Tickets + PendingTickets;
        public int BallsPerTicket => exchangeRates[VipLevel];
        // A live stake can make the wallet look empty. No free credit until the round ends.
        public bool CanRefill => Phase == RoundPhase.GameOver && TotalTickets == 0 && TotalBalls < MinBet;
        // Unlaunched chips are also restored on reload. Reserve room for that stake.
        public bool CanExchange => TotalTickets > 0 && (long)TotalBalls + BallsPerTicket +
            (Phase == RoundPhase.Betting || CanLaunch ? Bet : 0) <= int.MaxValue;
        public bool CanRedeem => Tickets > 0 && CanExchange;
        void BalanceChanged()
        {
            if(Phase == RoundPhase.GameOver && Chips >= MinBet)
            {
                Phase = RoundPhase.Idle;
                BallReady = true;
            }
            Changed?.Invoke();
        }
        public bool Refill()
        {
            if(!CanRefill)return false;
            Chips = RefillBalance;
            BalanceChanged();
            return true;
        }
        public bool RedeemOne()
        {
            if(!CanRedeem)return false;
            Tickets--;
            Chips += BallsPerTicket;
            BalanceChanged();
            return true;
        }
        public void Restore(int balls,int tickets)
        {
            Chips=Math.Max(0,balls);
            Tickets=Math.Max(0,tickets);
            Phase=Chips<MinBet?RoundPhase.GameOver:RoundPhase.Idle;
        }
        public bool CanFeed => Chips > 0 &&
            (Phase == RoundPhase.Idle || Phase == RoundPhase.Betting ||
             Phase == RoundPhase.Ready || Phase == RoundPhase.InPlay);

        public bool CanStart => Phase == RoundPhase.Betting && Bet >= MinBet && BallReady;
        public bool CanLaunch => Phase == RoundPhase.Ready && BallReady;

        public bool FeedChip(int count=1)
        {
            if (!CanFeed || count<1 || count>Chips || Bet>int.MaxValue-count) return false;
            Chips-=count;
            Bet+=count;
            if (Phase == RoundPhase.Idle) Phase = RoundPhase.Betting;
            Changed?.Invoke();
            return true;
        }

        public bool StartRound(Random rng)
        {
            if (!CanStart) return false;
            if (rng == null) rng = new Random();

            Multiplier = RollMultiplier(rng);
            int litCount = LitCountFor(Multiplier);
            for (int i = 0; i < ChannelCount; i++) LitChannels[i] = false;

            // Fisher-Yates-free unique selection; channel count is tiny.
            int picked = 0;
            while (picked < litCount)
            {
                int idx = rng.Next(ChannelCount);
                if (LitChannels[idx]) continue;
                LitChannels[idx] = true;
                picked++;
            }

            RoundReward = 0;
            Phase = RoundPhase.Ready;
            Changed?.Invoke();
            return true;
        }

        public static int LitCountFor(int multiplier)
        {
            switch (multiplier)
            {
                case 2: return 4;
                case 4: return 3;
                case 6: return 2;
                case 8: return 1;
                case 10: return 1;
                default: return 0;
            }
        }

        public static int RollMultiplier(Random rng)
        {
            if (rng == null) rng = new Random();
            double r = rng.NextDouble();
            if (r < 0.30) return 2;
            if (r < 0.55) return 4;
            if (r < 0.75) return 6;
            if (r < 0.90) return 8;
            return 10;
        }

        public bool Launch()
        {
            if (!CanLaunch) return false;
            Phase = RoundPhase.InPlay;
            BallReady = false;
            Changed?.Invoke();
            return true;
        }

        public void Retry()
        {
            if (Phase != RoundPhase.InPlay) return;
            Phase = RoundPhase.Ready;
            BallReady = true;
            Changed?.Invoke();
        }

        public bool ResolveChannel(int channelIndex)
        {
            if (Phase != RoundPhase.InPlay) return false;

            LastBet = Bet;
            LastTickets=0;PrintCount=0;
            bool win = channelIndex >= 0 && channelIndex < ChannelCount && LitChannels[channelIndex];
            if (win)
            {
                LastReward = RoundReward = Math.Min(Potential,int.MaxValue-TotalBalls);
                PayoutTray += RoundReward;
                LastTickets=PrintReward(RoundReward);
                Phase = RoundPhase.Payout;
            }
            else
            {
                LastReward = RoundReward = 0;
                Phase = RoundPhase.Settling;
            }
            Changed?.Invoke();
            return win;
        }

        public bool CollectTickets()
        {
            if (PendingTickets == 0) return false;
            Tickets += PendingTickets;
            PendingTickets = 0;
            Changed?.Invoke();
            return true;
        }

        public bool Collect()
        {
            if (PayoutTray <= 0 || Phase == RoundPhase.Payout) return false;
            Chips += PayoutTray;
            PayoutTray = 0;
            Changed?.Invoke();
            return true;
        }

        public void Returned()
        {
            BallReady = true;
            if (Phase == RoundPhase.Settling || Phase == RoundPhase.Payout) BeginNextRound();
            else Changed?.Invoke();
        }
        void BeginNextRound()
        {
            Bet = 0;
            Multiplier = 0;
            RoundReward = 0;
            for (int i = 0; i < ChannelCount; i++) LitChannels[i] = false;

            if (Chips < MinBet && PayoutTray > 0) { Chips += PayoutTray; PayoutTray = 0; }
            if (Chips < MinBet)
            {
                Phase = RoundPhase.GameOver;
            }
            else
            {
                Phase = RoundPhase.Idle;
                BallReady = true;
            }
            Changed?.Invoke();
        }

    }
}
