using System;
using System.Collections.Generic;
using NPC;
using UnityEngine;

namespace PocketHudMod
{
	// Who would pay the most to live in one of your apartments right now, using the game's own requirement check and rent formula.
	internal static class Tenants
	{
		internal struct Offer { public string Name, Apt, Pay; public float Score; }

		internal static readonly List<Offer> Best = new List<Offer>();
		internal static string Status = "";

		internal struct Plan { public string Title, Step, Why; public float Score; }
		internal static readonly List<Plan> Upgrades = new List<Plan>();
		internal static string UpgradeStatus = "";

		internal struct Swap { public string Title, Old, Gain; public float Score; }
		internal static readonly List<Swap> Swaps = new List<Swap>();
		internal static string SwapStatus = "";

		private sealed class Candidate { public string Name; public TenementResident Res; }
		private static List<Candidate> candidates;
		private static float next;

		internal static void Refresh()
		{
			if (Time.unscaledTime < next) return;
			next = Time.unscaledTime + 3f;
			try { Compute(); } catch (Exception) { Best.Clear(); Status = "could not read the tenement"; }
		}

		private static void Build()
		{
			candidates = new List<Candidate>();
			if (NPCDirector.globalDatabase == null) return;
			var seen = new HashSet<int>();
			foreach (NPCData nd in NPCDirector.globalDatabase)
			{
				Character ch = nd != null ? nd.character : null;
				if (ch == null || ch.resident == null || ch.resident.resident == null) continue;
				if (ch.resident.resident.ID != ch.ID || !seen.Add(ch.ID)) continue;   // relatives share the head's sheet
				candidates.Add(new Candidate { Name = ch.FullName, Res = ch.resident });
			}
		}

		private static void Compute()
		{
			Best.Clear();
			Upgrades.Clear();
			Swaps.Clear();
			UpgradeStatus = "";
			SwapStatus = "";
			TenementController tc = TenementController.instance;
			if (tc == null || tc.apartments == null || DifficultyController.instance == null) { Status = UpgradeStatus = "no tenement here"; return; }
			if (candidates == null || candidates.Count == 0) Build();
			if (candidates.Count == 0) { Status = "no tenants found"; return; }
			float rmPerOc = Money.instance != null ? Money.instance.OCToOtherCurrency(1f, Money.Currency.RM) : 0f;
			if (rmPerOc <= 0f) rmPerOc = 0.1f;
			var diff = DifficultyController.instance.currentDifficultyInfo;
			int free = 0;
			foreach (TenementApartment a in tc.apartments) if (Rentable(a)) free++;
			if (free == 0) { Status = UpgradeStatus = "no apartment is ready to rent"; return; }
			foreach (Candidate c in candidates)
			{
				if (tc.ResidentRented(c.Res.resident.ID, true)) continue;
				float bestScore = -1f; int bestOc = 0, bestRm = 0; TenementApartment bestApt = null;
				foreach (TenementApartment a in tc.apartments)
				{
					if (!Rentable(a) || c.Res.CheckRequirements(a) != TenementResident.CantRentReason.None) continue;
					int value = a.GetValue();
					int oc = c.Res.incomeOc != 0 ? (int)diff.GetRentIncome((int)((float)c.Res.incomeOc + value / 20f)) : 0;
					int rm = c.Res.incomeRm != 0 ? (int)diff.GetRentIncome((int)((float)c.Res.incomeRm + value / 200f)) : 0;
					float score = oc + rm / rmPerOc;
					if (score > bestScore) { bestScore = score; bestOc = oc; bestRm = rm; bestApt = a; }
				}
				if (bestApt == null) continue;
				string pay = (bestOc != 0 ? bestOc + " OC" : "") + (bestOc != 0 && bestRm != 0 ? " + " : "") + (bestRm != 0 ? Money.DisplayRm(bestRm) : "");
				string size = bestApt.type != null ? bestApt.type.size.ToString().ToLowerInvariant() : "";
				Best.Add(new Offer { Name = c.Name, Apt = "Apt " + bestApt.apartmentNumber + (size != "" ? ", " + size : ""), Pay = pay + "/mo", Score = bestScore });
			}
			try { ComputeSwaps(tc, diff, rmPerOc); } catch (Exception) { Swaps.Clear(); SwapStatus = "could not work it out"; }
			try { ComputeUpgrades(tc, diff, rmPerOc); } catch (Exception) { Upgrades.Clear(); UpgradeStatus = "could not work it out"; }
			Best.Sort((p, q) => q.Score.CompareTo(p.Score));
			if (Best.Count > 9) Best.RemoveRange(9, Best.Count - 9);
			Status = Best.Count == 0 ? "nobody fits your apartments yet" : "";
		}

