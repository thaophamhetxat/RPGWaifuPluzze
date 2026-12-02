using TMPro;
using UnityEngine;

namespace RPGWaifuPluzze.Unity
{
    /// <summary>
    /// Applies a per-instance dark outline to a TextMeshProUGUI without modifying
    /// the shared TMP font material used by other UI elements.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class MainHallNavLabelOutline : MonoBehaviour
    {
        [SerializeField] private Color32 outlineColor = new Color32(0x14, 0x0E, 0x08, 255);
        [SerializeField, Range(0f, 0.5f)] private float outlineWidth = 0.22f;

        private Material _materialInstance;

        private void OnEnable()
        {
            ApplyOutline();
        }

        private void OnDestroy()
        {
            ReleaseMaterial();
        }

        public void ApplyOutline()
        {
            var tmp = GetComponent<TextMeshProUGUI>();
            if (tmp == null || tmp.font == null || tmp.font.material == null) return;

            ReleaseMaterial();

            _materialInstance = new Material(tmp.font.material)
            {
                name = tmp.font.material.name + " (NavOutline)",
                hideFlags = HideFlags.HideAndDontSave
            };
            _materialInstance.EnableKeyword("OUTLINE_ON");
            _materialInstance.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
            _materialInstance.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);

            tmp.fontSharedMaterial = _materialInstance;
        }

        private void ReleaseMaterial()
        {
            if (_materialInstance != null)
            {
                if (Application.isPlaying) Destroy(_materialInstance);
                else DestroyImmediate(_materialInstance);
                _materialInstance = null;
            }
        }
    }
}
