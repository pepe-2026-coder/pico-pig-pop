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
        public int Potential => Bet * Multiplier;
        public static int TicketCount(int amount) => Math.Min(MaxTicketsPerRound, amount / TicketSize);
        public int LastBet, LastReward;
        public int RoundReward { get; private set; }
        public int PayoutTray { get; private set; }
        public RoundPhase Phase { get; private set; } = RoundPhase.Idle;
        public bool BallReady { get; private set; } = true;
        public bool[] LitChannels { get; } = new bool[ChannelCount];

        public event Action Changed;

        public int TotalBalls => Chips + PayoutTray;
        public int TotalTickets => Tickets + PendingTickets;
        public const int BallsPerTicket = 10;
        public const int RefillBalance = 300;
        // A live stake can make the wallet look empty. No free credit until the round ends.
        public bool CanRefill => Phase == RoundPhase.GameOver && TotalTickets == 0 && TotalBalls < MinBet;
        public bool CanRedeem => Tickets > 0 && TotalBalls <= int.MaxValue - BallsPerTicket;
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

        public bool FeedChip()
        {
            if (!CanFeed) return false;
            Chips--;
            Bet++;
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
            bool win = channelIndex >= 0 && channelIndex < ChannelCount && LitChannels[channelIndex];
            if (win)
            {
                LastReward = RoundReward = Potential;
                PayoutTray += RoundReward;
                PendingTickets += TicketCount(RoundReward);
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
