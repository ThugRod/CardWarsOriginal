using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Release builds. Use the Card Wars menu, or from the command line:
/// Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod CardWarsBuild.Android
///
/// Every release must be signed with the same key, or players cannot update. The key lives outside the project, in the
/// CardWarsSigning folder of your user folder (or wherever CARDWARS_SIGNING points): cardwars.keystore and password.txt.
public static class CardWarsBuild
{
	/// Main release: runs on 64-bit-only phones and on older 32-bit ones.
	[MenuItem("Card Wars/Build Android APK")]
	public static void Android()
	{
		BuildApk("CardWars.apk", ScriptingImplementation.IL2CPP, AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7);
	}

	/// Same backend and ABI as v1.12.8, for wrappers such as CardWars_nx that load that build.
	[MenuItem("Card Wars/Build Android APK (32-bit Mono)")]
	public static void Android32()
	{
		BuildApk("CardWars-armv7.apk", ScriptingImplementation.Mono2x, AndroidArchitecture.ARMv7);
	}

	/// Unity -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod CardWarsBuild.Windows
	[MenuItem("Card Wars/Build Windows version")]
	public static void Windows()
	{
		// A fresh folder, so that nothing from an earlier build ends up in the zip.
		string folder = Path.GetFullPath("Builds/CardWars-Windows"), zip = folder + ".zip";
		if (Directory.Exists(folder))
		{
			Directory.Delete(folder, true);
		}
		Build(BuildTarget.StandaloneWindows64, "CardWars-Windows/CardWars.exe", BuildOptions.CompressWithLz4HC);
		foreach (string debugFolder in Directory.GetDirectories(folder, "*DoNotShip"))
		{
			Directory.Delete(debugFolder, true);
		}
		File.Delete(zip);
		ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, true);
	}

	/// Run after building CardWars.apk and the Windows version. The game reads this file to see whether there is an update,
	/// so upload it last, when the files it describes are already there. Players see the text in Builds/whats-new.txt.
	[MenuItem("Card Wars/Write version file for the updater")]
	public static void VersionFile()
	{
		string notesFile = "Builds/whats-new.txt";
		string notes = File.Exists(notesFile) ? File.ReadAllText(notesFile).Replace("\r", "").Trim() : "";
		string json = "{\n  \"version\": \"" + PlayerSettings.bundleVersion + "\",\n  \"notes\": \""
			+ notes.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\",\n"
			+ "  \"android\": " + Describe("Builds/CardWars.apk") + ",\n"
			+ "  \"windows\": " + Describe("Builds/CardWars-Windows.zip") + "\n}\n";
		File.WriteAllText("Builds/version.json", json);
		Debug.Log("CARDWARS wrote Builds/version.json for " + PlayerSettings.bundleVersion + "\n" + json);
	}

	private static string Describe(string file)
	{
		using (SHA256 algorithm = SHA256.Create())
		using (FileStream stream = File.OpenRead(file))
		{
			string hash = BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
			return "{ \"size\": " + stream.Length + ", \"sha256\": \"" + hash + "\" }";
		}
	}

	/// Writes a file as well as a log line: Unity exits with 0 even when it never gets as far as running this.
	public static void CompileCheck()
	{
		File.WriteAllText("compile-check.txt", "passed " + DateTime.Now);
		Debug.Log("CARDWARS compile check passed");
	}

	private static void BuildApk(string fileName, ScriptingImplementation backend, AndroidArchitecture architectures)
	{
		ScriptingImplementation oldBackend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);
		AndroidArchitecture oldArchitectures = PlayerSettings.Android.targetArchitectures;
		string oldName = PlayerSettings.productName;
		try
		{
			UseReleaseKey();
			// Tells it apart from the old app on the home screen. Only for Android: on Windows the name decides where saves are.
			PlayerSettings.productName = "Card Wars Original";
			EditorUserBuildSettings.buildAppBundle = false;
			PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, backend);
			PlayerSettings.Android.targetArchitectures = architectures;

			Build(BuildTarget.Android, fileName, BuildOptions.None);
		}
		finally
		{
			PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, oldBackend);
			PlayerSettings.Android.targetArchitectures = oldArchitectures;
			PlayerSettings.productName = oldName;
			PlayerSettings.Android.useCustomKeystore = false;
			PlayerSettings.Android.keystoreName = string.Empty;
			PlayerSettings.Android.keystorePass = string.Empty;
			PlayerSettings.Android.keyaliasName = string.Empty;
			PlayerSettings.Android.keyaliasPass = string.Empty;
		}
	}

	private static void Build(BuildTarget target, string fileName, BuildOptions options)
	{
		string output = Path.GetFullPath(Path.Combine("Builds", fileName));
		Directory.CreateDirectory(Path.GetDirectoryName(output));
		BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
		{
			scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
			locationPathName = output,
			target = target,
			options = options
		});
		if (report.summary.result != BuildResult.Succeeded)
		{
			throw new Exception(target + " build " + report.summary.result + " with " + report.summary.totalErrors + " errors");
		}
		Debug.Log("CARDWARS built " + output);
	}

	private static void UseReleaseKey()
	{
		string folder = Environment.GetEnvironmentVariable("CARDWARS_SIGNING");
		if (string.IsNullOrEmpty(folder))
		{
			folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "CardWarsSigning");
		}
		string key = Path.Combine(folder, "cardwars.keystore");
		string password = Path.Combine(folder, "password.txt");
		if (!File.Exists(key) || !File.Exists(password))
		{
			throw new Exception("No release key in " + folder + ". Restore it from the backup: an APK signed with any other key cannot update the game.");
		}
		PlayerSettings.Android.useCustomKeystore = true;
		PlayerSettings.Android.keystoreName = key;
		PlayerSettings.Android.keystorePass = File.ReadAllText(password).Trim();
		PlayerSettings.Android.keyaliasName = "cardwars";
		PlayerSettings.Android.keyaliasPass = PlayerSettings.Android.keystorePass;
	}

	/// Lets OldSave read the old app's folder on Android 10 and older (newer versions never see the permission), and lets
	/// AppUpdater hand a new version to Android's installer. The 32-bit Mono APK has no updater.
	private class ManifestAdditions : IPostGenerateGradleAndroidProject
	{
		public int callbackOrder { get { return 0; } }

		public void OnPostGenerateGradleAndroidProject(string path)
		{
			const string android = "http://schemas.android.com/apk/res/android";
			string file = Path.Combine(path, "src/main/AndroidManifest.xml");
			XmlDocument xml = new XmlDocument();
			xml.Load(file);
			XmlElement permission = xml.CreateElement("uses-permission");
			permission.SetAttribute("name", android, "android.permission.READ_EXTERNAL_STORAGE");
			permission.SetAttribute("maxSdkVersion", android, "29");
			xml.DocumentElement.AppendChild(permission);
			XmlElement application = (XmlElement)xml.SelectSingleNode("/manifest/application");
			application.SetAttribute("requestLegacyExternalStorage", android, "true");
			if (PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) == ScriptingImplementation.IL2CPP)
			{
				XmlElement install = xml.CreateElement("uses-permission");
				install.SetAttribute("name", android, "android.permission.REQUEST_INSTALL_PACKAGES");
				xml.DocumentElement.AppendChild(install);
				XmlElement provider = xml.CreateElement("provider");
				provider.SetAttribute("name", android, "com.thugboatltd.cardwars.UpdateProvider");
				provider.SetAttribute("authorities", android, PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android) + ".update");
				provider.SetAttribute("exported", android, "false");
				provider.SetAttribute("grantUriPermissions", android, "true");
				application.AppendChild(provider);
			}
			xml.Save(file);
		}
	}
}
