#if DECENNIUM_TEST_ONLY && (UNITY_EDITOR || DEVELOPMENT_BUILD || HEADLESS_TESTS)
using System;

namespace Decennium.Foundation.Laboratory
{
    public enum MagazineReloadStatus { Loaded, NoFreeLoadingHand, NoCarriedBolts, MagazineFull }

    public sealed class MagazineReloadResult
    {
        public MagazineReloadStatus Status { get; }
        public RepeatingFiveMagazine Magazine { get; }
        public int CarriedBoltsRemaining { get; }
        public int BoltsLoaded { get; }
        internal MagazineReloadResult(MagazineReloadStatus status,RepeatingFiveMagazine magazine,int carriedRemaining,int loaded)
        {Status=status;Magazine=magazine;CarriedBoltsRemaining=carriedRemaining;BoltsLoaded=loaded;}
    }

    /// <summary>The public Repeating 5 fixture retains its original capacity. Native
    /// shots derive capacity from the actual weapon and versioned snapshot. Each
    /// paid reload still moves at most five actual bolts from carried inventory.</summary>
    public sealed class RepeatingFiveMagazine
    {
        public const int Capacity=5;
        internal const int MaxReloadPerAction=5;
        private readonly int magazineCapacity;
        public int LoadedBolts { get; }
        public bool CanFire=>LoadedBolts>0;

        public RepeatingFiveMagazine(int loadedBolts=0):this(loadedBolts,Capacity) {}
        private RepeatingFiveMagazine(int loadedBolts,int capacity)
        {
            if(loadedBolts<0||loadedBolts>capacity)throw new ArgumentOutOfRangeException(nameof(loadedBolts));
            LoadedBolts=loadedBolts;magazineCapacity=capacity;
        }
        internal static RepeatingFiveMagazine FromWeapon(Snapshot s,RepeatingCrossbowRecord weapon)
            =>new RepeatingFiveMagazine(weapon.LoadedBoltLots.Count,CampfireTenShotProfile.Capacity(s,weapon));
        internal static int ReloadMaximum(Snapshot s,RepeatingCrossbowRecord weapon,AmmunitionLotRecord lot)
            =>Math.Min(MaxReloadPerAction,Math.Min(CampfireTenShotProfile.Capacity(s,weapon)-weapon.LoadedBoltLots.Count,lot.AvailableQuantity));

        /// <summary>One bolt is spent for each attack attempt, independent of its hit result.</summary>
        public bool TrySpendForAttack(out RepeatingFiveMagazine remaining)
        {
            if(LoadedBolts==0){remaining=this;return false;}
            remaining=new RepeatingFiveMagazine(LoadedBolts-1,magazineCapacity);return true;
        }

        /// <summary>Models the source-defined transfer of up to the free capacity from carried bolts.
        /// The tactical caller must separately validate and spend the required Action.</summary>
        public MagazineReloadResult Reload(int carriedBolts,bool hasFreeLoadingHand)
        {
            if(carriedBolts<0)throw new ArgumentOutOfRangeException(nameof(carriedBolts));
            if(!hasFreeLoadingHand)return new MagazineReloadResult(MagazineReloadStatus.NoFreeLoadingHand,this,carriedBolts,0);
            if(LoadedBolts==magazineCapacity)return new MagazineReloadResult(MagazineReloadStatus.MagazineFull,this,carriedBolts,0);
            if(carriedBolts==0)return new MagazineReloadResult(MagazineReloadStatus.NoCarriedBolts,this,0,0);
            int loaded=Math.Min(MaxReloadPerAction,Math.Min(magazineCapacity-LoadedBolts,carriedBolts));
            return new MagazineReloadResult(MagazineReloadStatus.Loaded,new RepeatingFiveMagazine(LoadedBolts+loaded,magazineCapacity),carriedBolts-loaded,loaded);
        }
    }
}
#endif
