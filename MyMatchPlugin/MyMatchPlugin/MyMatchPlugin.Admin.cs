using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;

namespace MyMatchPlugin;

public partial class MyMatchPlugin
{
	private static readonly HashSet<ulong> AdminSteamIds = new HashSet<ulong>();

	private string AdminsFilePath => Path.Combine(((BasePlugin)this).ModuleDirectory, "admins.json");

	private bool IsAdmin(ulong steamId)
	{
		return AdminSteamIds.Contains(steamId);
	}

	private void SaveAdmins()
	{
		string text = JsonSerializer.Serialize<List<ulong>>(Enumerable.ToList<ulong>((global::System.Collections.Generic.IEnumerable<ulong>)AdminSteamIds), (JsonSerializerOptions)null);
		string path = AdminsFilePath;
		System.Threading.Tasks.Task.Run(delegate
		{
			try
			{
				File.WriteAllText(path, text);
			}
			catch (Exception ex)
			{
				Console.WriteLine("[MyMatchPlugin] Failed to save admins.json: " + ex.Message);
			}
		});
	}

	[ConsoleCommand("css_addadmin", "Grants admin to a player by SteamID64")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnAddAdminCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null && !IsAdmin(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You don't have permission to do that.");
			return;
		}
		ulong num = default(ulong);
		if (!ulong.TryParse(command.GetArg(1), out num))
		{
			Server.PrintToConsole("Invalid SteamID64: " + command.GetArg(1));
			return;
		}
		AdminSteamIds.Add(num);
		SaveAdmins();
		Server.PrintToConsole($"Granted admin to {num}.");
	}

	[ConsoleCommand("css_removeadmin", "Revokes admin from a player by SteamID64")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnRemoveAdminCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null && !IsAdmin(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You don't have permission to do that.");
			return;
		}
		ulong num = default(ulong);
		if (!ulong.TryParse(command.GetArg(1), out num))
		{
			Server.PrintToConsole("Invalid SteamID64: " + command.GetArg(1));
			return;
		}
		AdminSteamIds.Remove(num);
		SaveAdmins();
		Server.PrintToConsole($"Revoked admin from {num}.");
	}

	private static List<string> BuildConnectedPlayersLines()
	{
		List<CCSPlayerController> connectedPlayers = GetConnectedPlayers();
		List<string> val = new List<string>();
		for (int i = 0; i < connectedPlayers.Count; i++)
		{
			val.Add($"{i + 1}. {((CBasePlayerController)connectedPlayers[i]).PlayerName}");
		}
		return val;
	}

	[ConsoleCommand("css_kick", "Kick a player by number")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnKickCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null && !IsAdmin(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You don't have permission to do that.");
			return;
		}
		List<CCSPlayerController> connectedPlayers = GetConnectedPlayers();
		int num = default(int);
		if (!int.TryParse(command.GetArg(1), out num))
		{
			foreach (string current in BuildConnectedPlayersLines())
			{
				Reply(player, current);
			}
			return;
		}
		if (num < 1 || num > connectedPlayers.Count)
		{
			Reply(player, $"Invalid number, pick between 1 and {connectedPlayers.Count}.");
			return;
		}
		CCSPlayerController val = connectedPlayers[num - 1];
		string playerName = ((CBasePlayerController)val).PlayerName;
		string text = (player != null ? ((CBasePlayerController)player).PlayerName : "Console");
		Server.ExecuteCommand($"kickid {val.UserId} Kicked by admin");
		Server.PrintToChatAll(text + " kicked " + playerName + ".");
	}

	[ConsoleCommand("css_ban", "Ban a player by number")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnBanCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null && !IsAdmin(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You don't have permission to do that.");
			return;
		}
		List<CCSPlayerController> connectedPlayers = GetConnectedPlayers();
		int num = default(int);
		if (!int.TryParse(command.GetArg(1), out num))
		{
			foreach (string current in BuildConnectedPlayersLines())
			{
				Reply(player, current);
			}
			return;
		}
		if (num < 1 || num > connectedPlayers.Count)
		{
			Reply(player, $"Invalid number, pick between 1 and {connectedPlayers.Count}.");
			return;
		}
		int num2 = default(int);
		if (!int.TryParse(command.GetArg(2), out num2))
		{
			Reply(player, "Usage: !ban <number> <minutes> <reason...>");
			return;
		}
		List<string> val = new List<string>();
		for (int i = 3; i < command.ArgCount; i++)
		{
			val.Add(command.GetArg(i));
		}
		string text = ((val.Count > 0) ? string.Join(" ", (global::System.Collections.Generic.IEnumerable<string>)val) : "No reason given");
		CCSPlayerController val2 = connectedPlayers[num - 1];
		string playerName = ((CBasePlayerController)val2).PlayerName;
		string text2 = (player != null ? ((CBasePlayerController)player).PlayerName : "Console");
		Server.ExecuteCommand($"banid {num2} {((CBasePlayerController)val2).SteamID} kick");
		Server.ExecuteCommand("writeid");
		string text3 = ((num2 == 0) ? "permanently" : $"for {num2} minutes");
		Server.PrintToChatAll($"{text2} banned {playerName} {text3}. Reason: {text}");
	}

