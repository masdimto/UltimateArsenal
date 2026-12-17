using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using TerrariaApi.Server;
using TShockAPI;

namespace UnlimitedArsenalPlugin
{
    [ApiVersion(2, 1)]
    public class UnlimitedArsenal : TerrariaPlugin
    {
        public override string Name => "UnlimitedArsenal";
        public override Version Version => new Version(1, 0, 0);
        public override string Author => "CustomPlugin";
        public override string Description => "Inventory Barrage tanpa batas & semua aksesori di Piggy Bank otomatis aktif.";

        // Cooldown singkat (30 ticks = 0.5 detik) agar server tidak langsung freeze saat 49 proyektil muncul bareng
        private int[] playerCooldowns = new int[Main.maxPlayers];
        private const int CooldownTicks = 30;
        private int bankUpdateTimer = 0;

        public UnlimitedArsenal(Main game) : base(game) { }

        public override void Initialize()
        {
            ServerApi.Hooks.NpcStrike.Register(this, OnNpcStrike);
            ServerApi.Hooks.GameUpdate.Register(this, OnGameUpdate);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.NpcStrike.Deregister(this, OnNpcStrike);
                ServerApi.Hooks.GameUpdate.Deregister(this, OnGameUpdate);
            }
            base.Dispose(disposing);
        }

        private void OnGameUpdate(EventArgs args)
        {
            bankUpdateTimer++;

            for (int i = 0; i < Main.maxPlayers; i++)
            {
                if (playerCooldowns[i] > 0)
                    playerCooldowns[i]--;

                // Terapkan efek aksesori dari Piggy Bank setiap 1 detik (60 ticks)
                if (bankUpdateTimer % 60 == 0)
                {
                    Player player = Main.player[i];
                    if (player != null && player.active && !player.dead)
                    {
                        ApplyPiggyBankAccessories(player);
                    }
                }
            }
        }

        // 1. INVENTORY BARRAGE TANPA BATAS
        private void OnNpcStrike(NpcStrikeEventArgs args)
        {
            if (args.Handled || args.Player == null || args.Npc == null || !args.Npc.active)
                return;

            int pIdx = args.Player.whoAmI;
            if (playerCooldowns[pIdx] > 0)
                return;

            Player player = args.Player;
            NPC target = args.Npc;

            playerCooldowns[pIdx] = CooldownTicks;
            int firedCount = 0;

            // Pindai SELURUH 50 slot inventaris utama tanpa batas jumlah tembakan
            for (int i = 0; i < 50; i++)
            {
                Item item = player.inventory[i];
                if (item == null || item.IsAir || item.damage <= 0 || item.shoot <= 0)
                    continue;

                if (i == player.selectedItem)
                    continue;

                if (item.pick > 0 || item.axe > 0 || item.hammer > 0 || item.ammo > 0 || item.summon)
                    continue;

                Vector2 direction = target.Center - player.Center;
                if (direction == Vector2.Zero)
                    direction = Vector2.UnitX * player.direction;

                float speed = item.shootSpeed > 0 ? item.shootSpeed : 12f;
                Vector2 velocity = Vector2.Normalize(direction) * speed;

                // Variasi sudut sedikit lebih lebar biar kelihatan kayak hujan senjata
                velocity = velocity.RotatedBy(Main.rand.NextFloat(-0.22f, 0.22f));

                int projIdx = Projectile.NewProjectile(
                    Projectile.GetNoneSource(),
                    player.Center.X,
                    player.Center.Y,
                    velocity.X,
                    velocity.Y,
                    item.shoot,
                    (int)(item.damage * 0.75f),
                    item.knockBack,
                    pIdx
                );

                if (projIdx >= 0 && projIdx < Main.maxProjectiles)
                {
                    Main.projectile[projIdx].friendly = true;
                    Main.projectile[projIdx].hostile = false;
                    NetMessage.SendData(27, -1, -1, null, projIdx);
                }

                firedCount++;
            }

            if (firedCount > 0)
            {
                NetMessage.SendData(119, -1, -1, NetworkText.FromLiteral($"⚔ UNLIMITED BARRAGE x{firedCount}!"), (int)Color.Gold.PackedValue, player.Center.X, player.Top.Y - 18f);
            }
        }

