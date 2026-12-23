using System.Collections.Generic;
using System.IO;
using MiniJSON;
using UnityEngine;

public class SQSettings
{
	private static string cdnUrl;

	private static string manifestUrl;

	private static string serverUrl;

	private static int saveInterval;

	private static int patchingFileLimit;

	private static bool debugDisplayControllers;

	private static string bundleIdentifier;

	private static string bundleVersion;

	private static string bundleShortVersion;

	/// False when server_settings.json has no server_url: the game then only uses the network to look for updates.
	public static bool Online
	{
		get
		{
			return !string.IsNullOrEmpty(serverUrl);
		}
	}

	/// The web folder with version.json and the downloads it describes. The game does not look for updates when it is empty.
	public static string UpdateUrl { get; private set; }

	public static string CDN_URL
	{
		get
		{
			return cdnUrl;
		}
	}

	public static string MANIFEST_URL
	{
		get
		{
			return manifestUrl;
		}
	}

	public static string SERVER_URL
	{
		get
		{
            return serverUrl;
		}
	}

	public static int SAVE_INTERVAL
	{
		get
		{
			return saveInterval;
		}
	}

	public static int PATCHING_FILE_LIMIT
	{
		get
		{
			return patchingFileLimit;
		}
	}

	public static string BundleIdentifier
	{
		get
		{
			return bundleIdentifier;
		}
	}

	public static string ServerURL
	{
		get
		{
			return serverUrl;
		}
	}

	public static string BundleVersion
	{
		get
		{
			return bundleVersion;
		}
	}

	public static string BundleShortVersion
	{
		get
		{
			return bundleShortVersion;
		}
	}

	public static bool DebugDisplayControllers
	{
		get
		{
			return debugDisplayControllers;
		}
	}

	private SQSettings()
	{
	}

	private static string getJsonPath(string filePath)
	{
		WWW wWW = null;
		wWW = new WWW(filePath);
		while (!wWW.isDone)
		{
		}
		return wWW.text;
	}

	public static void Init()
	{
		TFUtils.DebugLog("Entering SQSettings Init()");
		bundleIdentifier = "com.turner.cardwars";
		string empty = string.Empty;
		// Always the bundled file: patches downloaded from the old server must not override it.
		string streamingAssetsFile = Path.Combine(TFUtils.GetStreamingAssetsPath(), "server_settings.json");
		empty = ((!streamingAssetsFile.Contains("://")) ? File.ReadAllText(streamingAssetsFile) : getJsonPath(streamingAssetsFile));
		Dictionary<string, object> dictionary = (Dictionary<string, object>)Json.Deserialize(empty);
		serverUrl = (string)dictionary["server_url"];
		object updateUrl;
		UpdateUrl = (dictionary.TryGetValue("update_url", out updateUrl) ? (string)updateUrl : string.Empty);
		if (!Online && Directory.Exists(TFUtils.GetPersistentAssetsPath()))
		{
			// Old downloaded game data would hide the data shipped with this version. Saves are stored elsewhere.
			Directory.Delete(TFUtils.GetPersistentAssetsPath(), true);
		}
		cdnUrl = (string)dictionary["server_url"] + "/static/";
        manifestUrl = (string)dictionary["server_url"] + "/static/manifest.json";
        streamingAssetsFile = TFUtils.GetStreamingAssetsFile("global_settings.json");
		empty = ((!streamingAssetsFile.Contains("://")) ? File.ReadAllText(streamingAssetsFile) : getJsonPath(streamingAssetsFile));
		dictionary = (Dictionary<string, object>)Json.Deserialize(empty);
		saveInterval = TFUtils.LoadInt(dictionary, "save_interval");
		object value;
		if (dictionary.TryGetValue("debugDisplayControllers", out value))
		{
			debugDisplayControllers = (bool)value;
		}
		int? num = TFUtils.TryLoadInt(dictionary, "patching_file_limit");
		if (num.HasValue)
		{
			patchingFileLimit = num.Value;
		}
		else
		{
			patchingFileLimit = 10;
		}
	}
}
