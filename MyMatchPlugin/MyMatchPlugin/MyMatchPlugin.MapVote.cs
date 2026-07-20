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
	private static readonly string[] MapPool = new string[17]
	{
		"de_dust2", "de_mirage", "de_inferno", "de_nuke", "de_ancient", "de_anubis", "de_overpass", "de_train", "de_vertigo", "de_cache",
		"de_stronghold", "de_warden", "cs_italy", "cs_office", "cs_agency", "cs_alpine", "field"
	};

	private const int MaxNominations = 4;

	private readonly Dictionary<ulong, int> _mapVotes = new Dictionary<ulong, int>();

	private readonly List<string> _nominatedMaps = new List<string>();

	private readonly HashSet<ulong> _playersWhoNominated = new HashSet<ulong>();

	private List<string> _currentVoteOptions = new List<string>();

	private bool _voteInProgress;

	[ConsoleCommand("css_maps", "Shows the map pool and lets you nominate a map")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnMapsCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		if (_nominatedMaps.Count > 0)
		{
			Reply(player, $"Current nominations ({_nominatedMaps.Count}/{MaxNominations}): {string.Join(", ", (global::System.Collections.Generic.IEnumerable<string>)_nominatedMaps)}");
		}
		BuildMapPoolMenu().Open(player);
	}

	private CenterHtmlMenu BuildMapPoolMenu()
	{
		CenterHtmlMenu menu = new CenterHtmlMenu("Nominate a Map", this);
		foreach (string mapName in MapPool)
		{
			menu.AddMenuOption(mapName, (CCSPlayerController p, ChatMenuOption option) =>
			{
				NominateMap(p, mapName);
			}, _nominatedMaps.Contains(mapName));
		}
		return menu;
	}

	[ConsoleCommand("css_nominate", "Nominate a map for the next vote")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnNominateCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		int num = default(int);
		if (!int.TryParse(command.GetArg(1), out num) || num < 1 || num > MapPool.Length)
		{
			Reply(player, $"Invalid number, pick between 1 and {MapPool.Length}. Use !maps to see the list.");
			return;
		}
		NominateMap(player, MapPool[num - 1]);
	}

	private void NominateMap(CCSPlayerController player, string mapName)
	{
		if (_playersWhoNominated.Contains(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You can only nominate one map.");
			return;
		}
		if (_nominatedMaps.Contains(mapName))
		{
			Reply(player, mapName + " is already nominated.");
		}
		else if (_nominatedMaps.Count >= MaxNominations)
		{
			Reply(player, $"Nominations are full ({MaxNominations}/{MaxNominations}).");
		}
		else
		{
			_nominatedMaps.Add(mapName);
			_playersWhoNominated.Add(((CBasePlayerController)player).SteamID);
			Server.PrintToChatAll($"{((CBasePlayerController)player).PlayerName} nominated {mapName} for the next map vote! ({_nominatedMaps.Count}/{MaxNominations})");
		}
	}

	private void StartMapVote()
	{
		global::System.Collections.Generic.IEnumerable<string> enumerable = Enumerable.Take<string>((global::System.Collections.Generic.IEnumerable<string>)Enumerable.OrderBy<string, int>(Enumerable.Where<string>((global::System.Collections.Generic.IEnumerable<string>)MapPool, (Func<string, bool>)([CompilerGenerated] (string map) => !_nominatedMaps.Contains(map))), (Func<string, int>)([CompilerGenerated] (string _) => _random.Next())), MaxNominations - _nominatedMaps.Count);
		_currentVoteOptions = Enumerable.ToList<string>(Enumerable.Concat<string>((global::System.Collections.Generic.IEnumerable<string>)_nominatedMaps, enumerable));
		_nominatedMaps.Clear();
		_playersWhoNominated.Clear();
		_mapVotes.Clear();
		_voteInProgress = true;
		Server.PrintToChatAll("Vote for the next map!");
		for (int i = 0; i < _currentVoteOptions.Count; i++)
		{
			Server.PrintToChatAll($"{i + 1}. {_currentVoteOptions[i]}");
		}
		BuildMapVoteMenu().OpenToAll();
		Server.PrintToChatAll("Type !votemap <number> to vote, or use the menu. Voting ends in 10 seconds.");
		((BasePlugin)this).AddTimer(10f, new Action(EndMapVote), (TimerFlags?)null);
	}

	private CenterHtmlMenu BuildMapVoteMenu()
	{
		CenterHtmlMenu menu = new CenterHtmlMenu("Vote for the Next Map", this);
		foreach (string mapName in _currentVoteOptions)
		{
			menu.AddMenuOption(mapName, (CCSPlayerController p, ChatMenuOption option) =>
			{
				CastVote(p, mapName);
			}, false);
		}
		return menu;
	}

	[ConsoleCommand("css_votemap", "Vote for the next map")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnVoteMapCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			int num = default(int);
			if (!_voteInProgress)
			{
				Reply(player, "No map vote in progress.");
			}
			else if (!int.TryParse(command.GetArg(1), out num) || num < 1 || num > _currentVoteOptions.Count)
			{
				Reply(player, $"Invalid number, pick between 1 and {_currentVoteOptions.Count}.");
			}
			else
			{
				CastVote(player, _currentVoteOptions[num - 1]);
			}
		}
	}

	[ConsoleCommand("css_votemenu", "Opens a menu to vote for the next map")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnVoteMenuCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player == null)
		{
			return;
		}
		if (!_voteInProgress)
		{
			Reply(player, "No map vote in progress.");
			return;
		}
		BuildMapVoteMenu().Open(player);
	}

	private void CastVote(CCSPlayerController player, string mapName)
	{
		int num = _currentVoteOptions.IndexOf(mapName);
		if (num >= 0)
		{
			_mapVotes[((CBasePlayerController)player).SteamID] = num;
			player.PrintToChat("You voted for " + mapName + ".");
		}
	}

	private void EndMapVote()
	{
		_voteInProgress = false;
		CloseMenusForAllPlayers();
		string text;
		if (_mapVotes.Count == 0)
		{
			text = _currentVoteOptions[_random.Next(_currentVoteOptions.Count)];
		}
		else
		{
			int[] tally = new int[_currentVoteOptions.Count];
			foreach (int current in _mapVotes.Values)
			{
				tally[current]++;
			}
			int maxVotes = Enumerable.Max((global::System.Collections.Generic.IEnumerable<int>)tally);
			List<int> val = Enumerable.ToList<int>(Enumerable.Where<int>(Enumerable.Range(0, tally.Length), (Func<int, bool>)((int i) => tally[i] == maxVotes)));
			int num = val[_random.Next(val.Count)];
			text = _currentVoteOptions[num];
		}
		Server.PrintToChatAll("Map vote result: " + text + " wins!");
		Server.ExecuteCommand("changelevel " + text);
	}
}
