#if UNITY_EDITOR
public static class PrepareNative148
{
    // Intake precedes the Python manifest; authoring and cold playback stay separate.
    public static void ReviewAndBuild()
    {
        PrepareFrenchEarly148.RenderKeyPoses();
        BuildFrenchEarlyBattle148.Build();
    }
}
#endif
