
using EFT.InventoryLogic;
using HarmonyLib;

namespace DynamicZeroing
{
    [HarmonyPatch(
        typeof(Weapon),
        nameof(Weapon.CreateOpticCalibrationData)
    )]
    public static class ZeroingPatch
    {
        [HarmonyPrefix]
        public static void Prefix(
            Weapon __instance,
            ref AmmoTemplate ammoTemplate,
            out AmmoTemplate __state
        )
        {
            AmmoTemplate? selectedAmmo =
                ZeroingManager.GetCalibrationAmmo(__instance);

            if (selectedAmmo != null)
                ammoTemplate = selectedAmmo;

            __state = ammoTemplate;
        }

        [HarmonyPostfix]
        public static void Postfix(
            Weapon __instance,
            AmmoTemplate __state
        )
        {
            ZeroingManager.RecordCalibration(
                __instance,
                __state
            );
        }
    }
}
