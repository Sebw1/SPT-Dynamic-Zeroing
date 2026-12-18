using EFT.InventoryLogic;
using EFT;
using System.Reflection;
using HarmonyLib;

namespace DynamicZeroing
{
    [HarmonyPatch(
        typeof(Player.FirearmController),
        nameof(Player.FirearmController.Shot)
    )]
    public static class ZeroingRefreshPatch
    {
        //Access the player feild Inherited from ItemHandsController
        private static readonly FieldInfo PlayerField = 
            AccessTools.Field(
                typeof(Player.ItemHandsController),
                "_player"
            );

        [HarmonyPostfix]
        public static void Postfix(
            Weapon weapon,
            Ammo ammo,
            Player.FirearmController __instance
        )
        {
            if(!ModConfig.EnableDynamicZeroing.Value)
                return;

            // Per Shot Recalibration is only available in Automatic mode
            if (ModConfig.ZeroingModeSetting.Value != ZeroingMode.Automatic)
                return;

            if(weapon == null || ammo == null)
                return;

            if(PlayerField == null)
                return;

            Player? player = PlayerField.GetValue(__instance) as Player;

            if(player == null || player.IsAI)
                return;

            // Does not recalibrate if the weapon has no ammo in the chamber or magazine
            AmmoTemplate? nextAmmo = ZeroingManager.GetLoadedAmmo(weapon);

            if (nextAmmo == null)
                return;

            if (!ZeroingManager.NeedsRecalibration(weapon, nextAmmo))
                return;

            // Recalculates the trajectory points
            weapon.RecalculateOpticCalibrationPoints();

            // Request an update to the applied optic alignment
            player.ProceduralWeaponAnimation.method_2();

            //Diagnostic Logging
            Plugin.LogSource.LogInfo(
                $"[DynamicZeroing] Recalibrated | " +
                $"Ammo velocity: {nextAmmo.InitialSpeed:F1} m/s | "
            );
        }
    }
}