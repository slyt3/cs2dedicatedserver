using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Utils;

namespace MyMatchPlugin;

public partial class MyMatchPlugin
{
	private readonly HashSet<ulong> _readyPlayers = new HashSet<ulong>();

	private int ReadyCount => _readyPlayers.Count;

	private void AddReady(ulong steamId)
	{
		_readyPlayers.Add(steamId);
	}

	private void RemoveReady(ulong steamId)
	{
		_readyPlayers.Remove(steamId);
	}

	private bool IsReady(ulong steamId)
	{
		return _readyPlayers.Contains(steamId);
	}

	[ConsoleCommand("css_readystatus", "Shows who is ready and who isn't")]
	public void OnReadyStatusCommand(CCSPlayerController? player, CommandInfo command)
	{
		List<CCSPlayerController> connectedPlayers = GetConnectedPlayers();
		List<string> readyNames = connectedPlayers.Where((CCSPlayerController p) => IsReady(((CBasePlayerController)p).SteamID)).Select((CCSPlayerController p) => ((CBasePlayerController)p).PlayerName).ToList();
		List<string> notReadyNames = connectedPlayers.Where((CCSPlayerController p) => !IsReady(((CBasePlayerController)p).SteamID)).Select((CCSPlayerController p) => ((CBasePlayerController)p).PlayerName).ToList();
		Reply(player, $"Ready ({readyNames.Count}/{ReadyThreshold}): {string.Join(", ", readyNames)}");
		Reply(player, $"Not Ready: {string.Join(", ", notReadyNames)}");
	}

	private void RefreshReadyStatusDisplay()
	{
		if (_matchStarted || _voteInProgress)
		{
			return;
		}
		List<CCSPlayerController> connectedPlayers = GetConnectedPlayers();
		if (connectedPlayers.Count == 0)
		{
			return;
		}
		List<string> val = Enumerable.ToList<string>(Enumerable.Select<CCSPlayerController, string>(Enumerable.Where<CCSPlayerController>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)connectedPlayers, (Func<CCSPlayerController, bool>)([CompilerGenerated] (CCSPlayerController p) => IsReady(((CBasePlayerController)p).SteamID))), (Func<CCSPlayerController, string>)((CCSPlayerController p) => ((CBasePlayerController)p).PlayerName)));
		List<string> val2 = Enumerable.ToList<string>(Enumerable.Select<CCSPlayerController, string>(Enumerable.Where<CCSPlayerController>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)connectedPlayers, (Func<CCSPlayerController, bool>)([CompilerGenerated] (CCSPlayerController p) => !IsReady(((CBasePlayerController)p).SteamID))), (Func<CCSPlayerController, string>)((CCSPlayerController p) => ((CBasePlayerController)p).PlayerName)));
		string text = $"Ready ({val.Count}/{ReadyThreshold}): {string.Join(", ", (global::System.Collections.Generic.IEnumerable<string>)val)}\nNot Ready: {string.Join(", ", (global::System.Collections.Generic.IEnumerable<string>)val2)}";
		foreach (CCSPlayerController current in connectedPlayers)
		{
			current.PrintToCenterAlert(text);
		}
	}
}
