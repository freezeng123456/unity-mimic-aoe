namespace Frontier
{
    public partial class World
    {
        public const string RussianPoleGuard="russian_pole_guard";
        public const string SovnyaDrill="russia_sovnya_drill";
        public const string ServiceRetinues="russia_service_retinues";
        public const string SovnyaCard="card_russia_sovnya_drill";
        public const string ServiceRetinuesCard="card_russia_service_retinues";

        private bool HasRussianDrill(EntityState unit,string technology)
            =>P(unit.owner) is PlayerState owner&&owner.civilization==Russian&&owner.technologies.Contains(technology);

        public bool UsesSovnyaSidearm(EntityState unit)
            =>(unit.def.id is CavalryArcher or Strelet)&&HasRussianDrill(unit,SovnyaDrill);

        private bool HasServiceRetinues(EntityState unit)
            =>unit.def.id==CavalryArcher&&HasRussianDrill(unit,ServiceRetinues);

        private float WeaponBaseDamage(EntityState unit,bool meleeMode)
        {
            float damage=meleeMode?unit.def.meleeDamage:unit.def.damage;
            if(meleeMode||unit.def.damageKind==DamageKind.Melee)
            {
                if(HasRussianDrill(unit,SovnyaDrill))
                    damage+=unit.def.id switch
                    {
                        CavalryArcher=>4,
                        Strelet or RussianPoleGuard=>3,
                        _=>0
                    };
                var bayonet=Rules.Tech(HausaSocketBayonet);
                return bayonet!=null&&P(unit.owner)?.technologies.Contains(bayonet.id)==true&&Applies(bayonet,unit)?damage*1.2f:damage;
            }
            return HasServiceRetinues(unit)?damage*1.25f:damage;
        }
    }
}
