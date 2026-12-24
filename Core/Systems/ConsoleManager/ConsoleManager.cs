#nullable enable
using System;
using System.Linq;
using AKidsDream.Utilities.Logging;
using AKidsDream.Commands;
using AKidsDream.Managers.SaveSystems;
using Godot;
using Serilog;

namespace AKidsDream.Util.Identifiers.Commands;

public interface IConsoleCommand
{
	void Init(GameContext context, ConsoleRegistrar registrar);
	void Exit(ConsoleRegistrar registrar);
}

[GlobalClass]
[Icon("res://Core/Systems/ConsoleManager/terminal.svg")]
public partial class ConsoleManager : Node
{
	private static readonly ILogger Log = GameLogger.For(typeof(ConsoleManager));
	private GameContext? _context;

	public void Init(GameContext context)
	{
		_context = context;
		RegisterCommands();
		Log.Here().Debug("ConsoleManager initialized with GameContext");
	}

	public override void _ExitTree()
	{
		foreach (var g in Global.ConsoleCommandRegistry.Item
			         .GroupBy(i => i.Key.Namespace).ToArray())
		{
			var registrar = new ConsoleRegistrar(g.Key);
			
			foreach (var pair in g)
			{
				try
				{
					pair.Value.Command.Exit(registrar);
					Log.Here().Debug("Unregistered console command {NamespacedKey}", pair.Value.Id);
				}
				catch (Exception e)
				{
					Log.Here().Err(e, "Failed to unregister console command {NamespacedKey}", pair.Value.Id);
				}
			}
		}
	}
	
	public void RegisterCommands()
	{
		foreach (var g in Global.ConsoleCommandRegistry.Item
			         .GroupBy(i => i.Key.Namespace))
		{
			var registrar = new ConsoleRegistrar(g.Key);
			
			foreach (var pair in g)
			{
				try
				{
					pair.Value.Command.Init(_context!, registrar);
					Log.Here().Debug("Registered console command {NamespacedKey}", pair.Value.Id);
				}
				catch (Exception e)
				{
					Log.Here().Err(e, "Failed to initialize console command {NamespacedKey}", pair.Value.Id);
				}
			}
		}
	}
}
