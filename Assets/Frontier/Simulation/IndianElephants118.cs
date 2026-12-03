namespace Frontier
{
    public partial class World
    {
        public const string Brahmin = "brahmin", FlailElephant = "flail_elephant",
            MahoutLancer = "mahout_lancer", Howdah = "howdah", SiegeElephant = "siege_elephant";

        public static bool IsIndianWarElephant(string id) =>
            id is FlailElephant or MahoutLancer or Howdah or SiegeElephant;

        private string OpeningScoutDefinition(int player) => OpeningScoutDefinition(Players[player].civilization);

        private static string OpeningScoutDefinition(string civilization) =>
            civilization switch
            {
                Indian=>Brahmin,
                Lakota=>LakotaWarChief,
                Aztec=>AztecLakeGuide,
                Haudenosaunee=>HaudGuide,
                Inca=>IncaRunner,
                UnitedStates=>AmericanSurveyor,
                Mexico=>MexicanSurveyor,
                Denmark=>DanishScout,
                Poland=>PolishHetman,
                _=>"explorer"
            };

        public float MeleeAreaRadius(EntityState unit) =>
            unit.def.id == Brahmin && (P(unit.owner)?.age ?? 0) < 2 ? 0 :
            unit.def.meleeSplash+(unit.def.id==CavalryArcher&&UsesSovnyaSidearm(unit)?1.25f:0);
    }
}
