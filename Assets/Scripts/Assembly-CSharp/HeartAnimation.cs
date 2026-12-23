using UnityEngine;

/// Starts a dungeon stage from its play button. (Named after the hearts that used to fly to the button first.)
public class HeartAnimation : MonoBehaviour
{
	public GameObject heartTweenDoneTarget;

	public string heartTweenDoneFunctionName;

	public Collider[] collidersToDisable;

	public GameObject heart;

	public UITweener blinkTween;

	private void Awake()
	{
		if (heart != null)
		{
			heart.SetActive(false);
		}
	}

	public void StartAnimation()
	{
		foreach (Collider collider in collidersToDisable)
		{
			if (collider != null)
			{
				collider.enabled = false;
			}
		}
		if (GetComponent<Collider>() != null)
		{
			GetComponent<Collider>().enabled = false;
		}
		if (blinkTween != null)
		{
			blinkTween.enabled = false;
		}
		if (!string.IsNullOrEmpty(heartTweenDoneFunctionName))
		{
			GameObject target = ((heartTweenDoneTarget != null) ? heartTweenDoneTarget : base.gameObject);
			target.SendMessage(heartTweenDoneFunctionName, base.gameObject, SendMessageOptions.DontRequireReceiver);
		}
	}
}
