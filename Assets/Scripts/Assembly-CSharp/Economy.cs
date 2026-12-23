/// Coins are the only currency. These are the prices and rewards that used to be paid in gems.
public static class Economy
{
	/// What one gem from an older save, or from a gem reward, is worth.
	public const int CoinsPerGem = 1000;

	public const int ThirdStarBonus = 500;

	/// Reviving after a defeat.
	public const int ReviveCost = 500;

	public static int GemsToCoins(int gems)
	{
		if (gems <= 0)
		{
			return 0;
		}
		return (gems > int.MaxValue / CoinsPerGem) ? int.MaxValue : (gems * CoinsPerGem);
	}
}
