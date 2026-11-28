using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Upgrader : CanvasMenuButton
    {
        [SerializeField] private ShopUpgrader _shopUpgrader;

        protected override Component Target => _shopUpgrader;
    }
}
