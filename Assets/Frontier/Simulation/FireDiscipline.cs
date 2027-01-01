namespace Frontier
{
    public enum FireDiscipline { Automatic, Counter, ArtilleryFirst, Silent }

    public partial class World
    {
        static bool UsesFireDiscipline(EntityDef d)=>d!=null&&d.kind==EntityKind.Unit&&
            !d.civilian&&!d.healer&&(d.tags&(Tags.Villager|Tags.Guardian))==0&&d.damage>0;

        public static bool CanSetFireDiscipline(EntityState unit)=>unit?.Alive==true&&unit.owner>=0&&
            unit.garrisonedIn==0&&unit.Complete&&UsesFireDiscipline(unit.def);

        CommandResult SetFireDiscipline(GameCommand c)
        {
            if((uint)c.index>(uint)FireDiscipline.Silent)return CommandResult.Fail("Unknown fire discipline");
            var policy=(FireDiscipline)c.index;
            bool applied=false;
            foreach(int id in c.actors)
            {
                var unit=Get(id);
                if(unit?.owner!=c.player||!CanSetFireDiscipline(unit))continue;
                applied=true;
                if(unit.fireDiscipline==policy)continue;
                unit.fireDiscipline=policy;
                // An explicit order still owns its aim. Unfired automatic shots can be
                // withheld, but never recall live projectiles or reset the reload timer.
                var order=unit.orders.Count>0?unit.orders.Peek():null;
                if(order?.kind==OrderKind.Attack)continue;
                unit.scanAt=Time;
                if(policy==FireDiscipline.Silent&&order?.kind!=OrderKind.AttackMove)
                {
                    unit.fireAt=-1;
                    unit.fulaniLongShot=false;
                    unit.attackTarget=0;
                    if(order==null)unit.path.Clear();
                }
                else if(unit.fireAt<0)unit.attackTarget=0;
            }
            return applied?CommandResult.Ok("Fire discipline changed"):CommandResult.Fail("Select armed troops or warships");
        }

        // Only rank observed, legal targets after normal range and patrol filters.
        // A preferred victim cannot drag a formation past an enemy already in reach.
        float TargetPreference(EntityState unit,EntityState target,float distance)
        {
            if(unit.fireDiscipline is not (FireDiscipline.Counter or FireDiscipline.ArtilleryFirst))return 0;
            bool melee=UsesMelee(unit,target,distance);
            if(distance<MinimumWeaponRange(unit,target,melee)||distance>(melee?1.4f:RangedRange(unit,target))+.1f)return 0;
            if(unit.fireDiscipline==FireDiscipline.ArtilleryFirst)return (target.def.tags&Tags.Artillery)!=0?2:1;
            bool naval=TexasMarineNavalTarget(unit,target);
            var kind=naval||target.def.kind==EntityKind.Building&&unit.def.siegeDamage>0?
                DamageKind.Siege:melee?DamageKind.Melee:unit.def.damageKind;
            float bonus=HitMultiplier(unit,target,kind,naval,unit.def.id==TexasNapoleonGun&&distance<TexasNapoleonCaseRange);
            return bonus>1?bonus:1;
        }
    }
}
