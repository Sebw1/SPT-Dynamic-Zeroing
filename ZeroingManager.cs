
using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;

namespace DynamicZeroing
{
    public static class ZeroingManager
    {
        private static readonly Dictionary<Weapon, AmmoTemplate>
            LastCalibratedAmmo =
                new Dictionary<Weapon, AmmoTemplate>();

        private static readonly Dictionary<Weapon, AmmoTemplate>
            ManualSelectedAmmo =
                new Dictionary<Weapon, AmmoTemplate>();

        public static AmmoTemplate? GetLoadedAmmo(Weapon weapon)
        {
            if (weapon == null)
                return null;

            bool hasAmmo = false;

            if (weapon.HasChambers && weapon.Chambers != null)
            {
                foreach (Slot chamber in weapon.Chambers)
                {
                    if (chamber != null &&
                        chamber.ContainedItem is Ammo)
                    {
                        hasAmmo = true;
                        break;
                    }
                }
            }

            if (!hasAmmo && weapon.GetCurrentMagazineCount() > 0)
                hasAmmo = true;

            if (!hasAmmo)
                return null;

            return weapon.CurrentAmmoTemplate;
        }

        public static AmmoTemplate? GetCalibrationAmmo(Weapon weapon)
        {
            if (weapon == null)
                return null;

            if (!ModConfig.EnableDynamicZeroing.Value)
                return weapon.Template.DefAmmoTemplate;

            if (ModConfig.ZeroingModeSetting.Value ==
                ZeroingMode.Manual)
            {
                if (ManualSelectedAmmo.TryGetValue(
                    weapon, out AmmoTemplate selectedAmmo))
                {
                    return selectedAmmo;
                }

                if (LastCalibratedAmmo.TryGetValue(
                    weapon, out AmmoTemplate previousAmmo))
                {
                    return previousAmmo;
                }

                // Manual mode has not been calibrated yet.
                return weapon.Template.DefAmmoTemplate;
            }

            // Automatic mode
            AmmoTemplate? loadedAmmo = GetLoadedAmmo(weapon);

            if (loadedAmmo != null)
                return loadedAmmo;

            if (LastCalibratedAmmo.TryGetValue(
                weapon, out AmmoTemplate lastAmmo))
            {
                return lastAmmo;
            }

            return weapon.Template.DefAmmoTemplate;
        }

        public static bool NeedsRecalibration(
            Weapon weapon,
            AmmoTemplate ammo)
        {
            return !LastCalibratedAmmo.TryGetValue(
                weapon, out AmmoTemplate previousAmmo)
                || previousAmmo != ammo;
        }

        public static void RecordCalibration(
            Weapon weapon,
            AmmoTemplate ammo)
        {
            if (weapon == null || ammo == null)
                return;

            LastCalibratedAmmo[weapon] = ammo;
        }

        public static bool ManualCalibrate(
            Player player,
            Weapon weapon)
        {
            if (player == null || weapon == null)
                return false;

            AmmoTemplate? loadedAmmo = GetLoadedAmmo(weapon);

            // Do nothing when the weapon is empty.
            if (loadedAmmo == null)
                return false;

            ManualSelectedAmmo[weapon] = loadedAmmo;

            RefreshCalibration(player, weapon);

            Plugin.LogSource.LogInfo(
                "[DynamicZeroing] Manual calibration | " +
                $"Ammo velocity: {loadedAmmo.InitialSpeed:F1} m/s"
            );

            return true;
        }

        public static void RefreshCalibration(
            Player player,
            Weapon weapon)
        {
            if (player == null || weapon == null)
                return;

            weapon.RecalculateOpticCalibrationPoints();

            player.ProceduralWeaponAnimation.method_2();
        }

        public static void HandleModeChange(
            Player player,
            Weapon weapon,
            ZeroingMode previousMode,
            ZeroingMode newMode)
        {
            if (player == null || weapon == null)
                return;

            if (previousMode == newMode)
                return;

            if (newMode == ZeroingMode.Manual)
            {
                // Preserve the most recently calculated ammo.
                if (LastCalibratedAmmo.TryGetValue(
                    weapon, out AmmoTemplate previousAmmo))
                {
                    ManualSelectedAmmo[weapon] = previousAmmo;
                }
                else
                {
                    ManualSelectedAmmo.Remove(weapon);
                }
            }
            else
            {
                // Automatic mode follows the loaded ammunition.
                ManualSelectedAmmo.Remove(weapon);
            }

            RefreshCalibration(player, weapon);
        }

        public static void ClearManualSelections()
        {
            ManualSelectedAmmo.Clear();
        }

        public static void ClearAll()
        {
            ManualSelectedAmmo.Clear();
            LastCalibratedAmmo.Clear();
        }
    }
}
