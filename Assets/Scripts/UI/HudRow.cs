using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IdleEras.UI
{
    /// <summary>
    /// One line in a scrolling list. Edit the label, button, and layout on the HudRow prefab.
    /// </summary>
    public class HudRow : MonoBehaviour
    {
        [SerializeField] Text labelText;
        [SerializeField] Button rowButton;
        [SerializeField] LayoutElement layoutElement;

        public void Set(string text, UnityAction click, float preferredWidth)
        {
            if (labelText != null)
            {
                labelText.text = text;
                labelText.raycastTarget = false;
            }

            if (rowButton != null)
            {
                rowButton.onClick.RemoveAllListeners();
                if (click != null)
                    rowButton.onClick.AddListener(click);
            }

            if (layoutElement != null && preferredWidth > 0f)
                layoutElement.preferredWidth = preferredWidth;
        }
    }
}
