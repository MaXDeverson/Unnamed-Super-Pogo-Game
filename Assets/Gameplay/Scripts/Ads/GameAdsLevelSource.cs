using Game.Ads;

/// <summary>
/// Tells the ads module how far the player has got. The levels in the <c>AdsConfig</c> wait for it: the loading ad, the
/// banner and the interstitials each come from a level of their own on.
/// </summary>
/// <remarks>
/// The game has no levels, so the player stays at 1 and every ad in the <c>AdsConfig</c> starts from level 1. A game with
/// levels returns its own here (the hero's, the last one opened).
/// </remarks>
public class GameAdsLevelSource : IAdsLevelSource
{
    public int ReachedLevel => 1;
}
