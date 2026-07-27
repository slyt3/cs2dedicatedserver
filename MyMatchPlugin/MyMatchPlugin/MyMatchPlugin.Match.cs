using System;
using System.Collections.Generic;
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
	private const int ReadyThreshold = 10;

	private bool _matchStarted;

	private bool _readyCooldownActive;

	private bool _resetScheduled;

	private bool _knifeRoundActive;

	private bool _awaitingSideDecision;

	private CsTeam? _knifeRoundWinner;

	private HookResult OnJoinTeamAttempt(CCSPlayerController? player, CommandInfo commandInfo)
	{
		if (player == null)
		{
			return (HookResult)0;
		}
		if (_matchStarted && !_teamA.Contains(((CBasePlayerController)player).SteamID) && !_teamB.Contains(((CBasePlayerController)player).SteamID))
		{
			Reply(player, "You can't switch teams right now.");
			return (HookResult)4;
		}
		return (HookResult)0;
	}

	private HookResult OnBuyAttempt(CCSPlayerController? player, CommandInfo commandInfo)
	{
		if (player == null)
		{
			return (HookResult)0;
		}
		if (_knifeRoundActive)
		{
			Reply(player, "Buying is disabled during the knife round.");
			return (HookResult)4;
		}
		return (HookResult)0;
	}

	private void StartKnifeRound()
	{
		Server.ExecuteCommand("mp_warmup_pausetimer 0");
		Server.ExecuteCommand("mp_ct_default_secondary \"\"");
		Server.ExecuteCommand("mp_t_default_secondary \"\"");
		Server.ExecuteCommand("mp_ct_default_melee weapon_knife");
		Server.ExecuteCommand("mp_t_default_melee weapon_knife");
		Server.ExecuteCommand("mp_warmup_end");
		_knifeRoundActive = true;
		Server.PrintToChatAll("Knife round! Winner picks the side.");
	}

	[GameEventHandler(/*Could not decode attribute arguments.*/)]
	public HookResult OnRoundEnd(EventRoundEnd @event, GameEventInfo info)
	{
		if (_knifeRoundActive)
		{
			_knifeRoundActive = false;
			_awaitingSideDecision = true;
			_knifeRoundWinner = (CsTeam)(byte)@event.Winner;
			string text = ((_knifeRoundWinner == (CsTeam?)3) ? "Counter-Terrorists" : "Terrorists");
			Server.PrintToChatAll(text + " won the knife round! " + DescribeSideDecider() + " — type !stay or !switch (15s).");
			AutoOpenSideMenuForDecider();
			((BasePlugin)this).AddTimer(15f, (Action)([CompilerGenerated] () =>
			{
				if (_awaitingSideDecision)
				{
					ResolveSideDecision(stay: true, "No decision made — sides stay the same. Match is starting!");
				}
			}), (TimerFlags?)null);
		}
		return (HookResult)0;
	}

	private string DescribeSideDecider()
	{
		if (_captainA.HasValue && _captainB.HasValue)
		{
			ulong steamId = ((_knifeRoundWinner == (CsTeam?)3) ? _captainA.Value : _captainB.Value);
			return ResolvePlayerName(steamId) + " decides";
		}
		return "Anyone on the winning team can decide";
	}

	private bool IsEligibleSideDecider(ulong steamId)
	{
		if (!_knifeRoundWinner.HasValue)
		{
			return false;
		}
		if (_captainA.HasValue && _captainB.HasValue)
		{
			ulong num = ((_knifeRoundWinner == (CsTeam?)3) ? _captainA.Value : _captainB.Value);
			return steamId == num;
		}
		List<ulong> val = ((_knifeRoundWinner == (CsTeam?)3) ? _teamA : _teamB);
		return val.Contains(steamId);
	}

	[ConsoleCommand("css_stay", "Stay on your current side after winning the knife round")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnStayCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!_awaitingSideDecision)
			{
				Reply(player, "No side decision pending.");
			}
			else if (!IsEligibleSideDecider(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "You can't make this call.");
			}
			else
			{
				ResolveSideDecision(stay: true, ((CBasePlayerController)player).PlayerName + " chose to stay! Match is starting!");
			}
		}
	}

	[ConsoleCommand("css_switch", "Switch sides after winning the knife round")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnSwitchCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!_awaitingSideDecision)
			{
				Reply(player, "No side decision pending.");
			}
			else if (!IsEligibleSideDecider(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "You can't make this call.");
			}
			else
			{
				ResolveSideDecision(stay: false, ((CBasePlayerController)player).PlayerName + " chose to switch sides! Match is starting!");
			}
		}
	}

	[ConsoleCommand("css_sidemenu", "Opens a menu to choose stay or switch after the knife round")]
	[CommandHelper(/*Could not decode attribute arguments.*/)]
	public void OnSideMenuCommand(CCSPlayerController? player, CommandInfo command)
	{
		if (player != null)
		{
			if (!_awaitingSideDecision)
			{
				Reply(player, "No side decision pending.");
			}
			else if (!IsEligibleSideDecider(((CBasePlayerController)player).SteamID))
			{
				Reply(player, "You can't make this call.");
			}
			else
			{
				OpenSideMenu(player);
			}
		}
	}

	private void OpenSideMenu(CCSPlayerController player)
	{
		ChatMenu val = new ChatMenu("Knife Round Won - Choose Side");
		((BaseMenu)val).AddMenuOption("Stay", (Action<CCSPlayerController, ChatMenuOption>)([CompilerGenerated] (CCSPlayerController p, ChatMenuOption option) =>
		{
			ResolveSideDecision(stay: true, ((CBasePlayerController)p).PlayerName + " chose to stay! Match is starting!");
		}), false);
		((BaseMenu)val).AddMenuOption("Switch", (Action<CCSPlayerController, ChatMenuOption>)([CompilerGenerated] (CCSPlayerController p, ChatMenuOption option) =>
		{
			ResolveSideDecision(stay: false, ((CBasePlayerController)p).PlayerName + " chose to switch sides! Match is starting!");
		}), false);
		((BaseMenu)val).Open(player);
	}

	private void AutoOpenSideMenuForDecider()
	{
		if (_captainA.HasValue && _captainB.HasValue)
		{
			ulong steamId = ((_knifeRoundWinner == (CsTeam?)3) ? _captainA.Value : _captainB.Value);
			CCSPlayerController? val = FindPlayerBySteamId(steamId);
			if (val != null)
			{
				OpenSideMenu(val);
			}
		}
	}

	private void ResolveSideDecision(bool stay, string announcement)
	{
		if (_awaitingSideDecision)
		{
			_awaitingSideDecision = false;
			_knifeRoundWinner = null;
			Server.ExecuteCommand("mp_freezetime 15");
			Server.ExecuteCommand("mp_buytime 20");
			CloseMenusForAllPlayers();
			Server.ExecuteCommand("mp_ct_default_secondary weapon_hkp2000");
			Server.ExecuteCommand("mp_t_default_secondary weapon_glock");
			if (!stay)
			{
				List<ulong> teamA = _teamA;
				List<ulong> teamB = _teamB;
				_teamA = teamB;
				_teamB = teamA;
				Server.ExecuteCommand("mp_swapteams");
			}
			else
			{
				Server.ExecuteCommand("mp_restartgame 1");
			}
			Server.PrintToChatAll(announcement);
		}
	}

	private void OnMapStartHandler(string mapName)
	{
		_readyCooldownActive = false;
		ForceWarmup();
		Server.PrintToChatAll("Ready-up is now open! Type !ready to join the next match.");
	}

	private void ForceWarmup()
	{
		Server.ExecuteCommand("mp_friendlyfire 0");
		Server.ExecuteCommand("mp_warmup_start");
		Server.ExecuteCommand("mp_warmup_pausetimer 1");
	}

	private void ResetMatchState()
	{
		_readyPlayers.Clear();
		_matchStarted = false;
		_captainA = null;
		_captainB = null;
		_draftInProgress = false;
		_draftComplete = false;
		_teamA = new List<ulong>();
		_teamB = new List<ulong>();
		_unpickedPool = new List<ulong>();
		_isCaptainATurn = true;
		_knifeRoundActive = false;
		_awaitingSideDecision = false;
		_knifeRoundWinner = null;
		_draftNameCache.Clear();
	}

	private void ResetForNewMatch()
	{
		_readyCooldownActive = true;
		ResetMatchState();
		ForceWarmup();
		StartMapVote();
	}

	private void CheckReadyThreshold()
	{
		if (!_matchStarted && ReadyCount >= ReadyThreshold)
		{
			_matchStarted = true;
			SelectRandomCaptains();
		}
	}

	private void StartMatchFromDraft()
	{
		Server.PrintToChatAll("Teams are set!");
		StartKnifeRound();
	}
}
