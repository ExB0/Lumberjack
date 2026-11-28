using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class BuyingHelper : CanvasMenuButton
    {
        [SerializeField] private ShopHelper _shopHelper;

        protected override Component Target => _shopHelper;
    }
}
