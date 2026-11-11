#if UNITY_EDITOR
public static class PrepareNative147
{
    public static void Prepare()
    {
        InspectJanissary147.Run();
        PrepareJanissary147.Prepare();
    }
    // Cold-start this method after Prepare exits. Validate the serialized clips
    // the player will load, without in-memory curve-edit caches from authoring.
    public static void ReviewAndBuild()
    {
        PrepareJanissary147.RenderKeyPoses();
        BuildOttomanBattle147.Build();
    }
}
#endif
