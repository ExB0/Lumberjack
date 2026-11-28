using UnityEngine;

namespace UI.MainMenu.Buttons
{
    public class Settings : CanvasMenuButton
    {
        [SerializeField] private Configurater _configurater;

        protected override Component Target => _configurater;
    }
}