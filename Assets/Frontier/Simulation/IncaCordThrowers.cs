namespace Frontier
{
    public partial class World
    {
        public const string IncaCordThrower="inca_cord_thrower";
        public const float CordBindDuration=2.6f;
        public const float CordBoundSpeed=.68f;

        public static bool IsCordBindTarget(EntityDef definition)=>definition.kind==EntityKind.Unit&&
            !definition.waterborne&&(definition.tags&Tags.Cavalry)!=0;

        private void BindMountedUnit(EntityState target,ProjectileState shot)
        {
            if(!target.Alive||!IsCordBindTarget(target.def))return;
            bool alreadyBound=target.cordBindUntil>Time;
            target.cordBindUntil=Time+CordBindDuration;
            if(!alreadyBound)
                Emit("CordBind",shot.owner,shot.source,"Weighted cord slowed cavalry",CordBindDuration,target.id,target.position);
        }
    }
}
