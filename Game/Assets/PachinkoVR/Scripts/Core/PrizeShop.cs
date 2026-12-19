using System;

namespace PachinkoVR.Core
{
    // IDs double as save bits. Append new IDs without renumbering existing ones.
    public enum Good { Original, Peppermint, Aurora, Sun, Noel, Cocoa, Comet, Bunny,
        Melon, Honey, Galaxy, Robot, Penguin, Orbit, Gumball, Train, CrownPig, Snowball, Pirate, Hoof, SantaGlove, Skeleton, Skull, Aquarium }
    public enum Shelf { Ball, Cabinet, Prize, Hands }

    public sealed partial class PachinkoSession
    {
        public static readonly Good[][] Shelves = {
            new[]{Good.Snowball, Good.Peppermint, Good.Aurora, Good.Skull, Good.Sun, Good.Melon, Good.Honey, Good.Galaxy},
            new[]{Good.Aquarium, Good.Noel, Good.Pirate},
            new[]{Good.Cocoa, Good.Bunny, Good.Comet, Good.Robot, Good.Penguin, Good.Orbit,
                Good.Gumball, Good.Train, Good.CrownPig},
            new[]{Good.SantaGlove, Good.Hoof, Good.Skeleton}
        };
        public static int Cost(Good item)
        {
            switch(item)
            {
                case Good.Peppermint: return 10;
                case Good.Aurora: return 20;
                case Good.Sun: return 45;
                case Good.SantaGlove: return 310;
                case Good.Skeleton: return 1810;
                case Good.Skull: return 30;
                case Good.Hoof: return 870;
                case Good.Pirate: return 2140;
                case Good.Aquarium: return 30;
                case Good.Noel: return 725;
                case Good.Snowball: return 5;
                case Good.Cocoa: return 40;
                case Good.Comet: return 580;
                case Good.Bunny: return 440;
                case Good.Melon: return 60;
                case Good.Honey: return 80;
                case Good.Galaxy: return 100;
                case Good.Robot: return 1300;
                case Good.Penguin: return 1690;
                case Good.Orbit: return 2035;
                case Good.Gumball: return 2240;
                case Good.Train: return 2425;
                case Good.CrownPig: return 2510;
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
        public Good HandSkin { get; private set; }
        public Good CabinetSkin { get; private set; }
        public bool Owned(Good item) => Cost(item)>=0 && (OwnedMask & (1 << (int)item))!=0;
        public bool Wearing(Good item) => item!=Good.Original && (BallSkin==item || CabinetSkin==item || HandSkin==item);

        public void RestoreShop(int mask, Good ball, Good cabinet, Good hands=Good.Original)
        {
            OwnedMask=mask;
            bool Valid(Good id, Shelf shelf) => Owned(id) && Array.IndexOf(Shelves[(int)shelf],id)>=0;
            HandSkin=Valid(hands,Shelf.Hands)?hands:Good.Original;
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
            else if(Array.IndexOf(Shelves[(int)Shelf.Hands],item)>=0)HandSkin=skin;
            else return false;
            Changed?.Invoke();
            return true;
        }
    }
}
