using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Timers;
using Microsoft.Extensions.Logging;
using static CounterStrikeSharp.API.Core.Listeners;
using static CounterStrikeSharp.API.Modules.Commands.CommandInfo;

namespace MyMatchPlugin;

public partial class MyMatchPlugin : BasePlugin
{
	private readonly Random _random = new Random();

	public override string ModuleName => "My Match Plugin";

	public override string ModuleVersion => "0.0.1";

	public override string ModuleAuthor => "Mantas";

	public override string ModuleDescription => "Custom 5v5 match features";

	public override void Load(bool hotReload)
	{
		LoggerExtensions.LogInformation(((BasePlugin)this).Logger, "MyMatchPlugin loaded successfully!", global::System.Array.Empty<object>());
		try
		{
			if (File.Exists(AdminsFilePath))
			{
				string text = File.ReadAllText(AdminsFilePath);
				List<ulong> val = JsonSerializer.Deserialize<List<ulong>>(text, (JsonSerializerOptions)null);
				if (val != null)
				{
					AdminSteamIds.Clear();
					foreach (ulong current in val)
					{
						AdminSteamIds.Add(current);
					}
				}
			}
		}
		catch
		{
			AdminSteamIds.Clear();
		}
		((BasePlugin)this).RegisterListener<OnMapStart>(new OnMapStart(OnMapStartHandler));
		((BasePlugin)this).AddCommandListener("jointeam", new CommandListenerCallback(OnJoinTeamAttempt), (HookMode)0);
		((BasePlugin)this).AddCommandListener("buy", new CommandListenerCallback(OnBuyAttempt), (HookMode)0);
		((BasePlugin)this).AddCommandListener("buymenu", new CommandListenerCallback(OnBuyAttempt), (HookMode)0);
		((BasePlugin)this).AddCommandListener("say", new CommandListenerCallback(OnSayCommand), (HookMode)0);
		((BasePlugin)this).AddCommandListener("say_team", new CommandListenerCallback(OnSayCommand), (HookMode)0);
		((BasePlugin)this).AddTimer(5f, new Action(RefreshReadyStatusDisplay), (TimerFlags?)(TimerFlags)1);
		ForceWarmup();
	}
}