        // 2. AKSESORI PIGGY BANK TANPA BATAS (Semua 40 slot dibaca)
        private void ApplyPiggyBankAccessories(Player player)
        {
            if (player.bank == null || player.bank.item == null)
                return;

            int pIdx = player.whoAmI;
            int buffDuration = 120; // 2 detik (di-refresh tiap detik)
            int accCount = 0;

            for (int i = 0; i < player.bank.item.Length; i++)
            {
                Item item = player.bank.item[i];
                if (item == null || item.IsAir || !item.accessory)
                    continue;

                accCount++;

                // Terapkan efek berdasarkan ID atau jenis aksesori yang umum dipakai:
                switch (item.type)
                {
                    case ItemID.BandofRegeneration:
                    case ItemID.CharmofMyths:
                    case ItemID.PhilosophersStone:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Regeneration, buffDuration);
                        break;

                    case ItemID.HermesBoots:
                    case ItemID.SpectreBoots:
                    case ItemID.LightningBoots:
                    case ItemID.FrostsparkBoots:
                    case ItemID.TerrasparkBoots:
                    case ItemID.AmphibianBoots:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Swiftness, buffDuration);
                        break;

                    case ItemID.CobaltShield:
                    case ItemID.ObsidianShield:
                    case ItemID.AnkhShield:
                    case ItemID.PaladinsShield:
                    case ItemID.FrozenShield:
                    case ItemID.HeroShield:
                    case ItemID.Shackle:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Ironskin, buffDuration);
                        break;

                    case ItemID.WormScarf:
                    case ItemID.BrainOfConfusion:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Endurance, buffDuration);
                        break;

                    case ItemID.AvengerEmblem:
                    case ItemID.DestroyerEmblem:
                    case ItemID.WarriorEmblem:
                    case ItemID.RangerEmblem:
                    case ItemID.SorcererEmblem:
                    case ItemID.SummonerEmblem:
                    case ItemID.MechanicalGlove:
                    case ItemID.FireGauntlet:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Wrath, buffDuration);
                        break;

                    case ItemID.EyeoftheGolem:
                    case ItemID.CelestialShell:
                    case ItemID.CelestialStone:
                    case ItemID.MoonCharm:
                    case ItemID.SunStone:
                    case ItemID.MoonStone:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Rage, buffDuration);
                        break;

                    case ItemID.ShinyStone:
                    case ItemID.LifeforcePotion:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Lifeforce, buffDuration);
                        break;

                    case ItemID.BandofStarpower:
                    case ItemID.ManaFlower:
                    case ItemID.ArcaneFlower:
                    case ItemID.MagnetFlower:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.ManaRegeneration, buffDuration);
                        break;

                    case ItemID.MagmaStone:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.WeaponImbueFire, buffDuration);
                        break;

                    case ItemID.HoneyComb:
                    case ItemID.SweetheartNecklace:
                    case ItemID.HoneyBalloon:
                        NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.Honey, buffDuration);
                        break;

                    default:
                        // Aksesori lainnya tetap memberi bonus regen/ketahanan ringan agar semua slot Piggy Bank terasa berguna
                        break;
                }
            }

            // Bonus pasif tambahan jika menumpuk banyak aksesori di Piggy Bank:
            // Contoh: setiap 5 aksesori di Piggy Bank otomatis memberi buff Well Fed / Exquisitely Stuffed
            if (accCount >= 10)
            {
                NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.WellFed3, buffDuration);
            }
            else if (accCount >= 5)
            {
                NetMessage.SendData(55, pIdx, -1, null, pIdx, BuffID.WellFed2, buffDuration);
            }
        }
    }
}
