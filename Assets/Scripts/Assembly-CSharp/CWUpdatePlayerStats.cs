using System;
using UnityEngine;

public class CWUpdatePlayerStats : MonoBehaviour
{
	private PlayerInfoScript pInfo;

	private GameState GameInstance;

	public UILabel nameLabel;

	public UILabel rankLabel;

	public UILabel coinLabel;

	public UILabel NumTrophies;

	public UILabel inventoryLabel;

	public UIFilledSprite xpBar;

	public UILabel xpLabel;

	private GlobalFlags gflags;

	private static CWUpdatePlayerStats g_updatePlayerStats;

	public bool holdUpdateFlag;

	private void Awake()
	{
		g_updatePlayerStats = this;
	}

	public static CWUpdatePlayerStats GetInstance()
	{
		return g_updatePlayerStats;
	}

	private void Start()
	{
		pInfo = PlayerInfoScript.GetInstance();
		nameLabel.text = pInfo.name;
		GameInstance = GameState.Instance;
		gflags = GlobalFlags.Instance;
		if (gflags.ReturnToMainMenu && gflags.Cleared)
		{
			inventoryLabel.text = pInfo.DeckManager.GetSortedInventory().Count + "/" + pInfo.MaxInventory;
			NumTrophies.text = pInfo.TotalTrophies.ToString();
			holdUpdateFlag = true;
		}
	}

	private void Update()
	{
		if (pInfo == null)
		{
			pInfo = PlayerInfoScript.GetInstance();
		}
		try
		{
			Deck currentDeck = GetCurrentDeck();
			LeaderItem leaderItem = null;
			if (currentDeck != null)
			{
				leaderItem = currentDeck.Leader;
			}
			if (leaderItem != null)
			{
				rankLabel.text = leaderItem.Rank.ToString();
			}
			if (nameLabel != null && leaderItem != null)
			{
				nameLabel.text = leaderItem.Form.Name;
			}
			if (xpBar != null && leaderItem != null)
			{
				xpBar.fillAmount = (float)leaderItem.XP / (float)(leaderItem.ToNextRank + leaderItem.XP);
			}
			if (xpLabel != null && leaderItem != null)
			{
				xpLabel.text = leaderItem.XP + "/" + (leaderItem.ToNextRank + leaderItem.XP);
			}
		}
		catch (ArgumentOutOfRangeException)
		{
		}
		if (!holdUpdateFlag && inventoryLabel != null)
		{
			inventoryLabel.text = pInfo.DeckManager.GetSortedInventory().Count + "/" + pInfo.MaxInventory;
		}
		coinLabel.text = pInfo.Coins.ToString();
		NumTrophies.text = pInfo.TotalTrophies.ToString();
	}

	private Deck GetCurrentDeck()
	{
		Deck result = null;
		if (CWDeckController.GetInstance() != null)
		{
			int currentDeck = CWDeckController.GetInstance().currentDeck;
			result = pInfo.DeckManager.Decks[currentDeck];
		}
		else if (GameInstance != null)
		{
			result = GameInstance.GetDeck(PlayerType.User);
		}
		return result;
	}
}
