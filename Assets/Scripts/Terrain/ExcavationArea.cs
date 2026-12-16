using AGXUnity;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AGXUnity.Model;

namespace PWRISimulator
{
    /// <summary>
    /// Deformable Terrain Shovelの掘削面を設定するクラス
    /// 掘削面を減らすことで土粒子の発生数を削減し、計算を軽くする狙い
    /// </summary>
    public class ExcavationArea : ScriptComponent
    {
        DeformableTerrain deformableTerrain;
        protected override bool Initialize()
        {
            if (deformableTerrain == null)
                deformableTerrain = GetComponent<DeformableTerrain>();
            
            // AGXUnity 5.3.0 以降、Shovel は地形に登録せずシミュレーション全体に足されるため、
            // DeformableTerrain.Shovels はなくなった。シーンの有効な Shovel を探して同じ設定をする。
            var shovels = FindObjectsOfType<DeformableTerrainShovel>();
            for (int i = 0; i < shovels.Length; i++)
            {
                var shovel = shovels[i].isActiveAndEnabled ? shovels[i].GetInitialized<DeformableTerrainShovel>() : null;
                if (shovel == null || shovel.Native == null)
                    continue;
                // 左右側面と背面を削減
                shovel.Native.getExcavationSettings(agxTerrain.Shovel.ExcavationMode.DEFORM_RIGHT).setEnable(false);
                shovel.Native.getExcavationSettings(agxTerrain.Shovel.ExcavationMode.DEFORM_LEFT).setEnable(false);
                shovel.Native.getExcavationSettings(agxTerrain.Shovel.ExcavationMode.DEFORM_BACK).setEnable(false);
            }

            return base.Initialize();
        }

    }
}
