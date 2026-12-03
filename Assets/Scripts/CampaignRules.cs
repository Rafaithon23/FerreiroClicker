public static class CampaignRules
{
    public const int LegendaryHammerTier = 3;
    public const int DarkKnightEnemyTier = 4;
    // Confere a vitória com o martelo lendário contra os Cavaleiros Negros.
    public static bool IsVictory(int hammerTier, int enemyTier, bool cleared)
        => cleared && hammerTier >= LegendaryHammerTier && enemyTier == DarkKnightEnemyTier;
}
