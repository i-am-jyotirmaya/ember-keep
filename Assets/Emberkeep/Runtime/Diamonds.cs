using System;

namespace Emberkeep
{
    // One purse per local player. Simulations can use an unsaved purse.
    internal sealed class Diamonds
    {
        public const int Cost=3, HitsPerGem=4;
        int local;
        internal KeeperStore Store { get; set; }
        internal int Local => local;
        public int Balance => (int)Math.Min(int.MaxValue,(long)local+(Store?.AvailableDiamonds??0));

        // Transfer only the shortfall. The verifier debits it once, then the
        // profile commits the credit and clears the pending operation together.
        internal void Pay(int price,Action<bool> ready)
        {
            if(price<=0 || price>Balance || Store?.Funding==true) { ready(false); return; }
            if(local>=price) { ready(true); return; }
            Store.Fund(price-local,ready);
        }

        internal void Credit(long amount)
        {
            local=(int)Math.Min(int.MaxValue,local+amount);
        }

        readonly Action<int> save;

        public Diamonds(int balance=Cost,Action<int> save=null)
        {
            local=Math.Max(balance,0);
            this.save=save;
        }

        public void Earn()
        {
            Credit(1);
            save?.Invoke(local);
        }

        public bool Spend(int price=Cost)
        {
            if(price<=0 || local<price) return false;
            local-=price;
            save?.Invoke(local);
            return true;
        }
    }
}
