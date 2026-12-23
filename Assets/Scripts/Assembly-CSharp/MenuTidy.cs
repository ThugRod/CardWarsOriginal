using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Takes the free-to-play leftovers (gems, hearts, shop, dead online buttons) off the screens as each scene loads.
/// Widgets are switched off rather than destroyed, because tweens and scripts in the scenes still refer to them.
public static class MenuTidy
{
	private class Rule
	{
		public string Scene;

		/// The end of the object's path in the hierarchy.
		public string Path;

		public Action<Transform> Apply;
	}

	private static readonly Dictionary<string, string[]> CoinSprites = new Dictionary<string, string[]>
	{
		{ "UI_Gem_Icon", new string[1] { "UI_Coin_Icon" } },
		{ "HUD_Gems", new string[2] { "HUD_Coins", "UI_Coin_Icon" } },
		{ "GsGems", new string[2] { "Prize_Coins1", "UI_Coin_Icon" } },
		{ "GsGems_3", new string[2] { "Prize_Coins2", "UI_Coin_Icon" } }
	};

	private static List<Rule> rules;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void Register()
	{
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	private static List<Rule> BuildRules()
	{
		List<Rule> list = new List<Rule>();
		Action<string, string, Action<Transform>> on = delegate(string scene, string path, Action<Transform> apply)
		{
			list.Add(new Rule { Scene = scene, Path = path, Apply = apply });
		};

		const string menu = "AdventureTime";
		on(menu, "G_PlayerStats/CoinsAndGems/Gems", Hide);
		on(menu, "G_PlayerStats/CoinsAndGems/Inventory", MoveTo(-600f, null));
		foreach (string name in new string[8] { "Stamina", "Stamina_BG", "Stamina_Frame", "Stamina_Timer", "Stamina_Value", "StaminaMax_Value", "StaminaSlash", "HeartRoot" })
		{
			on(menu, "G_PlayerStats/PlayerData/" + name, Hide);
		}
		on(menu, "G_PlayerStats/PlayerData/BG_Root/PlayerName_BG", CutOffHeartBar);
		on(menu, "D_0_MarketMenu/ButtonStamina", Hide);
		on(menu, "D_0_MarketMenu/ButtonGems", Hide);
		on(menu, "D_0_MarketMenu/ButtonFriends", Hide);
		on(menu, "D_0_MarketMenu/ButtonInventory", MoveTo(0f, 0f));
		on(menu, "D_3_MarketInventory/PurchasePanel/GemsButton", Hide);
		on(menu, "D_3_MarketInventory/PurchasePanel/CoinsButton", MoveTo(0f, null));
		on(menu, "E_1_YesNoWindow/StoreButton", Hide);
		on(menu, "I_0_ExtrasMenu/ExtrasMenu_DailyGift", Hide);
		on(menu, "I_0_ExtrasMenu/ExtrasMenu_Dungeon", MoveTo(0f, null));
		on(menu, "I_4_Dungeon/Buttons/GoButton/BattleButtonRoot/Heart", Hide);
		on(menu, "I_4_Dungeon/Buttons/GoButton/BattleButtonRoot/Stamina", Hide);
		on(menu, "A_0_OptionsMenu/CartoonNetwork", Hide);
		on(menu, "A_1_SettingsAudio/Notifications_Button", Hide);
		on(menu, "A_1_SettingsAudio/BattleWheel_Button", MoveTo(-11f, null));
		if (!SQSettings.Online)
		{
			on(menu, "A_0_OptionsMenu/YourID", Hide);
			on(menu, "F_0_QuestsMenu/QuestMenu_Multiplayer", Hide);
			on(menu, "F_0_QuestsMenu/QuestMenu_LeaderBoards", Hide);
			on(menu, "F_0_QuestsMenu/QuestMenu_Mapbutton_Solo", MoveTo(null, -60f));
			on(menu, "F_0_QuestsMenu/QuestMenu_Mapbutton_FionnaCake", MoveTo(null, -107f));
			on(menu, "F_1_QuestsMap_BottomInfo/OfflineStatus", Hide);
			on(menu, "G_PlayerStats/PlayerData/Trophies", Hide);
		}

		const string map = "QuestMapScene";
		on(map, "L_FreeGem/Gem/Art", ShowCoin);
		foreach (string panel in new string[2] { "F_QuestInfo", "O_1_PVPQuestInfo" })
		{
			on(map, panel + "/GoButton/BattleButtonRoot/Heart", Hide);
			on(map, panel + "/GoButton/BattleButtonRoot/Stamina", Hide);
		}

		const string battle = "BattleScene";
		on(battle, "M_0_PlayerStats/CoinsAndGems/Gems", Hide);
		on(battle, "M_0_PlayerStats/PlayerData/BG_Root/PlayerName_BG", CutOffHeartBar);
		if (!SQSettings.Online)
		{
			on(battle, "M_0_PlayerStats/PlayerData/Trophies", Hide);
		}
		foreach (string name in new string[4] { "Stamina", "Stamina_BG", "Stamina_Frame", "Stamina_Timer" })
		{
			on(battle, "M_0_PlayerStats/PlayerData/" + name, Hide);
		}
		on(battle, "N_0_WinnerResult/CoinsGems/Gem", Hide);
		on(battle, "N_0_WinnerResult/CoinsGems/Gem_Label", Hide);
		// "Buy more?" led to the gem shop. There is only something to dismiss now.
		on(battle, "M_7_OutOfGems/OKButton", Hide);
		on(battle, "M_7_OutOfGems/QuitButton", MoveTo(0f, null));
		on(battle, "M_7_OutOfGems/QuitButton/Label", SetText("!!D_3_OK"));
		on(battle, "M_7_OutOfGems/BG_Gem", Hide);
		on(battle, "P_10_NotEnoughGems/Background/Gem", Hide);
		on(battle, "P_10_NotEnoughGems/Button_Yes", Hide);
		on(battle, "P_10_NotEnoughGems/Button_No", MoveTo(0f, null));
		on(battle, "P_10_NotEnoughGems/Button_No/Label_Header", SetText("!!D_3_OK"));
		return list;
	}

	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (rules == null)
		{
			SQSettings.Init();
			rules = BuildRules();
		}
		List<Rule> sceneRules = rules.FindAll((Rule r) => r.Scene == scene.name);
		if (sceneRules.Count == 0)
		{
			return;
		}
		HashSet<Rule> unused = new HashSet<Rule>(sceneRules);
		foreach (GameObject root in scene.GetRootGameObjects())
		{
			foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
			{
				foreach (Rule rule in sceneRules)
				{
					if (PathEndsWith(t, rule.Path))
					{
						rule.Apply(t);
						unused.Remove(rule);
					}
				}
			}
			foreach (UISprite sprite in root.GetComponentsInChildren<UISprite>(true))
			{
				UseCoinSprite(sprite);
			}
		}
		foreach (Rule rule in unused)
		{
			Debug.LogWarning("MenuTidy: nothing at " + rule.Scene + ": " + rule.Path);
		}
	}

