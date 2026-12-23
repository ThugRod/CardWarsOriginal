using UnityEngine;

[RequireComponent(typeof(UITexture))]
public class LoadingScreenScript : MonoBehaviour
{
	/// The part of the height that is a black strip, painted into these pictures at the top and again at the bottom.
	private const float Strip = 34f / 512f;

	private UITexture picture;

	private void Awake()
	{
		picture = GetComponent<UITexture>();
		picture.uvRect = new Rect(0f, Strip, 1f, 1f - 2f * Strip);
		Vector3 scale = base.transform.localScale;
		base.transform.localScale = new Vector3(scale.x, scale.y * (1f - 2f * Strip), scale.z);
	}

	private void Update()
	{
		ScreenFill.Cover(picture);
	}

	private void Start()
	{
		if (GameState.Instance == null)
		{
			return;
		}
		QuestData activeQuest = GameState.Instance.ActiveQuest;
		if (activeQuest == null)
		{
			return;
		}
		UITexture componentInChildren = GetComponentInChildren<UITexture>();
		if (!string.IsNullOrEmpty(activeQuest.LoadingScreenTextureName))
		{
			Texture texture = SLOTGameSingleton<SLOTResourceManager>.GetInstance().LoadResource(activeQuest.LoadingScreenTextureName) as Texture;
			if (texture != null)
			{
				componentInChildren.mainTexture = texture;
			}
		}
	}
}
