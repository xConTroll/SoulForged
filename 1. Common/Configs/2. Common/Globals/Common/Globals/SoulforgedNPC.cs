using System;
using Soulforged.Common.Configs;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Soulforged.Common.Globals
{
	public class SoulforgedNPC : GlobalNPC
	{
		private int lastPlayer = -1;
		private Item lastWeapon;
		private uint lastHealTick;

		public override bool InstancePerEntity => true;

		public override void ModifyHitByItem(NPC npc, Player player, Item item, ref NPC.HitModifiers modifiers)
		{
			ApplyWeaponHitModifiers(npc, item, ref modifiers);
		}

		public override void ModifyHitByProjectile(NPC npc, Projectile projectile, ref NPC.HitModifiers modifiers)
		{
			if (projectile == null || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
				return;

			Player player = Main.player[projectile.owner];
			if (player != null && player.active)
				ApplyWeaponHitModifiers(npc, player.HeldItem, ref modifiers);
		}

		public override void OnHitByItem(NPC npc, Player player, Item item, NPC.HitInfo hit, int damageDone)
		{
			if (player == null || !player.active || !SoulforgedItem.CanLevel(item))
				return;

			lastPlayer = player.whoAmI;
			lastWeapon = item;
			ApplyWeaponOnHitEffects(npc, player, item);
		}

		public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
		{
			if (projectile == null || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
				return;

			Player player = Main.player[projectile.owner];
			if (player == null || !player.active)
				return;

			Item held = player.HeldItem;
			if (!SoulforgedItem.CanLevel(held))
				return;

			lastPlayer = player.whoAmI;
			lastWeapon = held;
			ApplyWeaponOnHitEffects(npc, player, held);
		}

		private static void ApplyWeaponHitModifiers(NPC npc, Item item, ref NPC.HitModifiers modifiers)
		{
			if (npc == null || !SoulforgedItem.CanLevel(item))
				return;

			if (!item.TryGetGlobalItem(out SoulforgedItem sf))
				return;

			if (item.CountsAsClass(DamageClass.Summon) && sf.Level > 0)
				modifiers.ArmorPenetration += sf.Level;

			if (sf.HasTrait(SoulforgedTrait.Executioner) && npc.lifeMax > 0 && (float)npc.life / npc.lifeMax <= 0.35f)
				modifiers.FinalDamage *= 1.15f;
		}

		private void ApplyWeaponOnHitEffects(NPC npc, Player player, Item item)
		{
			if (npc == null || player == null || !item.TryGetGlobalItem(out SoulforgedItem sf))
				return;

			if (sf.HasTrait(SoulforgedTrait.Blazing) && Main.rand.NextFloat() < 0.25f)
				npc.AddBuff(BuffID.OnFire, 180);

			if (sf.HasTrait(SoulforgedTrait.Frostbite) && Main.rand.NextFloat() < 0.25f)
				npc.AddBuff(BuffID.Frostburn, 180);

			if (sf.HasTrait(SoulforgedTrait.Venomous) && Main.rand.NextFloat() < 0.25f)
				npc.AddBuff(BuffID.Poisoned, 240);

			if (sf.HasTrait(SoulforgedTrait.Vampiric) && !npc.friendly && npc.lifeMax > 5 && npc.type != NPCID.TargetDummy)
			{
				uint now = Main.GameUpdateCount;
				if (now - lastHealTick >= 72)
				{
					lastHealTick = now;
					int heal = 2;
					player.statLife = Math.Min(player.statLifeMax2, player.statLife + heal);
					player.HealEffect(heal);
				}
			}
		}

		public override void OnKill(NPC npc)
		{
			if (npc == null || npc.friendly || npc.lifeMax <= 5 || npc.CountsAsACritter || npc.SpawnedFromStatue)
				return;

			if (npc.type == NPCID.TargetDummy)
				return;

			if (lastPlayer < 0 || lastPlayer >= Main.maxPlayers || lastWeapon == null || lastWeapon.IsAir)
				return;

			Player player = Main.player[lastPlayer];
			if (player == null || !player.active)
				return;

			int baseXp = Math.Max(4, npc.lifeMax / 18);
			if (npc.boss)
				baseXp = Math.Max(120, npc.lifeMax / 12);

			var cfg = ModContent.GetInstance<SoulforgedConfig>();
			float mult = cfg != null ? cfg.XpMultiplier : 1f;
			int finalXp = Math.Max(1, (int)Math.Round(baseXp * mult));

			if (lastWeapon.TryGetGlobalItem(out SoulforgedItem sfItem))
				sfItem.AddXp(lastWeapon, player, finalXp, npc.boss);
		}
	}
}
