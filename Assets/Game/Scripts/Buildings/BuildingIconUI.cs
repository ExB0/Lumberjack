
using UnityEngine;
using UnityEngine.UI;
using Buildings;

namespace Buildings
{
    [RequireComponent(typeof(RawImage))]
    public class BuildingIconUI : MonoBehaviour
    {
        [SerializeField] private Camera _renderCamera;

        private RawImage _rawImage;
        private UpgradableBuilding _building;

        private void Awake()
        {
            _rawImage = GetComponent<RawImage>();
        }

        private void OnEnable()
        {
            if (_building == null || !_building.IsReady)
            {
                return;
            }

            TurnOnRenderCamera();

            SetFOV();

            SetPositionY();

            RenderIcon();

            _rawImage.texture = _renderCamera.targetTexture;

            TurnOffRenderCamera();
        }

        public void SetUpgradableBuilding(UpgradableBuilding upgradableBuilding)
        {
            _building = upgradableBuilding;

            if (_building == null)
            {
                return;
            }

            if (_renderCamera.TryGetComponent(out ParentInstaller parentInstaller))
            {
                if (parentInstaller.Parent != null &&
                    _building.transform.parent != parentInstaller.Parent)
                {
                    _building.transform.SetParent(parentInstaller.Parent);
                }
            }
        }

        private void SetFOV()
        {
            float fov = _building.GetFOV();

            if (fov == 0)
            {
                return;
            }

            _renderCamera.fieldOfView = fov;
        }

        private void SetPositionY()
        {
            Vector3 position = _renderCamera.transform.localPosition;
            position.y = _building.GetPositionY();

            if(position.y == 0)
            {
                return ;
            }

            _renderCamera.transform.localPosition = position;
        }

        private void RenderIcon()
        {
            RenderTexture target = _renderCamera.targetTexture;

            if (target == null)
            {
                return;
            }

            RenderTexture previous = RenderTexture.active;

            RenderTexture.active = target;

            GL.Clear(true, true, _renderCamera.backgroundColor);

            RenderTexture.active = previous;

            _renderCamera.Render();
        }

        private void TurnOffRenderCamera()
        {
            _renderCamera.gameObject.SetActive(false);
            //Debug.Log("TurnOffRenderCamera");
        }

        private void TurnOnRenderCamera()
        {
            _renderCamera.gameObject.SetActive(true);
            //Debug.Log("TurnOnRenderCamera");
        }
    }
}
