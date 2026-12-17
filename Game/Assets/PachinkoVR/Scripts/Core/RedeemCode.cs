using System;

namespace PachinkoVR.Core {
    public enum VoucherResult { Enter, Invalid, Used, Owned, Full, Tickets, Item, Unavailable }

    public sealed partial class PachinkoSession {
        // Validate everything before mutating the receipt ledger or wallet. A rejected
        // item code never deducts tickets, and a new skin does not replace equipped gear.
        public VoucherResult RedeemCode(VoucherBook book,string digits,Func<string,bool> used,
                                Action<string> mark,out int value){
            value=0;
            if(book==null)return VoucherResult.Unavailable;
            if(!book.Find(digits,out var stamp,out int grant))return VoucherResult.Invalid;
            if(used(stamp))return VoucherResult.Used;
            if(grant>0){
                // Leave room for the next earned payout.
                if(grant>1000||TotalTickets>int.MaxValue-grant-MaxTicketsPerRound)return VoucherResult.Full;
            }else{
                var id=(Good)(-grant);
                if(Cost(id)<=0)return VoucherResult.Invalid;
                if(Owned(id))return VoucherResult.Owned;
            }
            mark(stamp);
            value=Math.Abs(grant);
            if(grant>0)Tickets+=grant;
            else OwnedMask|=1<<value;
            Changed?.Invoke();
            return grant>0?VoucherResult.Tickets:VoucherResult.Item;
        }
    }
}
