using System;
using System.Linq;
using System.Runtime.CompilerServices;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Timers;
using CounterStrikeSharp.API.Modules.Utils;

namespace MyMatchPlugin;

public partial class MyMatchPlugin
{
	private const int WarmupMoneyAmount = 16000;

	[GameEventHandler(/*Could not decode attribute arguments.*/)]
	public HookResult OnPlayerDisconnect(EventPlayerDisconnect @event, GameEventInfo info)
	{
		CCSPlayerController userid = @event.Userid;
		if (userid != null)
		{
			RemoveReady(((CBasePlayerController)userid).SteamID);
		}
		return (HookResult)0;
	}

	[GameEventHandler(/*Could not decode attribute arguments.*/)]
	public HookResult OnRoundStart(EventRoundStart @event, GameEventInfo info)
	{
		Server.ExecuteCommand("mp_friendlyfire 0");
		if (!_matchStarted)
		{
			TopUpWarmupMoney();
		}
		return (HookResult)0;
	}

	[GameEventHandler(/*Could not decode attribute arguments.*/)]
	public HookResult OnPlayerSpawn(EventPlayerSpawn @event, GameEventInfo info)
	{
		CCSPlayerController player = @event.Userid;
		if (player == null)
		{
			return (HookResult)0;
		}
		if (!_matchStarted)
		{
			CCSPlayerController_InGameMoneyServices inGameMoneyServices = player.InGameMoneyServices;
			if (inGameMoneyServices != null)
			{
				inGameMoneyServices.Account = WarmupMoneyAmount;
			}
		}
		return (HookResult)0;
	}

	private static void TopUpWarmupMoney()
	{
		foreach (CCSPlayerController current in Enumerable.Where<CCSPlayerController>((global::System.Collections.Generic.IEnumerable<CCSPlayerController>)Utilities.GetPlayers(), (Func<CCSPlayerController, bool>)((CCSPlayerController p) => ((CEntityInstance)p).IsValid && !p.IsBot && !((CBasePlayerController)p).IsHLTV)))
		{
			CCSPlayerController_InGameMoneyServices inGameMoneyServices = current.InGameMoneyServices;
			if (inGameMoneyServices != null)
			{
				inGameMoneyServices.Account = WarmupMoneyAmount;
			}
		}
	}

	[GameEventHandler(/*Could not decode attribute arguments.*/)]
	public HookResult OnWinPanelMatch(EventCsWinPanelMatch @event, GameEventInfo info)
	{
		if (_matchStarted && !_resetScheduled)
		{
			_resetScheduled = true;
			((BasePlugin)this).AddTimer(7f, (Action)([CompilerGenerated] () =>
			{
				_resetScheduled = false;
				ResetForNewMatch();
			}), (TimerFlags?)null);
		}
		return (HookResult)0;
	}
}