		private sealed class Need { public string Key, Label, Next; public int Steps; }

		private sealed class Acc { public string Title, Step, Why; public float Score; public int BestLeft = 99; public float BestRent; }

		private static void Miss(List<Need> l, string key, string label, Enum req, Enum cur)
		{
			int r = Convert.ToInt32(req), c = Convert.ToInt32(cur);
			if (r <= c) return;
			l.Add(new Need { Key = key, Label = label, Steps = r - c, Next = Enum.GetName(cur.GetType(), c + 1) });
		}

		private static List<Need> NeedList(TenementResident r, TenementApartment a, TenementGeneral g)
		{
			var needs = new List<Need>();
			string ap = "Apt " + a.apartmentNumber + ": ", ak = "A" + a.apartmentNumber + ":";
			Miss(needs, ak + "El", ap + "Electricity", r.electricity, a.currentElectricity);
			Miss(needs, ak + "Wa", ap + "Water", r.waterMin, a.currentWater);
			Miss(needs, ak + "He", ap + "Heating", r.heatingMin, a.currentHeating);
			Miss(needs, ak + "Ba", ap + "Bathroom", r.bathroomMin, a.currentBathroom);
			Miss(needs, ak + "Wl", ap + "Walls", r.wallMin, a.currentWall);
			Miss(needs, ak + "Bc", ap + "Balcony", r.balconyMin, a.currentBalcony);
			Miss(needs, ak + "Ki", ap + "Kitchen", r.kitchenMin, a.currentKitchen);
			Miss(needs, "T:Elev", "Tenement: Elevator", r.elevator, g.currentElevator);
			Miss(needs, "T:Stair", "Tenement: Stairs", r.stairsMin, g.currentStairs);
			Miss(needs, "T:Base", "Tenement: Basement", r.basementMin, g.currentBasement);
			Miss(needs, "T:Sauna", "Tenement: Sauna", r.basementSaunaMin, g.currentSauna);
			Miss(needs, "T:Wall", "Tenement: Outer walls", r.outerWallsMin, g.currentFacade);
			Miss(needs, "T:Yard", "Tenement: Courtyard", r.courtyardMin, g.currentCourtyard);
			Miss(needs, "T:Mine", "Tenement: Mine", r.mineMin, g.currentMine);
			return needs;
		}

		// Occupied apartments where somebody on the list would pay more than the current tenant does.
		private static void ComputeSwaps(TenementController tc, DifficultyInfo diff, float rmPerOc)
		{
			var g = tc.general;
			if (g == null) return;
			bool any = false;
			foreach (TenementApartment a in tc.apartments)
			{
				if (a == null || a.apartmentNumber == 1 || a.resident == null || a.onlyFurniture || a.moveStarted || a.evictionStarted || a.resident.disableEvictButton) continue;
				any = true;
				float now = a.GetRawOcIncome() + a.GetRawRmIncome() / rmPerOc;
				int value = a.GetValue();
				Candidate best = null; float bestRent = 0f; int bestOc = 0, bestRm = 0;
				foreach (Candidate c in candidates)
				{
					if (c.Res.resident.ID == a.resident.resident.ID || tc.ResidentRented(c.Res.resident.ID, true)) continue;
					if (!c.Res.UpgradeMeetsSizeRequirement(a.type.size) || NeedList(c.Res, a, g).Count > 0) continue;
					int oc = c.Res.incomeOc != 0 ? (int)diff.GetRentIncome((int)((float)c.Res.incomeOc + value / 20f)) : 0;
					int rm = c.Res.incomeRm != 0 ? (int)diff.GetRentIncome((int)((float)c.Res.incomeRm + value / 200f)) : 0;
					float rent = oc + rm / rmPerOc;
					if (rent > bestRent) { bestRent = rent; best = c; bestOc = oc; bestRm = rm; }
				}
				if (best == null || bestRent <= now * 1.05f + 1f) continue;
				string pay = (bestOc != 0 ? bestOc + " OC" : "") + (bestOc != 0 && bestRm != 0 ? " + " : "") + (bestRm != 0 ? Money.DisplayRm(bestRm) : "");
				Swaps.Add(new Swap { Title = "Apt " + a.apartmentNumber + ": " + best.Name, Old = "replaces " + a.resident.resident.name, Gain = pay + "/mo (now " + Mathf.RoundToInt(now) + ")", Score = bestRent - now });
			}
			Swaps.Sort((p, q) => q.Score.CompareTo(p.Score));
			if (Swaps.Count > 7) Swaps.RemoveRange(7, Swaps.Count - 7);
			SwapStatus = Swaps.Count == 0 ? (any ? "nobody on the list pays more than your tenants" : "no tenant could be replaced") : "";
		}

