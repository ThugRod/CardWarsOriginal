using System;
using System.Runtime.CompilerServices;
using UnityEngine;

public class DungeonWorldItem : MonoBehaviour
{
	public GameObject WidgetHighlight;

	public GameObject WidgetLocked;

	public UILabel LabelName;

	public UILabel LabelUnlockTime;

	public UISprite Icon;

	private DateTime lockEventTime;

	public DungeonData Dungeon { get; private set; }

	public bool Locked { get; private set; }

	[method: MethodImpl(32)]
	public event Action<DungeonWorldItem> OnSelectEvent;

	public void SetData(DungeonData dungeon)
	{
		Dungeon = dungeon;
		LabelName.text = KFFLocalization.Get(dungeon.Name);
		Icon.spriteName = dungeon.IconName;
		UpdateLockStatus();
		SetHighlighted(false);
	}

	public void SetHighlighted(bool highlighted)
	{
		WidgetHighlight.SetActive(highlighted);
	}

	private void Update()
	{
		UpdateLockStatus();
	}

	private void OnClick()
	{
		if (this.OnSelectEvent != null)
		{
			this.OnSelectEvent(this);
		}
	}

	/// Every dungeon is open every day.
	private void UpdateLockStatus()
	{
		Locked = false;
		WidgetLocked.SetActive(false);
		LabelUnlockTime.text = string.Empty;
	}
}
