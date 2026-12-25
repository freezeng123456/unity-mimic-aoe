using UnityEngine;

namespace Frontier
{
    public enum NoticeCue { None, Shipment, AgeAdvanced, PopulationShortage, ResourceDepleted, BuildingComplete, Treasure, Raid }

    // Keep the gameplay event mapping independent of the recorded signals.
    public static class NoticeSoundClips
    {
        public static bool TryClassify(string kind, out NoticeCue cue)
        {
            switch (kind)
            {
                case "ShipmentArrived": cue = NoticeCue.Shipment; return true;
                case "AgeAdvanced": cue = NoticeCue.AgeAdvanced; return true;
                case "PopulationShortage": cue = NoticeCue.PopulationShortage; return true;
                case "ResourceDepleted": cue = NoticeCue.ResourceDepleted; return true;
                case "BuildingComplete": cue = NoticeCue.BuildingComplete; return true;
                case "TreasureClaimed": cue = NoticeCue.Treasure; return true;
                default: cue = NoticeCue.None; return false;
            }
        }

        public static AudioClip Create(NoticeCue cue) =>
            FieldSoundBank.Copy("Notices/" + cue, "Notice " + cue);
    }
}
