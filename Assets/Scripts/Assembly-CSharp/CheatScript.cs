using UnityEngine;

public class CheatScript : MonoBehaviour
{
	public int ID;

	private void OnClick()
	{
		if (Debug.isDebugBuild && ID == 1)
		{
			PlayerInfoScript.GetInstance().Coins += 1000;
		}
	}
}
