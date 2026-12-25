using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketHudMod
{
	/// <summary>
	/// The plain look (default): the needs as a list down the right edge, the clock and money as plain text at the top right,
	/// the expectations bar at the top centre, notifications as dark boxes and equipped items in the bottom corners.
	/// Laid out like a clean HUD replacement; the paper look (Look = Paper) is the older drawn-forms style in Hud.cs.
	/// </summary>
	internal static class PlainHud
	{
		private static readonly Color Orange = new Color32(244, 170, 52, 255);
		private static readonly Color Soft = new Color32(205, 205, 200, 255);
		private static readonly Color Track = new Color(0f, 0f, 0f, 0.5f);
		private static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

		private static GUIStyle St(int size, TextAnchor a, bool bold = false, bool wrap = false)
		{
			int key = size * 1000 + (int)a * 10 + (bold ? 1 : 0) + (wrap ? 100000 : 0);
			GUIStyle s;
			if (!styles.TryGetValue(key, out s))
			{
				s = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = a, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, wordWrap = wrap, clipping = TextClipping.Overflow, richText = false };
				s.normal.textColor = Color.white;
				styles[key] = s;
			}
			return s;
		}

		// Text with a thin dark shadow so it reads over any scene.
		private static void T(Rect r, string text, GUIStyle st, Color c)
		{
			if (string.IsNullOrEmpty(text)) return;
			Color old = GUI.color;
			GUI.color = new Color(0f, 0f, 0f, 0.85f * Art.Alpha);
			GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, st);
			GUI.color = new Color(c.r, c.g, c.b, c.a * Art.Alpha);
			GUI.Label(r, text, st);
			GUI.color = old;
		}

		private static float Pulse { get { return 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f); } }

		private static Color Level(float v)
		{
			if (v < 10f) return Color.Lerp(new Color32(210, 52, 46, 255), new Color32(255, 120, 100, 255), Pulse);
			if (v < 30f) return new Color32(232, 120, 48, 255);
			if (v < 55f) return new Color32(222, 190, 52, 255);
			return new Color32(126, 190, 66, 255);
		}

		private static void Bar(Rect r, float t, Color c)
		{
			Art.Rect(r, Track);
			Art.Rect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(t), r.height), c);
		}

		internal static void Draw(float vw, float vh, bool menu)
		{
			float m = PocketHudPlugin.EdgeMargin.Value, right = vw - m - 12f;
			if (PocketHudPlugin.ShowWallet.Value) { ClockAndMoney(right, m + 8f); }
			if (PocketHudPlugin.ShowNeeds.Value) Needs(right, vh * 0.34f, menu);
			if (PocketHudPlugin.ShowFeed.Value) Slips(m + 12f, m + 10f);
			if (PocketHudPlugin.ShowHands.Value) Hands(m + 12f, right, vh - m - 12f);
			if (!menu && PocketHudPlugin.ExpectationBar.Value && !PocketHudPlugin.ExpectationHudInstalled) ExpectationBar(vw / 2f, m * 0.25f + 4f);
		}

		// Top right: the time (only with a watch or clock), the weekday (only with a calendar) and the two balances.
		private static void ClockAndMoney(float right, float top)
		{
			const float moneyW = 190f, timeW = 150f;
			bool clock = GameData.HasClock && GameData.Hours >= 0;
			float mx = right - moneyW;
			GUIStyle lab = St(18, TextAnchor.MiddleLeft, true), val = St(26, TextAnchor.MiddleRight, true);
			Color oc = Flash(GameData.FlashOC, GameData.LastOCGain, Color.white), rm = Flash(GameData.FlashRM, GameData.LastRMGain, Color.white);
			T(new Rect(mx, top, 50f, 34f), "OC", lab, Soft);
			T(new Rect(mx + 30f, top, moneyW - 30f, 34f), GameData.FormatOC(GameData.OC), val, oc);
			T(new Rect(mx, top + 34f, 50f, 34f), "RM", lab, Soft);
			T(new Rect(mx + 30f, top + 34f, moneyW - 30f, 34f), GameData.FormatRM(GameData.RM), val, rm);
			if (clock)
			{
				float tx = mx - 18f - timeW;
				T(new Rect(tx, top - 4f, timeW, 44f), GameData.Hours.ToString("00") + ":" + GameData.Minutes.ToString("00"), St(40, TextAnchor.MiddleRight, true), Orange);
				if (GameData.HasCalendar && !string.IsNullOrEmpty(GameData.Weekday))
					T(new Rect(tx, top + 36f, timeW, 28f), GameData.Weekday, St(22, TextAnchor.MiddleRight), Color.white);
				Art.Rect(new Rect(mx - 10f, top + 4f, 1f, 60f), new Color(1f, 1f, 1f, 0.28f));
			}
			// the latest payments, for a few seconds
			float y = top + 72f, now = Time.unscaledTime;
			GUIStyle rr = St(16, TextAnchor.MiddleRight);
			int shown = 0;
			for (int i = GameData.Entries.Count - 1; i >= 0 && shown < 4; i--)
			{
				var e = GameData.Entries[i];
				float age = now - e.Born;
				if (age >= 9f) continue;
				float a = Mathf.Clamp01(age / 0.25f) * Mathf.Clamp01((9f - age) / 1.2f);
				Color c = e.Gain ? new Color32(130, 210, 90, 255) : new Color32(240, 110, 96, 255);
				c.a = a;
				T(new Rect(mx, y, moneyW, 22f), (e.Gain ? "+ " : "- ") + GameData.FormatDelta(e).TrimStart('-', '+', ' '), rr, c);
				y += 22f; shown++;
			}
		}

		private static Color Flash(float when, bool gain, Color normal)
		{
			float age = Time.unscaledTime - when;
			if (when <= 0f || age > 1.6f) return normal;
			Color f = gain ? new Color32(130, 210, 90, 255) : new Color32(240, 110, 96, 255);
			return Color.Lerp(f, normal, Mathf.Clamp01((age - 0.8f) / 0.8f));
		}

		// Down the right edge: health and mind, a hairline, then the five needs, then what needs attention.
		private static void Needs(float right, float top, bool menu)
		{
			const float w = 190f, rowH = 38f;
			float x = right - w, y = top;
			Row(ref y, x, w, rowH, "Health", GameData.Health, new Color32(222, 72, 70, 255));
			Row(ref y, x, w, rowH, "Mental wellbeing", GameData.Mind, new Color32(86, 176, 232, 255));
			Art.Rect(new Rect(x, y + 2f, w, 1f), new Color(1f, 1f, 1f, 0.28f));
			y += 12f;
			Row(ref y, x, w, rowH, "Satiety", GameData.Food, Level(GameData.Food));
			Row(ref y, x, w, rowH, "Hydration", GameData.Water, Level(GameData.Water));
			Row(ref y, x, w, rowH, "Rest", GameData.Rest, Level(GameData.Rest));
			Row(ref y, x, w, rowH, "Toilet reserve", GameData.Toilet, Level(GameData.Toilet));
			Row(ref y, x, w, rowH, "Cleanliness", GameData.Clean, Level(GameData.Clean));
			// warnings: a dot and a line each
			y += 10f;
			GUIStyle ws = St(16, TextAnchor.MiddleLeft, true);
			foreach (var wn in GameData.Warnings)
			{
				string t = wn.Text + (wn.Text == "Police" || wn.Text == "Rad" || wn.Text == "Fungus" ? " " + wn.Level : "");
				Color c = Color.Lerp(wn.Ink, Color.white, 0.45f);
				if (wn.Severe) c = Color.Lerp(c, new Color32(255, 110, 96, 255), Pulse);
				Art.Rect(new Rect(x + 2f, y + 8f, 8f, 8f), c);
				T(new Rect(x + 18f, y, w - 18f, 24f), t, ws, wn.Severe ? c : Color.white);
				y += 24f;
			}
			MoodAndAddictions(ref y, x, w);   // in play too, so the top bar is not needed
		}

		private static void Row(ref float y, float x, float w, float h, string label, float v, Color c)
		{
			bool critical = v < 10f;
			T(new Rect(x, y, w - 44f, 20f), label, St(15, TextAnchor.MiddleLeft), Color.white);
			T(new Rect(x + w - 44f, y, 44f, 20f), Mathf.RoundToInt(v).ToString(), St(17, TextAnchor.MiddleRight, true), critical ? c : Color.white);
			Bar(new Rect(x, y + 22f, w, 6f), v / 100f, c);
			y += h;
		}

		// Expectations and each addiction (the craving as a bar, how hooked as the number).
		private static void MoodAndAddictions(ref float y, float x, float w)
		{
			if (!PocketHudPlugin.ShowMoodAndAddictions.Value) return;
			y += 8f;
			Art.Rect(new Rect(x, y, w, 1f), new Color(1f, 1f, 1f, 0.28f));
			y += 10f;
			string word = GameData.Expect < 34f ? "Low" : GameData.Expect > 66f ? "High" : "Middling";
			T(new Rect(x, y, w - 44f, 20f), "Expectations: " + word, St(15, TextAnchor.MiddleLeft), Color.white);
			T(new Rect(x + w - 44f, y, 44f, 20f), Mathf.RoundToInt(GameData.Expect).ToString(), St(17, TextAnchor.MiddleRight, true), Color.white);
			Bar(new Rect(x, y + 22f, w, 6f), GameData.Expect / 100f, Orange);
			Art.Rect(new Rect(x + w / 2f - 1f, y + 19f, 2f, 12f), new Color(1f, 1f, 1f, 0.6f));   // 50: neutral
			y += 38f;
			foreach (var a in GameData.Addictions)
			{
				bool bad = a.Craving > 90f;
				T(new Rect(x, y, w - 56f, 20f), a.Name, St(15, TextAnchor.MiddleLeft), bad ? (Color)new Color32(255, 120, 104, 255) : Color.white);
				T(new Rect(x + w - 56f, y, 56f, 20f), a.Label ?? (Mathf.RoundToInt(a.Hooked) + "%"), St(15, TextAnchor.MiddleRight, true), Soft);
				Bar(new Rect(x, y + 22f, w, 5f), a.Craving / 100f, a.Craving >= (a.Name == "Mushrooms" ? 33f : GameData.CravingDue) ? (Color)new Color32(222, 72, 70, 255) : (Color)new Color32(160, 120, 60, 255));
				y += 34f;
			}
		}

		// Top centre: the expectations level, a thin bar and what it does to your mood (the game's own formula).
		private static void ExpectationBar(float cx, float top)
		{
			float level = GameData.Expect, offset = (-1f + level / 50f) * 1.5f;
			Color tint = Color.Lerp(new Color(0.55f, 0.82f, 0.62f), new Color(0.95f, 0.62f, 0.35f), Mathf.Clamp01(level / 100f));
			T(new Rect(cx - 120f, top, 240f, 20f), "EXPECTATIONS " + Mathf.RoundToInt(level), St(15, TextAnchor.MiddleCenter, true), tint);
			Bar(new Rect(cx - 75f, top + 22f, 150f, 4f), level / 100f, tint);
			T(new Rect(cx - 120f, top + 28f, 240f, 16f), "mood " + (offset >= 0f ? "+" : "") + offset.ToString("0.00"), St(12, TextAnchor.MiddleCenter), new Color(0.92f, 0.86f, 0.73f, 0.85f));
		}

		// Notifications: dark boxes with a coloured edge, top left. The game's own queue, sounds and timing are kept.
		private static void Slips(float x0, float y0)
		{
			float y = y0, now = Time.unscaledTime;
			const float w = 370f;
			GUIStyle head = St(14, TextAnchor.UpperLeft, true), body = St(17, TextAnchor.UpperLeft, false, true);
			foreach (GameData.Slip s in GameData.Slips)
			{
				float aIn = Mathf.Clamp01((now - s.Born) / 0.22f);
				float aOut = s.Gone >= 0f ? 1f - Mathf.Clamp01((now - s.Gone) / 0.45f) : 1f;
				float a = Mathf.SmoothStep(0f, 1f, aIn) * aOut;
				float slide = (1f - Mathf.SmoothStep(0f, 1f, aIn)) * -40f;
				float bodyH = string.IsNullOrEmpty(s.Body) ? 0f : body.CalcHeight(new GUIContent(s.Body), w - 28f);
				Rect r = new Rect(x0 + slide, y, w, 34f + bodyH + 12f);
				float saved = Art.Alpha;
				Art.Alpha = saved * a;
				Color edge = Color.Lerp(s.Ink, Color.white, 0.4f);
				Art.Rect(r, new Color(0.04f, 0.04f, 0.04f, 0.7f));
				Art.Rect(new Rect(r.x, r.y, 4f, r.height), edge);
				T(new Rect(r.x + 14f, r.y + 8f, w - 28f, 20f), s.Head, head, edge);
				T(new Rect(r.x + 14f, r.y + 30f, w - 28f, bodyH + 4f), s.Body, body, Color.white);
				Art.Alpha = saved;
				y += r.height + 8f;
			}
		}

		// Bottom corners: what you hold in each hand, its picture, name, amount and a thin bar.
		private static void Hands(float left, float right, float bottom)
		{
			if (GameData.Left.Any) Hand(new Rect(left, bottom - 70f, 270f, 70f), GameData.Left, false);
			if (GameData.Right.Any) Hand(new Rect(right - 270f, bottom - 70f, 270f, 70f), GameData.Right, true);
		}

		private static void Hand(Rect r, GameData.Hand h, bool iconRight)
		{
			Art.Rect(r, new Color(0.04f, 0.04f, 0.04f, 0.55f));
			Rect icon = iconRight ? new Rect(r.xMax - 70f, r.y, 70f, 70f) : new Rect(r.x, r.y, 70f, 70f);
			Art.Sprite(new Rect(icon.x + 6f, icon.y + 6f, 58f, 58f), h.Icon, Color.white);
			float tx = iconRight ? r.x + 10f : icon.xMax + 8f, tw = r.width - 70f - 18f;
			TextAnchor al = iconRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
			bool low = h.Fill >= 0f && h.Fill < 0.2f;
			T(new Rect(tx, r.y + 6f, tw, 20f), h.Name, St(15, al), Color.white);
			if (!string.IsNullOrEmpty(h.Amount)) T(new Rect(tx, r.y + 26f, tw, 26f), h.Amount, St(20, al, true), low ? (Color)new Color32(255, 120, 104, 255) : Color.white);
			if (h.Fill >= 0f) Bar(new Rect(tx, r.yMax - 14f, tw, 5f), h.Fill, low ? (Color)new Color32(222, 72, 70, 255) : Level(h.Fill * 100f));
		}
	}
}
