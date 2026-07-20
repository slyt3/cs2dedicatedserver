using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;

namespace MyMatchPlugin;

public partial class MyMatchPlugin
{
	private static readonly Lazy<HashSet<string>> RegisteredCommandNames = new Lazy<HashSet<string>>(() => new HashSet<string>(GetAllConsoleCommandAttributes().Select((ConsoleCommandAttribute a) => a.Command), StringComparer.OrdinalIgnoreCase));

	private static IEnumerable<ConsoleCommandAttribute> GetAllConsoleCommandAttributes()
	{
		return typeof(MyMatchPlugin).GetMethods(BindingFlags.Public | BindingFlags.Instance).SelectMany((MethodInfo m) => m.GetCustomAttributes<ConsoleCommandAttribute>(false));
	}

	private static void Reply(CCSPlayerController? player, string message)
	{
		if (player == null)
		{
			Server.PrintToConsole(message);
			return;
		}
		player.PrintToChat(message);
	}

	private HookResult OnSayCommand(CCSPlayerController? player, CommandInfo commandInfo)
	{
		if (player == null)
		{
			return (HookResult)0;
		}
		string text = commandInfo.GetArg(1).Trim();
		if (!text.StartsWith('.'))
		{
			return (HookResult)0;
		}
		string rest = text.Substring(1);
		int spaceIndex = rest.IndexOf(' ');
		string typedWord = (spaceIndex >= 0) ? rest.Substring(0, spaceIndex) : rest;
		string commandName = "css_" + typedWord;
		if (!RegisteredCommandNames.Value.Contains(commandName))
		{
			return (HookResult)0;
		}
		string arguments = (spaceIndex >= 0) ? rest.Substring(spaceIndex) : "";
		player.ExecuteClientCommandFromServer(commandName + arguments);
		return (HookResult)4;
	}

	private void SetReady(CCSPlayerController player)
	{
		if (_readyCooldownActive)
		{
			player.PrintToChat("Ready-up is not open yet.");
			return;
		}
		if (_matchStarted)
		{
			player.PrintToChat("The match has already started.");
			return;
		}
		AddReady(((CBasePlayerController)player).SteamID);
		Server.PrintToChatAll($"{((CBasePlayerController)player).PlayerName} is ready! ({ReadyCount} ready)");
		CheckReadyThreshold();
	}

	private void SetUnready(CCSPlayerController player)
	{
		if (_matchStarted)
		{
			player.PrintToChat("The match has already started.");
			return;
		}
		RemoveReady(((CBasePlayerController)player).SteamID);
		Server.PrintToChatAll($"{((CBasePlayerController)player).PlayerName} is no longer ready. ({ReadyCount} ready)");
		CheckReadyThreshold();
	}

	[ConsoleCommand("css_ready", "Mark yourself as ready for the next match")]
	public void OnReadyCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			SetReady(player);
		}
	}

	[ConsoleCommand("css_unready", "Mark yourself as no longer ready")]
	public void OnUnreadyCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			SetUnready(player);
		}
	}

	[ConsoleCommand("css_commands", "Shows all available commands")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnCommandsCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		Reply(player, "Available commands:");
		foreach (ConsoleCommandAttribute current in GetAllConsoleCommandAttributes().OrderBy((ConsoleCommandAttribute a) => a.Command))
		{
			string command2 = current.Command;
			int length = "css_".Length;
			string text = "." + command2.Substring(length, command2.Length - length);
			Reply(player, text + " - " + current.Description);
		}
	}

	private bool IsMatchParticipant(ulong steamId)
	{
		return _teamA.Contains(steamId) || _teamB.Contains(steamId);
	}

	[ConsoleCommand("css_pause", "Pause the match")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnPauseCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!IsMatchParticipant(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "Only match players can pause.");
				return;
			}
			if (_teamA.Count == 0 && _teamB.Count == 0)
			{
				Reply(player, "No match in progress to pause.");
				return;
			}
			Server.ExecuteCommand("mp_pause_match");
			Server.PrintToChatAll(((CBasePlayerController)player).PlayerName + " paused the match! (resumes when unpaused)");
		}
	}

	[ConsoleCommand("css_unpause", "Resume the match")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnUnpauseCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!IsMatchParticipant(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "Only match players can pause.");
				return;
			}
			if (_teamA.Count == 0 && _teamB.Count == 0)
			{
				Reply(player, "No match in progress to pause.");
				return;
			}
			Server.ExecuteCommand("mp_unpause_match");
			Server.PrintToChatAll(((CBasePlayerController)player).PlayerName + " unpaused the match!");
		}
	}
}
