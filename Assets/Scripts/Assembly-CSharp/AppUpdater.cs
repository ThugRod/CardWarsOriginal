using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using MiniJSON;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_STANDALONE_WIN
using System.IO.Compression;
#endif

/// Offers a newer version when there is one. Reads version.json from update_url in server_settings.json, downloads the file
/// for this platform, checks it, and installs it: Android asks the player to confirm, Windows restarts the game.
/// Saves are kept outside the game's own files, so an update never touches them.
public class AppUpdater : MonoBehaviour
{
#if UNITY_ANDROID
	private const string Platform = "android";

	/// UpdateProvider.java looks for this name.
	private const string FileName = "CardWars.apk";
#else
	private const string Platform = "windows";

	private const string FileName = "CardWars-Windows.zip";

	/// The folder inside the zip.
	private const string ZipFolder = "CardWars-Windows";
#endif

	private const float StallSeconds = 60f;

	private static AppUpdater instance;

	private UpdatePopup popup;

	private string newVersion;

	private string notes;

	private long size;

	private string sha256;

	private bool cancelled;

	private static string WorkFolder
	{
		get
		{
			return Path.Combine(Application.temporaryCachePath, "update");
		}
	}

	private static string DownloadPath
	{
		get
		{
			return Path.Combine(WorkFolder, FileName);
		}
	}

