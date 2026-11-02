using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChaosDice.UI
{
    // Authored geometry/tints belong to the scene. Only state-dependent sprites,
    // visibility and charge text are written here; no lifecycle authoring passes.
    public sealed class ProfileUltimateWidget : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Sprite allInIcon;
        [SerializeField] private Sprite otherUltimateIcon;
        [SerializeField] private Image[] cells;
        [SerializeField] private Sprite chargingCell;
        [SerializeField] private Sprite readyCell;
        [SerializeField] private GameObject ready;
        [SerializeField] private TMP_Text progress;

        public void Render(CommanderProfile commander, int charge, int maximum)
        {
            if (commander == null || maximum <= 0)
            {
                Debug.LogError("Profile ultimate requires a commander and a valid charge maximum.", this);
                return;
            }

            var full = charge >= maximum;
            icon.sprite = commander.UltimateAbilityId == "daebak_ultimate_all_in_jackpot"
                ? allInIcon : otherUltimateIcon;
            for (var i = 0; i < cells.Length; i++)
            {
                cells[i].sprite = full ? readyCell : chargingCell;
                cells[i].gameObject.SetActive(i < charge);
            }
            ready.SetActive(full);
            progress.transform.parent.gameObject.SetActive(!full);
            if (!full) progress.text = charge + "/" + maximum;
        }
    }
}
