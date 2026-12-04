using Godot;
using System;
using Addons.TweenComp.Resources.Blueprint;

namespace Addons.TweenComp.Resources.Blueprint;

[GlobalClass]
public partial class HealthBarComponent : Node
{
	[Export] public HealthComponent HealthComponent;
}
