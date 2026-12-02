using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PocketHudMod
{
	/// <summary>
	/// Pocket HUD: the HUD becomes the things you carry. Needs on masking tape, health and mind on needle dials,
	/// effects as rubber stamps, the time on a cheap LCD watch, money on a receipt that prints each payment,
	/// events as typed slips, equipped items on luggage tags, and a status clipboard while menus are open.
	/// Display only: it reads the game's values and hides the game's own HUD pieces it replaces.
	/// </summary>
	[BepInPlugin(Guid, "Obenseuer Pocket HUD", Version)]
	public class PocketHudPlugin : BaseUnityPlugin
	{
		public const string Guid = "com.juanberta.obenseuer.pockethud";
		public const string Version = "1.3.0";

		internal static ManualLogSource Log;
		internal static ConfigEntry<bool> Enabled, ShowNeeds, ShowMoodAndAddictions, ShowItemHints, ShowTenants, ShowWallet, ShowFeed, ShowHands, RestyleMenus, PaperMenus, ThemeBank, ThemeLootMap, ThemeRecipeMarker, QuietNpcLog;
		internal static ConfigEntry<string> Look;
		internal static ConfigEntry<bool> ExpectationBar;
		internal static bool ExpectationHudInstalled;
		internal static bool IsPlain { get { return Look == null || Look.Value != "Paper"; } }
		internal static ConfigEntry<float> Scale, Opacity, EdgeMargin, BottomMargin;

		private static readonly HashSet<string> warned = new HashSet<string>();
		private bool wasEnabled;
		private bool otherHud;

		/// <summary>NPCSceneUtilities.HandleNPCChangeScene prints debug lines per NPC every in-game second.
		/// Only that method is touched: each Console.WriteLine(string) call in it becomes a pop of its argument.</summary>
		private void ApplyQuietNpcLog()
		{
			if (!QuietNpcLog.Value)
				return;
			try
			{
				var harmony = new Harmony("com.juanberta.obenseuer.pockethud.quietnpclog");
				var target = AccessTools.Method(AccessTools.TypeByName("NPC.NPCSceneUtilities"), "HandleNPCChangeScene");
				harmony.Patch(target, transpiler: new HarmonyMethod(typeof(PocketHudPlugin), nameof(QuietNpcLogTranspiler)));
			}
			catch (Exception e)
			{
				Logger.LogWarning("Could not quiet the NPC log: " + e.Message);
			}
		}

		private static IEnumerable<CodeInstruction> QuietNpcLogTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			System.Reflection.MethodInfo writeLine = AccessTools.Method(typeof(Console), "WriteLine", new[] { typeof(string) });
			foreach (CodeInstruction ci in instructions)
			{
				if (ci.Calls(writeLine))
				{
					ci.opcode = OpCodes.Pop;
					ci.operand = null;
				}
				yield return ci;
			}
		}

		private void Awake()
		{
			Log = Logger;
			Enabled = Config.Bind("General", "Enabled", true, "Show the Pocket HUD and hide the game's own HUD pieces it replaces. Off: the game's HUD comes back.");
			Look = Config.Bind("General", "Look", "Plain", new ConfigDescription("Plain: the needs as a list down the right edge, the clock and money as plain text at the top right, dark notification boxes, and the game's own dark menus. Paper: the older look with drawn forms, stamps, a wristwatch, a receipt wallet and paper menus.", new AcceptableValueList<string>("Plain", "Paper")));
			ExpectationBar = Config.Bind("Parts", "ExpectationBar", false, "Plain look: also an expectations bar at the top centre during play. Off by default: the list on the right already shows expectations and addictions (and hides the Skills Pack Expectation HUD while it does).");
			ShowItemHints = Config.Bind("Parts", "BestItemHints", true, "In the status clipboard (menus): which item in your pockets is best to raise or lower expectations and to calm each addiction.");
			ShowTenants = Config.Bind("Parts", "BestTenants", true, "On the Tenement menu page, the clipboard becomes a list of the tenants who would pay the most for your apartments.");
			ShowMoodAndAddictions = Config.Bind("Parts", "ExpectationsAndAddictions", true, "In the status clipboard (menus): your expectations level and the addictions you have, with how badly you crave each.");
			ShowNeeds = Config.Bind("Parts", "NeedsAndWarnings", true, "Needs strip, health/mind dials and warning stamps (and the status clipboard in menus).");
			ShowWallet = Config.Bind("Parts", "WatchAndWallet", true, "The wristwatch and the receipt wallet.");
			ShowFeed = Config.Bind("Parts", "Notifications", true, "Event notifications as typed slips.");
			ShowHands = Config.Bind("Parts", "EquippedTags", true, "Equipped items on luggage tags in the bottom corners.");
			RestyleMenus = Config.Bind("Parts", "MenuRestyle", true, "Menus: manila folder tabs and a paper label on storage headers (the game's own buttons still take the clicks).");
			PaperMenus = Config.Bind("Parts", "MenuPaperTheme", true, "Menus: dark frames become cardboard, rows and cards become manila paper with ink text (colours only; item slots and icons keep the game's look).");
			ThemeBank = Config.Bind("Other mods", "BankInventoryPaperLook", true, "If Bank Inventory is installed: its search box and crafting/bank buttons use the paper look too.");
			ThemeRecipeMarker = Config.Bind("Other mods", "RecipeMarkerPaperLook", true, "If Recipe Marker is installed: its recipe search box uses the paper look too.");
			ThemeLootMap = Config.Bind("Other mods", "LootMapPaperLook", true, "If Loot Map is installed: its panel on the map page uses the paper look too.");
			QuietNpcLog = Config.Bind("General", "QuietNpcLog", true, "Hide the NPC schedule lines the game prints to the console every in-game second. They only fill the log and cost frame time over a long session.");
			Scale = Config.Bind("Layout", "Scale", 0.85f, new ConfigDescription("Overall size of the HUD.", new AcceptableValueRange<float>(0.5f, 1.6f)));
			Opacity = Config.Bind("Layout", "Opacity", 1f, new ConfigDescription("Opacity during gameplay (menus are always fully opaque).", new AcceptableValueRange<float>(0.1f, 1f)));
			EdgeMargin = Config.Bind("Layout", "EdgeMargin", 24f, new ConfigDescription("Distance from the screen edges.", new AcceptableValueRange<float>(0f, 120f)));
			BottomMargin = Config.Bind("Layout", "BottomMargin", 34f, new ConfigDescription("Distance of the needs strip from the bottom of the screen.", new AcceptableValueRange<float>(0f, 200f)));

			SceneManager.sceneLoaded += (s, m) => GameData.ResetMoney(4f);
			GameData.ResetMoney(4f);
			ApplyQuietNpcLog();
			Logger.LogInfo("Obenseuer Pocket HUD " + Version + " loaded.");
		}

		private void Start()
		{
			foreach (var kv in BepInEx.Unity.Mono.Bootstrap.UnityChainloader.Instance.Plugins)
			{
				string id = kv.Key ?? "";
				if (id.IndexOf("expectationhud", StringComparison.OrdinalIgnoreCase) >= 0) ExpectationHudInstalled = true;
				if (id.IndexOf("uioverhaul", StringComparison.OrdinalIgnoreCase) >= 0 || id.IndexOf("compacthud", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					otherHud = true;
					Logger.LogWarning("Another HUD replacement is installed (" + id + "). Use only one: remove it or set Pocket HUD's Enabled = false.");
				}
			}
		}

		internal static void WarnOnce(string key, string msg)
		{
			if (warned.Add(key)) Log.LogWarning(msg);
		}

		private void Update()
		{
			bool menuOpen = false;
			try { menuOpen = GameUIController.instance != null && GameUIController.instance.IsMenuVisible; } catch (Exception) { }
			if (menuOpen && Input.GetKeyDown(KeyCode.F10) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) MenuTheme.DumpUnderMouse();
			if (menuOpen && Enabled.Value && RestyleMenus.Value && !IsPlain) { try { Hud.HideStorageFrame(); } catch (Exception) { } }
			else Hud.RestoreStorageFrame();
			// Other mods read these flags and switch their own panels to the paper look (no hard dependency either way).
			// Skills Pack's Expectation HUD reads this and stays off while our list shows the expectations
			AppDomain.CurrentDomain.SetData("Obenseuer.PocketHud.ShowsExpectations", Enabled.Value && IsPlain && ShowNeeds.Value && ShowMoodAndAddictions.Value);
			AppDomain.CurrentDomain.SetData("Obenseuer.DiegeticTheme.BankInventory", Enabled.Value && !IsPlain && ThemeBank.Value);
			AppDomain.CurrentDomain.SetData("Obenseuer.DiegeticTheme.RecipeMarker", Enabled.Value && !IsPlain && ThemeRecipeMarker.Value);
			AppDomain.CurrentDomain.SetData("Obenseuer.DiegeticTheme.LootMap", Enabled.Value && !IsPlain && ThemeLootMap.Value);
			if (!Enabled.Value) return;
			try { GameData.Update(); GameData.UpdateSlips(); }
			catch (Exception e) { WarnOnce("update", "Reading the game: " + e); }
		}

		private void LateUpdate()
		{
			try
			{
				bool menuOpen = GameUIController.instance != null && GameUIController.instance.IsMenuVisible;
				// after the game's own updates this frame: first put our colours back where the game reset them
				// (vending rows every frame), then check new or recoloured text, so it's judged on the real surface
				if (Enabled.Value && PaperMenus.Value && !IsPlain) MenuTheme.LateApply(menuOpen);
				MenuTheme.Update(menuOpen, Enabled.Value && PaperMenus.Value && !IsPlain);
				if (Enabled.Value && PaperMenus.Value && !IsPlain) MenuTheme.LateApply(menuOpen);
			}
			catch (Exception) { }
			if (!Enabled.Value)
			{
				if (wasEnabled) { NativeHud.RestoreAll(); wasEnabled = false; }
				return;
			}
			wasEnabled = true;
			NativeHud.Hide(ShowNeeds.Value, ShowWallet.Value, ShowWallet.Value, ShowHands.Value, ShowFeed.Value);
			// the look-at text goes above the needs strip and its stamps
			float sc = Screen.height / 1080f * Scale.Value;
			NativeHud.LiftUseText(ShowNeeds.Value && !IsPlain, (BottomMargin.Value + 240f) * sc);
		}

		private void OnGUI()
		{
			if (!Enabled.Value || !GameData.Ready || Event.current.type != EventType.Repaint) return;
			bool menu = false;
			try { menu = GameUIController.instance != null && GameUIController.instance.IsMenuVisible; } catch (Exception) { }
			if (Blocked(menu)) return;
			if (!menu && !NativeHud.GameplayHudVisible) return;
			GUI.depth = 10;
			Hud.Draw(menu, Opacity.Value);
			if (otherHud && menu)
			{
				GUIStyle s = Art.Text(Art.TypeFont, 14, TextAnchor.UpperLeft);
				Art.Label(new Rect(16, Screen.height - 28, 900, 20), "Pocket HUD: another HUD mod is installed too. Keep only one.", s, new Color(1f, 0.6f, 0.4f));
			}
		}

		private void OnDestroy() { NativeHud.RestoreAll(); MenuTheme.Restore(); }

		// Screens the HUD must stay off: loading screens and the pause menu (it keeps the gameplay HUD "visible").
		private static float nextBlockLog;
		private static bool Blocked(bool menu)
		{
			string why = null;
			try
			{
				if (SaveController.Loading) why = "loading";
				else if (LoadingScreenShowing()) why = "loading screen";
				else if (!menu && GameController.instance != null && GameController.instance.GameIsPaused && PauseMenuShowing()) why = "paused";
				else if (!menu && ConversationActive()) why = "conversation";
				// building mode (L in the tenement): its furniture bar and placement preview need the screen
				else if (BuildingSystemMenu.instance != null && BuildingSystemMenu.instance.menuIsOpen) why = "building";
				// another mod's window (Scam Artist's ledger, Special Orders...) frees the cursor during play
				else if (!menu && Cursor.visible && Cursor.lockState != CursorLockMode.Locked) why = "mod window";
			}
			catch (Exception) { }
			if (why != null && Time.unscaledTime >= nextBlockLog)
			{
				nextBlockLog = Time.unscaledTime + 30f;
				Log.LogInfo("HUD hidden: " + why);
			}
			return why != null;
		}

		// The loading screen's canvas stays enabled between loads; it is showing only while its screens are opaque.
		private static bool LoadingScreenShowing()
		{
			LoadingScreen ls = LoadingScreen.instance;
			if (ls == null || !ls.Active || !ls.gameObject.activeInHierarchy) return false;
			bool showing = false;
			string detail = "";
			foreach (string f in new[] { "normalScreen", "whiteScreen" })
			{
				var cg = HarmonyLib.Traverse.Create(ls).Field(f).GetValue<CanvasGroup>();
				if (cg == null) continue;
				bool vis = NativeHud.EffectivelyVisible(cg.transform);
				detail += f + " alpha=" + cg.alpha.ToString("0.00") + " visible=" + vis + "; ";
				if (vis) showing = true;
			}
			if (!loggedLoading) { loggedLoading = true; Log.LogInfo("Loading screen check: " + detail + "levelLoadDone=" + ls.LevelLoadDone); }
			return showing && !ls.LevelLoadDone;
		}

		private static bool loggedLoading;
		private static System.Reflection.PropertyInfo convProp;
		private static bool convLooked;

		// A conversation (people, phone calls) is on screen: the dialogue options sit where the needs strip is.
		private static bool ConversationActive()
		{
			if (!convLooked)
			{
				convLooked = true;
				Type dm = Type.GetType("PixelCrushers.DialogueSystem.DialogueManager, Assembly-CSharp-firstpass");
				convProp = dm != null ? dm.GetProperty("isConversationActive", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static) : null;
				if (convProp == null) Log.LogWarning("Couldn't find the dialogue system; the HUD won't hide during conversations.");
			}
			try { return convProp != null && (bool)convProp.GetValue(null, null); } catch (Exception) { return false; }
		}
		private static PauseMenu pause;
		private static bool PauseMenuShowing()
		{
			if (pause == null) pause = UnityEngine.Object.FindObjectOfType<PauseMenu>();
			return pause == null || NativeHud.EffectivelyVisible(pause.transform);
		}
	}
}
