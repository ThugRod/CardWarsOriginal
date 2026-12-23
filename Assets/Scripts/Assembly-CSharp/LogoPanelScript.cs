using System.Collections;
using UnityEngine;

/// Covers the menu with the loading picture until the game is ready. It used to play three company logos first.
public class LogoPanelScript : MonoBehaviour
{
	public UITexture CNLogo;

	public UITexture D3Logo;

	public UITexture KFFLogo;

	public UITexture Loading;

	public UITexture Background;

	private void Start()
	{
		foreach (UITexture logo in new UITexture[4] { CNLogo, D3Logo, KFFLogo, Background })
		{
			if (logo != null)
			{
				logo.enabled = false;
			}
		}
		if (Loading != null)
		{
			Loading.enabled = true;
			Loading.color = Color.white;
		}
		bool isReturn = GlobalFlags.Instance.ReturnToMainMenu || GlobalFlags.Instance.ReturnToBuildDeck;
		if (!isReturn && !AuthScreenController.AuthStarted)
		{
			PlayerInfoScript.GetInstance().Login();
		}
	}

	private void Update()
	{
		if (Loading != null)
		{
			ScreenFill.Cover(Loading);
		}
	}

	public void Complete()
	{
		if (Loading != null)
		{
			Loading.enabled = false;
		}
		Object.Destroy(base.gameObject);
		SLOTGame.GetInstance().StartCoroutine(DelayedResourceUnload());
	}

	private static IEnumerator DelayedResourceUnload()
	{
		yield return 0;
		yield return 0;
		Resources.UnloadUnusedAssets();
	}
}
