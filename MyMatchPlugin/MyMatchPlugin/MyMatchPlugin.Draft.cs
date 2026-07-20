using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Menu;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;

namespace MyMatchPlugin;

public partial class MyMatchPlugin
{
	private ulong? _captainA;

	private ulong? _captainB;

	private bool _draftInProgress;

	private List<ulong> _teamA = new List<ulong>();

	private List<ulong> _teamB = new List<ulong>();

	private List<ulong> _unpickedPool = new List<ulong>();

	private bool _isCaptainATurn = true;

	private bool _draftComplete;

	private readonly Dictionary<ulong, string> _draftNameCache = new Dictionary<ulong, string>();

	private void CacheDraftNames()
	{
		_draftNameCache.Clear();
		foreach (CCSPlayerController player in GetConnectedPlayers())
		{
			_draftNameCache[((CBasePlayerController)player).SteamID] = ((CBasePlayerController)player).PlayerName;
		}
	}

	private void SelectRandomCaptains()
	{
		CacheDraftNames();
		List<ulong> val = Enumerable.ToList<ulong>((global::System.Collections.Generic.IEnumerable<ulong>)_readyPlayers);
		int num = _random.Next(val.Count);
		ulong num2 = val[num];
		val.RemoveAt(num);
		int num3 = _random.Next(val.Count);
		ulong num4 = val[num3];
		_captainA = num2;
		_captainB = num4;
		_draftInProgress = true;
		List<ulong> obj = new List<ulong>();
		obj.Add(_captainA.Value);
		_teamA = obj;
		List<ulong> obj2 = new List<ulong>();
		obj2.Add(_captainB.Value);
		_teamB = obj2;
		_unpickedPool = Enumerable.ToList<ulong>(Enumerable.Where<ulong>((global::System.Collections.Generic.IEnumerable<ulong>)_readyPlayers, (Func<ulong, bool>)([CompilerGenerated] (ulong id) => id != _captainA.Value && id != _captainB.Value)));
		AssignPlayerTeam(_captainA.Value, (CsTeam)3);
		AssignPlayerTeam(_captainB.Value, (CsTeam)2);
		AssignPlayerTeamsStaggered((global::System.Collections.Generic.IEnumerable<ulong>)_unpickedPool, (CsTeam)1);
		string text = ResolvePlayerName(num2);
		string text2 = ResolvePlayerName(num4);
		Server.PrintToChatAll($"Captains have been chosen: {text} and {text2}!");
		if (_unpickedPool.Count == 0)
		{
			CompleteDraft();
			return;
		}
		BroadcastAvailablePlayers();
		AutoOpenPickMenuForCurrentCaptain();
	}

	private string ResolvePlayerName(ulong steamId)
	{
		if (_draftNameCache.TryGetValue(steamId, out string? cached))
		{
			return cached;
		}
		CCSPlayerController? obj = FindPlayerBySteamId(steamId);
		return ((obj != null) ? ((CBasePlayerController)obj).PlayerName : null) ?? "Unknown";
	}

	private List<string> BuildAvailablePlayersLines()
	{
		List<string> obj = new List<string>();
		obj.Add("Available players:");
		List<string> val = obj;
		for (int i = 0; i < _unpickedPool.Count; i++)
		{
			val.Add($"{i + 1}. {ResolvePlayerName(_unpickedPool[i])}");
		}
		return val;
	}

	private void BroadcastAvailablePlayers()
	{
		foreach (string current in BuildAvailablePlayersLines())
		{
			Server.PrintToChatAll(current);
		}
	}

	[ConsoleCommand("css_pick", "Captain picks a player for their team")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnPickCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		if (!_draftInProgress || _draftComplete)
		{
			Reply(player, "No draft in progress.");
			return;
		}
		ulong num = (_isCaptainATurn ? _captainA.Value : _captainB.Value);
		int num2 = default(int);
		if (((CBasePlayerController)player).SteamID != num)
		{
			Reply(player, "It's not your turn to pick. Waiting on " + ResolvePlayerName(num) + ".");
		}
		else if (!int.TryParse(command.GetArg(1), out num2))
		{
			Reply(player, "Usage: !pick <number>");
			BroadcastAvailablePlayers();
		}
		else if (num2 < 1 || num2 > _unpickedPool.Count)
		{
			Reply(player, $"Invalid number, pick between 1 and {_unpickedPool.Count}.");
		}
		else
		{
			ExecutePick(_unpickedPool[num2 - 1], num);
		}
	}

	[ConsoleCommand("css_pickmenu", "Opens a menu to pick a player for the draft")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnPickMenuCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		if (!_draftInProgress || _draftComplete)
		{
			Reply(player, "No draft in progress.");
			return;
		}
		ulong num = (_isCaptainATurn ? _captainA.Value : _captainB.Value);
		if (((CBasePlayerController)player).SteamID != num)
		{
			Reply(player, "It's not your turn to pick. Waiting on " + ResolvePlayerName(num) + ".");
		}
		else
		{
			OpenPickMenu(player, num);
		}
	}

