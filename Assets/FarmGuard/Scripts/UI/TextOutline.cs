using TMPro;
using UnityEngine;

namespace FarmGuard
{
    /// <summary>Garis tepi dan bayangan teks, seperti font_outline_color / font_shadow_color di Godot.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class TextOutline : MonoBehaviour
    {
        public Color outlineColor = Color.black;
        [Range(0f, 1f)] public float outlineWidth = 0.2f;
        public bool shadow = true;

        void Awake()
        {
            var text = GetComponent<TMP_Text>();
            var mat = text.fontMaterial; // instans material per teks
            text.outlineColor = outlineColor;
            text.outlineWidth = outlineWidth;
            if (shadow)
            {
                mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, outlineColor);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.5f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
            }
        }
    }
}
