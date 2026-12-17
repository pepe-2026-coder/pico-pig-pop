using System;

namespace PachinkoVR.Core
{
    // IDs double as save bits. Append new IDs without renumbering existing ones.
    public enum Good { Original, Peppermint, Aurora, Sun, Noel, Cocoa, Comet, Bunny,
        Melon, Honey, Galaxy, Robot, Penguin, Orbit, Gumball, Train, CrownPig }
    public enum Shelf { Ball, Cabinet, Prize }

    public sealed partial class PachinkoSession
    {
        public static readonly Good[][] Shelves = {
            new[]{Good.Peppermint, Good.Aurora, Good.Sun, Good.Melon, Good.Honey, Good.Galaxy},
            new[]{Good.Noel},
            new[]{Good.Cocoa, Good.Comet, Good.Bunny, Good.Robot, Good.Penguin, Good.Orbit,
                Good.Gumball, Good.Train, Good.CrownPig}
        };
        public static int Cost(Good item)
        {
            switch(item)
            {
                case Good.Peppermint: return 2;
                case Good.Aurora: return 3;
                case Good.Sun: return 5;
                case Good.Noel: return 0;
                case Good.Cocoa: return 1;
                case Good.Comet: return 3;
                case Good.Bunny: return 4;
                case Good.Melon: return 12;
                case Good.Honey: return 45;
                case Good.Galaxy: return 120;
                case Good.Robot: return 24;
                case Good.Penguin: return 60;
                case Good.Orbit: return 80;
                case Good.Gumball: return 100;
                case Good.Train: return 145;
                case Good.CrownPig: return 175;
                default: return -1;
            }
        }
        public int OwnedMask { get; private set; }
        public static bool IsPrize(Good item)=>Array.IndexOf(Shelves[(int)Shelf.Prize],item)>=0;
        public int Collected {
            get {
                int count=0;
                foreach(var tab in Shelves)foreach(var id in tab)if(Owned(id))count++;
                return count;
            }
        }
        public Good BallSkin { get; private set; }
        public Good CabinetSkin { get; private set; }
        public bool Owned(Good item) => Cost(item)>=0 && (OwnedMask & (1 << (int)item))!=0;
        public bool Wearing(Good item) => item!=Good.Original && (BallSkin==item || CabinetSkin==item);

        public void RestoreShop(int mask, Good ball, Good cabinet)
        {
            OwnedMask=mask;
            bool Valid(Good id, Shelf shelf) => Owned(id) && Array.IndexOf(Shelves[(int)shelf],id)>=0;
            BallSkin=Valid(ball,Shelf.Ball)?ball:Good.Original;
            CabinetSkin=Valid(cabinet,Shelf.Cabinet)?cabinet:Good.Original;
        }

        // Match the wallet's displayed balance. Only sweep the glass if the pocket is short.
        public bool Unlock(Good item)
        {
            int cost=Cost(item);
            if(cost<0 || Owned(item) || TotalTickets<cost)return false;
            if(Tickets<cost){Tickets+=PendingTickets;PendingTickets=0;}
            Tickets-=cost;
            OwnedMask|=1 << (int)item;
            Changed?.Invoke();
            return true;
        }
        public bool ToggleSkin(Good item)
        {
            if(!Owned(item))return false;
            var skin=Wearing(item)?Good.Original:item;
            if(Array.IndexOf(Shelves[(int)Shelf.Ball],item)>=0)BallSkin=skin;
            else if(Array.IndexOf(Shelves[(int)Shelf.Cabinet],item)>=0)CabinetSkin=skin;
            else return false;
            Changed?.Invoke();
            return true;
        }
    }
}
