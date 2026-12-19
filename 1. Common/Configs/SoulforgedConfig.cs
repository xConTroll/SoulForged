using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace Soulforged.Common.Configs
{
	public class SoulforgedConfig : ModConfig
	{
		public override ConfigScope Mode => ConfigScope.ServerSide;

		[Range(0.5f, 5f)]
		[Increment(0.25f)]
		[DefaultValue(1f)]
		public float XpMultiplier;

		[DefaultValue(true)]
		public bool ShowLevelUpEffects;

		[DefaultValue(false)]
		public bool ShowXpPopup;

		[DefaultValue(false)]
		public bool VanillaOnly;
	}
}