	private static bool PathEndsWith(Transform t, string path)
	{
		int end = path.Length;
		while (true)
		{
			int slash = path.LastIndexOf('/', end - 1);
			int length = end - slash - 1;
			string name = t.name;
			if (name.Length != length || string.CompareOrdinal(path, slash + 1, name, 0, length) != 0)
			{
				return false;
			}
			if (slash < 0)
			{
				return true;
			}
			end = slash;
			t = t.parent;
			if (t == null)
			{
				return false;
			}
		}
	}

	private static void Hide(Transform t)
	{
		// Panel fades switch colliders back on, so the object is also shrunk to nothing.
		t.localScale = Vector3.zero;
		foreach (UIWidget widget in t.GetComponentsInChildren<UIWidget>(true))
		{
			widget.enabled = false;
		}
		foreach (UnityEngine.UI.Graphic graphic in t.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
		{
			graphic.enabled = false;
		}
		foreach (Renderer renderer in t.GetComponentsInChildren<Renderer>(true))
		{
			renderer.enabled = false;
		}
		foreach (Collider collider in t.GetComponentsInChildren<Collider>(true))
		{
			collider.enabled = false;
		}
	}

	/// The heart and its bar are painted into the player info frame. Use the part before them, closed off with the frame's right edge.
	private static void CutOffHeartBar(Transform t)
	{
		const string full = "HUD_PlayerInfo", start = "HUD_PlayerInfo_NoHearts", end = "HUD_PlayerInfo_End";
		UISprite frame = t.GetComponent<UISprite>();
		if (frame == null || frame.atlas == null || frame.spriteName != full || frame.atlas.GetSprite(start) == null || frame.atlas.GetSprite(end) == null)
		{
			return;
		}
		UISprite edge = UnityEngine.Object.Instantiate(t.gameObject, t.parent).GetComponent<UISprite>();
		edge.name = "PlayerName_BG_End";
		Vector3 scale = t.localScale;
		float cut = PixelWidth(frame, full) - PixelWidth(frame, start);
		frame.spriteName = start;
		t.localScale = new Vector3(scale.x - cut, scale.y, scale.z);
		edge.spriteName = end;
		edge.transform.localPosition = t.localPosition + new Vector3(scale.x - cut, 0f, 0f);
		edge.transform.localRotation = t.localRotation;
		edge.transform.localScale = new Vector3(PixelWidth(frame, end), scale.y, scale.z);
	}

	private static float PixelWidth(UISprite sprite, string name)
	{
		float width = sprite.atlas.GetSprite(name).outer.width;
		if (sprite.atlas.coordinates == UIAtlas.Coordinates.TexCoords)
		{
			width *= sprite.atlas.texture.width;
		}
		return width * sprite.atlas.pixelSize;
	}

	private static Action<Transform> MoveTo(float? x, float? y)
	{
		return delegate(Transform t)
		{
			Vector3 position = t.localPosition;
			t.localPosition = new Vector3(x ?? position.x, y ?? position.y, position.z);
		};
	}

	private static Action<Transform> SetText(string key)
	{
		return delegate(Transform t)
		{
			UILabel label = t.GetComponent<UILabel>();
			if (label != null)
			{
				label.text = KFFLocalization.Get(key);
			}
		};
	}

	/// For a gem whose own atlas has no coin: borrows the coin, and its atlas, from another sprite in the scene.
	private static void ShowCoin(Transform t)
	{
		const string coin = "UI_Coin_Icon";
		UISprite sprite = t.GetComponent<UISprite>();
		foreach (UISprite other in t.root.GetComponentsInChildren<UISprite>(true))
		{
			if (sprite != null && other.atlas != null && other.atlas.GetSprite(coin) != null)
			{
				sprite.atlas = other.atlas;
				sprite.spriteName = coin;
				float size = Mathf.Max(t.localScale.x, t.localScale.y);
				t.localScale = new Vector3(size, size, t.localScale.z);
				return;
			}
		}
	}

	private static void UseCoinSprite(UISprite sprite)
	{
		string[] replacements;
		if (sprite.atlas == null || string.IsNullOrEmpty(sprite.spriteName) || !CoinSprites.TryGetValue(sprite.spriteName, out replacements))
		{
			return;
		}
		foreach (string replacement in replacements)
		{
			if (sprite.atlas.GetSprite(replacement) != null)
			{
				sprite.spriteName = replacement;
				return;
			}
		}
	}
}
