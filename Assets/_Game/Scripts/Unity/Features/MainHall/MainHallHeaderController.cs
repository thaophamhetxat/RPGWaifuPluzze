using System.Globalization;
using TMPro;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Wires the MainHall header (D05) to the save: player level + power on the
    /// info banner, and the 3 currency pills (gold / gems / stamina).
    /// Numbers come ONLY from GameRoot.SaveData.player. Formatting follows the
    /// hall scene's own convention: power uses the Vietnamese dot thousands
    /// separator, and gold/gems are plain integers without a K suffix.
    /// Player name, avatar letter and mail badge are NOT wired here (no data
    /// for them in the save yet).
    /// </summary>
    public class MainHallHeaderController : MonoBehaviour
    {
        [Header("Header Texts (D05)")]
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text powerText;
        [SerializeField] private TMP_Text goldValueText;
        [SerializeField] private TMP_Text gemValueText;
        [SerializeField] private TMP_Text staminaValueText;

        private static readonly CultureInfo VietnameseCulture = new CultureInfo("vi-VN");

        private void Start()
        {
            RefreshHallFromSave();
        }

        public void RefreshHallFromSave()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.SaveData == null || GameRoot.Instance.SaveData.player == null)
            {
                Debug.LogError("[MainHallHeaderController] GameRoot/SaveData/player is missing; hall header keeps scene placeholders.", this);
                return;
            }

            var player = GameRoot.Instance.SaveData.player;

            if (levelText != null) levelText.text = FormatLevel(player.level);
            else Debug.LogWarning("[MainHallHeaderController] levelText is not assigned.", this);

            if (powerText != null) powerText.text = FormatPower(player.power);
            else Debug.LogWarning("[MainHallHeaderController] powerText is not assigned.", this);

            if (goldValueText != null) goldValueText.text = player.gold.ToString();
            else Debug.LogWarning("[MainHallHeaderController] goldValueText is not assigned.", this);

            if (gemValueText != null) gemValueText.text = player.gems.ToString();
            else Debug.LogWarning("[MainHallHeaderController] gemValueText is not assigned.", this);

            if (staminaValueText != null) staminaValueText.text = FormatStamina(player.stamina, player.staminaMax);
            else Debug.LogWarning("[MainHallHeaderController] staminaValueText is not assigned.", this);
        }

        public static string FormatLevel(int level)
        {
            return $"Lv {level}";
        }

        public static string FormatPower(int power)
        {
            return $"Lực chiến: {power.ToString("N0", VietnameseCulture)}";
        }

        public static string FormatStamina(int stamina, int staminaMax)
        {
            return $"{stamina}/{staminaMax}";
        }
    }
}
