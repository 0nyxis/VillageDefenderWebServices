using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BuildCost : MonoBehaviour
{
    [SerializeField] public Dictionary<ResourcesType, int> costs;

    /// <summary>
    /// Vrai si les ressources données suffisent à payer ce building.
    /// </summary>
    public bool CanAfford(IReadOnlyDictionary<ResourcesType, int> _resources)
    {
        if (costs == null) return true;

        foreach (KeyValuePair<ResourcesType, int> cost in costs)
        {
            if (cost.Value <= 0) continue;

            int owned = 0;
            if (_resources != null) _resources.TryGetValue(cost.Key, out owned);
            if (owned < cost.Value) return false;
        }
        return true;
    }

    /// <summary>
    /// Retire le coût des ressources. Ne fait rien et renvoie false si on n'a pas assez.
    /// </summary>
    public bool TryPay(Dictionary<ResourcesType, int> _resources)
    {
        if (!CanAfford(_resources)) return false;
        if (costs == null) return true;

        foreach (KeyValuePair<ResourcesType, int> cost in costs)
        {
            if (cost.Value <= 0) continue;
            _resources[cost.Key] -= cost.Value;
        }
        return true;
    }

    /// <summary>
    /// Texte du prix, ex : "12 Wood  5 Stone" (ou "Gratuit" si aucun coût).
    /// </summary>
    public string GetCostText()
    {
        if (costs == null || costs.All(c => c.Value <= 0)) return "Gratuit";

        return string.Join("  ", costs
            .Where(c => c.Value > 0)
            .OrderBy(c => c.Key)
            .Select(c => $"{c.Value} {c.Key}"));
    }
}