	private void OpenPickMenu(CCSPlayerController captainPlayer, ulong currentCaptain)
	{
		CenterHtmlMenu menu = new CenterHtmlMenu("Pick a Player", this);
		foreach (ulong steamId in _unpickedPool)
		{
			menu.AddMenuOption(ResolvePlayerName(steamId), (CCSPlayerController p, ChatMenuOption option) =>
			{
				ExecutePick(steamId, currentCaptain);
			}, false);
		}
		menu.Open(captainPlayer);
	}

	private void AutoOpenPickMenuForCurrentCaptain()
	{
		ulong num = (_isCaptainATurn ? _captainA.Value : _captainB.Value);
		CCSPlayerController? val = FindPlayerBySteamId(num);
		if (val != null)
		{
			OpenPickMenu(val, num);
		}
	}

	private void ExecutePick(ulong pickedSteamId, ulong currentCaptain)
	{
		string text = ResolvePlayerName(pickedSteamId);
		_unpickedPool.Remove(pickedSteamId);
		List<ulong> val = (_isCaptainATurn ? _teamA : _teamB);
		val.Add(pickedSteamId);
		AssignPlayerTeam(pickedSteamId, (CsTeam)(_isCaptainATurn ? 3 : 2));
		Server.PrintToChatAll(ResolvePlayerName(currentCaptain) + " picked " + text + "!");
		_isCaptainATurn = !_isCaptainATurn;
		if (_unpickedPool.Count == 1)
		{
			ulong num = _unpickedPool[0];
			_unpickedPool.RemoveAt(0);
			bool flag = ((_teamA.Count != _teamB.Count) ? (_teamA.Count < _teamB.Count) : _isCaptainATurn);
			string text2 = ResolvePlayerName(num);
			if (flag)
			{
				_teamA.Add(num);
				AssignPlayerTeam(num, (CsTeam)3);
				Server.PrintToChatAll(text2 + " was auto-assigned to Team A (last remaining player)");
			}
			else
			{
				_teamB.Add(num);
				AssignPlayerTeam(num, (CsTeam)2);
				Server.PrintToChatAll(text2 + " was auto-assigned to Team B (last remaining player)");
			}
			CompleteDraft();
		}
		else if (_unpickedPool.Count == 0)
		{
			CompleteDraft();
		}
		else
		{
			BroadcastAvailablePlayers();
			AutoOpenPickMenuForCurrentCaptain();
		}
	}

	private void CompleteDraft()
	{
		_draftComplete = true;
		_draftInProgress = false;
		string text = string.Join(", ", Enumerable.Select<ulong, string>((global::System.Collections.Generic.IEnumerable<ulong>)_teamA, (Func<ulong, string>)ResolvePlayerName));
		string text2 = string.Join(", ", Enumerable.Select<ulong, string>((global::System.Collections.Generic.IEnumerable<ulong>)_teamB, (Func<ulong, string>)ResolvePlayerName));
		Server.PrintToChatAll($"Draft complete! Team A: {text}. Team B: {text2}.");
		StartMatchFromDraft();
	}

	private static void CloseMenusForAllPlayers()
	{
		foreach (CCSPlayerController player in GetConnectedPlayers())
		{
			MenuManager.CloseActiveMenu(player);
		}
	}

	private static CCSPlayerController? FindPlayerBySteamId(ulong steamId)
	{
		return Enumerable.FirstOrDefault<CCSPlayerController>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)Utilities.GetPlayers(), (Func<CCSPlayerController, bool>)((CCSPlayerController p) => ((CBasePlayerController)p).SteamID == steamId));
	}

	private static List<CCSPlayerController> GetConnectedPlayers()
	{
		return Enumerable.ToList<CCSPlayerController>(Enumerable.Where<CCSPlayerController>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)Utilities.GetPlayers(), (Func<CCSPlayerController, bool>)((CCSPlayerController p) => ((CEntityInstance)p).IsValid && !p.IsBot && !((CBasePlayerController)p).IsHLTV && (int)((CBasePlayerController)p).Connected == 0)));
	}

	private static void AssignPlayerTeam(ulong steamId, CsTeam team)
	{
		CCSPlayerController? obj = FindPlayerBySteamId(steamId);
		if (obj != null)
		{
			obj.ChangeTeam(team);
		}
	}

	private void AssignPlayerTeamsStaggered(global::System.Collections.Generic.IEnumerable<ulong> steamIds, CsTeam team)
	{
		float num = 0f;
		foreach (ulong steamId in steamIds)
		{
			((BasePlugin)this).AddTimer(num, (Action)delegate
			{
				AssignPlayerTeam(steamId, team);
			}, (TimerFlags?)null);
			num += 0.1f;
		}
	}
}
