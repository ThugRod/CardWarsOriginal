using System.Collections.Generic;
using JsonFx.Json;
using Multiplayer;
using UnityEngine;

public class PlayQuestButton : AsyncData<string>
{
	public GameObject heartTweenDoneEvents;

	public Collider[] collidersToDisable;

	public GameObject heart;

	public UITweener blinkTween;

	public UIButtonTween FailedToGetDeck;

	public UIButtonTween LoadingActivityShow;

	public UIButtonTween LoadingActivityHide;

	public RefreshMatch RefreshMatchScript;

	private CWQuestLoad cwQuestLoad;

	private void Awake()
	{
		if (heartTweenDoneEvents != null)
		{
			cwQuestLoad = heartTweenDoneEvents.GetComponent(typeof(CWQuestLoad)) as CWQuestLoad;
		}
		if (heart != null)
		{
			heart.SetActive(false);
		}
	}

	public void StringCallback(string data, ResponseFlag flag)
	{
		Asyncdata.Set(flag, data);
	}

	private void Update()
	{
		if (Asyncdata.processed)
		{
			return;
		}
		Asyncdata.processed = true;
		if ((bool)LoadingActivityHide)
		{
			LoadingActivityHide.Play(true);
		}
		if (Asyncdata.MP_Data != null)
		{
			CWMPMapController.MPData mLastMPData = CWMPMapController.GetInstance().mLastMPData;
			Dictionary<string, object> dictionary = JsonReader.Deserialize<Dictionary<string, object>>(Asyncdata.MP_Data);
			if (dictionary != null)
			{
				mLastMPData.mCards = (string[])dictionary["cards"];
				StartQuest();
			}
		}
		else if ((bool)FailedToGetDeck)
		{
			FailedToGetDeck.Play(true);
		}
	}

	private void OnClick()
	{
		UIButtonSound component = GetComponent<UIButtonSound>();
		if (cwQuestLoad != null && !cwQuestLoad.CanStartQuest())
		{
			component.audioClip = cwQuestLoad.errorSound;
			return;
		}
		if (GlobalFlags.Instance.InMPMode && Asyncdata.processed)
		{
			CWMPMapController.MPData mLastMPData = CWMPMapController.GetInstance().mLastMPData;
			int num = 0;
			string leader = "Leader_Jake";
			if (CWDeckController.GetInstance() != null)
			{
				int currentMPDeck = CWDeckController.GetInstance().currentMPDeck;
				Deck deck = PlayerInfoScript.GetInstance().DeckManager.Decks[currentMPDeck];
				leader = deck.Leader.Form.ID;
				num = deck.Leader.Rank;
			}
			if ((bool)LoadingActivityShow)
			{
				LoadingActivityShow.Play(true);
			}
			if ((bool)RefreshMatchScript)
			{
				RefreshMatchScript.StopAllCoroutines();
			}
			global::Multiplayer.Multiplayer.MatchGetDeck(SessionManager.GetInstance().theSession, mLastMPData.mMatchID, num, leader, num, StringCallback);
		}
		if (!GlobalFlags.Instance.InMPMode)
		{
			StartQuest();
		}
		component.audioClip = cwQuestLoad.okSound;
		GlobalFlags.Instance.enableMapDrag = true;
	}

	private void StartQuest()
	{
		Collider[] array = collidersToDisable;
		foreach (Collider collider in array)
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
		if (heartTweenDoneEvents != null)
		{
			heartTweenDoneEvents.SendMessage("OnClick", SendMessageOptions.DontRequireReceiver);
		}
	}
}