	private static string DownloadUrl
	{
		get
		{
			return SQSettings.UpdateUrl + FileName;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Create()
	{
#if UNITY_STANDALONE_WIN || (UNITY_ANDROID && (ENABLE_IL2CPP || UNITY_EDITOR))
		// The 32-bit Mono APK is left out: it runs inside wrappers that cannot install anything.
		if (instance == null)
		{
			instance = new GameObject("AppUpdater").AddComponent<AppUpdater>();
			DontDestroyOnLoad(instance.gameObject);
		}
#endif
	}

	private IEnumerator Start()
	{
		RemoveOldDownload();
		// SQSettings has been read by the time the menu is there.
		while (MenuController.GetInstance() == null)
		{
			yield return null;
		}
		if (string.IsNullOrEmpty(SQSettings.UpdateUrl))
		{
			yield break;
		}
		using (UnityWebRequest request = UnityWebRequest.Get(SQSettings.UpdateUrl + "version.json"))
		{
			request.timeout = 15;
			yield return request.SendWebRequest();
			if (request.result != UnityWebRequest.Result.Success || !Read(request.downloadHandler.text))
			{
				// No internet, or nothing newer.
				yield break;
			}
		}
		while (MenuController.GetInstance() == null || !MenuController.GetInstance().IsAtFrontPage)
		{
			yield return null;
		}
		popup = UpdatePopup.Create();
		if (popup != null)
		{
			Offer(KFFLocalization.Get("!!UPDATE_ASK").Replace("{0}", newVersion).Replace("{1}", Mathf.CeilToInt(size / 1000000f).ToString()) + "\n\n" + notes);
		}
	}

	/// True when the text describes a version newer than this one.
	private bool Read(string json)
	{
		try
		{
			Dictionary<string, object> data = (Dictionary<string, object>)Json.Deserialize(json);
			newVersion = (string)data["version"];
			if (new Version(newVersion) <= new Version(Application.version))
			{
				return false;
			}
			object text;
			notes = (data.TryGetValue("notes", out text) ? (string)text : string.Empty);
			Dictionary<string, object> file = (Dictionary<string, object>)data[Platform];
			size = Convert.ToInt64(file["size"]);
			sha256 = (string)file["sha256"];
			return true;
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("AppUpdater: version.json is not usable: " + ex.Message);
			return false;
		}
	}

	private void Offer(string message)
	{
		popup.Show(message, "!!UPDATE_INSTALL", Install, "!!UPDATE_LATER", popup.Close);
	}

	private void Install()
	{
		if (!CanReplaceGame())
		{
			popup.Show(KFFLocalization.Get("!!UPDATE_MANUAL"), "!!UPDATE_INSTALL", delegate
			{
				Application.OpenURL(DownloadUrl);
				popup.Close();
			}, "!!UPDATE_LATER", popup.Close);
			return;
		}
		StartCoroutine(DownloadAndInstall());
	}

	private IEnumerator DownloadAndInstall()
	{
		cancelled = false;
		int oldSleepTimeout = Screen.sleepTimeout;
		Screen.sleepTimeout = SleepTimeout.NeverSleep;
		bool downloaded = false;
		RemoveOldDownload();
		using (UnityWebRequest request = new UnityWebRequest(DownloadUrl, UnityWebRequest.kHttpVerbGET))
		{
			request.downloadHandler = new DownloadHandlerFile(DownloadPath) { removeFileOnAbort = true };
			request.SendWebRequest();
			ulong lastBytes = 0uL;
			float lastProgress = Time.realtimeSinceStartup;
			while (!request.isDone && !cancelled)
			{
				if (request.downloadedBytes != lastBytes)
				{
					lastBytes = request.downloadedBytes;
					lastProgress = Time.realtimeSinceStartup;
				}
				else if (Time.realtimeSinceStartup - lastProgress > StallSeconds)
				{
					break;
				}
				int percent = (int)Mathf.Clamp(lastBytes * 100f / size, 0f, 99f);
				popup.Show(KFFLocalization.Get("!!UPDATE_PROGRESS").Replace("{0}", percent.ToString()), null, null, "!!UPDATE_CANCEL", Cancel);
				yield return null;
			}
			downloaded = request.isDone && request.result == UnityWebRequest.Result.Success;
			if (!request.isDone)
			{
				request.Abort();
			}
		}
		if (!cancelled && downloaded)
		{
			popup.Show(KFFLocalization.Get("!!UPDATE_PREPARING"), null, null, null, null);
			Task<bool> prepare = Task.Run(() => Prepare(DownloadPathForTask));
			while (!prepare.IsCompleted)
			{
				yield return null;
			}
			downloaded = !prepare.IsFaulted && prepare.Result;
			if (prepare.IsFaulted)
			{
				UnityEngine.Debug.LogWarning("AppUpdater: " + prepare.Exception.InnerException.Message);
			}
		}
		Screen.sleepTimeout = oldSleepTimeout;
		if (cancelled)
		{
			RemoveOldDownload();
			popup.Close();
		}
		else if (!downloaded)
		{
			RemoveOldDownload();
			Offer(KFFLocalization.Get("!!UPDATE_FAILED"));
		}
		else
		{
			Apply();
		}
	}

	private string DownloadPathForTask;

	private void Awake()
	{
		// Application's paths can only be read on the main thread.
		DownloadPathForTask = DownloadPath;
	}

	private void Cancel()
	{
		cancelled = true;
	}

	/// Checks the download and, on Windows, unpacks it next to itself. Runs in the background.
	private bool Prepare(string path)
	{
		using (SHA256 algorithm = SHA256.Create())
		using (FileStream stream = File.OpenRead(path))
		{
			if (!string.Equals(BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", string.Empty), sha256, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
#if UNITY_STANDALONE_WIN
		ZipFile.ExtractToDirectory(path, Path.GetDirectoryName(path));
		File.Delete(path);
#endif
		return true;
	}

	private static void RemoveOldDownload()
	{
		try
		{
			if (Directory.Exists(WorkFolder))
			{
				Directory.Delete(WorkFolder, true);
			}
		}
		catch (Exception)
		{
			// Still in use. The next start tries again.
		}
	}

#if UNITY_ANDROID
	private static bool CanReplaceGame()
	{
		return true;
	}

	private void Apply()
	{
		popup.Show(KFFLocalization.Get("!!UPDATE_READY"), "!!UPDATE_INSTALL", OpenInstaller, "!!UPDATE_LATER", popup.Close);
		OpenInstaller();
	}

	private void OpenInstaller()
	{
#if !UNITY_EDITOR
		try
		{
			using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
			using (AndroidJavaClass provider = new AndroidJavaClass("com.thugboatltd.cardwars.UpdateProvider"))
			{
				provider.CallStatic("install", activity, DownloadPath);
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("AppUpdater: " + ex.Message);
			popup.Show(KFFLocalization.Get("!!UPDATE_FAILED"), "!!UPDATE_INSTALL", Install, "!!UPDATE_LATER", popup.Close);
		}
#endif
	}
#else
	private static string GameFolder
	{
		get
		{
			return Path.GetDirectoryName(Path.GetFullPath(Application.dataPath));
		}
	}

	private static string ExeName
	{
		get
		{
			string data = Path.GetFileName(Path.GetFullPath(Application.dataPath));
			return data.Substring(0, data.Length - "_Data".Length) + ".exe";
		}
	}

	/// False in a folder that needs administrator rights, or when the program was renamed.
	private static bool CanReplaceGame()
	{
		try
		{
			string test = Path.Combine(GameFolder, "update-test.tmp");
			File.WriteAllText(test, string.Empty);
			File.Delete(test);
			return ExeName == "CardWars.exe";
		}
		catch (Exception)
		{
			return false;
		}
	}

	/// The game cannot overwrite itself while it runs, so a small script waits for it to close, copies, and starts it again.
	private void Apply()
	{
		const string script = "@echo off\r\n"
			+ "set /a tries=0\r\n"
			+ ":wait\r\n"
			+ "set /a tries+=1\r\n"
			+ "if %tries% gtr 60 goto start\r\n"
			+ "tasklist /fi \"PID eq %CARDWARS_PID%\" /nh | find \"%CARDWARS_PID%\" >nul && (ping -n 2 127.0.0.1 >nul & goto wait)\r\n"
			+ "robocopy \"%CARDWARS_NEW%\" \"%CARDWARS_FOLDER%\" /e /r:20 /w:1 /np >\"%CARDWARS_NEW%.log\"\r\n"
			+ ":start\r\n"
			+ "start \"\" /d \"%CARDWARS_FOLDER%\" \"%CARDWARS_FOLDER%\\%CARDWARS_EXE%\"\r\n";
		try
		{
			string unpacked = Path.GetFullPath(Path.Combine(WorkFolder, ZipFolder));
			if (!File.Exists(Path.Combine(unpacked, ExeName)))
			{
				throw new FileNotFoundException("no " + ExeName + " in the download");
			}
			string scriptPath = Path.GetFullPath(Path.Combine(WorkFolder, "update.cmd"));
			File.WriteAllText(scriptPath, script);
			ProcessStartInfo start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c \"\"%CARDWARS_SCRIPT%\"\"");
			start.UseShellExecute = false;
			start.CreateNoWindow = true;
			start.WorkingDirectory = Environment.SystemDirectory;
			// As variables, because folder names can hold characters that a script file cannot.
			start.EnvironmentVariables["CARDWARS_SCRIPT"] = scriptPath;
			start.EnvironmentVariables["CARDWARS_PID"] = Process.GetCurrentProcess().Id.ToString();
			start.EnvironmentVariables["CARDWARS_NEW"] = unpacked;
			start.EnvironmentVariables["CARDWARS_FOLDER"] = GameFolder;
			start.EnvironmentVariables["CARDWARS_EXE"] = ExeName;
			popup.Show(KFFLocalization.Get("!!UPDATE_RESTART"), null, null, null, null);
			Process.Start(start);
			Application.Quit();
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("AppUpdater: " + ex.Message);
			Offer(KFFLocalization.Get("!!UPDATE_FAILED"));
		}
	}
#endif
}
