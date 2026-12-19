using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Soulforged.Common.Configs;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Soulforged.Common.Globals
{
	public enum SoulforgedTrait
	{
		None = 0,
		Vampiric = 1,
		Blazing = 2,
		Frostbite = 3,
		Venomous = 4,
		Executioner = 5,
		Keen = 6,
		Haste = 7
	}

	public class SoulforgedItem : GlobalItem
	{
		public const int MaxLevel = 10;

		public int Level;
		public int Xp;
		public int Kills;
		public int BossKills;
		public SoulforgedTrait Trait1;
		public SoulforgedTrait Trait2;

		public override bool InstancePerEntity => true;

		public override GlobalItem Clone(Item from, Item to)
		{
			var clone = (SoulforgedItem)base.Clone(from, to);
			clone.Level = Level;
			clone.Xp = Xp;
			clone.Kills = Kills;
			clone.BossKills = BossKills;
			clone.Trait1 = Trait1;
			clone.Trait2 = Trait2;
			return clone;
		}

		public bool HasTrait(SoulforgedTrait trait)
		{
			return Trait1 == trait || Trait2 == trait;
		}

		public static bool CanLevel(Item item)
		{
			if (item == null || item.IsAir)
				return false;

			if (item.damage <= 0 || item.accessory || item.ammo != AmmoID.None || item.maxStack > 1)
				return false;

			if (item.type <= ItemID.None)
				return false;

			var cfg = ModContent.GetInstance<SoulforgedConfig>();
			if (cfg != null && cfg.VanillaOnly && item.type >= ItemID.Count)
				return false;

			return true;
		}

		public static int XpForNextLevel(int currentLevel)
		{
			return 50 + currentLevel * currentLevel * 35;
		}

		public void AddXp(Item item, Player player, int amount, bool isBoss)
		{
			if (!CanLevel(item))
				return;

			Kills++;
			if (isBoss)
				BossKills++;

			if (amount <= 0 || Level >= MaxLevel)
				return;

			var cfg = ModContent.GetInstance<SoulforgedConfig>();
			bool showFx = cfg == null || cfg.ShowLevelUpEffects;

			if (cfg != null && cfg.ShowXpPopup && player != null && player.active)
				CombatText.NewText(player.getRect(), new Color(170, 215, 255), $"+{amount} XP");

			Xp += amount;
			int oldLevel = Level;
			int gained = 0;

			while (Level < MaxLevel)
			{
				int needed = XpForNextLevel(Level);
				if (Xp < needed)
					break;

				Xp -= needed;
				Level++;
				gained++;
			}

			if (Level >= MaxLevel)
				Xp = 0;

			bool unlockedTrait = false;
			if (oldLevel < 5 && Level >= 5 && Trait1 == SoulforgedTrait.None)
			{
				Trait1 = RollTrait(SoulforgedTrait.None);
				unlockedTrait = true;
			}
			if (oldLevel < MaxLevel && Level >= MaxLevel && Trait2 == SoulforgedTrait.None)
			{
				Trait2 = RollTrait(Trait1);
				unlockedTrait = true;
			}

			if (gained > 0 && player != null && player.active && showFx)
				PlayLevelUpEffect(player, Level, unlockedTrait);
		}

		private static SoulforgedTrait RollTrait(SoulforgedTrait exclude)
		{
			for (int i = 0; i < 12; i++)
			{
				var pick = (SoulforgedTrait)Main.rand.Next(1, 8);
				if (pick != exclude)
					return pick;
			}
			return exclude == SoulforgedTrait.Keen ? SoulforgedTrait.Haste : SoulforgedTrait.Keen;
		}

		private static void PlayLevelUpEffect(Player player, int newLevel, bool unlockedTrait)
		{
			SoundEngine.PlaySound(unlockedTrait ? SoundID.Item29 : SoundID.Item4, player.Center);

			Color textColor = GetTierColor(newLevel);
			string label = newLevel >= MaxLevel ? "MAX RANK!" : $"Rank {newLevel}!";
			if (unlockedTrait && newLevel == 5)
				label = "Rank 5! Trait unlocked";

			CombatText.NewText(player.getRect(), textColor, label, dramatic: newLevel >= MaxLevel || unlockedTrait);

			int dustType = newLevel >= MaxLevel ? DustID.GoldCoin : (unlockedTrait ? DustID.BlueTorch : DustID.Torch);
			for (int i = 0; i < 18; i++)
			{
				Vector2 vel = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 18f) * 2.8f;
				Dust d = Dust.NewDustPerfect(player.Center, dustType, vel, 100, default, 1.3f);
				d.noGravity = true;
			}
		}

		public override void HoldItem(Item item, Player player)
		{
			if (Level < 5 || player == null || !player.active || !CanLevel(item))
				return;

			var cfg = ModContent.GetInstance<SoulforgedConfig>();
			if (cfg != null && !cfg.ShowLevelUpEffects)
				return;

			bool maxed = Level >= MaxLevel;
			if (!Main.rand.NextBool(maxed ? 8 : 16))
				return;

			Vector2 offset = new Vector2(Main.rand.NextFloat(-16f, 16f), Main.rand.NextFloat(-18f, 14f));
			int dustType = maxed ? DustID.GoldCoin : DustID.BlueTorch;
			Dust d = Dust.NewDustPerfect(player.Center + offset, dustType, new Vector2(0f, -0.7f), 110, default, maxed ? 1.0f : 0.85f);
			d.noGravity = true;
		}

		public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
		{
			if (Level > 0 && CanLevel(item))
				damage += Level * 0.02f;
		}

		public override void ModifyWeaponCrit(Item item, Player player, ref float crit)
		{
			if (!CanLevel(item))
				return;

			if (Level >= 2)
				crit += Level / 2;

			if (HasTrait(SoulforgedTrait.Keen))
				crit += 6f;
		}

		public override float UseSpeedMultiplier(Item item, Player player)
		{
			if (!CanLevel(item))
				return 1f;

			float mult = 1f;
			if (Level >= MaxLevel)
				mult += 0.10f;
			else if (Level >= 5)
				mult += 0.05f;

			if (HasTrait(SoulforgedTrait.Haste))
				mult += 0.08f;

			return mult;
		}

		public override void ModifyWeaponKnockback(Item item, Player player, ref StatModifier knockback)
		{
			if (Level > 0 && CanLevel(item) && item.CountsAsClass(DamageClass.Melee))
				knockback += Level * 0.04f;
		}

		public override void ModifyItemScale(Item item, Player player, ref float scale)
		{
			if (!CanLevel(item) || !item.CountsAsClass(DamageClass.Melee))
				return;

			if (Level >= MaxLevel)
				scale *= 1.12f;
			else if (Level >= 5)
				scale *= 1.06f;
		}

		public override bool CanConsumeAmmo(Item weapon, Item ammo, Player player)
		{
			if (CanLevel(weapon) && weapon.CountsAsClass(DamageClass.Ranged))
			{
				if (Level >= MaxLevel && Main.rand.NextFloat() < 0.20f)
					return false;
				if (Level >= 5 && Main.rand.NextFloat() < 0.10f)
					return false;
			}
			return true;
		}

		public override void ModifyManaCost(Item item, Player player, ref float reduce, ref float mult)
		{
			if (Level > 0 && CanLevel(item) && item.CountsAsClass(DamageClass.Magic))
				reduce -= Level * 0.01f;
		}

		public override void SaveData(Item item, TagCompound tag)
		{
			if (Level <= 0 && Xp <= 0 && Kills <= 0)
				return;

			tag["sfLevel"] = Level;
			tag["sfXp"] = Xp;
			tag["sfKills"] = Kills;
			tag["sfBosses"] = BossKills;
			if (Trait1 != SoulforgedTrait.None)
				tag["sfT1"] = (int)Trait1;
			if (Trait2 != SoulforgedTrait.None)
				tag["sfT2"] = (int)Trait2;
		}

		public override void LoadData(Item item, TagCompound tag)
		{
			Level = tag.ContainsKey("sfLevel") ? Math.Clamp(tag.GetInt("sfLevel"), 0, MaxLevel) : 0;
			Xp = tag.ContainsKey("sfXp") ? Math.Max(0, tag.GetInt("sfXp")) : 0;
			Kills = tag.ContainsKey("sfKills") ? Math.Max(0, tag.GetInt("sfKills")) : 0;
			BossKills = tag.ContainsKey("sfBosses") ? Math.Max(0, tag.GetInt("sfBosses")) : 0;
			Trait1 = tag.ContainsKey("sfT1") ? (SoulforgedTrait)Math.Clamp(tag.GetInt("sfT1"), 0, 7) : SoulforgedTrait.None;
			Trait2 = tag.ContainsKey("sfT2") ? (SoulforgedTrait)Math.Clamp(tag.GetInt("sfT2"), 0, 7) : SoulforgedTrait.None;

			if (Level >= MaxLevel)
				Xp = 0;
		}

		public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
		{
			if (!CanLevel(item))
				return;

			Color tierColor = GetTierColor(Level);
			string title = Level >= MaxLevel ? $"Soulforged  Rank {Level}/{MaxLevel} [MAX]" : $"Soulforged  Rank {Level}/{MaxLevel}";

			tooltips.Add(new TooltipLine(Mod, "SoulforgedRank", title)
			{
				OverrideColor = tierColor
			});

			if (Level < MaxLevel)
			{
				int needed = XpForNextLevel(Level);
				int pct = needed > 0 ? Math.Clamp((int)((long)Xp * 100 / needed), 0, 100) : 0;
				string bar = BuildBar(pct, 10);
				tooltips.Add(new TooltipLine(Mod, "SoulforgedXp", $"{bar} {pct}% ({Xp}/{needed} XP)")
				{
					OverrideColor = new Color(185, 195, 210)
				});
			}

			if (Level > 0)
			{
				int dmg = Level * 2;
				int crit = Level / 2 + (HasTrait(SoulforgedTrait.Keen) ? 6 : 0);
				int spd = (Level >= MaxLevel ? 10 : (Level >= 5 ? 5 : 0)) + (HasTrait(SoulforgedTrait.Haste) ? 8 : 0);

				var parts = new List<string> { $"+{dmg}% dmg" };
				if (crit > 0)
					parts.Add($"+{crit}% crit");
				if (spd > 0)
					parts.Add($"+{spd}% spd");

				string classBonus = GetClassBonusText(item, Level);
				if (classBonus != null)
					parts.Add(classBonus);

				tooltips.Add(new TooltipLine(Mod, "SoulforgedBonus", string.Join("  •  ", parts))
				{
					OverrideColor = new Color(160, 230, 175)
				});
			}

			if (Trait1 != SoulforgedTrait.None || Trait2 != SoulforgedTrait.None)
			{
				var names = new List<string>();
				if (Trait1 != SoulforgedTrait.None)
					names.Add(Trait1.ToString());
				if (Trait2 != SoulforgedTrait.None)
					names.Add(Trait2.ToString());

				tooltips.Add(new TooltipLine(Mod, "SoulforgedTraits", "Traits: " + string.Join(", ", names))
				{
					OverrideColor = new Color(125, 215, 255)
				});
			}

			if (Kills > 0)
			{
				string stats = BossKills > 0 ? $"Kills: {Kills}  •  Bosses: {BossKills}" : $"Kills: {Kills}";
				tooltips.Add(new TooltipLine(Mod, "SoulforgedStats", stats)
				{
					OverrideColor = new Color(160, 168, 182)
				});
			}
		}

		private static string GetClassBonusText(Item item, int level)
		{
			if (item.CountsAsClass(DamageClass.Ranged) && level >= 5)
				return level >= MaxLevel ? "20% save ammo" : "10% save ammo";
			if (item.CountsAsClass(DamageClass.Magic))
				return $"-{level}% mana";
			if (item.CountsAsClass(DamageClass.Summon))
				return $"+{level} pen";
			if (item.CountsAsClass(DamageClass.Melee))
				return $"+{level * 4}% kb";
			return null;
		}

		private static string BuildBar(int percent, int width)
		{
			int filled = Math.Clamp(percent * width / 100, 0, width);
			return "[" + new string('#', filled) + new string('-', width - filled) + "]";
		}

		private static Color GetTierColor(int level)
		{
			if (level >= MaxLevel) return new Color(255, 215, 80);
			if (level >= 8) return new Color(205, 130, 255);
			if (level >= 5) return new Color(100, 190, 255);
			if (level >= 2) return new Color(120, 230, 130);
			return new Color(220, 220, 220);
		}
	}
}
