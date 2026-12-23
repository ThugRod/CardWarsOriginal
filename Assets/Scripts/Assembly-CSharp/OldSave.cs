using System;
using System.Collections;
using System.IO;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

/// Brings progress over from the old Card Wars app (up to v1.12.9). Its signing key was lost, so this version has to be
/// a separate app. Android 10 and older let us read the old app's files; from Android 11 players copy game.json by hand.
public static class OldSave
{
	public const string OldAppId = "com.ThugBoatLTD.CardWars";

	private const string SaveFile = "game.json";

	/// The Windows version up to v1.12.9 was built under another company name, and that decides the folder.
	private const string OldWindowsFolder = "../../shishkabob/Card Wars";

	/// True only on a first start, on a phone that still has the old app and lets us read its files.
	public static bool ShouldImport()
	{
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
		// No permission needed here, so there is nothing to wait for.
		Copy(Path.Combine(Application.persistentDataPath, OldWindowsFolder), Application.persistentDataPath);
		return false;
#elif UNITY_ANDROID && !UNITY_EDITOR
		try
		{
			if (File.Exists(Path.Combine(Application.persistentDataPath, SaveFile)) || OldFolder(Application.persistentDataPath, Application.identifier) == null)
			{
				return false;
			}
			using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
			{
				if (version.GetStatic<int>("SDK_INT") > 29)
				{
					return false;
				}
			}
			using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
			using (AndroidJavaObject packages = activity.Call<AndroidJavaObject>("getPackageManager"))
			using (packages.Call<AndroidJavaObject>("getPackageInfo", OldAppId, 0))
			{
				return true;
			}
		}
		catch (Exception)
		{
			// The old app is not installed.
			return false;
		}
#else
		return false;
#endif
	}

	/// Asks to read storage if needed, copies the save, and always goes on to the game.
	public static IEnumerator Import(Action then)
	{
#if UNITY_ANDROID && !UNITY_EDITOR
		if (!Permission.HasUserAuthorizedPermission(Permission.ExternalStorageRead))
		{
			bool answered = false;
			PermissionCallbacks callbacks = new PermissionCallbacks();
			callbacks.PermissionGranted += delegate { answered = true; };
			callbacks.PermissionDenied += delegate { answered = true; };
			callbacks.PermissionDeniedAndDontAskAgain += delegate { answered = true; };
			Permission.RequestUserPermission(Permission.ExternalStorageRead, callbacks);
			// The game is paused while the question is up; the limit is only there so that it can never get stuck here.
			for (float waited = 0f; !answered && waited < 15f; waited += Mathf.Min(Time.unscaledDeltaTime, 0.1f))
			{
				yield return null;
			}
		}
		Copy(OldFolder(Application.persistentDataPath, Application.identifier), Application.persistentDataPath);
#endif
		then();
		yield break;
	}

	/// The old app's folder, next to this app's own; null when this app's data is not in shared storage.
	public static string OldFolder(string folder, string appId)
	{
		string own = "/Android/data/" + appId + "/";
		return folder.Contains(own) ? folder.Replace(own, "/Android/data/" + OldAppId + "/") : null;
	}

	/// Never overwrites a save, and leaves the old one where it is.
	public static bool Copy(string from, string to)
	{
		try
		{
			string source = Path.Combine(from, SaveFile);
			string target = Path.Combine(to, SaveFile);
			if (!File.Exists(source) || File.Exists(target))
			{
				return false;
			}
			File.Copy(source, target);
			return true;
		}
		catch (Exception ex)
		{
			TFUtils.ErrorLog("Could not bring over the old save: " + ex.Message);
			return false;
		}
	}
}
