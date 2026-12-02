public static class ForestPatrolQuest
{
    public enum Stage { NotStarted, HuntSlime, ReturnToGuild, Complete }
    public const int RewardCoins = 25;

    public static string ObjectiveFor(Stage stage)
    {
        switch (stage)
        {
            case Stage.HuntSlime: return "Forest Patrol: defeat the slime on the eastern forest path.";
            case Stage.ReturnToGuild: return "Forest Patrol: return to the receptionist for your reward.";
            case Stage.Complete: return "Forest Patrol complete. Your 25-coin reward has been claimed.";
            default: return "Speak to the receptionist about Forest Patrol.";
        }
    }
}
