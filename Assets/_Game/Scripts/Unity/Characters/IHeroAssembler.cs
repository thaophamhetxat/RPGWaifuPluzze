using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Contract for configuring one hero's costume on a hero root.
    /// Implemented by RebelClauseCostumeAssembler. Callers pass CostumeConfig[]
    /// and never build parallel body/weapon/hair arrays themselves.
    /// </summary>
    public interface IHeroAssembler
    {
        int CostumeCount { get; }

        GameObject ApplyWornCostume(Transform heroRoot, GameObject currentHeroModel, RuntimeAnimatorController animatorController, GameObject facialPrefab, CostumeConfig[] costumes);

        bool SwapCostume(Transform heroRoot, GameObject currentHeroModel, int costumeIndex, RuntimeAnimatorController animatorController, GameObject facialPrefab, CostumeConfig[] costumes, out GameObject newHeroModel);
    }
}
