using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class MenuController : MonoBehaviour
    {
        [System.Serializable]
        public class MenuPage
        {
            [Tooltip("Имя страницы (для логов)")]
            public string name;

            [Tooltip("Кнопка, которая открывает эту страницу")]
            public Button openButton;

            [Tooltip("Canvas с этой страницей (должен иметь SmoothCanvas)")]
            public SmoothCanvas canvas;
        }

        [Header("Страницы меню")]
        [SerializeField] private MenuPage[] pages;

        [Header("Главный Canvas с кнопками")]
        [Tooltip("Canvas с кнопками навигации (ButtonsCanvas)")]
        [SerializeField] private SmoothCanvas buttonsCanvas;

        [Header("Дополнительные объекты")]
        [Tooltip("Например GameName — что скрывать при открытии страницы")]
        [SerializeField] private GameObject[] objectsToHideOnOpen;

        [Tooltip("Что включать при возврате в главное меню")]
        [SerializeField] private GameObject[] objectsToShowOnBack;

        private MenuPage currentPage;

        private void Start()
        {
            foreach (var page in pages)
            {
                if (page.openButton == null || page.canvas == null)
                {
                    Debug.LogWarning($"[MenuController] У страницы '{page.name}' не прокинуты ссылки!", this);
                    continue;
                }

                var capturedPage = page;
                page.openButton.onClick.AddListener(() => OpenPage(capturedPage));
            }
        }

        public void OpenPage(MenuPage page)
        {
            if (page == null || page.canvas == null) return;

            if (currentPage != null && currentPage.canvas != null)
                currentPage.canvas.Hide();

            if (buttonsCanvas != null)
                buttonsCanvas.Hide();

            foreach (var obj in objectsToHideOnOpen)
                if (obj != null) obj.SetActive(false);

            page.canvas.Show();
            currentPage = page;
        }

        public void BackToMain()
        {
            if (currentPage != null && currentPage.canvas != null)
                currentPage.canvas.Hide();

            currentPage = null;

            if (buttonsCanvas != null)
                buttonsCanvas.Show();

            foreach (var obj in objectsToShowOnBack)
                if (obj != null) obj.SetActive(true);
        }

        public void OpenPageByName(string pageName)
        {
            foreach (var page in pages)
            {
                if (page.name == pageName)
                {
                    OpenPage(page);
                    return;
                }
            }
            Debug.LogWarning($"[MenuController] Страница '{pageName}' не найдена!");
        }
    }
}