		// For people who don't fit yet: which single upgrade brings the best of them closest to moving in.
		private static void ComputeUpgrades(TenementController tc, DifficultyInfo diff, float rmPerOc)
		{
			var g = tc.general;
			if (g == null) { UpgradeStatus = "no tenement here"; return; }
			var acc = new Dictionary<string, Acc>();
			foreach (Candidate c in candidates)
			{
				TenementResident r = c.Res;
				if (tc.ResidentRented(r.resident.ID, true)) continue;
				List<Need> bestNeeds = null; float bestRent = 0f; TenementApartment bestApt = null;
				foreach (TenementApartment a in tc.apartments)
				{
					if (!Rentable(a) || !r.UpgradeMeetsSizeRequirement(a.type.size)) continue;
					List<Need> needs = NeedList(r, a, g);
					if (needs.Count == 0) { bestNeeds = null; break; }   // already fits this apartment: it's in the tenant list
					int total = 0; foreach (Need n in needs) total += n.Steps;
					int bestTotal = 0; if (bestNeeds != null) foreach (Need n in bestNeeds) bestTotal += n.Steps;
					int value = a.GetValue();
					float rent = (r.incomeOc != 0 ? (float)diff.GetRentIncome((int)((float)r.incomeOc + value / 20f)) : 0f) + (r.incomeRm != 0 ? (float)diff.GetRentIncome((int)((float)r.incomeRm + value / 200f)) / rmPerOc : 0f);
					if (bestNeeds == null || total < bestTotal || (total == bestTotal && rent > bestRent)) { bestNeeds = needs; bestRent = rent; bestApt = a; }
				}
				if (bestNeeds == null) continue;
				int steps = 0; foreach (Need n in bestNeeds) steps += n.Steps;
				if (steps > 5) continue;
				foreach (Need n in bestNeeds)
				{
					Acc a;
					if (!acc.TryGetValue(n.Key, out a)) { a = new Acc { Title = n.Label }; acc[n.Key] = a; }
					a.Score += bestRent / steps;
					a.Step = "next level: " + n.Next;
					int left = steps - 1;
					if (left < a.BestLeft || (left == a.BestLeft && bestRent > a.BestRent))
					{
						a.BestLeft = left; a.BestRent = bestRent;
						a.Why = left == 0 ? "unlocks " + c.Name : "toward " + c.Name + " (+" + left + ")";
					}
				}
			}
			foreach (var kv in acc) Upgrades.Add(new Plan { Title = kv.Value.Title, Step = kv.Value.Step, Why = kv.Value.Why, Score = kv.Value.Score + (kv.Value.BestLeft == 0 ? 100000f : 0f) });
			Upgrades.Sort((p, q) => q.Score.CompareTo(p.Score));
			if (Upgrades.Count > 7) Upgrades.RemoveRange(7, Upgrades.Count - 7);
			UpgradeStatus = Upgrades.Count == 0 ? "nobody is close to fitting" : "";
		}

		private static bool Rentable(TenementApartment a)
		{
			return a != null && a.apartmentNumber != 1 && !a.underConstruction && a.resident == null && a.IsApartmentAvailable();
		}
	}
}
