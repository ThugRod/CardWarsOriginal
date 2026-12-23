using System;
using UnityEngine;

/// The message window of AppUpdater: a copy of the menu's yes/no popup, made taller and with its own buttons.
public class UpdatePopup : MonoBehaviour
{
	private class Button : MonoBehaviour
	{
		public Action Clicked;

		private void OnClick()
		{
			if (Clicked != null)
			{
				Clicked();
			}
		}
	}

	private UILabel message;

	private Button yes;

	private Button no;

	/// Null when there is no menu to show it on.
	public static UpdatePopup Create()
	{
		foreach (ConfirmPopupController original in Resources.FindObjectsOfTypeAll<ConfirmPopupController>())
		{
			if (original.name != "I_9_ConfirmPopup" || original.gameObject.scene != MenuController.GetInstance().gameObject.scene)
			{
				continue;
			}
			GameObject copy = Instantiate(original.gameObject, original.transform.parent);
			copy.name = "UpdatePopup";
			// Its scripts and animations still act on the original.
			foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true))
			{
				if (script is ConfirmPopupController || script is UITweener || script is UIButtonMessage)
				{
					DestroyImmediate(script);
				}
			}
			UpdatePopup popup = copy.AddComponent<UpdatePopup>();
			popup.Build();
			copy.SetActive(true);
			return popup;
		}
		return null;
	}

	private void Build()
	{
		transform.localScale = Vector3.one;
		Resize("StaticArt/Frame", 1240f, 700f);
		Resize("StaticArt/Background", 1200f, 650f);
		Transform title = transform.Find("Title");
		title.localPosition = new Vector3(0f, 95f, title.localPosition.z);
		message = title.GetComponentInChildren<UILabel>(true);
		message.transform.localScale = new Vector3(52f, 52f, 1f);
		message.lineWidth = 1080;
		message.multiLine = true;
		message.lineHeight = 430;
		message.maxFontSize = 56;
		message.shrinkToFit = true;
		yes = MakeButton("Buttons/Button_Yes");
		no = MakeButton("Buttons/Button_No");
	}

	private void Resize(string path, float width, float height)
	{
		Transform t = transform.Find(path);
		t.localScale = new Vector3(width, height, t.localScale.z);
	}

	private Button MakeButton(string path)
	{
		Transform t = transform.Find(path);
		t.localPosition = new Vector3(t.localPosition.x, -215f, t.localPosition.z);
		return t.gameObject.AddComponent<Button>();
	}

	/// A button without a label is hidden; one that is left alone moves to the middle.
	public void Show(string text, string yesKey, Action onYes, string noKey, Action onNo)
	{
		message.text = text;
		Set(yes, yesKey, onYes, (noKey == null) ? 0f : -250f);
		Set(no, noKey, onNo, (yesKey == null) ? 0f : 250f);
	}

	private static void Set(Button button, string key, Action clicked, float x)
	{
		button.gameObject.SetActive(key != null);
		button.Clicked = clicked;
		if (key != null)
		{
			button.transform.localPosition = new Vector3(x, button.transform.localPosition.y, button.transform.localPosition.z);
			button.GetComponentInChildren<UILabel>(true).text = KFFLocalization.Get(key);
		}
	}

	public void Close()
	{
		Destroy(gameObject);
	}
}
