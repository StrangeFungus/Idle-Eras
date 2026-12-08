using UnityEngine;
using UnityEngine.EventSystems;

namespace IdleEras.UI
{
    /// <summary>
    /// Left click examines. Right click opens the item menu from ui.md.
    /// </summary>
    public class ItemContext : MonoBehaviour, IPointerClickHandler
    {
        HudController hud;
        string itemId;
        bool inBank;
        int quality = (int)IdleEras.Items.ItemQuality.Normal;

        public void Bind(HudController owner, string id, bool banked)
        {
            Bind(owner, id, banked, (int)IdleEras.Items.ItemQuality.Normal);
        }

        public void Bind(HudController owner, string id, bool banked, int itemQuality)
        {
            hud = owner;
            itemId = id;
            inBank = banked;
            quality = itemQuality;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (hud == null)
                return;

            if (eventData.button == PointerEventData.InputButton.Right)
                hud.OpenItemMenu(itemId, inBank, quality);
            else
                hud.ExamineItem(itemId, quality);
        }

        public void OpenMenu()
        {
            if (hud != null)
                hud.OpenItemMenu(itemId, inBank, quality);
        }

        public void Examine()
        {
            if (hud != null)
                hud.ExamineItem(itemId, quality);
        }
    }
}
