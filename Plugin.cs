using System;
using BepInEx;
using HarmonyLib;
using BepInEx.Logging;
using EFT;

namespace DynamicZeroing
{
    [BepInPlugin(
        "com.spt.dynamiczeroing",
        "Dynamic Zeroing",
        "0.1.0"
    )]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource LogSource = null!;
        private ZeroingMode _previousZeroingMode;

        private void Update()
        {
            if (!ModConfig.EnableDynamicZeroing.Value)
                return;

            if (ModConfig.ZeroingModeSetting.Value !=
                ZeroingMode.Manual)
                return;

            if (!ModConfig.ManualZeroingKey.Value.IsDown())
                return;

            if (!TryGetEquippedWeapon(
                out Player player,
                out EFT.InventoryLogic.Weapon weapon))
            {
                return;
            }

            ZeroingManager.ManualCalibrate(player, weapon);
        }

        private static bool TryGetEquippedWeapon(
            out Player player,
            out EFT.InventoryLogic.Weapon weapon)
        {
            player = GamePlayerOwner.MyPlayer;
            weapon = null!;

            if (player == null)
                return false;

            Player.FirearmController controller =
                player.HandsController as Player.FirearmController;

            if (controller == null)
                return false;

            weapon = controller.Item;

            return weapon != null;
        }

        private void OnZeroingModeChanged(
            object sender,
            System.EventArgs args)
        {
            ZeroingMode newMode =
                ModConfig.ZeroingModeSetting.Value;

            ZeroingMode previousMode = _previousZeroingMode;
            _previousZeroingMode = newMode;

            if (!ModConfig.EnableDynamicZeroing.Value)
                return;

            if (TryGetEquippedWeapon(
                out Player player,
                out EFT.InventoryLogic.Weapon weapon))
            {
                ZeroingManager.HandleModeChange(
                    player,
                    weapon,
                    previousMode,
                    newMode
                );
            }

            Logger.LogInfo(
                "[DynamicZeroing] Mode changed to " + newMode
            );
        }

        private void OnZeroingEnabledChanged(
            object sender,
            System.EventArgs args)
        {
            bool enabled = ModConfig.EnableDynamicZeroing.Value;

            if (TryGetEquippedWeapon(
                out Player player,
                out EFT.InventoryLogic.Weapon weapon))
            {
                // When disabled, GetCalibrationAmmo returns
                // the weapon's default ammunition.
                //
                // When enabled, it follows the selected mode.
                ZeroingManager.RefreshCalibration(player, weapon);
            }

            Logger.LogInfo(
                "[DynamicZeroing] Dynamic Zeroing is now " +
                (enabled ? "Enabled" : "Disabled")
            );
        }

        private void Awake()
        {
            LogSource = Logger;
            try
            {
                // Register the user-configured settings
                ModConfig.Initialize(Config);
                // Install Harmony patches
                var harmony = new Harmony(
                    "com.spt.dynamiczeroing.ballistics"
                );

                harmony.PatchAll();

                _previousZeroingMode = ModConfig.ZeroingModeSetting.Value;

                ModConfig.EnableDynamicZeroing.SettingChanged +=
                    OnZeroingEnabledChanged;

                ModConfig.ZeroingModeSetting.SettingChanged +=
                    OnZeroingModeChanged;

                Logger.LogInfo("Dynamic Zeroing loaded successfully.");
            }      
            catch (System.Exception ex)
            {
                Logger.LogError(
                    $"Mod initialization failed: {ex}"
                );
            }
        }
    }
}


