//
// Copyright (c) 2026 7Bpencil
//
// This source code is licensed under the MIT license found in the
// LICENSE file in the root directory of this source tree.
//

using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using SevenBoldPencil.Common;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;
using HbaoFeature = RenderStackStructure.HbaoStructure.HbaoFeature;
using HbaoQualityPreset = RenderStackStructure.HbaoStructure.QualityPreset;

namespace SevenBoldPencil.HBAO.OFF;

[BepInPlugin("7Bpencil.HBAO.OFF", "7Bpencil.HBAO.OFF", "1.0.0")]
public class Plugin : BasePlugin
{
    public static Plugin Instance;
    public ConfigEntry<bool> IsHbaoEnabled;
    public Option<HbaoFeature> HbaoFeatureOption;

    public override void Load()
    {
        Instance = this;
        IsHbaoEnabled = Config.Bind<bool>("", "HBAO", false);
        IsHbaoEnabled.SettingChanged += (_, _) => SetHBAO();
        new Patch_RenderStackController_Initialize().Enable();
        new Patch_HbaoFeature_Dispose().Enable();
    }

    public void SetHBAO()
    {
        if (HbaoFeatureOption.Some(out var hbaoFeature))
        {
            var current = hbaoFeature.VolumeValue._current;
            current.Enabled = IsHbaoEnabled.Value;
            hbaoFeature.VolumeValue._current = current;
        }
    }
}

public class Patch_RenderStackController_Initialize : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(RenderStackController), nameof(RenderStackController.Initialize));
    }

    [PatchPostfix]
    public static void Postfix(RenderStackController __instance)
    {
        foreach (var feature in __instance._volumeSystem.Stack._features._features)
        {
            if (feature is HbaoFeature hbaoFeature)
            {
                Plugin.Instance.HbaoFeatureOption = new(hbaoFeature);
                hbaoFeature.QualityChangedField += new Action<HbaoQualityPreset>(_ => Plugin.Instance.SetHBAO());
                return;
            }
        }
    }
}

public class Patch_HbaoFeature_Dispose : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(HbaoFeature), nameof(HbaoFeature.Dispose));
    }

    [PatchPrefix]
    public static void Prefix(HbaoFeature __instance)
    {
        if (Plugin.Instance.HbaoFeatureOption.Some(out var oldHbaoFeature))
        {
            if (oldHbaoFeature == __instance)
            {
                Plugin.Instance.HbaoFeatureOption = default;
            }
        }
    }
}