	[ConsoleCommand("css_forcestart", "Admin: force the match to start immediately")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnForceStartCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!IsAdmin(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "You don't have permission to do that.");
				return;
			}
			if (_draftInProgress || _draftComplete)
			{
				Reply(player, "A match is already starting/in progress.");
				return;
			}
			if (ReadyCount < 2)
			{
				Reply(player, "Need at least 2 ready players to force start.");
				return;
			}
			_matchStarted = true;
			SelectRandomCaptains();
			Server.PrintToChatAll(((CBasePlayerController)player).PlayerName + " force-started the match!");
		}
	}

	[ConsoleCommand("css_changemap", "Admin: instantly change to a specific map")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnChangeMapCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!IsAdmin(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "You don't have permission to do that.");
				return;
			}
			string arg = command.GetArg(1);
			Server.PrintToChatAll(((CBasePlayerController)player).PlayerName + " is changing the map to " + arg + "...");
			Server.ExecuteCommand("changelevel " + arg);
		}
	}

	[ConsoleCommand("css_warmup", "Admin: force warmup mode")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnWarmupCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!IsAdmin(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "You don't have permission to do that.");
				return;
			}
			_readyCooldownActive = false;
			ResetMatchState();
			ForceWarmup();
			Server.PrintToChatAll(((CBasePlayerController)player).PlayerName + " started warmup mode! Ready-up is open again.");
		}
	}

	[ConsoleCommand("css_startgame", "Admin: force the game to go live immediately")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnStartGameCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!IsAdmin(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "You don't have permission to do that.");
				return;
			}
			Server.ExecuteCommand("mp_warmup_pausetimer 0");
			Server.ExecuteCommand("mp_freezetime 15");
			Server.ExecuteCommand("mp_buytime 20");
			Server.ExecuteCommand("mp_warmup_end");
			Server.PrintToChatAll(((CBasePlayerController)player).PlayerName + " started the game!");
		}
	}

	[ConsoleCommand("css_quickstart", "Admin: start the match immediately if both teams already have 5 players")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnQuickStartCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		if (!IsAdmin(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You don't have permission to do that.");
			return;
		}
		List<CCSPlayerController> connectedPlayers = GetConnectedPlayers();
		List<CCSPlayerController> val = Enumerable.ToList<CCSPlayerController>(Enumerable.Where<CCSPlayerController>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)connectedPlayers, (Func<CCSPlayerController, bool>)((CCSPlayerController p) => (int)p.Team == 3)));
		List<CCSPlayerController> val2 = Enumerable.ToList<CCSPlayerController>(Enumerable.Where<CCSPlayerController>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)connectedPlayers, (Func<CCSPlayerController, bool>)((CCSPlayerController p) => (int)p.Team == 2)));
		if (val.Count != 5 || val2.Count != 5)
		{
			Reply(player, $"Need exactly 5 players on each team to quick-start (currently CT: {val.Count}, T: {val2.Count}).");
			return;
		}
		_teamA = Enumerable.ToList<ulong>(Enumerable.Select<CCSPlayerController, ulong>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)val, (Func<CCSPlayerController, ulong>)((CCSPlayerController p) => ((CBasePlayerController)p).SteamID)));
		_teamB = Enumerable.ToList<ulong>(Enumerable.Select<CCSPlayerController, ulong>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)val2, (Func<CCSPlayerController, ulong>)((CCSPlayerController p) => ((CBasePlayerController)p).SteamID)));
		_matchStarted = true;
		CacheDraftNames();
		Server.PrintToChatAll(((CBasePlayerController)player).PlayerName + " quick-started the match — teams were already set!");
		StartKnifeRound();
	}

	[ConsoleCommand("css_sub", "Admin: substitute a connected player into a slot left by someone who disconnected")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnSubCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		if (!IsAdmin(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You don't have permission to do that.");
			return;
		}
		if (!_matchStarted)
		{
			Reply(player, "No match in progress.");
			return;
		}
		List<CCSPlayerController> connectedPlayers = GetConnectedPlayers();
		int num = default(int);
		if (!int.TryParse(command.GetArg(1), out num))
		{
			foreach (string current in BuildConnectedPlayersLines())
			{
				Reply(player, current);
			}
			return;
		}
		if (num < 1 || num > connectedPlayers.Count)
		{
			Reply(player, $"Invalid number, pick between 1 and {connectedPlayers.Count}.");
			return;
		}
		CCSPlayerController val = connectedPlayers[num - 1];
		if (_teamA.Contains(((CBasePlayerController)val).SteamID) || _teamB.Contains(((CBasePlayerController)val).SteamID))
		{
			Reply(player, ((CBasePlayerController)val).PlayerName + " is already on a team.");
			return;
		}
		HashSet<ulong> connectedSteamIds = Enumerable.ToHashSet<ulong>(Enumerable.Select<CCSPlayerController, ulong>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)connectedPlayers, (Func<CCSPlayerController, ulong>)((CCSPlayerController p) => ((CBasePlayerController)p).SteamID)));
		ulong? num2 = FindMissingRosterMember(_teamA, connectedSteamIds);
		ulong? num3 = FindMissingRosterMember(_teamB, connectedSteamIds);
		if (num2.HasValue)
		{
			_teamA.Remove(num2.Value);
			_teamA.Add(((CBasePlayerController)val).SteamID);
			AssignPlayerTeam(((CBasePlayerController)val).SteamID, (CsTeam)3);
			Server.PrintToChatAll(((CBasePlayerController)val).PlayerName + " substituted in for a disconnected player on the CT side.");
		}
		else if (num3.HasValue)
		{
			_teamB.Remove(num3.Value);
			_teamB.Add(((CBasePlayerController)val).SteamID);
			AssignPlayerTeam(((CBasePlayerController)val).SteamID, (CsTeam)2);
			Server.PrintToChatAll(((CBasePlayerController)val).PlayerName + " substituted in for a disconnected player on the T side.");
		}
		else
		{
			Reply(player, "No disconnected player to substitute for — both rosters are fully connected.");
		}
	}

	private static ulong? FindMissingRosterMember(List<ulong> roster, HashSet<ulong> connectedSteamIds)
	{
		foreach (ulong current in roster)
		{
			if (!connectedSteamIds.Contains(current))
			{
				return current;
			}
		}
		return null;
	}
}
